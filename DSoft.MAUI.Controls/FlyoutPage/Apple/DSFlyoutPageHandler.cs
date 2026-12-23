// Portions of this file are based on the .NET MAUI FlyoutViewHandler (https://github.com/dotnet/maui).
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License.
// See THIRD-PARTY-NOTICES.md in the repository root for the full licence text.
#if IOS || MACCATALYST
using System.Collections.Specialized;
using System.ComponentModel;
using DSoft.Maui.Controls.Core.Enums;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using UIKit;

namespace DSoft.Maui.Controls.Platforms;

/// <summary>
/// iOS and Mac Catalyst handler for <see cref="DSFlyoutPage"/>. Based on the .NET 11 FlyoutViewHandler (MIT, dotnet/maui)
/// so the layout and animation are the same on .NET 10 and .NET 11, with flyout side, width and presentation options added.
/// </summary>
public class DSFlyoutPageHandler : ViewHandler<DSFlyoutPage, UIView>, IDSFlyoutContainerDelegate
{
    #region Mappers

    // Flyout and Detail must be mapped before anything that depends on them.
    private static readonly IPropertyMapper<DSFlyoutPage, DSFlyoutPageHandler> LayoutMapper = new PropertyMapper<DSFlyoutPage, DSFlyoutPageHandler>()
    {
        [nameof(FlyoutPage.Flyout)] = MapFlyout,
        [nameof(FlyoutPage.Detail)] = MapDetail,
    };

    public static IPropertyMapper<DSFlyoutPage, DSFlyoutPageHandler> Mapper = new PropertyMapper<DSFlyoutPage, DSFlyoutPageHandler>(ViewHandler.ViewMapper, LayoutMapper)
    {
        [nameof(FlyoutPage.IsPresented)] = MapIsPresented,
        [nameof(FlyoutPage.FlyoutLayoutBehavior)] = MapFlyoutBehavior,
        // The standard page raises this one on rotation (and when it is first measured), which is when a split can start or stop.
        [nameof(IFlyoutView.FlyoutBehavior)] = MapFlyoutBehavior,
        [nameof(FlyoutPage.IsGestureEnabled)] = MapIsGestureEnabled,
        [nameof(DSFlyoutPage.FlyoutWidth)] = MapFlyoutWidth,
        [nameof(DSFlyoutPage.FlyoutWidthRatio)] = MapFlyoutWidth,
        [nameof(DSFlyoutPage.FlyoutSide)] = MapFlyoutSide,
        [nameof(DSFlyoutPage.FlyoutPresentation)] = MapFlyoutPresentation,
        [nameof(DSFlyoutPage.ScrimColor)] = MapScrimColor,
        [nameof(DSFlyoutPage.DimDetail)] = MapDimDetail,
        [nameof(DSFlyoutPage.FollowHinge)] = MapFollowHinge,
        [Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.FlyoutPage.ApplyShadowProperty.PropertyName] = MapDimDetail,
        [nameof(IView.FlowDirection)] = MapFlowDirection,
    };

    public static CommandMapper<DSFlyoutPage, DSFlyoutPageHandler> CommandMapper = new(ViewCommandMapper);

    #endregion

    #region Fields

    private DSFlyoutContainerManager _manager;
    private DSFlyoutContainerViewController _containerVC;
    private WeakReference<Page> _subscribedFlyout;
    private PropertyChangedEventHandler _flyoutChangedHandler;
    private UIBarButtonItem _rightMenuButton;

    #endregion

    public DSFlyoutPageHandler() : base(Mapper, CommandMapper)
    {
    }

    #region Lifecycle

    protected override UIView CreatePlatformView()
    {
        // Set before any mapping so the standard left-hand menu button is never created.
        VirtualView.HandlerOwnsMenuButton = true;

        _manager = new DSFlyoutContainerManager(this);
        _containerVC = new DSFlyoutContainerViewController(_manager);

        // Force the view to load so the container views exist before the first mapping runs.
        _containerVC.LoadViewIfNeeded();

        return _containerVC.View;
    }

    protected override void ConnectHandler(UIView platformView)
    {
        base.ConnectHandler(platformView);

        VirtualView.HandlerOwnsMenuButton = true;

        // Takes part in the view controller hierarchy so status bar and rotation reach the manager.
        ViewController = _containerVC;

        StartHingeUpdates(platformView);
        StartVerticalBarUpdates(platformView);
    }

