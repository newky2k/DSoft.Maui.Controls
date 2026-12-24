using System.ComponentModel;

namespace DSoft.Maui.Controls;

/// <summary>
/// Says whether the app should show its phone or tablet layout, and reports changes when a device folds or unfolds or the window is
/// resized. Opt in with <c>builder.UseDSFormFactor()</c>; without it the value is worked out once, from the screen size, and never changes.
/// </summary>
public static class DSFormFactor
{
    internal const double DefaultTabletMinimumSize = 600;

    private static readonly List<FormFactorTracker> Trackers = new();
    private static FormFactor? _current;

    #region Properties

    internal static double TabletMinimumSize { get; set; } = DefaultTabletMinimumSize;

    internal static bool PartiallyOpenIsTablet { get; set; } = true;

    /// <summary>Bindable view of <see cref="Current"/>, used by <see cref="OnFormFactorExtension"/>.</summary>
    internal static FormFactorSource Source { get; } = new();

    /// <summary>
    /// The form factor of the app's main window. Before that window exists it is an estimate from the screen size.
    /// </summary>
    public static FormFactor Current => _current ??= Estimate();

    #endregion

    #region Events

    /// <summary>
    /// Raised on the UI thread when <see cref="Current"/> changes. This is a static event, so unsubscribe when a page goes away.
    /// </summary>
    public static event EventHandler<FormFactorChangedEventArgs> CurrentChanged;

    #endregion

    #region Methods

    /// <summary>The form factor of the app's main window, the same as <see cref="Current"/>.</summary>
    public static FormFactor GetFormFactor() => Current;

    /// <summary>
    /// The form factor of the window that shows this page or view. Falls back to <see cref="Current"/> when it is not in a window yet.
    /// </summary>
    public static FormFactor GetFormFactor(this VisualElement element)
    {
        var window = element?.Window;
        return window is null ? Current : Trackers.Find(t => t.Window == window)?.Value ?? Current;
    }

    internal static void Track(Window window, object platformWindow)
    {
        var tracker = Trackers.Find(t => t.Window == window);
        if (tracker is null)
        {
            tracker = new FormFactorTracker(window);
            Trackers.Add(tracker);
        }

        tracker.Connect(platformWindow);
    }

    internal static void Untrack(FormFactorTracker tracker)
    {
        Trackers.Remove(tracker);
        UpdateCurrent();
    }

    internal static void UpdateCurrent()
    {
        // The first window is the main one. With no windows left the last value stands.
        if (Trackers.Count == 0 || Trackers[0].Value is not { } value || _current == value)
        {
            return;
        }

        _current = value;
        Source.RaiseChanged();
        CurrentChanged?.Invoke(null, new FormFactorChangedEventArgs(value));
    }

    /// <summary>
    /// The rule. The hinge decides while the app fills the screen; otherwise the size of the window does. That is the width for a
    /// window on a tablet or desktop, where a wide window can be short. It is the shorter side everywhere else, so a phone on its
    /// side stays a phone.
    /// </summary>
    internal static FormFactor Decide(HingeState hinge, double width, double height, bool fillsScreen, bool isLargeDevice)
    {
        if (fillsScreen)
        {
            switch (hinge)
            {
                case HingeState.FullyOpen:
                    return FormFactor.Tablet;
                case HingeState.PartiallyOpen:
                    return PartiallyOpenIsTablet ? FormFactor.Tablet : FormFactor.Phone;
                case HingeState.Closed:
                    return FormFactor.Phone;
            }
        }

        // A known hinge means a foldable, which keeps its phone layout in a small split screen window.
        var size = isLargeDevice && !fillsScreen && hinge == HingeState.Unknown ? width : Math.Min(width, height);

        return size >= TabletMinimumSize ? FormFactor.Tablet : FormFactor.Phone;
    }

    private static FormFactor Estimate()
    {
        try
        {
            var display = DeviceDisplay.Current.MainDisplayInfo;
            if (display.Density > 0 && display.Width > 0 && display.Height > 0)
            {
                return Decide(HingeState.Unknown, display.Width / display.Density, display.Height / display.Density, true, false);
            }
        }
        catch (Exception)
        {
            // The display cannot be read this early on every platform.
        }

        return DeviceInfo.Current.Idiom == DeviceIdiom.Phone ? FormFactor.Phone : FormFactor.Tablet;
    }

    #endregion

    internal sealed class FormFactorSource : INotifyPropertyChanged
    {
        // MAUI bindings listen weakly, so this static object does not keep pages alive.
        public event PropertyChangedEventHandler PropertyChanged;

        public FormFactor Current => DSFormFactor.Current;

        internal void RaiseChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Current)));
    }
}
