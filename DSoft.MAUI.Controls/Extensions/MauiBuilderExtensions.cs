using DSoft.Maui.Controls;
#if IOS || MACCATALYST || ANDROID
using DSoft.Maui.Controls.Platforms;
#endif
using DSoft.Maui.Controls.TouchTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Microsoft.Maui.Hosting
{
    public static class MauiBuilderExtensions
    {
        public static MauiAppBuilder UseDSoftControls(this MauiAppBuilder builder)
        {
            builder.ConfigureEffects(effects =>
            {
                effects.Add<TouchEffect, TouchPlatformEffect>();
                effects.Add<ScrollCaptureEffect, ScrollCapturePlatformEffect>();

            });

            return builder;
        }

        /// <summary>
        /// Opt in to the <see cref="DSFlyoutPage"/> handler on iOS and Mac Catalyst, and on Android when built for .NET 11 (Android on .NET 10 and Windows keep the standard handler). This is separate from
        /// <see cref="UseDSoftControls"/> so apps only get the custom flyout when they ask for it, and then only for pages
        /// that use <see cref="DSFlyoutPage"/>. A standard <c>FlyoutPage</c> is never affected. Without this call a
        /// <see cref="DSFlyoutPage"/> behaves like a standard <c>FlyoutPage</c>, and the extra properties have no effect.
        /// </summary>
        public static MauiAppBuilder UseDSFlyoutPage(this MauiAppBuilder builder)
        {
#if IOS || MACCATALYST || (ANDROID && NET11_0_OR_GREATER)
            builder.ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<DSFlyoutPage, DSFlyoutPageHandler>();
            });
#endif

            return builder;
        }

        /// <summary>
        /// Opt in to live <see cref="DSFormFactor"/> updates: <see cref="DSFormFactor.Current"/> and <c>OnFormFactor</c> then follow
        /// folding, unfolding and window size. Hinge state needs .NET 11; on .NET 10 only the window size is used.
        /// </summary>
        /// <param name="builder">The app builder.</param>
        /// <param name="tabletMinimumSize">Window size, in device-independent units, from which it counts as a tablet: the width of a window on a tablet or desktop, otherwise the shorter side.</param>
        /// <param name="partiallyOpenIsTablet">Whether a partly open foldable counts as a tablet.</param>
        public static MauiAppBuilder UseDSFormFactor(this MauiAppBuilder builder, double tabletMinimumSize = DSFormFactor.DefaultTabletMinimumSize, bool partiallyOpenIsTablet = true)
        {
            DSFormFactor.TabletMinimumSize = tabletMinimumSize;
            DSFormFactor.PartiallyOpenIsTablet = partiallyOpenIsTablet;

            // Before the content, so the value is right by the time the first page is built on screen.
            Microsoft.Maui.Handlers.WindowHandler.Mapper.PrependToMapping(nameof(IWindow.Content), (handler, window) =>
            {
                if (window is Window mauiWindow && handler.PlatformView is { } platformWindow)
                {
                    DSFormFactor.Track(mauiWindow, platformWindow);
                }
            });

            return builder;
        }

        /// <summary>
        /// Opt in to <see cref="NavigationTitle"/>, a native subtitle, title icon and badges in the bar of a <c>NavigationPage</c>
        /// on iOS 26 and later, Mac Catalyst 26 and later, and Android. The standard navigation handlers are kept. Without this
        /// call the <c>NavigationTitle</c> properties have no effect. Shell is not supported.
        /// </summary>
        public static MauiAppBuilder UseDSNavigationTitle(this MauiAppBuilder builder)
        {
#if IOS || MACCATALYST || ANDROID
            Microsoft.Maui.Handlers.ViewHandler.ViewMapper.AppendToMapping(nameof(NavigationTitle), (handler, view) =>
            {
                if (view is Microsoft.Maui.Controls.NavigationPage navigationPage)
                    NavigationTitleTracker.Attach(navigationPage);
            });
#endif
#if ANDROID
            Microsoft.Maui.Handlers.ToolbarHandler.Mapper.AppendToMapping(nameof(IToolbar.Title), (handler, toolbar) =>
                NavigationTitleTracker.OnToolbarTitleChanged(toolbar));
#endif

            return builder;
        }

        /// <summary>The original name of <see cref="UseDSFlyoutPage"/>, kept so existing apps still compile and run.</summary>
        [Obsolete("UseDSoftFlyoutPage has been renamed. Use UseDSFlyoutPage instead. This method will be removed in a future version.")]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
        public static MauiAppBuilder UseDSoftFlyoutPage(this MauiAppBuilder builder) => builder.UseDSFlyoutPage();
    }
}