    protected override void DisconnectHandler(UIView platformView)
    {
        StopHingeUpdates(platformView);
        StopVerticalBarUpdates(platformView);
        ObserveToolbars(null);
        UnsubscribeFlyoutChanges();

        if (VirtualView is not null)
        {
            VirtualView.HandlerOwnsMenuButton = false;
        }

        _manager?.TearDown();
        _manager = null;
        _containerVC = null;
        ViewController = null;

        base.DisconnectHandler(platformView);
    }

    #endregion

    #region Hinge

    private void ApplyHinge(HingeState state)
    {
        if (VirtualView is not null)
        {
            VirtualView.Hinge = state;
        }

        _manager?.UpdateHinge(state);
    }

#if NET11_0_OR_GREATER && IOS
    private UIHingeInteraction _hingeInteraction;

    // UIHinge is new in iOS 27.1 and only in the .NET 11 bindings.
    private void StartHingeUpdates(UIView view)
    {
        if (!OperatingSystem.IsIOSVersionAtLeast(27, 1))
        {
            return;
        }

        _hingeInteraction = new UIHingeInteraction((_, update) =>
        {
            ApplyHinge(update.Hinge?.Status switch
            {
                UIHingeStatus.Closed => HingeState.Closed,
                UIHingeStatus.PartiallyOpen => HingeState.PartiallyOpen,
                UIHingeStatus.FullyOpen => HingeState.FullyOpen,
                _ => HingeState.Unknown,
            });
        });

        view.AddInteraction(_hingeInteraction);
    }

    private void StopHingeUpdates(UIView view)
    {
        if (_hingeInteraction is not null)
        {
            view.RemoveInteraction(_hingeInteraction);
            _hingeInteraction = null;
        }
    }
#else
    private void StartHingeUpdates(UIView view)
    {
    }

    private void StopHingeUpdates(UIView view)
    {
    }
#endif

    #endregion

    #region Property mapping

    private static void MapFlyout(DSFlyoutPageHandler handler, DSFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        handler._manager.SetFlyoutViewController(page.Flyout?.ToUIViewController(handler.MauiContext));
    }

    private static void MapDetail(DSFlyoutPageHandler handler, DSFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        handler._manager.SetDetailViewController(page.Detail?.ToUIViewController(handler.MauiContext));
    }

