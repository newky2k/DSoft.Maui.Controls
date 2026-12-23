namespace DSoft.Maui.Controls;

/// <summary>Works out the form factor of one window from its hinge and size.</summary>
internal sealed partial class FormFactorTracker
{
    private object _platformWindow;
    private HingeState _hinge;

    public FormFactorTracker(Window window)
    {
        Window = window;
        window.SizeChanged += OnSizeChanged;
        window.Destroying += OnDestroying;
    }

    public Window Window { get; }

    public FormFactor? Value { get; private set; }

    public void Connect(object platformWindow)
    {
        if (ReferenceEquals(_platformWindow, platformWindow))
        {
            return;
        }

        StopHinge();
        _hinge = HingeState.Unknown;
        _platformWindow = platformWindow;
        StartHinge();
        Update();
    }

    private void OnHingeChanged(HingeState state)
    {
        _hinge = state;
        Update();
    }

    private void OnSizeChanged(object sender, EventArgs e) => Update();

    private void OnDestroying(object sender, EventArgs e)
    {
        Window.SizeChanged -= OnSizeChanged;
        Window.Destroying -= OnDestroying;
        StopHinge();
        _platformWindow = null;
        DSFormFactor.Untrack(this);
    }

    private void Update()
    {
        if (_platformWindow is null || !TryMeasure(out var shorterSide, out var fillsScreen))
        {
            return;
        }

        Value = DSFormFactor.Decide(_hinge, shorterSide, fillsScreen);
        DSFormFactor.UpdateCurrent();
    }

#if !IOS && !MACCATALYST && !ANDROID
    private void StartHinge()
    {
    }

    private void StopHinge()
    {
    }

    private bool TryMeasure(out double shorterSide, out bool fillsScreen)
    {
        shorterSide = Math.Min(Window.Width, Window.Height);
        fillsScreen = false;
        return shorterSide > 0;
    }
#endif
}
