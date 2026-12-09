using DSoft.Maui.Controls.Core.Enums;
using MauiFlyoutPage = Microsoft.Maui.Controls.FlyoutPage;

namespace DSoft.Maui.Controls;

/// <summary>
/// A <see cref="Microsoft.Maui.Controls.FlyoutPage"/> with consistent rendering on .NET 10 and .NET 11, and extra options for
/// tablets, foldables and dual-screen devices: flyout side, flyout width, presentation style and a width based split threshold.
/// Requires <c>UseDSoftControls()</c>. Without it the page falls back to the default FlyoutPage handler.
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

    /// <summary>Fixed flyout width in device independent units. Zero or negative means use <see cref="FlyoutWidthRatio"/> or the default.</summary>
    public double FlyoutWidth
    {
        get => (double)GetValue(FlyoutWidthProperty);
        set => SetValue(FlyoutWidthProperty, value);
    }

    #endregion

    #region FlyoutWidthRatio

    public static readonly BindableProperty FlyoutWidthRatioProperty = BindableProperty.Create(
        nameof(FlyoutWidthRatio), typeof(double), typeof(DSoftFlyoutPage), -1d);

    /// <summary>Flyout width as a fraction (0 to 1) of the page width. Ignored when <see cref="FlyoutWidth"/> is set.</summary>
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
    /// Page width at or above which the flyout is shown permanently beside the detail (split). Below it the flyout is a popover.
    /// Zero disables this and <see cref="Microsoft.Maui.Controls.FlyoutPage.FlyoutLayoutBehavior"/> is used as normal.
    /// </summary>
    public double SplitThreshold
    {
        get => (double)GetValue(SplitThresholdProperty);
        set => SetValue(SplitThresholdProperty, value);
    }

    private static void OnSplitThresholdChanged(BindableObject bindable, object oldValue, object newValue)
        => ((DSoftFlyoutPage)bindable).UpdateSplit();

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
        }
    }

    /// <inheritdoc />
    public override bool ShouldShowToolbarButton()
    {
        // With a threshold the split state is width based, so ignore the idiom and orientation rules of the base class.
        if (SplitThreshold > 0)
        {
            return !((IFlyoutPageController)this).ShouldShowSplitMode;
        }

        return base.ShouldShowToolbarButton();
    }

    /// <summary>Reports the width of the native container. The page is not always measured by MAUI, so the handler supplies it.</summary>
    internal void ReportContainerWidth(double width)
    {
        if (width > 0 && width != _lastWidth)
        {
            _lastWidth = width;
            UpdateSplit();
        }
    }

    private void UpdateSplit()
    {
        if (SplitThreshold <= 0 || _lastWidth <= 0)
        {
            return;
        }

        FlyoutLayoutBehavior = _lastWidth >= SplitThreshold ? FlyoutLayoutBehavior.Split : FlyoutLayoutBehavior.Popover;
    }

    #endregion
}
