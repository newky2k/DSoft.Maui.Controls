using DSoft.Maui.Controls.Core.Enums;
using MauiFlyoutPage = Microsoft.Maui.Controls.FlyoutPage;

namespace DSoft.Maui.Controls;

/// <summary>
/// A <see cref="Microsoft.Maui.Controls.FlyoutPage"/> with consistent rendering on .NET 10 and .NET 11, and extra options for
/// tablets, foldables and dual-screen devices: flyout side, flyout width, presentation style and a width based split threshold.
/// Opt in with <c>UseDSoftFlyoutPage()</c> on the app builder. Without it the page falls back to the default FlyoutPage handler.
/// </summary>
public class DSoftFlyoutPage : MauiFlyoutPage
{
    #region Fields

    private double _lastWidth = -1;

    #endregion

    #region Bindable Properties

    #region FlyoutSide

    public static readonly BindableProperty FlyoutSideProperty = BindableProperty.Create(
        nameof(FlyoutSide), typeof(FlyoutSide), typeof(DSoftFlyoutPage), FlyoutSide.Auto);

    /// <summary>The edge the flyout comes from. Default <see cref="FlyoutSide.Auto"/> follows the flow direction.</summary>
    public FlyoutSide FlyoutSide
    {
        get => (FlyoutSide)GetValue(FlyoutSideProperty);
        set => SetValue(FlyoutSideProperty, value);
    }

    #endregion

    #region FlyoutWidth

    public static readonly BindableProperty FlyoutWidthProperty = BindableProperty.Create(
        nameof(FlyoutWidth), typeof(double), typeof(DSoftFlyoutPage), -1d);

    /// <summary>
    /// Fixed flyout width in device independent units, used on every screen size. Zero or negative (the default) means the standard
    /// FlyoutPage width, or <see cref="FlyoutWidthRatio"/> if that is set.
    /// </summary>
    public double FlyoutWidth
    {
        get => (double)GetValue(FlyoutWidthProperty);
        set => SetValue(FlyoutWidthProperty, value);
    }

    #endregion

    #region FlyoutWidthRatio

    public static readonly BindableProperty FlyoutWidthRatioProperty = BindableProperty.Create(
        nameof(FlyoutWidthRatio), typeof(double), typeof(DSoftFlyoutPage), -1d);

    /// <summary>
    /// Flyout width as a fraction (0 to 1) of the page width on a phone-sized page (under 600), for example 0.7. On a wider page, such as
    /// a tablet or a spanned dual-screen phone, a fixed width of 320 is used instead so the flyout does not change size with the screen.
    /// Not set by default, which gives the standard FlyoutPage width. Ignored when <see cref="FlyoutWidth"/> is set.
    /// </summary>
    public double FlyoutWidthRatio
    {
        get => (double)GetValue(FlyoutWidthRatioProperty);
        set => SetValue(FlyoutWidthRatioProperty, value);
    }

    #endregion

    #region FlyoutPresentation

    public static readonly BindableProperty FlyoutPresentationProperty = BindableProperty.Create(
        nameof(FlyoutPresentation), typeof(FlyoutPresentation), typeof(DSoftFlyoutPage), FlyoutPresentation.Auto);

    /// <summary>How the flyout is shown in popover mode: overlay, push, or automatic by device.</summary>
    public FlyoutPresentation FlyoutPresentation
    {
        get => (FlyoutPresentation)GetValue(FlyoutPresentationProperty);
        set => SetValue(FlyoutPresentationProperty, value);
    }

    #endregion

    #region SplitThreshold

    public static readonly BindableProperty SplitThresholdProperty = BindableProperty.Create(
        nameof(SplitThreshold), typeof(double), typeof(DSoftFlyoutPage), 0d,
        propertyChanged: OnSplitThresholdChanged);