    private static void MapIsPresented(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateIsPresented(page.IsPresented, animated: true);

    private static void MapFlyoutBehavior(DSFlyoutPageHandler handler, DSFlyoutPage page)
    {
        // Not IFlyoutView.FlyoutBehavior: that never reports a split on a phone idiom device.
        handler._manager?.UpdateFlyoutBehavior(page.IsSplitActive ? FlyoutBehavior.Locked : FlyoutBehavior.Flyout);
    }

    private static void MapIsGestureEnabled(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateIsGestureEnabled(page.IsGestureEnabled);

    private static void MapFlyoutWidth(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateFlyoutWidth(page.FlyoutWidth, page.FlyoutWidthRatio);

    private static void MapFlyoutSide(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateFlyoutSide(page.FlyoutSide);

    private static void MapFlyoutPresentation(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateFlyoutPresentation(page.FlyoutPresentation);

    private static void MapFollowHinge(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateFollowHinge(page.FollowHinge);

    private static void MapDimDetail(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.UpdateApplyShadow(page.DimDetail || Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.FlyoutPage.GetApplyShadow(page));

    private static void MapScrimColor(DSFlyoutPageHandler handler, DSFlyoutPage page)
        => handler._manager?.SetScrimColor(page.ScrimColor?.ToPlatform());

    private static void MapFlowDirection(DSFlyoutPageHandler handler, DSFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        var rtl = ((IVisualElementController)page).EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft);
        handler._manager.UpdateFlowDirection(rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
    }

    #endregion

    #region IDSFlyoutContainerDelegate

    void IDSFlyoutContainerDelegate.OnPresentedChangedByGesture(bool isPresented)
    {
        var page = VirtualView;
        if (page is null)
        {
            return;
        }

        // During a rotation the split state can still be reported while the size settles. Writing false then
        // would throw from the IsPresented validation in FlyoutPage.
        if (!isPresented && page.IsSplitActive)
        {
            return;
        }

        page.IsPresented = isPresented;
    }

    void IDSFlyoutContainerDelegate.OnLayoutBoundsChanged(Rect flyoutBounds, Rect detailBounds)
    {
        // detailBounds carries the full container size.
        VirtualView?.ReportContainerWidth(detailBounds.Width);

        if (VirtualView is IFlyoutPageController controller)
        {
            controller.FlyoutBounds = flyoutBounds;
            controller.DetailBounds = detailBounds;
        }
    }

    void IDSFlyoutContainerDelegate.OnLeftBarButtonNeedsUpdate() => UpdateBarButton();

    void IDSFlyoutContainerDelegate.OnViewDidAppear()
    {
    }

    void IDSFlyoutContainerDelegate.OnViewWillDisappear()
    {
    }

    bool IDSFlyoutContainerDelegate.GetCurrentIsPresented() => VirtualView?.IsPresented ?? false;

    bool IDSFlyoutContainerDelegate.GetIgnoreSafeArea() => VirtualView is ISafeAreaView sav && sav.IgnoreSafeArea;

    bool IDSFlyoutContainerDelegate.GetFlyoutOverlapsDetail() => false;

    bool IDSFlyoutContainerDelegate.GetSkipShadowInSplitMode() => false;

    bool IDSFlyoutContainerDelegate.GetPreservePresentedStateOnTransition() => false;

    #endregion

    #region Bar button

    private void UpdateBarButton()
    {
        var page = VirtualView;
        if (page is null)
        {
            return;
        }

        SubscribeToFlyoutChanges(page);
        ObserveToolbars(page);

        if (page.Detail?.Handler is not IPlatformViewHandler detailHandler || detailHandler.ViewController is null)
        {
            return;
        }

        var detailVC = detailHandler.ViewController;
        var targetVC = detailVC is UINavigationController nav
            ? nav.ViewControllers?.FirstOrDefault() ?? detailVC
            : detailVC;

        var onRight = page.IsFlyoutOnRight;

        // Clear the other side if the flyout moved. Only our own right-hand button is removed, never the page's toolbar items.
        if (onRight)
        {
            targetVC.NavigationItem.LeftBarButtonItem = null;
        }
        else
        {
            SetBarButton(targetVC, true, null);
        }

        if (!page.ShouldShowMenuButton() || page.Flyout is null)
        {
            SetBarButton(targetVC, onRight, null);
            return;
        }

        var weakPage = new WeakReference<DSFlyoutPage>(page);
        var mauiContext = MauiContext;

        void OnTapped(object sender, EventArgs e)
        {
            if (weakPage.TryGetTarget(out var p))
            {
                p.IsPresented = !p.IsPresented;
            }
        }

        page.Flyout.IconImageSource.LoadImage(mauiContext, result =>
        {
            if (!weakPage.TryGetTarget(out var fp))
            {
                return;
            }

            UIBarButtonItem item = null;
            var icon = result?.Value;

            if (icon is not null)
            {
                // Keep the icon within the navigation bar height.
                if (icon.Size.Height > 44 && fp.Flyout.IconImageSource is not FontImageSource { Size: > 0 })
                {
                    var ratio = 44 / icon.Size.Height;
                    icon = icon.Scale(new CoreGraphics.CGSize(icon.Size.Width * ratio, 44));
                }

                try
                {
                    item = new UIBarButtonItem(icon, UIBarButtonItemStyle.Plain, OnTapped);
                }
                catch (Exception)
                {
                    // UIBarButtonItem creation can throw for an unsupported image.
                }
            }

            item ??= new UIBarButtonItem(fp.Flyout?.Title ?? string.Empty, UIBarButtonItemStyle.Plain, OnTapped);

            if (!string.IsNullOrEmpty(fp.AutomationId))
            {
                item.AccessibilityIdentifier = $"btn_{fp.AutomationId}";
            }

            SetBarButton(targetVC, fp.IsFlyoutOnRight, item);
        });
    }

#if NET11_0_OR_GREATER && IOS
    private IUITraitChangeRegistration _verticalBarRegistration;

    // The vertical bar is new in iOS 27.1 and only in the .NET 11 bindings. It comes and goes with the size and orientation of the window.
    private void StartVerticalBarUpdates(UIView view)
    {
        if (OperatingSystem.IsIOSVersionAtLeast(27, 1))
        {
            var weakHandler = new WeakReference<DSFlyoutPageHandler>(this);
            _verticalBarRegistration = view.RegisterForTraitChanges(UITraitCollection.SystemTraitsAffectingVerticalBarEdge, (_, _) =>
            {
                if (weakHandler.TryGetTarget(out var handler))
                {
                    handler.UpdateBarButton();
                }
            });
        }
    }

    private void StopVerticalBarUpdates(UIView view)
    {
        if (_verticalBarRegistration is not null)
        {
            view.UnregisterForTraitChanges(_verticalBarRegistration);
            _verticalBarRegistration = null;
        }
    }

    // Read from the flyout's own view: while the device folds or unfolds, the detail page still has the old value.
    private bool HasVerticalBar()
        => OperatingSystem.IsIOSVersionAtLeast(27, 1) && PlatformView?.TraitCollection.VerticalBarEdge is UIVerticalBarEdge.Leading or UIVerticalBarEdge.Trailing;
#else
    private void StartVerticalBarUpdates(UIView view)
    {
    }

    private void StopVerticalBarUpdates(UIView view)
    {
    }

    private bool HasVerticalBar() => false;
#endif

    private void SetBarButton(UIViewController vc, bool onRight, UIBarButtonItem item)
    {
        if (!onRight)
        {
            vc.NavigationItem.LeftBarButtonItem = item;
            return;
        }

        // Merge with the page's own right-hand toolbar items instead of replacing them. In a normal bar the first item is the
        // rightmost, so the menu button goes first. A vertical bar runs the same items the other way, so there it goes last to be on top.
        var items = (vc.NavigationItem.RightBarButtonItems ?? Array.Empty<UIBarButtonItem>())
            .Where(i => !ReferenceEquals(i, _rightMenuButton))
            .ToList();

        if (item is not null)
        {
            items.Insert(item.Image is not null && HasVerticalBar() ? items.Count : 0, item);
        }

        vc.NavigationItem.RightBarButtonItems = items.ToArray();
        _rightMenuButton = item;
    }

    private readonly List<INotifyCollectionChanged> _observedToolbars = new();

    // MAUI replaces the whole list whenever the page's toolbar items change, which drops the menu button, so put it back afterwards.
    private void ObserveToolbars(DSFlyoutPage page)
    {
        foreach (var toolbar in _observedToolbars)
        {
            toolbar.CollectionChanged -= OnToolbarItemsChanged;
        }

        _observedToolbars.Clear();

        foreach (var source in new[] { page, page?.Detail, (page?.Detail as NavigationPage)?.RootPage })
        {
            if (source?.ToolbarItems is INotifyCollectionChanged toolbar && !_observedToolbars.Contains(toolbar))
            {
                toolbar.CollectionChanged += OnToolbarItemsChanged;
                _observedToolbars.Add(toolbar);
            }
        }
    }

    private void OnToolbarItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (_rightMenuButton is not null)
        {
            CoreFoundation.DispatchQueue.MainQueue.DispatchAsync(UpdateBarButton);
        }
    }

    private void SubscribeToFlyoutChanges(DSFlyoutPage page)
    {
        var flyout = page.Flyout;
        if (flyout is null)
        {
            return;
        }

        if (_subscribedFlyout is not null && _subscribedFlyout.TryGetTarget(out var old))
        {
            if (ReferenceEquals(old, flyout))
            {
                return;
            }

            old.PropertyChanged -= _flyoutChangedHandler;
        }

        _flyoutChangedHandler ??= OnFlyoutPropertyChanged;
        flyout.PropertyChanged += _flyoutChangedHandler;
        _subscribedFlyout = new WeakReference<Page>(flyout);
    }

    private void UnsubscribeFlyoutChanges()
    {
        if (_subscribedFlyout is not null && _subscribedFlyout.TryGetTarget(out var flyout) && _flyoutChangedHandler is not null)
        {
            flyout.PropertyChanged -= _flyoutChangedHandler;
        }

        _subscribedFlyout = null;
    }

    private void OnFlyoutPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == Page.IconImageSourceProperty.PropertyName || e.PropertyName == Page.TitleProperty.PropertyName)
        {
            UpdateBarButton();
        }
    }

    #endregion
}
#endif
