#if IOS || MACCATALYST || ANDROID
using System.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Platform;
#if ANDROID
using PlatformImage = Android.Graphics.Drawables.Drawable;
#else
using PlatformImage = UIKit.UIImage;
#endif

namespace DSoft.Maui.Controls.Platforms;

/// <summary>
/// Follows the current page of one <see cref="NavigationPage"/> and copies its <see cref="NavigationTitle"/> values to the
/// native bar. It listens to MAUI events only, so the navigation handlers are not replaced. Its lifetime is the lifetime of
/// the navigation page.
/// </summary>
internal partial class NavigationTitleTracker
{
    /// <summary>A loaded icon, kept on its page so going back to the page shows the icon straight away.</summary>
    private sealed record LoadedIcon(ImageSource Source, IImageSourceServiceResult<PlatformImage> Result);

    /// <summary>One badge. Negative sizes and null colors mean the standard value.</summary>
    internal sealed record Badge(
        string Text, NavigationBadgeStyle Style, Color Color, Color OwnTextColor, double Padding, double Spacing, double CornerRadius,
        NavigationBadgePosition Position, bool IsPill)
    {
        public bool IsSolid => Style == NavigationBadgeStyle.Solid;

        /// <summary>
        /// Null when there is no color to use: the text then takes the color of the title, or is cut out of a solid badge.
        /// </summary>
        public Color TextColor => OwnTextColor ?? (IsSolid ? GetContrastColor(Color) : Color);

        private static Color GetContrastColor(Color color) => color is null
            ? null
            : color.Red * 0.299f + color.Green * 0.587f + color.Blue * 0.114f > 0.6f ? Colors.Black : Colors.White;
    }

    /// <summary>What to show in the bar. Texts are null when there is nothing to show.</summary>
    private sealed record TitleContent(
        string Title, string Subtitle, PlatformImage Icon, bool TintIcon, Badge Badge, Badge SubtitleBadge, string FontFamily, bool IsCentered, Color TextColor);

    #region Fields

    private static readonly HashSet<string> WatchedProperties =
    [
        NavigationTitle.SubtitleProperty.PropertyName,
        NavigationTitle.IconProperty.PropertyName,
        NavigationTitle.BadgeProperty.PropertyName,
        NavigationTitle.BadgeColorProperty.PropertyName,
        NavigationTitle.BadgeStyleProperty.PropertyName,
        NavigationTitle.BadgeTextColorProperty.PropertyName,
        NavigationTitle.BadgePaddingProperty.PropertyName,
        NavigationTitle.BadgeSpacingProperty.PropertyName,
        NavigationTitle.BadgeCornerRadiusProperty.PropertyName,
        NavigationTitle.BadgePositionProperty.PropertyName,
        NavigationTitle.SubtitleBadgeProperty.PropertyName,
        NavigationTitle.SubtitleBadgeColorProperty.PropertyName,
        NavigationTitle.SubtitleBadgeStyleProperty.PropertyName,
        NavigationTitle.SubtitleBadgeTextColorProperty.PropertyName,
        NavigationTitle.SubtitleBadgePaddingProperty.PropertyName,
        NavigationTitle.SubtitleBadgeSpacingProperty.PropertyName,
        NavigationTitle.SubtitleBadgeCornerRadiusProperty.PropertyName,
        NavigationTitle.SubtitleBadgePositionProperty.PropertyName,
        NavigationTitle.FontFamilyProperty.PropertyName,
        NavigationTitle.IsCenteredProperty.PropertyName,
        Page.TitleProperty.PropertyName,
        NavigationPage.TitleViewProperty.PropertyName
    ];

    private static readonly BindableProperty TrackerProperty = BindableProperty.CreateAttached(
        "Tracker", typeof(NavigationTitleTracker), typeof(NavigationTitleTracker), null);

    private static readonly BindableProperty LoadedIconProperty = BindableProperty.CreateAttached(
        "LoadedIcon", typeof(LoadedIcon), typeof(NavigationTitleTracker), null);

    private readonly NavigationPage _navigationPage;
    private Page _page;
    private ImageSource _loadingIcon;

    #endregion

    #region Methods

    private NavigationTitleTracker(NavigationPage navigationPage)
    {
        _navigationPage = navigationPage;
        _navigationPage.PropertyChanged += OnNavigationPagePropertyChanged;

        // MAUI holds this subscription weakly, so it does not keep the navigation page alive.
        if (Application.Current is Application application)
            application.RequestedThemeChanged += OnThemeChanged;

        TrackCurrentPage();
    }

    /// <summary>Starts tracking the navigation page. Does nothing when it is already tracked.</summary>
    internal static void Attach(NavigationPage navigationPage)
    {
        if (navigationPage.GetValue(TrackerProperty) is null)
            navigationPage.SetValue(TrackerProperty, new NavigationTitleTracker(navigationPage));
    }

    private void TrackCurrentPage()
    {
        if (_page != _navigationPage.CurrentPage)
        {
            if (_page is not null)
            {
                _page.PropertyChanged -= OnPagePropertyChanged;
                _page.HandlerChanged -= OnPageHandlerChanged;
                _page.Appearing -= OnPageShown;
                _page.Loaded -= OnPageShown;
            }

            _page = _navigationPage.CurrentPage;
            _loadingIcon = null;

            if (_page is not null)
            {
                _page.PropertyChanged += OnPagePropertyChanged;
                _page.HandlerChanged += OnPageHandlerChanged;
                _page.Appearing += OnPageShown;
                _page.Loaded += OnPageShown;
            }
        }

        Refresh();
    }

