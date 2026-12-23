namespace DSoft.Maui.Controls;

/// <summary>
/// Adds a subtitle, an icon and badges to the page title in the native navigation bar of a <see cref="NavigationPage"/>, without a
/// TitleView. Set the attached properties on the page and opt in with <c>UseDSNavigationTitle()</c> on the app builder.
/// Supported on iOS 26 and later, Mac Catalyst 26 and later, and Android. Elsewhere only the standard title is shown.
/// </summary>
public static class NavigationTitle
{
    #region Subtitle

    /// <summary>The text under the title. Null or empty shows no subtitle.</summary>
    public static readonly BindableProperty SubtitleProperty = BindableProperty.CreateAttached(
        "Subtitle", typeof(string), typeof(NavigationTitle), null);

    /// <summary>Gets the subtitle of a page.</summary>
    public static string GetSubtitle(BindableObject page) => (string)page.GetValue(SubtitleProperty);

    /// <summary>Sets the subtitle of a page.</summary>
    public static void SetSubtitle(BindableObject page, string value) => page.SetValue(SubtitleProperty, value);

    #endregion

    #region Icon

    /// <summary>
    /// The icon before the title, scaled to fit the bar. A <see cref="FontImageSource"/> without a color follows the title
    /// color. Any other image keeps its own colors. Null shows no icon.
    /// </summary>
    public static readonly BindableProperty IconProperty = BindableProperty.CreateAttached(
        "Icon", typeof(ImageSource), typeof(NavigationTitle), null);

    /// <summary>Gets the title icon of a page.</summary>
    [System.ComponentModel.TypeConverter(typeof(ImageSourceConverter))]
    public static ImageSource GetIcon(BindableObject page) => (ImageSource)page.GetValue(IconProperty);

    /// <summary>Sets the title icon of a page.</summary>
    public static void SetIcon(BindableObject page, ImageSource value) => page.SetValue(IconProperty, value);

    #endregion

    #region Badge

    /// <summary>
    /// A short text in a rounded outline after the title, such as a count. Null or empty shows no badge.
    /// </summary>
    public static readonly BindableProperty BadgeProperty = BindableProperty.CreateAttached(
        "Badge", typeof(string), typeof(NavigationTitle), null);

    /// <summary>Gets the title badge of a page.</summary>
    public static string GetBadge(BindableObject page) => (string)page.GetValue(BadgeProperty);

    /// <summary>Sets the title badge of a page.</summary>
    public static void SetBadge(BindableObject page, string value) => page.SetValue(BadgeProperty, value);

    #endregion

    #region BadgeColor

    /// <summary>
    /// The outline and text color of the title badge. Null uses the title color.
    /// </summary>
    public static readonly BindableProperty BadgeColorProperty = BindableProperty.CreateAttached(
        "BadgeColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the title badge color of a page.</summary>
    public static Color GetBadgeColor(BindableObject page) => (Color)page.GetValue(BadgeColorProperty);

    /// <summary>Sets the title badge color of a page.</summary>
    public static void SetBadgeColor(BindableObject page, Color value) => page.SetValue(BadgeColorProperty, value);

    #endregion

    #region SubtitleBadge

    /// <summary>
    /// A short text in a pill outline before the subtitle, such as a code. Null or empty shows no badge.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeProperty = BindableProperty.CreateAttached(
        "SubtitleBadge", typeof(string), typeof(NavigationTitle), null);

    /// <summary>Gets the subtitle badge of a page.</summary>
    public static string GetSubtitleBadge(BindableObject page) => (string)page.GetValue(SubtitleBadgeProperty);

    /// <summary>Sets the subtitle badge of a page.</summary>
    public static void SetSubtitleBadge(BindableObject page, string value) => page.SetValue(SubtitleBadgeProperty, value);

    #endregion

    #region SubtitleBadgeColor

    /// <summary>
    /// The outline and text color of the subtitle badge. Null uses the subtitle color.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeColorProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the subtitle badge color of a page.</summary>
    public static Color GetSubtitleBadgeColor(BindableObject page) => (Color)page.GetValue(SubtitleBadgeColorProperty);

    /// <summary>Sets the subtitle badge color of a page.</summary>
    public static void SetSubtitleBadgeColor(BindableObject page, Color value) => page.SetValue(SubtitleBadgeColorProperty, value);

    #endregion

    #region FontFamily

    /// <summary>
    /// The font of the title, subtitle and badges, by the name it is registered with in <c>ConfigureFonts</c>. Null keeps the
    /// standard bar font.
    /// </summary>
    public static readonly BindableProperty FontFamilyProperty = BindableProperty.CreateAttached(
        "FontFamily", typeof(string), typeof(NavigationTitle), null);

    /// <summary>Gets the title font of a page.</summary>
    public static string GetFontFamily(BindableObject page) => (string)page.GetValue(FontFamilyProperty);

    /// <summary>Sets the title font of a page.</summary>
    public static void SetFontFamily(BindableObject page, string value) => page.SetValue(FontFamilyProperty, value);

    #endregion

    #region IsCentered

    /// <summary>
    /// Centers the title and subtitle on Android. On iOS and Mac Catalyst the system decides where the title goes, so this has
    /// no effect.
    /// </summary>
    public static readonly BindableProperty IsCenteredProperty = BindableProperty.CreateAttached(
        "IsCentered", typeof(bool), typeof(NavigationTitle), false);

    /// <summary>Gets whether the title of a page is centered.</summary>
    public static bool GetIsCentered(BindableObject page) => (bool)page.GetValue(IsCenteredProperty);

    /// <summary>Sets whether the title of a page is centered.</summary>
    public static void SetIsCentered(BindableObject page, bool value) => page.SetValue(IsCenteredProperty, value);

    #endregion
}
