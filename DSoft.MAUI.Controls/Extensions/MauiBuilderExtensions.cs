using DSoft.Maui.Controls;
#if IOS || MACCATALYST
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
        /// Opt in to the <see cref="DSoftFlyoutPage"/> handler on iOS and Mac Catalyst, and on Android when built for .NET 11 (Android on .NET 10 and Windows keep the standard handler). This is separate from
        /// <see cref="UseDSoftControls"/> so apps only get the custom flyout when they ask for it, and then only for pages
        /// that use <see cref="DSoftFlyoutPage"/>. A standard <c>FlyoutPage</c> is never affected. Without this call a
        /// <see cref="DSoftFlyoutPage"/> behaves like a standard <c>FlyoutPage</c>, and the extra properties have no effect.
        /// </summary>
        public static MauiAppBuilder UseDSoftFlyoutPage(this MauiAppBuilder builder)
        {
#if IOS || MACCATALYST || (ANDROID && NET11_0_OR_GREATER)
            builder.ConfigureMauiHandlers(handlers =>
            {
                handlers.AddHandler<DSoftFlyoutPage, DSoftFlyoutPageHandler>();
            });
#endif

            return builder;
        }
    }
}
