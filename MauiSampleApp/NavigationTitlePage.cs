using DSoft.Maui.Controls;

namespace MauiSampleApp;

/// <summary>
/// Demo of <see cref="NavigationTitle"/>: subtitle, icon, badges, font and centering, next to plain pages, a bar text color and a
/// TitleView.
/// </summary>
public class NavigationTitlePage : ContentPage
{
    private static readonly (string Name, Func<ImageSource> Create)[] IconChoices =
    [
        ("None", () => null),
        ("Font glyph, title color", () => new FontImageSource { Glyph = "\u2605" }),
        ("Font glyph, own color", () => new FontImageSource { Glyph = "\u2605", Color = Colors.Orange }),
        ("Image", () => ImageSource.FromFile("dotnet_bot.png")),
        ("Missing image", () => ImageSource.FromFile("missing.png"))
    ];

    private NavigationPage Nav => Parent as NavigationPage;

    public NavigationTitlePage() : this(1, "Set without a TitleView")
    {
    }

    private NavigationTitlePage(int level, string subtitle)
    {
        Title = $"Page {level}";
        NavigationTitle.SetSubtitle(this, subtitle);

        var title = new Button { Text = "Change title" };
        title.Clicked += (s, e) => Title += "!";

        var entry = new Entry { Text = subtitle, Placeholder = "No subtitle" };
        entry.TextChanged += (s, e) => NavigationTitle.SetSubtitle(this, e.NewTextValue);

        var withSubtitle = new Button { Text = "Push decorated page" };
        withSubtitle.Clicked += async (s, e) => await Navigation.PushAsync(new NavigationTitlePage(level + 1, $"Subtitle for page {level + 1}"));

        var withoutSubtitle = new Button { Text = "Push plain page" };
        withoutSubtitle.Clicked += async (s, e) => await Navigation.PushAsync(new NavigationTitlePage(level + 1, null));

        var icon = new Picker { Title = "Icon", ItemsSource = IconChoices.Select(c => c.Name).ToList() };
        icon.SelectedIndexChanged += (s, e) => NavigationTitle.SetIcon(this, IconChoices[icon.SelectedIndex].Create());
        icon.SelectedIndex = subtitle is null ? 0 : 1;

        var badge = new Entry { Placeholder = "Title badge" };
        badge.TextChanged += (s, e) => NavigationTitle.SetBadge(this, e.NewTextValue);

        var subtitleBadge = new Entry { Placeholder = "Subtitle badge" };
        subtitleBadge.TextChanged += (s, e) => NavigationTitle.SetSubtitleBadge(this, e.NewTextValue);
        NavigationTitle.SetSubtitleBadgeColor(this, Colors.RoyalBlue);

        if (subtitle is not null)
        {
            badge.Text = "40";
            subtitleBadge.Text = "ABC_DEF";
        }

        var badgeOptions = new Button { Text = "Title badge options" };
        badgeOptions.Clicked += async (s, e) => await Navigation.PushAsync(new NavigationBadgeOptionsPage(this, isSubtitle: false));

        var subtitleBadgeOptions = new Button { Text = "Subtitle badge options" };
        subtitleBadgeOptions.Clicked += async (s, e) => await Navigation.PushAsync(new NavigationBadgeOptionsPage(this, isSubtitle: true));

        var font = new Button { Text = "Toggle font" };
        font.Clicked += (s, e) => NavigationTitle.SetFontFamily(this, NavigationTitle.GetFontFamily(this) is null ? "OpenSansSemibold" : null);

        var centered = new Button { Text = "Toggle centered (Android)" };
        centered.Clicked += (s, e) => NavigationTitle.SetIsCentered(this, !NavigationTitle.GetIsCentered(this));

        var color = new Button { Text = "Toggle bar text color" };
        color.Clicked += (s, e) => Nav.BarTextColor = Nav.BarTextColor is null ? Colors.Crimson : null;

        var titleView = new Button { Text = "Toggle TitleView" };
        titleView.Clicked += (s, e) => NavigationPage.SetTitleView(this,
            NavigationPage.GetTitleView(this) is null ? new Label { Text = "TitleView", VerticalOptions = LayoutOptions.Center } : null);

        var close = new Button { Text = "Close" };
        close.Clicked += async (s, e) => await Navigation.PopModalAsync();

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 2,
                Children = { new Label { Text = "Subtitle" }, entry, icon, badge, badgeOptions, subtitleBadge, subtitleBadgeOptions, withSubtitle, withoutSubtitle, title, font, centered, color, titleView, close }
            }
        };
    }
}
