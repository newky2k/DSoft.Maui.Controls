#if ANDROID && NET11_0_OR_GREATER
using Android.App;
using Android.Runtime;
using AndroidX.Core.Content;
using AndroidX.Core.Util;
using AndroidX.Window.Java.Layout;
using AndroidX.Window.Layout;

namespace DSoft.Maui.Controls
{
    /// <summary>Reports the fold posture of a foldable device, using Jetpack WindowManager.</summary>
    internal sealed class HingeTracker : Java.Lang.Object, IConsumer
    {
        private readonly Action<HingeState> _changed;
        private readonly Activity _activity;
        private WindowInfoTrackerCallbackAdapter _adapter;

        private HingeTracker(Activity activity, Action<HingeState> changed)
        {
            _activity = activity;
            _changed = changed;
        }

        public static HingeTracker Start(Activity activity, Action<HingeState> changed)
        {
            if (activity is null)
            {
                return null;
            }

            var tracker = new HingeTracker(activity, changed);
            tracker._adapter = new WindowInfoTrackerCallbackAdapter(WindowInfoTracker.Companion.GetOrCreate(activity));
            tracker._adapter.AddWindowLayoutInfoListener(activity, ContextCompat.GetMainExecutor(activity), tracker);
            return tracker;
        }

        public void Stop()
        {
            _adapter?.RemoveWindowLayoutInfoListener(this);
            _adapter = null;
        }

        private static IFoldingFeature TryFolding(IDisplayFeature feature)
        {
            try
            {
                return feature.JavaCast<IFoldingFeature>();
            }
            catch (InvalidCastException)
            {
                return null;
            }
        }

        public void Accept(Java.Lang.Object value)
        {
            var state = HingeState.Closed;
            if (value is WindowLayoutInfo info)
            {
                foreach (var feature in info.DisplayFeatures)
                {
                    if (TryFolding(feature) is { } folding)
                    {
                        state = folding.State == FoldingFeatureState.HalfOpened ? HingeState.PartiallyOpen : HingeState.FullyOpen;
                        break;
                    }
                }
            }

            _changed(state);
        }
    }
}
#endif
