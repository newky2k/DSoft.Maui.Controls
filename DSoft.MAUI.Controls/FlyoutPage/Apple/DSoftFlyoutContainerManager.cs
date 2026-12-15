// Portions of this file are based on the .NET MAUI FlyoutViewHandler (https://github.com/dotnet/maui).
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License.
// See THIRD-PARTY-NOTICES.md in the repository root for the full licence text.
#if IOS || MACCATALYST
using System;
using CoreGraphics;
using Microsoft.Maui;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Platform;
using DSoft.Maui.Controls.Core.Enums;
using UIKit;
using PointF = CoreGraphics.CGPoint;

namespace DSoft.Maui.Controls.Platforms;

/// <summary>
/// Manages flyout/detail split layout with pan gesture, tap-to-close, and animated show/hide.
/// Pure UIKit — no Controls references.
/// Communicates state changes back through <see cref="IDSoftFlyoutContainerDelegate"/>.
/// </summary>
internal class DSoftFlyoutContainerManager
{

	readonly WeakReference<IDSoftFlyoutContainerDelegate> _delegateRef;
	WeakReference<UIViewController> _parentVCRef;

	// Container views (plain UIViews that hold child VC views)
	UIView _flyoutContainerView;
	UIView _detailContainerView;
	UIView _clickOffView;

	// Cached colors so SetShadowBackgroundColor/SetScrimColor survive being called before
	// the containers exist (or after a future teardown/re-pack), instead of being lost.
	UIColor _shadowBackgroundColor;
	UIColor _scrimColor;

	// Whether the current layout pass wants the detail content dimmed via the click-off scrim
	// overlay (see PerformLayout). Recomputed on every layout since it depends on idiom/split state.
	bool _dimDetailWithScrim;

	// Gesture recognizers
	UIPanGestureRecognizer _panGesture;
	UITapGestureRecognizer _tapGesture;

	// Child VCs (managed via parent VC's containment API)
	UIViewController _flyoutVC;
	UIViewController _detailVC;

	bool _isPresented;
	bool _isGestureEnabled = true;
	bool _applyShadow;
	bool _skipShadowInSplitMode;
	bool _preservePresentedStateOnTransition;
	bool _initialLayoutFinished;
	bool _flyoutOverlapsDetail;

	FlyoutBehavior _flyoutBehavior = FlyoutBehavior.Flyout;
	FlowDirection _flowDirection = FlowDirection.MatchParent;
	double _flyoutWidth = -1; // -1 means platform default
	double _flyoutHeight = -1; // -1 means full height
	double _flyoutWidthRatio = -1; // -1 means unset
	FlyoutSide _flyoutSide = FlyoutSide.Auto;
	FlyoutPresentation _presentation = FlyoutPresentation.Auto;


	internal DSoftFlyoutContainerManager(IDSoftFlyoutContainerDelegate containerDelegate)
	{
		_delegateRef = new WeakReference<IDSoftFlyoutContainerDelegate>(containerDelegate);
	}


	/// <summary>
	/// On iPad, the flyout overlaps the detail (slides over from left).
	/// On iPhone, the detail slides right to reveal the flyout behind it.
	/// Consumers can override via <see cref="IDSoftFlyoutContainerDelegate.GetFlyoutOverlapsDetail"/> to force overlay mode.
	/// </summary>
	bool FlyoutOverlapsDetailsInPopoverMode => _presentation switch
	{
		FlyoutPresentation.Overlay => true,
		FlyoutPresentation.Push => false,
		_ => _flyoutOverlapsDetail || UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Pad,
	};

	bool IsRTL => _flowDirection == FlowDirection.RightToLeft;

	/// <summary>True when the flyout is docked to the right edge. Drives all side-dependent layout and gesture maths.</summary>
	bool IsRight => _flyoutSide switch
	{
		FlyoutSide.Left => false,
		FlyoutSide.Right => true,
		_ => IsRTL,
	};

	UIView ParentView => _parentVCRef is not null && _parentVCRef.TryGetTarget(out var vc) ? vc.View : null;

	/// <summary>
	/// The currently-hosted Detail child VC. Used by <see cref="DSoftFlyoutContainerViewController"/>
	/// to route status-bar/home-indicator delegate queries explicitly to Detail, matching the
	/// legacy renderer's behavior (it never asked the Flyout VC for these).
	/// </summary>
	internal UIViewController ActiveDetailViewController => _detailVC;

	/// <summary>Exposes the scrim (click-off) view so callers can apply brush-based backgrounds (e.g. gradients). Used by Shell.</summary>
	internal UIView ScrimView => _clickOffView;

	bool ShouldShowSplitMode
	{
		get
		{
			// Split works in both presentation styles so phones in landscape, foldables and
			// dual-screen devices can show the flyout beside the detail.
			// FlyoutBehavior is already resolved by Controls: Locked = split, Flyout = not-split.
			// Trust it — don't recompute from raw bounds,
			// or Popover/SplitOnPortrait will split incorrectly.
			return _flyoutBehavior == FlyoutBehavior.Locked;
		}
	}


