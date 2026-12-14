namespace DSoft.Maui.Controls.Core.Enums;

/// <summary>
/// How the flyout is shown when it is in popover (not split) mode.
/// </summary>
public enum FlyoutPresentation
{
    /// <summary>Overlay on tablets and wide screens, push on phones.</summary>
    Auto,

    /// <summary>The flyout slides over the detail content, which stays in place and is dimmed.</summary>
    Overlay,

    /// <summary>The detail content slides aside to reveal the flyout beneath it.</summary>
    Push
}