    /// <summary>
    /// Page width at or above which the flyout is docked permanently beside the detail, like Apple's Mail app. Below it the flyout is
    /// a drawer. A docked flyout is a fixed 320 wide on a tablet, or half the page on a phone-idiom device such as a dual-screen phone
    /// spanned across both screens, unless <see cref="FlyoutWidth"/> is set. Zero disables docking and
    /// <see cref="Microsoft.Maui.Controls.FlyoutPage.FlyoutLayoutBehavior"/> is used as normal.
    /// </summary>
    public double SplitThreshold
    {
        get => (double)GetValue(SplitThresholdProperty);
        set => SetValue(SplitThresholdProperty, value);
    }

    private static void OnSplitThresholdChanged(BindableObject bindable, object oldValue, object newValue)
        => ((DSoftFlyoutPage)bindable).UpdateSplit();

    #endregion

    #region FollowHinge

    public static readonly BindableProperty FollowHingeProperty = BindableProperty.Create(
        nameof(FollowHinge), typeof(bool), typeof(DSoftFlyoutPage), true);

    /// <summary>
    /// On a foldable or dual-screen phone that is open and spanning both screens, the flyout is half the page while the device is
    /// partly open, and a fixed 320 when it is open flat (drawer or docked). Default true. Set false to stop the half-page change
    /// with posture: the flyout then stays at the fixed 320 on a spanned foldable. Closed, one screen, uses the normal phone width.
    /// </summary>
    public bool FollowHinge
    {
        get => (bool)GetValue(FollowHingeProperty);
        set => SetValue(FollowHingeProperty, value);
    }

    #endregion

    #region DimDetail

    public static readonly BindableProperty DimDetailProperty = BindableProperty.Create(
        nameof(DimDetail), typeof(bool), typeof(DSoftFlyoutPage), false);

    /// <summary>Dim the detail while the flyout is open. Default false, like the standard FlyoutPage (also see the iOS ApplyShadow setting).</summary>
    public bool DimDetail
    {
        get => (bool)GetValue(DimDetailProperty);
        set => SetValue(DimDetailProperty, value);
    }

    #endregion

    #region ScrimColor

    public static readonly BindableProperty ScrimColorProperty = BindableProperty.Create(
        nameof(ScrimColor), typeof(Color), typeof(DSoftFlyoutPage), null);

    /// <summary>Colour of the overlay dimming the detail while the flyout is open. Null uses the platform default.</summary>
    public Color ScrimColor
    {
        get => (Color)GetValue(ScrimColorProperty);
        set => SetValue(ScrimColorProperty, value);
    }

    #endregion

    #endregion

    #region Methods