    private void OnNavigationPagePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == NavigationPage.CurrentPageProperty.PropertyName)
            TrackCurrentPage();
        else if (e.PropertyName == NavigationPage.BarTextColorProperty.PropertyName)
            Refresh();
    }

    private void OnPagePropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (!WatchedProperties.Contains(e.PropertyName))
            return;

        // MAUI writes its own title when these change, possibly after this handler, so wait for that.
        if (e.PropertyName == Page.TitleProperty.PropertyName || e.PropertyName == NavigationPage.TitleViewProperty.PropertyName)
            _navigationPage.Dispatcher.Dispatch(Refresh);
        else
            Refresh();
    }

    // The native page is not in the navigation bar's hierarchy yet when its handler is set, so wait for the push to be set up.
    private void OnPageHandlerChanged(object sender, EventArgs e) => _navigationPage.Dispatcher.Dispatch(Refresh);

    // The default text colors depend on the theme, which the native bar has only applied once this event is over.
    private void OnThemeChanged(object sender, AppThemeChangedEventArgs e) => _navigationPage.Dispatcher.Dispatch(Refresh);

    private void OnPageShown(object sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        if (_page is null)
            return;

        // A TitleView replaces the whole title area, so everything else is dropped with the title.
        if (NavigationPage.GetTitleView(_page) is not null)
        {
            UpdatePlatformTitle(null);
            return;
        }

        var icon = NavigationTitle.GetIcon(_page);
        var loaded = (LoadedIcon)_page.GetValue(LoadedIconProperty);

        UpdatePlatformTitle(new TitleContent(
            _page.Title ?? _navigationPage.Title ?? string.Empty,
            NullIfEmpty(NavigationTitle.GetSubtitle(_page)),
            icon is not null && loaded?.Source == icon ? loaded.Result?.Value : null,
            // An uncolored font icon is drawn in white, so it is tinted to match the title instead.
            icon is FontImageSource { Color: null },
            CreateTitleBadge(_page),
            CreateSubtitleBadge(_page),
            NullIfEmpty(NavigationTitle.GetFontFamily(_page)),
            NavigationTitle.GetIsCentered(_page),
            _navigationPage.BarTextColor));

        if (icon is not null && loaded?.Source != icon)
            _ = LoadIconAsync(_page, icon);
    }

    private async Task LoadIconAsync(Page page, ImageSource icon)
    {
        var context = page.Handler?.MauiContext ?? _navigationPage.Handler?.MauiContext;

        if (context is null || _loadingIcon == icon)
            return;

        _loadingIcon = icon;
        IImageSourceServiceResult<PlatformImage> result = null;

        try
        {
            result = await icon.GetPlatformImageAsync(context);
        }
        catch (Exception ex)
        {
            // A missing image must not take the page down. The title is shown without it.
            context.Services.GetService<ILogger<NavigationPage>>()?.LogWarning(ex, "Unable to load the navigation title icon.");
        }

        if (_loadingIcon == icon)
            _loadingIcon = null;

        // The icon was replaced while this one was loading.
        if (NavigationTitle.GetIcon(page) != icon)
        {
            result?.Dispose();
            return;
        }

        var previous = (LoadedIcon)page.GetValue(LoadedIconProperty);
        page.SetValue(LoadedIconProperty, new LoadedIcon(icon, result));

        if (page == _page)
            Refresh();

        previous?.Result?.Dispose();
    }

    private static Badge CreateTitleBadge(Page page) => NullIfEmpty(NavigationTitle.GetBadge(page)) is not string text ? null : new Badge(
        text, NavigationTitle.GetBadgeStyle(page), NavigationTitle.GetBadgeColor(page), NavigationTitle.GetBadgeTextColor(page),
        NavigationTitle.GetBadgePadding(page), NavigationTitle.GetBadgeSpacing(page), NavigationTitle.GetBadgeCornerRadius(page),
        NavigationTitle.GetBadgePosition(page), IsPill: false);

    private static Badge CreateSubtitleBadge(Page page) => NullIfEmpty(NavigationTitle.GetSubtitleBadge(page)) is not string text ? null : new Badge(
        text, NavigationTitle.GetSubtitleBadgeStyle(page), NavigationTitle.GetSubtitleBadgeColor(page), NavigationTitle.GetSubtitleBadgeTextColor(page),
        NavigationTitle.GetSubtitleBadgePadding(page), NavigationTitle.GetSubtitleBadgeSpacing(page), NavigationTitle.GetSubtitleBadgeCornerRadius(page),
        NavigationTitle.GetSubtitleBadgePosition(page), IsPill: true);

    private static string NullIfEmpty(string value) => string.IsNullOrEmpty(value) ? null : value;

    private IFontManager GetFontManager() =>
        (_page.Handler?.MauiContext ?? _navigationPage.Handler?.MauiContext)?.Services.GetService<IFontManager>();

    /// <param name="content">Null when the page has a TitleView.</param>
    private partial void UpdatePlatformTitle(TitleContent content);

    #endregion
}
#endif