	/// <summary>
	/// Called from the container VC's ViewDidLoad. Sets up the view hierarchy
	/// and stores the parent VC reference for containment API calls.
	/// </summary>
	internal void SetupContainerViews(UIViewController parentVC)
	{
		_parentVCRef = new WeakReference<UIViewController>(parentVC);

		// Query Shell-vs-FlyoutPage behavior differences from the delegate before PackContainers
		// reads _flyoutOverlapsDetail to decide the z-order of flyout vs detail containers.
		if (_delegateRef.TryGetTarget(out var configDelegate))
		{
			_flyoutOverlapsDetail = configDelegate.GetFlyoutOverlapsDetail();
			_skipShadowInSplitMode = configDelegate.GetSkipShadowInSplitMode();
			_preservePresentedStateOnTransition = configDelegate.GetPreservePresentedStateOnTransition();
		}

		var parentView = parentVC.View!;
		_flyoutContainerView = new UIView { ClipsToBounds = true };
		_detailContainerView = new UIView { BackgroundColor = UIColor.Black, ClipsToBounds = true };
		_clickOffView = new UIView { BackgroundColor = new UIColor(0, 0, 0, 0) };

		PackContainers(parentView);
		SetupTapGesture();
		UpdatePanGesture();
	}

	/// <summary>
	/// Called from handler when parent VC's view lays out subviews.
	/// </summary>
	internal void OnParentViewDidLayoutSubviews()
	{
		LayoutPanes(animated: false);

		if (!_initialLayoutFinished)
		{
			_initialLayoutFinished = true;

			// Read IsPresented from virtual view at layout time, as the value
			// may differ from _isPresented due to FlyoutPage internal validation.
			bool isPresented = _isPresented;
			if (_delegateRef.TryGetTarget(out var del))
			{
				isPresented = del.GetCurrentIsPresented();
			}

			// Locked behavior ensures the flyout is always open; ShouldShowSplitMode is no longer
			// true for Shell (see _flyoutOverlapsDetail guard), so check _flyoutBehavior directly.
			if (ShouldShowSplitMode || _flyoutBehavior == FlyoutBehavior.Locked)
			{
				SetPresented(true, animated: false, notifyDelegate: false);
			}
			else
			{
				SetPresented(isPresented, animated: false, notifyDelegate: false);
			}

			// Behavior may have resolved before the first layout, so refresh the bar button now.
			NotifyLeftBarButtonNeedsUpdate();
		}
	}

	/// <summary>
	/// Called from handler when parent VC transitions size (rotation, multitasking).
	/// </summary>
	internal void OnParentViewWillTransitionToSize(CGSize toSize)
	{

		if (!OperatingSystem.IsMacCatalyst())
		{
			bool shouldSplit = ShouldShowSplitMode;
			if (FlyoutOverlapsDetailsInPopoverMode)
			{
				// notifyDelegate: false — rotation is platform-initiated.
				// Preserve manual presented state only if the consumer opted in (see IDSoftFlyoutContainerDelegate.GetPreservePresentedStateOnTransition).
				bool targetPresented = shouldSplit || (_preservePresentedStateOnTransition && _isPresented);
				SetPresented(targetPresented, animated: true, notifyDelegate: false);
			}
			else if (!shouldSplit && _isPresented)
			{
				// iPhone rotation: notify delegate so virtual view stays in sync.
				SetPresented(false, animated: true, notifyDelegate: true);
			}
		}

		NotifyLeftBarButtonNeedsUpdate();
	}

	/// <summary>
	/// Called from container VC's ViewDidAppear.
	/// </summary>
	internal void OnViewDidAppear()
	{
		if (_delegateRef.TryGetTarget(out var del))
		{
			del.OnViewDidAppear();
		}
	}

	/// <summary>
	/// Called from container VC's ViewWillDisappear.
	/// </summary>
	internal void OnViewWillDisappear()
	{
		if (_delegateRef.TryGetTarget(out var del))
		{
			del.OnViewWillDisappear();
		}
	}


	internal void SetFlyoutViewController(UIViewController flyoutVC)
	{
		if (_parentVCRef is null || !_parentVCRef.TryGetTarget(out var parentVC))
		{
			return;
		}

		if (_flyoutVC is not null)
		{
			_flyoutVC.WillMoveToParentViewController(null);
			_flyoutVC.View?.RemoveFromSuperview();
			_flyoutVC.RemoveFromParentViewController();
		}

		_flyoutVC = flyoutVC;

		if (_flyoutVC is not null && _flyoutContainerView is not null)
		{
			parentVC.AddChildViewController(_flyoutVC);
			if (_flyoutVC.View is not null)
			{
				_flyoutContainerView.AddSubview(_flyoutVC.View);
				_flyoutVC.View.Frame = _flyoutContainerView.Bounds;
			}
			_flyoutVC.DidMoveToParentViewController(parentVC);
		}

		NotifyLeftBarButtonNeedsUpdate();
	}