    /// <summary>True when the flyout resolves to the right edge for the current flow direction.</summary>
    internal bool IsFlyoutOnRight => FlyoutSide switch
    {
        FlyoutSide.Left => false,
        FlyoutSide.Right => true,
        _ => ((IVisualElementController)this).EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft),
    };

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width > 0 && width != _lastWidth)
        {
            _lastWidth = width;
            UpdateSplit();

            // A size change such as a rotation can start or stop the standard split, so refresh the flyout behaviour.
            Handler?.UpdateValue(nameof(IFlyoutView.FlyoutBehavior));
        }
    }

    private HingeState _hinge;

    /// <summary>
    /// The hinge state of a foldable or dual-screen device. Reported on iOS 27.1 and later and on Android, both only when built for .NET 11 (Android reads it from Jetpack WindowManager), otherwise
    /// <see cref="HingeState.Unknown"/>. Raises <c>PropertyChanged</c> when it changes. When the page spans both screens, the flyout (docked or
    /// a drawer, with no width set) takes half the page while <see cref="HingeState.PartiallyOpen"/> and a fixed 320 while
    /// <see cref="HingeState.FullyOpen"/>. Closed, or unknown, uses the standard phone width.
    /// </summary>
    public HingeState Hinge
    {
        get => _hinge;
        internal set
        {
            if (_hinge != value)
            {
                _hinge = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Set by the DSoft handler while it owns the menu button, so the standard left-hand button is suppressed.</summary>
    internal bool HandlerOwnsMenuButton { get; set; }

    /// <summary>Makes the navigation toolbar work out again whether it shows the standard menu button.</summary>
    internal void RefreshMenuButton() => OnPropertyChanged(nameof(FlyoutLayoutBehavior));

    /// <summary>
    /// True when the flyout is docked beside the detail. With a <see cref="SplitThreshold"/> this is purely width based. The
    /// standard FlyoutPage never splits on a phone idiom device (such as a dual-screen phone), so it can't be used for that case.
    /// </summary>
    internal bool IsSplitActive => SplitThreshold > 0
        ? _lastWidth >= SplitThreshold
        : ((IFlyoutPageController)this).ShouldShowSplitMode;

    /// <summary>
    /// True when the page is at least <see cref="SplitThreshold"/> wide, so the flyout is docked beside the detail.
    /// Raises <c>PropertyChanged</c> when it changes. False when no threshold is set.
    /// </summary>
    public bool IsWideLayout => SplitThreshold > 0 && _lastWidth >= SplitThreshold;

    /// <summary>Whether a menu button should be shown at all: hidden while the flyout is docked beside the detail.</summary>
    internal bool ShouldShowMenuButton()
    {
        // With a threshold the split state is width based, so ignore the idiom and orientation rules of the base class.
        if (SplitThreshold > 0)
        {
            return !IsSplitActive;
        }

        return base.ShouldShowToolbarButton();
    }

    /// <inheritdoc />
    public override bool ShouldShowToolbarButton()
    {
        // The standard navigation handler always puts the button on the left. When our handler is placing it on the
        // right, report false so the standard left-hand button is removed and only ours shows.
        if (HandlerOwnsMenuButton && IsFlyoutOnRight)
        {
            return false;
        }

        return ShouldShowMenuButton();
    }

    /// <summary>Reports the width of the native container. The page is not always measured by MAUI, so the handler supplies it.</summary>
    internal void ReportContainerWidth(double width)
    {
        if (width > 0 && width != _lastWidth)
        {
            _lastWidth = width;
            UpdateSplit();

            // A size change such as a rotation can start or stop the standard split, so refresh the flyout behaviour.
            Handler?.UpdateValue(nameof(IFlyoutView.FlyoutBehavior));
        }
    }

    // True once this page has switched FlyoutLayoutBehavior itself, so it knows to put it back.
    private bool _splitManaged;
    private FlyoutLayoutBehavior _behaviorBeforeSplit;

    private void UpdateSplit()
    {
        if (SplitThreshold <= 0)
        {
            ReleaseSplit();
            return;
        }

        if (_lastWidth <= 0)
        {
            return;
        }

        if (!_splitManaged)
        {
            _behaviorBeforeSplit = FlyoutLayoutBehavior;
        }

        _splitManaged = true;
        OnPropertyChanged(nameof(IsWideLayout));

        bool dock = _lastWidth >= SplitThreshold;
        if (!dock)
        {
            // The base page locks IsPresented while split and only unlocks it when it appears again, so unlock it here
            // or changing IsPresented throws and the flyout can no longer be closed.
            ((IFlyoutPageController)this).CanChangeIsPresented = true;
        }

        FlyoutLayoutBehavior = dock ? FlyoutLayoutBehavior.Split : FlyoutLayoutBehavior.Popover;

        // On a phone idiom the base page does not open the flyout for Split, so do it here to keep IsPresented in step.
        if (IsSplitActive && !IsPresented)
        {
            IsPresented = true;
        }
    }

    /// <summary>The threshold was turned off: leave split and go back to the standard FlyoutLayoutBehavior with the flyout closed.</summary>
    private void ReleaseSplit()
    {
        if (!_splitManaged)
        {
            return;
        }

        _splitManaged = false;
        OnPropertyChanged(nameof(IsWideLayout));

        ((IFlyoutPageController)this).CanChangeIsPresented = true;
        FlyoutLayoutBehavior = _behaviorBeforeSplit;

        if (IsPresented && !IsSplitActive)
        {
            IsPresented = false;
        }
    }

    #endregion
}
