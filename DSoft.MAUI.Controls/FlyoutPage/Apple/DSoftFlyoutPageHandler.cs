// Portions of this file are based on the .NET MAUI FlyoutViewHandler (https://github.com/dotnet/maui).
// Copyright (c) .NET Foundation and Contributors. Licensed under the MIT License.
// See THIRD-PARTY-NOTICES.md in the repository root for the full licence text.
#if IOS || MACCATALYST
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
/// iOS and Mac Catalyst handler for <see cref="DSoftFlyoutPage"/>. Based on the .NET 11 FlyoutViewHandler (MIT, dotnet/maui)
/// so the layout and animation are the same on .NET 10 and .NET 11, with flyout side, width and presentation options added.
/// </summary>
public class DSoftFlyoutPageHandler : ViewHandler<DSoftFlyoutPage, UIView>, IDSoftFlyoutContainerDelegate
{
    #region Mappers

    // Flyout and Detail must be mapped before anything that depends on them.
    private static readonly IPropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler> LayoutMapper = new PropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler>()
    {
        [nameof(FlyoutPage.Flyout)] = MapFlyout,
        [nameof(FlyoutPage.Detail)] = MapDetail,
    };

    public static IPropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler> Mapper = new PropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler>(ViewHandler.ViewMapper, LayoutMapper)
    {
        [nameof(FlyoutPage.IsPresented)] = MapIsPresented,
        [nameof(FlyoutPage.FlyoutLayoutBehavior)] = MapFlyoutBehavior,
        // The standard page raises this one on rotation (and when it is first measured), which is when a split can start or stop.
        [nameof(IFlyoutView.FlyoutBehavior)] = MapFlyoutBehavior,
        [nameof(FlyoutPage.IsGestureEnabled)] = MapIsGestureEnabled,
        [nameof(DSoftFlyoutPage.FlyoutWidth)] = MapFlyoutWidth,
        [nameof(DSoftFlyoutPage.FlyoutWidthRatio)] = MapFlyoutWidth,
        [nameof(DSoftFlyoutPage.FlyoutSide)] = MapFlyoutSide,
        [nameof(DSoftFlyoutPage.FlyoutPresentation)] = MapFlyoutPresentation,
        [nameof(DSoftFlyoutPage.ScrimColor)] = MapScrimColor,
        [nameof(DSoftFlyoutPage.DimDetail)] = MapDimDetail,
        [nameof(DSoftFlyoutPage.FollowHinge)] = MapFollowHinge,
        [Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.FlyoutPage.ApplyShadowProperty.PropertyName] = MapDimDetail,
        [nameof(IView.FlowDirection)] = MapFlowDirection,
    };

    public static CommandMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler> CommandMapper = new(ViewCommandMapper);

    #endregion

    #region Fields

    private DSoftFlyoutContainerManager _manager;
    private DSoftFlyoutContainerViewController _containerVC;
    private WeakReference<Page> _subscribedFlyout;
    private PropertyChangedEventHandler _flyoutChangedHandler;
    private UIBarButtonItem _rightMenuButton;

    #endregion

    public DSoftFlyoutPageHandler() : base(Mapper, CommandMapper)
    {
    }

    #region Lifecycle

    protected override UIView CreatePlatformView()
    {
        // Set before any mapping so the standard left-hand menu button is never created.
        VirtualView.HandlerOwnsMenuButton = true;

        _manager = new DSoftFlyoutContainerManager(this);
        _containerVC = new DSoftFlyoutContainerViewController(_manager);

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
    }