	internal void SetDetailViewController(UIViewController detailVC)
	{
		if (_parentVCRef is null || !_parentVCRef.TryGetTarget(out var parentVC))
		{
			return;
		}

		if (_detailVC is not null)
		{
			_detailVC.WillMoveToParentViewController(null);
			_detailVC.View?.RemoveFromSuperview();
			_detailVC.RemoveFromParentViewController();
		}

		_detailVC = detailVC;

		if (_detailVC is not null && _detailContainerView is not null)
		{
			parentVC.AddChildViewController(_detailVC);
			if (_detailVC.View is not null)
			{
				_detailContainerView.AddSubview(_detailVC.View);
				_detailVC.View.Frame = _detailContainerView.Bounds;
			}
			_detailVC.DidMoveToParentViewController(parentVC);
		}

		// Detail drives status bar/home-indicator preferences, so invalidate both on swap.
		parentVC.SetNeedsStatusBarAppearanceUpdate();
		parentVC.SetNeedsUpdateOfHomeIndicatorAutoHidden();

		// A newly-attached Detail VC (and its UINavigationBar, if any) needs the
		// current flow direction applied — it won't have picked it up otherwise.
		ApplySemanticContentAttribute();

		ToggleAccessibilityElementsHidden();
		NotifyLeftBarButtonNeedsUpdate();
	}


	internal void UpdateIsPresented(bool isPresented, bool animated)
	{
		if (_isPresented == isPresented)
		{
			UpdateClickOffView();
			return;
		}

		// Cannot open when Disabled
		if (isPresented && _flyoutBehavior == FlyoutBehavior.Disabled)
		{
			return;
		}

		// Cannot close when Locked (Split) or in split mode
		if (!isPresented && (_flyoutBehavior == FlyoutBehavior.Locked || ShouldShowSplitMode))
		{
			return;
		}

		SetPresented(isPresented, animated, notifyDelegate: false);
	}

	internal void UpdateFlyoutBehavior(FlyoutBehavior behavior)
	{
		var previousBehavior = _flyoutBehavior;
		_flyoutBehavior = behavior;
		if (!_initialLayoutFinished)
		{
			return;
		}

		// Resolving to Flyout mode: preserve presented state only if opted in (see IDSoftFlyoutContainerDelegate.GetPreservePresentedStateOnTransition),
		// otherwise force-close/open to match ShouldShowSplitMode.
		bool shouldPresent;
		if (behavior == FlyoutBehavior.Disabled)
		{
			shouldPresent = false;
		}
		else if (behavior == FlyoutBehavior.Locked)
		{
			shouldPresent = true;
		}
		else
		{
			shouldPresent = _preservePresentedStateOnTransition ? _isPresented : ShouldShowSplitMode;
		}

		bool stateChanged = shouldPresent != _isPresented;

		if (stateChanged)
		{
			// Notify delegate so VirtualView.IsPresented and IsPresentedChanged stay in sync.
			// Safe because the mapper fires after ShouldShowSplitMode has settled;
			// the guard in OnPresentedChangedByGesture handles any remaining edge cases.
			SetPresented(shouldPresent, animated: true, notifyDelegate: true);
		}
		else
		{
			LayoutPanes(animated: true);
			UpdateClickOffView();
			ToggleAccessibilityElementsHidden();
		}

		// Only update the bar button when behavior or presented state actually changed.
		// Skipping redundant calls prevents excessive ShouldShowToolbarButton invocations
		// when the same behavior is re-applied (e.g., repeated DisplayInfoChanged events).
		if (previousBehavior != behavior || stateChanged)
		{
			NotifyLeftBarButtonNeedsUpdate();
		}
	}

