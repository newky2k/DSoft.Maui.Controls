namespace DSoft.Maui.Controls;

/// <summary>The state of the hinge on a foldable or dual-screen device, as reported to a <see cref="DSoftFlyoutPage"/>.</summary>
public enum HingeState
{
    /// <summary>No hinge information: not a foldable, an older OS, or a platform that does not report it.</summary>
    Unknown = 0,

    /// <summary>The device is closed, so a single screen is showing.</summary>
    Closed = 1,

    /// <summary>The device is partly open, for example book posture.</summary>
    PartiallyOpen = 2,

    /// <summary>The device is open as far as it goes, laid flat.</summary>
    FullyOpen = 3,
}