    protected override void DisconnectHandler(UIView platformView)
    {
        StopHingeUpdates(platformView);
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

    private static void MapFlyout(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        handler._manager.SetFlyoutViewController(page.Flyout?.ToUIViewController(handler.MauiContext));
    }

    private static void MapDetail(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        handler._manager.SetDetailViewController(page.Detail?.ToUIViewController(handler.MauiContext));
    }

    private static void MapIsPresented(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateIsPresented(page.IsPresented, animated: true);

    private static void MapFlyoutBehavior(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
    {
        // Not IFlyoutView.FlyoutBehavior: that never reports a split on a phone idiom device.
        handler._manager?.UpdateFlyoutBehavior(page.IsSplitActive ? FlyoutBehavior.Locked : FlyoutBehavior.Flyout);
    }

    private static void MapIsGestureEnabled(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateIsGestureEnabled(page.IsGestureEnabled);

    private static void MapFlyoutWidth(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateFlyoutWidth(page.FlyoutWidth, page.FlyoutWidthRatio);

    private static void MapFlyoutSide(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateFlyoutSide(page.FlyoutSide);

    private static void MapFlyoutPresentation(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateFlyoutPresentation(page.FlyoutPresentation);

    private static void MapFollowHinge(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateFollowHinge(page.FollowHinge);

    private static void MapDimDetail(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.UpdateApplyShadow(page.DimDetail || Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.FlyoutPage.GetApplyShadow(page));

    private static void MapScrimColor(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
        => handler._manager?.SetScrimColor(page.ScrimColor?.ToPlatform());

    private static void MapFlowDirection(DSoftFlyoutPageHandler handler, DSoftFlyoutPage page)
    {
        if (handler._manager is null)
        {
            return;
        }

        var rtl = ((IVisualElementController)page).EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft);
        handler._manager.UpdateFlowDirection(rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight);
    }

    #endregion

    #region IDSoftFlyoutContainerDelegate

    void IDSoftFlyoutContainerDelegate.OnPresentedChangedByGesture(bool isPresented)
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

    void IDSoftFlyoutContainerDelegate.OnLayoutBoundsChanged(Rect flyoutBounds, Rect detailBounds)
    {
        // detailBounds carries the full container size.
        VirtualView?.ReportContainerWidth(detailBounds.Width);

        if (VirtualView is IFlyoutPageController controller)
        {
            controller.FlyoutBounds = flyoutBounds;
            controller.DetailBounds = detailBounds;
        }
    }

    void IDSoftFlyoutContainerDelegate.OnLeftBarButtonNeedsUpdate() => UpdateBarButton();

    void IDSoftFlyoutContainerDelegate.OnViewDidAppear()
    {
    }

    void IDSoftFlyoutContainerDelegate.OnViewWillDisappear()
    {
    }

    bool IDSoftFlyoutContainerDelegate.GetCurrentIsPresented() => VirtualView?.IsPresented ?? false;

    bool IDSoftFlyoutContainerDelegate.GetIgnoreSafeArea() => VirtualView is ISafeAreaView sav && sav.IgnoreSafeArea;

    bool IDSoftFlyoutContainerDelegate.GetFlyoutOverlapsDetail() => false;

    bool IDSoftFlyoutContainerDelegate.GetSkipShadowInSplitMode() => false;

    bool IDSoftFlyoutContainerDelegate.GetPreservePresentedStateOnTransition() => false;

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

        var weakPage = new WeakReference<DSoftFlyoutPage>(page);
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

    private void SetBarButton(UIViewController vc, bool onRight, UIBarButtonItem item)
    {
        if (!onRight)
        {
            vc.NavigationItem.LeftBarButtonItem = item;
            return;
        }

        // Merge with the page's own right-hand toolbar items instead of replacing them. The first item is the rightmost.
        var items = (vc.NavigationItem.RightBarButtonItems ?? Array.Empty<UIBarButtonItem>())
            .Where(i => !ReferenceEquals(i, _rightMenuButton))
            .ToList();

        if (item is not null)
        {
            items.Insert(0, item);
        }

        vc.NavigationItem.RightBarButtonItems = items.ToArray();
        _rightMenuButton = item;
    }

    private void SubscribeToFlyoutChanges(DSoftFlyoutPage page)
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