	internal void UpdateFlyoutWidth(double width, double ratio)
	{
		_flyoutWidth = width;
		_flyoutWidthRatio = ratio;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: false);
		}
	}

	internal void UpdateFlyoutSide(FlyoutSide side)
	{
		if (_flyoutSide == side)
		{
			return;
		}

		_flyoutSide = side;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: false);
			NotifyLeftBarButtonNeedsUpdate();
		}
	}

	internal void UpdateFlyoutPresentation(FlyoutPresentation presentation)
	{
		if (_presentation == presentation)
		{
			return;
		}

		_presentation = presentation;

		var parentView = ParentView;
		if (parentView is not null)
		{
			// Re-stack the containers: push has the detail above the flyout, overlay the reverse.
			PackContainers(parentView);

			// Re-adding the containers puts them above the dim layer, which would hide it. Re-insert it in the right place.
			if (_clickOffView?.Superview is not null)
			{
				_clickOffView.RemoveFromSuperview();
			}
		}

		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: false);
			UpdateClickOffView();
		}
	}

	/// <summary>Used by Shell, which supports a fixed flyout height; FlyoutPage always uses full height.</summary>
	internal void UpdateFlyoutHeight(double height)
	{
		_flyoutHeight = height;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: false);
		}
	}

	internal void UpdateIsGestureEnabled(bool enabled)
	{
		_isGestureEnabled = enabled;
		UpdatePanGesture();
	}

	internal void UpdateFlowDirection(FlowDirection direction)
	{
		bool directionChanged = _flowDirection != direction;
		_flowDirection = direction;
		ApplySemanticContentAttribute();

		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: false);

			// Recreate the hamburger bar button on real flow-direction changes so it
			// renders correctly. Initial setup is notified by SetDetailViewController /
			// SetFlyoutViewController.
			if (directionChanged)
			{
				NotifyLeftBarButtonNeedsUpdate();
			}
		}
	}

	/// <summary>
	/// Mirrors the Detail's UINavigationController view and NavigationBar for RTL/LTR,
	/// since neither inherits SemanticContentAttribute from its parent view.
	/// </summary>
	void ApplySemanticContentAttribute()
	{
		if (_detailVC is UINavigationController navController)
		{
			var semanticAttr = IsRTL
				? UISemanticContentAttribute.ForceRightToLeft
				: UISemanticContentAttribute.ForceLeftToRight;

			if (navController.View is not null)
			{
				navController.View.SemanticContentAttribute = semanticAttr;
			}
			navController.NavigationBar.SemanticContentAttribute = semanticAttr;
		}
	}

	internal void UpdateApplyShadow(bool applyShadow)
	{
		if (_applyShadow == applyShadow)
		{
			return;
		}

		_applyShadow = applyShadow;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: true);
		}
	}


	/// <summary>Sets the background color shown behind the detail content when <see cref="UpdateApplyShadow"/> dims it.
	/// Defaults to black. Pass <see cref="UIColor.SystemBackground"/> to replicate a light-overlay dim (Shell's historical behavior). Used by Shell.</summary>
	internal void SetShadowBackgroundColor(UIColor color)
	{
		_shadowBackgroundColor = color;

		if (_detailContainerView is not null)
		{
			_detailContainerView.BackgroundColor = color;
		}
	}

	/// <summary>Sets the scrim (click-off overlay) background color. Pass <c>null</c> to fall back to the default dim/clear behavior computed during layout (see <see cref="_dimDetailWithScrim"/>), which isn't always fully transparent. Used by Shell.</summary>
	internal void SetScrimColor(UIColor color)
	{
		_scrimColor = color;

		if (_clickOffView is not null)
		{
			_clickOffView.BackgroundColor = ScrimBackground();
		}
	}

	internal void TearDown()
	{
		if (_tapGesture is not null)
		{
			_clickOffView?.RemoveGestureRecognizer(_tapGesture);
			_tapGesture.Dispose();
			_tapGesture = null;
		}

		if (_panGesture is not null)
		{
			ParentView?.RemoveGestureRecognizer(_panGesture);
			_panGesture.Dispose();
			_panGesture = null;
		}

		_clickOffView?.RemoveFromSuperview();
		_clickOffView?.Dispose();
		_clickOffView = null;

		// Remove child VCs via containment API
		SetFlyoutViewController(null);
		SetDetailViewController(null);

		_flyoutContainerView?.RemoveFromSuperview();
		_flyoutContainerView?.Dispose();
		_flyoutContainerView = null;

		_detailContainerView?.RemoveFromSuperview();
		_detailContainerView?.Dispose();
		_detailContainerView = null;
	}


	void LayoutPanes(bool animated)
	{
		var parentView = ParentView;
		if (parentView is null || _flyoutContainerView is null || _detailContainerView is null)
		{
			return;
		}

		// Split always lays out like the overlay case: flyout docked at the edge, detail narrowed beside it.
		bool useOverlay = FlyoutOverlapsDetailsInPopoverMode || ShouldShowSplitMode;

		var frame = parentView.Bounds;

		// Apply safe area insets when the page has opted in (IgnoreSafeArea = false).
		// By default on iOS, IgnoreSafeArea = true so this is skipped.
		bool ignoreSafeArea = _delegateRef.TryGetTarget(out var safeAreaDel) && safeAreaDel.GetIgnoreSafeArea();
		if (OperatingSystem.IsIOSVersionAtLeast(11) && !ignoreSafeArea)
		{
			var safeAreaTop = parentView.SafeAreaInsets.Top;
			if (safeAreaTop > 0)
			{
				frame.Y = safeAreaTop;
				frame.Height -= safeAreaTop;
			}
		}

		var flyoutFrame = frame;
		nfloat opacity = 1;
		_dimDetailWithScrim = false;

		// Apply custom flyout height when set; default uses full frame height.
		if (_flyoutHeight > 0)
		{
			flyoutFrame.Height = (nfloat)_flyoutHeight;
		}

		// Calculate flyout width
		flyoutFrame.Width = GetFlyoutWidth(frame);

		// RTL: flyout on right side (phone mode only)
		if (IsRight && !useOverlay)
		{
			flyoutFrame.X = (int)(frame.Width - flyoutFrame.Width);
		}

		// Calculate detail frame
		var detailFrame = frame;
		if (_isPresented)
		{
			if (!useOverlay || ShouldShowSplitMode)
			{
				// Handle RTL positioning for split and locked modes.
				if (IsRight && ShouldShowSplitMode && (!_flyoutOverlapsDetail || _flyoutBehavior == FlyoutBehavior.Locked))
				{
					detailFrame.X = 0;
				}
				else
				{
					detailFrame.X += flyoutFrame.Width;
				}
			}

			if (useOverlay && ShouldShowSplitMode)
			{
				detailFrame.Width -= flyoutFrame.Width;
			}

			// Shadow only makes sense in overlay mode (flyout on top of detail).
			// Skip dimming when opted in (see IDSoftFlyoutContainerDelegate.GetSkipShadowInSplitMode) and either:
			//  - the idiom is Pad or Mac Catalyst (desktop/tablet split-view UX never dims the detail pane), or
			//  - ShouldShowSplitMode is true (covers Shell's Locked+RTL split layout on iPhone too, not just Pad/Mac).
			bool isDesktopOrTabletIdiom = UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Pad
				|| OperatingSystem.IsMacCatalyst();
			if (_applyShadow && !(_skipShadowInSplitMode && (isDesktopOrTabletIdiom || ShouldShowSplitMode)))
			{
				if (useOverlay)
				{
					// Overlay: dim with the click-off scrim, which also covers the nav bar.
					_dimDetailWithScrim = true;
				}
				else
				{
					// Push: fade the detail itself, animated with the slide. This matches the interactive
					// drag (ApplyShadowDuringGesture) and the .NET 10 renderer, so a button tap and a drag look the same.
					opacity = 0.5f;
				}
			}
		}

		// RTL detail offset (phone mode)
		if (IsRight && !useOverlay)
		{
			detailFrame.X = detailFrame.X * -1;
		}

		// Dim the detail content via the click-off scrim overlay rather than Layer.Opacity — see
		// the comment above where _dimDetailWithScrim is set for why. Fall back to the
		// consumer-supplied _scrimColor (set via SetScrimColor) instead of Clear when not
		// dimming, so a custom FlyoutBackdrop isn't wiped out by this layout pass.
		if (_clickOffView is not null)
		{
			_clickOffView.BackgroundColor = ScrimBackground();
		}

		// Animate or set detail frame
		var detailChildView = _detailVC?.View;
		if (animated && !useOverlay)
		{
			UIView.Animate(0.250, 0, UIViewAnimationOptions.CurveEaseOut, () =>
			{
				_detailContainerView.Frame = detailFrame;
				if (detailChildView is not null)
				{
					detailChildView.Layer.Opacity = (float)opacity;
				}
			}, () => { });
		}
		else
		{
			_detailContainerView.Frame = detailFrame;
			if (detailChildView is not null)
			{
				detailChildView.Layer.Opacity = (float)opacity;
			}
		}

		// Calculate flyout frame for overlap mode (iPad popover)
		if (useOverlay)
		{
			if (!_isPresented)
			{
				if (!IsRight)
				{
					flyoutFrame.X -= flyoutFrame.Width;
				}
				else
				{
					flyoutFrame.X = frame.Width;
				}
			}
			else if (IsRight)
			{
				if (ShouldShowSplitMode)
				{
					flyoutFrame.X = detailFrame.Width;
				}
				else
				{
					flyoutFrame.X = frame.Width - flyoutFrame.Width;
				}
			}
		}

		// Animate or set flyout frame. Push animates it too: its frame only changes when the flyout width does (for example when a
		// foldable changes posture), and snapping it while the detail slides leaves a gap.
		if (animated && useOverlay)
		{
			UIView.Animate(0.250, 0, UIViewAnimationOptions.CurveEaseOut, () =>
			{
				_flyoutContainerView.Frame = flyoutFrame;
				if (detailChildView is not null)
				{
					detailChildView.Layer.Opacity = (float)opacity;
				}
			}, () => { });
		}
		else if (animated)
		{
			UIView.Animate(0.250, 0, UIViewAnimationOptions.CurveEaseOut, () => _flyoutContainerView.Frame = flyoutFrame, () => { });
		}
		else
		{
			_flyoutContainerView.Frame = flyoutFrame;
		}

		// Resize child VC views to fill containers
		ResizeChildToContainer(_flyoutVC, _flyoutContainerView);
		ResizeChildToContainer(_detailVC, _detailContainerView);

		// Notify delegate of bounds
		NotifyLayoutBoundsChanged(flyoutFrame, detailFrame, frame);

		if (_isPresented)
		{
			UpdateClickOffViewFrame();
		}
	}

	static void ResizeChildToContainer(UIViewController childVC, UIView containerView)
	{
		if (childVC?.View is not null)
		{
			childVC.View.Frame = containerView.Bounds;
		}
	}

	// Pages narrower than this are treated as a phone. The idiom can't be used: a dual-screen phone reports the phone idiom.
	const double PhoneWidthLimit = 600;
	const double DefaultWideWidth = 320;

	HingeState _hinge;
	bool _followHinge = true;

	internal void UpdateFollowHinge(bool follow)
	{
		if (_followHinge == follow)
		{
			return;
		}

		_followHinge = follow;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: true);
		}
	}


	internal void UpdateHinge(HingeState hinge)
	{
		if (_hinge == hinge)
		{
			return;
		}

		_hinge = hinge;
		if (_initialLayoutFinished)
		{
			LayoutPanes(animated: true);
		}
	}

	nfloat GetFlyoutWidth(CGRect containerFrame)
	{
		if (_flyoutWidth > 0)
		{
			return (nfloat)Math.Min(_flyoutWidth, containerFrame.Width);
		}

		// A foldable or dual-screen phone that is open, with the page spanning both screens, is not a standard phone, so it does not
		// get the phone width (80% of the page would be far too wide). The menu takes a fixed width, or half the page while the
		// device is partly open unless the page was told not to follow the hinge. Closed (one screen) and devices that report no
		// hinge fall through to the normal phone rules.
		bool spanned = containerFrame.Width >= PhoneWidthLimit;
		bool foldableOpen = _hinge == HingeState.PartiallyOpen || _hinge == HingeState.FullyOpen;
		if (spanned && foldableOpen)
		{
			if (_followHinge && _hinge == HingeState.PartiallyOpen)
			{
				return (nfloat)(int)(containerFrame.Width * 0.5);
			}

			return (nfloat)Math.Min(DefaultWideWidth, containerFrame.Width);
		}

		// Docked beside the detail with no explicit width, like Apple's Mail app. Tablet or desktop: a fixed sidebar. A phone
		// idiom device without a hinge reading (a dual-screen phone spanned across both screens): half the page.
		if (ShouldShowSplitMode)
		{
			bool tablet = OperatingSystem.IsMacCatalyst() || UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Pad;
			return tablet
				? (nfloat)Math.Min(DefaultWideWidth, containerFrame.Width)
				: (nfloat)(int)(containerFrame.Width * 0.5);
		}

		if (_flyoutWidthRatio > 0)
		{
			// A ratio was set. Phone-sized page: that fraction of the page. Wider page (tablet, dual-screen phone): a fixed width,
			// so the flyout does not change size with the screen.
			if (containerFrame.Width < PhoneWidthLimit)
			{
				return (nfloat)(int)(containerFrame.Width * Math.Min(_flyoutWidthRatio, 1));
			}

			return (nfloat)Math.Min(DefaultWideWidth, containerFrame.Width);
		}

		// Nothing set: same as the standard FlyoutPage.
		// iPad: always 320pt (matches old SlideFlyoutTransition and UIKit popover default).
		// iPhone: 80% of shorter dimension regardless of overlay mode — matches old renderer.
		if (UIDevice.CurrentDevice.UserInterfaceIdiom == UIUserInterfaceIdiom.Pad)
		{
			return 320;
		}

		return (nfloat)(int)(Math.Min(containerFrame.Width, containerFrame.Height) * 0.8);
	}


	void SetPresented(bool value, bool animated, bool notifyDelegate)
	{
		if (_isPresented == value && _initialLayoutFinished)
		{
			UpdateClickOffView();
			return;
		}

		_isPresented = value;
		LayoutPanes(animated);
		UpdateClickOffView(animated);
		ToggleAccessibilityElementsHidden();

		if (notifyDelegate)
		{
			if (_delegateRef.TryGetTarget(out var del))
			{
				del.OnPresentedChangedByGesture(value);
			}
		}
	}


	void UpdateClickOffView(bool animated = false)
	{
		if (_clickOffView is null)
		{
			return;
		}

		if (ShouldShowSplitMode)
		{
			RemoveClickOffView();
			return;
		}

		if (_isPresented)
		{
			AddClickOffView(animated);
		}
		else
		{
			RemoveClickOffView(animated);
		}
	}

	void AddClickOffView(bool animated = false)
	{
		var parentView = ParentView;
		if (_clickOffView is null || parentView is null)
		{
			return;
		}

		if (_clickOffView.Superview == parentView)
		{
			_clickOffView.Layer.RemoveAllAnimations();
			_clickOffView.Alpha = 1;
			return;
		}

		// In overlay mode, insert below the flyout so the flyout covers the left portion of any
		// gradient backdrop — matching the old ShellFlyoutRenderer TapoffView behavior.
		if (FlyoutOverlapsDetailsInPopoverMode && _flyoutContainerView is not null)
		{
			parentView.InsertSubviewBelow(_clickOffView, _flyoutContainerView);
		}
		else
		{
			parentView.AddSubview(_clickOffView);
		}

		UpdateClickOffViewFrame();

		// Fade the scrim in with the flyout rather than snapping it on.
		if (animated)
		{
			_clickOffView.Alpha = 0;
			UIView.Animate(0.250, 0, UIViewAnimationOptions.CurveEaseOut, () => _clickOffView.Alpha = 1, () => { });
		}
		else
		{
			_clickOffView.Alpha = 1;
		}
	}

	/// <summary>
	/// Scrim colour. Only the overlay presentation paints the scrim: the push presentation fades the detail itself, and the scrim
	/// (which is laid out at the final detail frame) would otherwise show as a band that jumps ahead of the sliding detail.
	/// </summary>
	UIColor ScrimBackground()
	{
		if (!FlyoutOverlapsDetailsInPopoverMode)
		{
			return UIColor.Clear;
		}

		return _scrimColor ?? (_dimDetailWithScrim ? UIColor.SystemBackground.ColorWithAlpha(0.5f) : UIColor.Clear);
	}

	void UpdateClickOffViewFrame()
	{
		if (_clickOffView is null || _flyoutContainerView is null || _detailContainerView is null)
		{
			return;
		}

		if (FlyoutOverlapsDetailsInPopoverMode)
		{
			// Full-width frame — the flyout container sits on top and covers the left portion.
			// This lets a gradient backdrop render across the full width while only the
			// area to the right of the flyout is visible, matching the old renderer behavior.
			var detailsFrame = _detailContainerView.Frame;
			_clickOffView.Frame = new CGRect(0, detailsFrame.Y, detailsFrame.Width, detailsFrame.Height);
		}
		else
		{
			_clickOffView.Frame = _detailContainerView.Frame;
		}
	}

	void RemoveClickOffView(bool animated = false)
	{
		var scrim = _clickOffView;
		if (scrim is null || scrim.Superview is null)
		{
			return;
		}

		if (!animated)
		{
			scrim.RemoveFromSuperview();
			scrim.Alpha = 1;
			return;
		}

		UIView.Animate(0.250, 0, UIViewAnimationOptions.CurveEaseOut, () => scrim.Alpha = 0, () =>
		{
			// Only remove when it was not shown again meanwhile.
			if (!_isPresented || ShouldShowSplitMode)
			{
				scrim.RemoveFromSuperview();
			}

			scrim.Alpha = 1;
		});
	}


	void PackContainers(UIView parentView)
	{
		if (_flyoutContainerView is null || _detailContainerView is null)
		{
			return;
		}

		if (!FlyoutOverlapsDetailsInPopoverMode)
		{
			// Phone: flyout behind, detail on top
			parentView.AddSubview(_flyoutContainerView);
			parentView.AddSubview(_detailContainerView);
		}
		else
		{
			// iPad: detail behind, flyout on top
			parentView.AddSubview(_detailContainerView);
			parentView.AddSubview(_flyoutContainerView);
		}

		// Re-apply any colors requested before the containers existed (or across a future
		// teardown/re-pack), so SetShadowBackgroundColor/SetScrimColor calls are never lost.
		if (_shadowBackgroundColor is not null)
		{
			_detailContainerView.BackgroundColor = _shadowBackgroundColor;
		}

		if (_clickOffView is not null)
		{
			_clickOffView.BackgroundColor = ScrimBackground();
		}
	}


	void SetupTapGesture()
	{
		if (_clickOffView is null)
		{
			return;
		}

		_tapGesture = new UITapGestureRecognizer(() =>
		{
			SetPresented(false, animated: true, notifyDelegate: true);
		});

		if (FlyoutOverlapsDetailsInPopoverMode)
		{
			_tapGesture.ShouldReceiveTouch = (_, _) =>
				!ShouldShowSplitMode && _isPresented;
		}

		_clickOffView.AddGestureRecognizer(_tapGesture);
	}


	void UpdatePanGesture()
	{
		var parentView = ParentView;
		if (parentView is null)
		{
			return;
		}

		if (!_isGestureEnabled)
		{
			if (_panGesture is not null)
			{
				parentView.RemoveGestureRecognizer(_panGesture);
			}
			return;
		}

		if (_panGesture is not null)
		{
			parentView.AddGestureRecognizer(_panGesture);
			return;
		}

		var center = new PointF();
		_panGesture = new UIPanGestureRecognizer(g =>
		{
			int directionModifier = IsRight ? -1 : 1;

			switch (g.State)
			{
				case UIGestureRecognizerState.Began:
					center = g.LocationInView(g.View);
					break;

				case UIGestureRecognizerState.Changed:
					HandlePanChanged(g, center, directionModifier);
					break;

				case UIGestureRecognizerState.Ended:
					HandlePanEnded(directionModifier);
					break;
			}
		});

		_panGesture.CancelsTouchesInView = false;
		_panGesture.ShouldReceiveTouch = (_, t) =>
			!(t.View is UISlider) &&
			!IsSwipeView(t.View) &&
			!ShouldShowSplitMode &&
			_flyoutBehavior != FlyoutBehavior.Disabled;
		_panGesture.MaximumNumberOfTouches = 2;

		parentView.AddGestureRecognizer(_panGesture);
	}

	void HandlePanChanged(UIPanGestureRecognizer g, PointF center, int directionModifier)
	{
		if (_flyoutContainerView is null || _detailContainerView is null)
		{
			return;
		}

		var currentPosition = g.LocationInView(g.View);
		var motion = (currentPosition.X - center.X) * directionModifier;

		if (!FlyoutOverlapsDetailsInPopoverMode)
		{
			// Phone mode: move detail view
			var targetFrame = _detailContainerView.Frame;
			var flyoutWidth = _flyoutContainerView.Frame.Width;

			if (_isPresented)
			{
				targetFrame.X = (nfloat)Math.Max(0, flyoutWidth + Math.Min(0, motion));
			}
			else
			{
				targetFrame.X = (nfloat)Math.Min(flyoutWidth, Math.Max(0, motion));
			}

			targetFrame.X = targetFrame.X * directionModifier;
			ApplyShadowDuringGesture(targetFrame);
			_detailContainerView.Frame = targetFrame;
		}
		else
		{
			// iPad popover mode: move flyout view
			var targetFrame = _flyoutContainerView.Frame;
			var flyoutWidth = _flyoutContainerView.Frame.Width;

			if (_isPresented)
			{
				targetFrame.X = (nfloat)Math.Max(-flyoutWidth, Math.Min(0, motion));
			}
			else
			{
				targetFrame.X = (nfloat)Math.Min(0, Math.Max(0, motion) - flyoutWidth);
			}

			if (IsRight)
			{
				var containerWidth = ParentView!.Bounds.Width;
				targetFrame.X = (nfloat)(containerWidth - (flyoutWidth + targetFrame.X));
			}

			ApplyShadowDuringGesture(targetFrame);
			_flyoutContainerView.Frame = targetFrame;
		}
	}

	void HandlePanEnded(int directionModifier)
	{
		if (_flyoutContainerView is null || _detailContainerView is null)
		{
			return;
		}

		if (!FlyoutOverlapsDetailsInPopoverMode)
		{
			var detailFrame = _detailContainerView.Frame;
			var flyoutWidth = _flyoutContainerView.Frame.Width;

			if (_isPresented)
			{
				if (detailFrame.X * directionModifier < flyoutWidth * 0.75)
				{
					SetPresented(false, animated: true, notifyDelegate: true);
				}
				else
				{
					LayoutPanes(animated: true);
				}
			}
			else
			{
				if (detailFrame.X * directionModifier > flyoutWidth * 0.25)
				{
					SetPresented(true, animated: true, notifyDelegate: true);
				}
				else
				{
					LayoutPanes(animated: true);
				}
			}
		}
		else
		{
			var flyoutFrame = _flyoutContainerView.Frame;
			var flyoutOffsetX = flyoutFrame.X + flyoutFrame.Width;

			if (IsRight)
			{
				flyoutOffsetX = (nfloat)(ParentView!.Bounds.Width - flyoutFrame.X);
			}

			var flyoutWidth = flyoutFrame.Width;

			if (_isPresented)
			{
				if (flyoutOffsetX < flyoutWidth * 0.75)
				{
					SetPresented(false, animated: true, notifyDelegate: true);
				}
				else
				{
					LayoutPanes(animated: true);
				}
			}
			else
			{
				if (flyoutOffsetX > flyoutWidth * 0.25)
				{
					SetPresented(true, animated: true, notifyDelegate: true);
				}
				else
				{
					LayoutPanes(animated: true);
				}
			}
		}
	}

	void ApplyShadowDuringGesture(CGRect targetFrame)
	{
		if (!_applyShadow || _flyoutContainerView is null)
		{
			return;
		}

		var detailChildView = _detailVC?.View;
		if (detailChildView is null)
		{
			return;
		}

		var flyoutWidth = _flyoutContainerView.Frame.Width;
		nfloat openProgress;

		if (!FlyoutOverlapsDetailsInPopoverMode)
		{
			openProgress = !IsRight
				? targetFrame.X / flyoutWidth
				: (nfloat)((ParentView!.Bounds.Width - targetFrame.GetMaxX()) / flyoutWidth);
		}
		else
		{
			openProgress = !IsRight
				? (targetFrame.X + flyoutWidth) / flyoutWidth
				: (nfloat)((ParentView!.Bounds.Width - targetFrame.X) / flyoutWidth);
		}

		var opacity = (float)(0.5 + (0.5 * (1 - openProgress)));
		detailChildView.Layer.Opacity = opacity;
	}


	void ToggleAccessibilityElementsHidden()
	{
		bool isModalFlyout = _isPresented && !ShouldShowSplitMode && _flyoutOverlapsDetail;

		if (_flyoutContainerView is not null)
		{
			_flyoutContainerView.AccessibilityElementsHidden = !_isPresented;
			_flyoutContainerView.AccessibilityViewIsModal = isModalFlyout;
		}

		if (_detailContainerView is not null)
		{
			// Use _flyoutOverlapsDetail (not the idiom-inclusive FlyoutOverlapsDetailsInPopoverMode)
			// so only Shell's explicit "always overlay" mode skips hiding. Otherwise FlyoutPage on
			// iPad would wrongly stay "accessible" while the scrim still blocks taps on it.
			bool shouldHideDetail = _isPresented && !ShouldShowSplitMode && !_flyoutOverlapsDetail;
			_detailContainerView.AccessibilityElementsHidden = shouldHideDetail;
		}
	}


	static bool IsSwipeView(UIView view)
	{
		if (view is null)
		{
			return false;
		}

		if (view.Superview is MauiSwipeView)
		{
			return true;
		}

		return IsSwipeView(view.Superview);
	}

	void NotifyLayoutBoundsChanged(CGRect flyoutFrame, CGRect detailFrame, CGRect containerFrame)
	{
		if (!_delegateRef.TryGetTarget(out var del))
		{
			return;
		}

		var flyoutBounds = new Rect(flyoutFrame.X, 0, flyoutFrame.Width, flyoutFrame.Height);
		var detailBounds = new Rect(detailFrame.X, 0, containerFrame.Width, containerFrame.Height);
		del.OnLayoutBoundsChanged(flyoutBounds, detailBounds);
	}

	void NotifyLeftBarButtonNeedsUpdate()
	{
		if (_delegateRef.TryGetTarget(out var del))
		{
			del.OnLeftBarButtonNeedsUpdate();
		}
	}
}
#endif
