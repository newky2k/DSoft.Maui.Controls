#if ANDROID && NET11_0_OR_GREATER
using Android.App;
using DSoft.Maui.Controls.Core.Enums;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using AView = Android.Views.View;

namespace DSoft.Maui.Controls
{
    /// <summary>
    /// Android handler for <see cref="DSoftFlyoutPage"/>. It is the standard MAUI flyout handler with a drawer layout that supports a
    /// right-hand flyout and the push presentation, plus the DSoft width, docking and hinge options. With none of those set it
    /// behaves like the standard FlyoutPage.
    /// </summary>
    public class DSoftFlyoutPageHandler : FlyoutViewHandler
    {
        private const double PhoneWidthLimit = 600;
        private const double DefaultWideWidth = 320;
        private const uint DefaultScrim = 0x99000000;

        private static readonly IPropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler> DSoftMapper =
            new PropertyMapper<DSoftFlyoutPage, DSoftFlyoutPageHandler>(FlyoutViewHandler.Mapper)
            {
                [nameof(IFlyoutView.Flyout)] = (h, p) => { MapFlyout(h, p); h.ApplyLayout(); },
                [nameof(IFlyoutView.FlyoutBehavior)] = (h, p) => { h.PrepareForDocking(); MapFlyoutBehavior(h, p); h.ApplyLayout(); },
                [nameof(IFlyoutView.IsGestureEnabled)] = (h, p) => { MapIsGestureEnabled(h, p); h.ApplyLayout(); },
                [nameof(Microsoft.Maui.Controls.FlyoutPage.FlyoutLayoutBehavior)] = (h, p) => { h.PrepareForDocking(); MapFlyoutBehavior(h, p); h.ApplyLayout(); },
                [nameof(IFlyoutView.FlyoutWidth)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.FlyoutWidthRatio)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.FlyoutSide)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.FlyoutPresentation)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.DimDetail)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.ScrimColor)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.FollowHinge)] = (h, p) => h.ApplyLayout(),
                [nameof(DSoftFlyoutPage.SplitThreshold)] = (h, p) => { h.PrepareForDocking(); MapFlyoutBehavior(h, p); h.ApplyLayout(); },
            };

        private HingeTracker _hinge;
        private HingeState _hingeState;

        public DSoftFlyoutPageHandler() : base(DSoftMapper)
        {
        }

        private DSoftDrawerLayout Drawer => PlatformView as DSoftDrawerLayout;

        private double Density => Context?.Resources?.DisplayMetrics?.Density ?? 1;

        protected override MauiDrawerLayout CreatePlatformView()
        {
            // The base creates the drawer and inflates the navigation root. Keep that root and host it in our drawer layout.
            var stock = base.CreatePlatformView();
            var content = stock.ContentView;
            content?.RemoveFromParent();

            var drawer = new DSoftDrawerLayout(Context);
            if (content is not null)
            {
                drawer.SetContentView(content);
            }

            return drawer;
        }

        protected override void ConnectHandler(MauiDrawerLayout platformView)
        {
            base.ConnectHandler(platformView);

            platformView.LayoutChange += OnLayoutChange;
            _hinge = HingeTracker.Start(Context?.GetActivity() as Activity, OnHingeChanged);
        }

        protected override void DisconnectHandler(MauiDrawerLayout platformView)
        {
            platformView.LayoutChange -= OnLayoutChange;
            _hinge?.Stop();
            _hinge = null;

            if (VirtualView is DSoftFlyoutPage page)
            {
                page.HandlerOwnsMenuButton = false;
            }

            base.DisconnectHandler(platformView);
        }

        private void OnHingeChanged(HingeState state)
        {
            _hingeState = state;
            if (VirtualView is DSoftFlyoutPage page)
            {
                page.Hinge = state;
            }

            ApplyLayout();
        }

        private void OnLayoutChange(object sender, AView.LayoutChangeEventArgs e)
        {
            if (VirtualView is not DSoftFlyoutPage page || PlatformView is null || PlatformView.Width <= 0)
            {
                return;
            }

            // The page is not always measured by MAUI, so report the real container width (in device independent units).
            page.ReportContainerWidth(PlatformView.Width / Density);
            ApplyLayout();
        }

        /// <summary>
        /// Docking moves the flyout out of the drawer into a side by side layout. If the drawer is open or still sliding at that
        /// moment, its drag helper keeps moving a view that no longer has drawer layout parameters and the app crashes. So
        /// when the flyout is about to dock, stop and close the drawer first.
        /// </summary>
        private void PrepareForDocking()
        {
            if (VirtualView is DSoftFlyoutPage page && Drawer is { } drawer && drawer.CurrentBehavior != FlyoutBehavior.Locked && page.IsSplitActive)
            {
                drawer.SetDrawerLockMode(AndroidX.DrawerLayout.Widget.DrawerLayout.LockModeLockedClosed);
                drawer.CloseFlyout(false);
            }
        }

        /// <summary>Applies the side, presentation, dim, width and docking options to the drawer.</summary>
        private void ApplyLayout()
        {
            if (VirtualView is not DSoftFlyoutPage page || Drawer is not { } drawer)
            {
                return;
            }

            bool right = page.IsFlyoutOnRight;
            drawer.FlyoutOnRight = right;
            drawer.Push = page.FlyoutPresentation == FlyoutPresentation.Push;

            // Docking. The standard page only docks on a tablet idiom device, so the page decides it from the width when a
            // threshold is set. Without a threshold this matches the standard behaviour.
            bool split = page.IsSplitActive;
            bool wasSplit = drawer.CurrentBehavior == FlyoutBehavior.Locked;
            if (split != wasSplit)
            {
                // Docking moves the flyout out of the drawer. Close the drawer first, without animation, so the drawer is not still
                // sliding a view that no longer belongs to it.
                drawer.CloseFlyout(false);
                drawer.FlyoutLayoutModeValue = split ? MauiDrawerLayout.FlyoutLayoutMode.SideBySide : MauiDrawerLayout.FlyoutLayoutMode.Flyout;
                drawer.SetBehavior(split ? FlyoutBehavior.Locked : FlyoutBehavior.Flyout);
                if (!split)
                {
                    drawer.SetGestureEnabled(page.IsGestureEnabled);
                }
            }

            drawer.FlyoutWidth = FlyoutWidthPixels(page, drawer, split);

            // Dim: the standard handler dims with the drawer scrim. Only an explicit DimDetail or ScrimColor changes that.
            bool dim = !page.IsSet(DSoftFlyoutPage.DimDetailProperty) || page.DimDetail;
            uint scrim = page.ScrimColor is { } colour ? (uint)colour.ToPlatform().ToArgb() : DefaultScrim;
            drawer.SetScrimColor(dim ? unchecked((int)scrim) : Android.Graphics.Color.Transparent.ToArgb());

            // The standard menu button always opens the drawer from the left, so on the right the page hides it and this adds
            // its own.
            if (page.HandlerOwnsMenuButton != right)
            {
                page.HandlerOwnsMenuButton = right;
                page.RefreshMenuButton();
            }

            UpdateMenuButton(page, right && !split);

            drawer.ApplySide();
        }

        private double FlyoutWidthPixels(DSoftFlyoutPage page, DSoftDrawerLayout drawer, bool split)
        {
            double density = Density;
            double pageWidth = drawer.Width / density;
            if (pageWidth <= 0)
            {
                pageWidth = DeviceDisplay.Current.MainDisplayInfo.Width / DeviceDisplay.Current.MainDisplayInfo.Density;
            }

            if (page.FlyoutWidth > 0)
            {
                return Math.Min(page.FlyoutWidth, pageWidth) * density;
            }

            // A foldable that is open with the page spanning both screens is not a standard phone.
            bool foldableOpen = _hingeState == HingeState.PartiallyOpen || _hingeState == HingeState.FullyOpen;
            if (pageWidth >= PhoneWidthLimit && foldableOpen)
            {
                if (page.FollowHinge && _hingeState == HingeState.PartiallyOpen)
                {
                    return (int)(pageWidth * 0.5) * density;
                }

                return Math.Min(DefaultWideWidth, pageWidth) * density;
            }

            if (page.FlyoutWidthRatio > 0)
            {
                return pageWidth < PhoneWidthLimit
                    ? (int)(pageWidth * Math.Min(page.FlyoutWidthRatio, 1)) * density
                    : Math.Min(DefaultWideWidth, pageWidth) * density;
            }

            if (split && Microsoft.Maui.Devices.DeviceInfo.Idiom == Microsoft.Maui.Devices.DeviceIdiom.Phone)
            {
                return (int)(pageWidth * 0.5) * density;
            }

            // Nothing set: the standard width (a fixed width on a tablet, the drawer default on a phone).
            double stock = ((IFlyoutView)page).FlyoutWidth;
            return stock <= 0 ? Android.Views.ViewGroup.LayoutParams.MatchParent : stock * density;
        }

        private ToolbarItem _menuItem;

        private void UpdateMenuButton(DSoftFlyoutPage page, bool wanted)
        {
            var target = (page.Detail as NavigationPage)?.CurrentPage ?? page.Detail as Page;
            if (_menuItem is not null && (!wanted || !target?.ToolbarItems.Contains(_menuItem) == true))
            {
                foreach (var old in (page.Detail as NavigationPage)?.Navigation.NavigationStack ?? [])
                {
                    old.ToolbarItems.Remove(_menuItem);
                }

                (page.Detail as Page)?.ToolbarItems.Remove(_menuItem);
                _menuItem = null;
            }

            if (!wanted || target is null || _menuItem is not null)
            {
                return;
            }

            _menuItem = new ToolbarItem
            {
                Order = ToolbarItemOrder.Primary,
                IconImageSource = new FontImageSource { Glyph = "☰", Size = 22, Color = Microsoft.Maui.Graphics.Colors.Black },
                Command = new Command(() => page.IsPresented = !page.IsPresented),
            };
            target.ToolbarItems.Add(_menuItem);
        }
    }
}
#endif
