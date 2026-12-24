#if ANDROID
using Android.App;

namespace DSoft.Maui.Controls;

internal sealed partial class FormFactorTracker
{
    // The smallest screen width from which Android itself treats a device as a tablet.
    private const double TabletScreenSize = 600;

#if NET11_0_OR_GREATER
    private HingeTracker _hingeTracker;

    // "Closed" from the tracker only means no fold is showing, which is also true of an ordinary tablet, so let the size decide.
    private void StartHinge()
        => _hingeTracker = HingeTracker.Start(_platformWindow as Activity,
            state => OnHingeChanged(state == HingeState.Closed ? HingeState.Unknown : state));

    private void StopHinge()
    {
        _hingeTracker?.Stop();
        _hingeTracker = null;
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

        if (_platformWindow is not Activity activity || activity.WindowManager?.CurrentWindowMetrics?.Bounds is not { } bounds)
        {
            return false;
        }

        var density = activity.Resources?.DisplayMetrics?.Density ?? 1;
        width = bounds.Width() / density;
        height = bounds.Height() / density;

        if (activity.WindowManager.MaximumWindowMetrics?.Bounds is { } screen)
        {
            isLargeDevice = Math.Min(screen.Width(), screen.Height()) / density >= TabletScreenSize;
        }

        fillsScreen = !activity.IsInMultiWindowMode;
        return width > 0 && height > 0;
    }
}
#endif
