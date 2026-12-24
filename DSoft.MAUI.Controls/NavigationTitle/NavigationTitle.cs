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
    /// A short text in a rounded shape next to the title, such as a count. Null or empty shows no badge.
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
    /// The color of the title badge: its outline and text, or its fill when solid. Null uses the title color.
    /// </summary>
    public static readonly BindableProperty BadgeColorProperty = BindableProperty.CreateAttached(
        "BadgeColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the title badge color of a page.</summary>
    public static Color GetBadgeColor(BindableObject page) => (Color)page.GetValue(BadgeColorProperty);

    /// <summary>Sets the title badge color of a page.</summary>
    public static void SetBadgeColor(BindableObject page, Color value) => page.SetValue(BadgeColorProperty, value);

    #endregion

    #region BadgeStyle

    /// <summary>
    /// Whether the title badge is outlined or solid.
    /// </summary>
    public static readonly BindableProperty BadgeStyleProperty = BindableProperty.CreateAttached(
        "BadgeStyle", typeof(NavigationBadgeStyle), typeof(NavigationTitle), NavigationBadgeStyle.Outlined);

    /// <summary>Gets the title badge style of a page.</summary>
    public static NavigationBadgeStyle GetBadgeStyle(BindableObject page) => (NavigationBadgeStyle)page.GetValue(BadgeStyleProperty);

    /// <summary>Sets the title badge style of a page.</summary>
    public static void SetBadgeStyle(BindableObject page, NavigationBadgeStyle value) => page.SetValue(BadgeStyleProperty, value);

    #endregion

    #region BadgeTextColor

    /// <summary>
    /// The text color of the title badge. Null uses the badge color when outlined. When solid, null uses black or white, whichever
    /// reads better on the badge color, or lets the bar show through the text when there is no badge color.
    /// </summary>
    public static readonly BindableProperty BadgeTextColorProperty = BindableProperty.CreateAttached(
        "BadgeTextColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the title badge text color of a page.</summary>
    public static Color GetBadgeTextColor(BindableObject page) => (Color)page.GetValue(BadgeTextColorProperty);

    /// <summary>Sets the title badge text color of a page.</summary>
    public static void SetBadgeTextColor(BindableObject page, Color value) => page.SetValue(BadgeTextColorProperty, value);

    #endregion

    #region BadgePadding

    /// <summary>
    /// The space on the left and right of the text in the title badge. A negative value uses the standard space.
    /// </summary>
    public static readonly BindableProperty BadgePaddingProperty = BindableProperty.CreateAttached(
        "BadgePadding", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the title badge padding of a page.</summary>
    public static double GetBadgePadding(BindableObject page) => (double)page.GetValue(BadgePaddingProperty);

    /// <summary>Sets the title badge padding of a page.</summary>
    public static void SetBadgePadding(BindableObject page, double value) => page.SetValue(BadgePaddingProperty, value);

    #endregion

    #region BadgeSpacing

    /// <summary>
    /// The gap between the title badge and the text next to it. A negative value uses the standard gap.
    /// </summary>
    public static readonly BindableProperty BadgeSpacingProperty = BindableProperty.CreateAttached(
        "BadgeSpacing", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the title badge spacing of a page.</summary>
    public static double GetBadgeSpacing(BindableObject page) => (double)page.GetValue(BadgeSpacingProperty);

    /// <summary>Sets the title badge spacing of a page.</summary>
    public static void SetBadgeSpacing(BindableObject page, double value) => page.SetValue(BadgeSpacingProperty, value);

    #endregion

    #region BadgeCornerRadius

    /// <summary>
    /// The corner radius of the title badge, up to half its height. A negative value uses the standard corners, which are slightly rounded.
    /// </summary>
    public static readonly BindableProperty BadgeCornerRadiusProperty = BindableProperty.CreateAttached(
        "BadgeCornerRadius", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the title badge corner radius of a page.</summary>
    public static double GetBadgeCornerRadius(BindableObject page) => (double)page.GetValue(BadgeCornerRadiusProperty);

    /// <summary>Sets the title badge corner radius of a page.</summary>
    public static void SetBadgeCornerRadius(BindableObject page, double value) => page.SetValue(BadgeCornerRadiusProperty, value);

    #endregion

    #region BadgePosition

    /// <summary>
    /// Whether the title badge goes before or after the text.
    /// </summary>
    public static readonly BindableProperty BadgePositionProperty = BindableProperty.CreateAttached(
        "BadgePosition", typeof(NavigationBadgePosition), typeof(NavigationTitle), NavigationBadgePosition.After);

    /// <summary>Gets the title badge position of a page.</summary>
    public static NavigationBadgePosition GetBadgePosition(BindableObject page) => (NavigationBadgePosition)page.GetValue(BadgePositionProperty);

    /// <summary>Sets the title badge position of a page.</summary>
    public static void SetBadgePosition(BindableObject page, NavigationBadgePosition value) => page.SetValue(BadgePositionProperty, value);

    #endregion

    #region SubtitleBadge

    /// <summary>
    /// A short text in a pill next to the subtitle, such as a code. Null or empty shows no badge.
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
    /// The color of the subtitle badge: its outline and text, or its fill when solid. Null uses the subtitle color.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeColorProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the subtitle badge color of a page.</summary>
    public static Color GetSubtitleBadgeColor(BindableObject page) => (Color)page.GetValue(SubtitleBadgeColorProperty);

    /// <summary>Sets the subtitle badge color of a page.</summary>
    public static void SetSubtitleBadgeColor(BindableObject page, Color value) => page.SetValue(SubtitleBadgeColorProperty, value);

    #endregion

    #region SubtitleBadgeStyle

    /// <summary>
    /// Whether the subtitle badge is outlined or solid.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeStyleProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeStyle", typeof(NavigationBadgeStyle), typeof(NavigationTitle), NavigationBadgeStyle.Outlined);

    /// <summary>Gets the subtitle badge style of a page.</summary>
    public static NavigationBadgeStyle GetSubtitleBadgeStyle(BindableObject page) => (NavigationBadgeStyle)page.GetValue(SubtitleBadgeStyleProperty);

    /// <summary>Sets the subtitle badge style of a page.</summary>
    public static void SetSubtitleBadgeStyle(BindableObject page, NavigationBadgeStyle value) => page.SetValue(SubtitleBadgeStyleProperty, value);

    #endregion

    #region SubtitleBadgeTextColor

    /// <summary>
    /// The text color of the subtitle badge. Null uses the badge color when outlined. When solid, null uses black or white, whichever
    /// reads better on the badge color, or lets the bar show through the text when there is no badge color.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeTextColorProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeTextColor", typeof(Color), typeof(NavigationTitle), null);

    /// <summary>Gets the subtitle badge text color of a page.</summary>
    public static Color GetSubtitleBadgeTextColor(BindableObject page) => (Color)page.GetValue(SubtitleBadgeTextColorProperty);

    /// <summary>Sets the subtitle badge text color of a page.</summary>
    public static void SetSubtitleBadgeTextColor(BindableObject page, Color value) => page.SetValue(SubtitleBadgeTextColorProperty, value);

    #endregion

    #region SubtitleBadgePadding

    /// <summary>
    /// The space on the left and right of the text in the subtitle badge. A negative value uses the standard space.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgePaddingProperty = BindableProperty.CreateAttached(
        "SubtitleBadgePadding", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the subtitle badge padding of a page.</summary>
    public static double GetSubtitleBadgePadding(BindableObject page) => (double)page.GetValue(SubtitleBadgePaddingProperty);

    /// <summary>Sets the subtitle badge padding of a page.</summary>
    public static void SetSubtitleBadgePadding(BindableObject page, double value) => page.SetValue(SubtitleBadgePaddingProperty, value);

    #endregion

    #region SubtitleBadgeSpacing

    /// <summary>
    /// The gap between the subtitle badge and the text next to it. A negative value uses the standard gap.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeSpacingProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeSpacing", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the subtitle badge spacing of a page.</summary>
    public static double GetSubtitleBadgeSpacing(BindableObject page) => (double)page.GetValue(SubtitleBadgeSpacingProperty);

    /// <summary>Sets the subtitle badge spacing of a page.</summary>
    public static void SetSubtitleBadgeSpacing(BindableObject page, double value) => page.SetValue(SubtitleBadgeSpacingProperty, value);

    #endregion

    #region SubtitleBadgeCornerRadius

    /// <summary>
    /// The corner radius of the subtitle badge, up to half its height. A negative value uses the standard corners, which are fully round.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgeCornerRadiusProperty = BindableProperty.CreateAttached(
        "SubtitleBadgeCornerRadius", typeof(double), typeof(NavigationTitle), -1d);

    /// <summary>Gets the subtitle badge corner radius of a page.</summary>
    public static double GetSubtitleBadgeCornerRadius(BindableObject page) => (double)page.GetValue(SubtitleBadgeCornerRadiusProperty);

    /// <summary>Sets the subtitle badge corner radius of a page.</summary>
    public static void SetSubtitleBadgeCornerRadius(BindableObject page, double value) => page.SetValue(SubtitleBadgeCornerRadiusProperty, value);

    #endregion

    #region SubtitleBadgePosition

    /// <summary>
    /// Whether the subtitle badge goes before or after the text.
    /// </summary>
    public static readonly BindableProperty SubtitleBadgePositionProperty = BindableProperty.CreateAttached(
        "SubtitleBadgePosition", typeof(NavigationBadgePosition), typeof(NavigationTitle), NavigationBadgePosition.Before);

    /// <summary>Gets the subtitle badge position of a page.</summary>
    public static NavigationBadgePosition GetSubtitleBadgePosition(BindableObject page) => (NavigationBadgePosition)page.GetValue(SubtitleBadgePositionProperty);

    /// <summary>Sets the subtitle badge position of a page.</summary>
    public static void SetSubtitleBadgePosition(BindableObject page, NavigationBadgePosition value) => page.SetValue(SubtitleBadgePositionProperty, value);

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
