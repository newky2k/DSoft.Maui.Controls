#if IOS || MACCATALYST
using UIKit;

namespace DSoft.Maui.Controls;

internal sealed partial class FormFactorTracker
{
#if NET11_0_OR_GREATER && IOS
    private UIHingeInteraction _hingeInteraction;

    // UIHinge is new in iOS 27.1 and only in the .NET 11 bindings.
    private void StartHinge()
    {
        if (_platformWindow is not UIWindow window || !OperatingSystem.IsIOSVersionAtLeast(27, 1))
        {
            return;
        }

        _hingeInteraction = new UIHingeInteraction((_, update) =>
        {
            OnHingeChanged(update.Hinge?.Status switch
            {
                UIHingeStatus.Closed => HingeState.Closed,
                UIHingeStatus.PartiallyOpen => HingeState.PartiallyOpen,
                UIHingeStatus.FullyOpen => HingeState.FullyOpen,
                _ => HingeState.Unknown,
            });
        });

        window.AddInteraction(_hingeInteraction);
    }

    private void StopHinge()
    {
        if (_hingeInteraction is not null)
        {
            (_platformWindow as UIWindow)?.RemoveInteraction(_hingeInteraction);
            _hingeInteraction = null;
        }
    }
#else
    private void StartHinge()
    {
    }

    private void StopHinge()
    {
    }
#endif

    private bool TryMeasure(out double width, out double height, out bool fillsScreen, out bool isLargeDevice)
    {
        width = height = 0;
        fillsScreen = isLargeDevice = false;

        if (_platformWindow is not UIWindow window)
        {
            return false;
        }

        var size = window.Bounds.Size;
        width = size.Width;
        height = size.Height;
        isLargeDevice = window.TraitCollection.UserInterfaceIdiom is UIUserInterfaceIdiom.Pad or UIUserInterfaceIdiom.Mac;

        // Compare side by side whichever way round each is, because the two can rotate at different moments.
        var screen = (window.WindowScene?.Screen ?? window.Screen).Bounds.Size;
        fillsScreen = Math.Min(size.Width, size.Height) >= Math.Min(screen.Width, screen.Height) - 1
            && Math.Max(size.Width, size.Height) >= Math.Max(screen.Width, screen.Height) - 1;
        return width > 0 && height > 0;
    }
}
#endif
