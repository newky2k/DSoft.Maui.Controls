#if ANDROID
using Android.App;

namespace DSoft.Maui.Controls;

internal sealed partial class FormFactorTracker
{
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

    private bool TryMeasure(out double shorterSide, out bool fillsScreen)
    {
        shorterSide = 0;
        fillsScreen = false;

        if (_platformWindow is not Activity activity || activity.WindowManager?.CurrentWindowMetrics?.Bounds is not { } bounds)
        {
            return false;
        }

        var density = activity.Resources?.DisplayMetrics?.Density ?? 1;
        shorterSide = Math.Min(bounds.Width(), bounds.Height()) / density;
        fillsScreen = !activity.IsInMultiWindowMode;
        return shorterSide > 0;
    }
}
#endif
