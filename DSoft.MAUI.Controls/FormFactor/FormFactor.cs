namespace DSoft.Maui.Controls;

/// <summary>The kind of layout a window has room for right now. Unlike <c>DeviceIdiom</c> it can change while the app runs.</summary>
public enum FormFactor
{
    /// <summary>A phone-sized window, including a closed foldable and a narrow split-screen window on a tablet.</summary>
    Phone = 0,

    /// <summary>A tablet-sized window, including an open foldable when the app fills the screen.</summary>
    Tablet = 1,
}
