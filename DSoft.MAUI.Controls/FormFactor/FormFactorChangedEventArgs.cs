namespace DSoft.Maui.Controls;

/// <summary>Event data for <see cref="DSFormFactor.CurrentChanged"/>.</summary>
public sealed class FormFactorChangedEventArgs : EventArgs
{
    public FormFactorChangedEventArgs(FormFactor formFactor)
    {
        FormFactor = formFactor;
    }

    /// <summary>The new form factor.</summary>
    public FormFactor FormFactor { get; }
}
