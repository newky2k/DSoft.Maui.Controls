using DSoft.Maui.Controls;
using DSoft.Maui.Controls.Core.Enums;

namespace MauiSampleApp;

/// <summary>
/// Demo of <see cref="DSFlyoutPage"/>: which side the menu opens from, whether it slides over the content or pushes it,
/// and whether the content is dimmed. Docking when the page is wide (for example a dual-screen phone spanned across both screens)
/// is off by default so the other options are easy to see.
/// </summary>
public class FlyoutDemoPage : DSFlyoutPage
{
    // Wider than one dual-screen display, narrower than both together.
    private const double DockWidth = 700;

    private static readonly (string Title, string Glyph, string Blurb)[] Items =
    {
        ("Inbox", "✉", "12 unread messages"),
        ("Calendar", "▦", "3 events today"),
        ("Notes", "✎", "Pinned: demo script"),
        ("Settings", "⚙", "Account and devices"),
    };

    // The default scrim is a translucent white wash, like the standard FlyoutPage. A dark one is easier to see over a white page.
    private static readonly Color DimColor = Colors.Black.WithAlpha(0.35f);

    private static readonly (string Name, Color? Color)[] ScrimChoices =
    {
        ("Dark (default for this demo)", DimColor),
        ("Blue tint", Colors.Blue.WithAlpha(0.35f)),
        ("Red tint", Colors.Red.WithAlpha(0.35f)),
        ("Heavy black", Colors.Black.WithAlpha(0.7f)),
        ("Standard (platform default)", null),
    };

    private readonly Label _heading = new() { FontSize = 34, FontAttributes = FontAttributes.Bold };
    private readonly Label _blurb = new() { FontSize = 17, TextColor = Colors.Gray };
    private readonly Label _status = new() { FontSize = 14, TextColor = Colors.Gray };

    public FlyoutDemoPage()
    {
        FlyoutSide = FlyoutSide.Left;
        // The standard page docks the menu on a tablet-sized screen in landscape. This demo starts as a drawer; the dock switch opts in.
        FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
        FlyoutPresentation = FlyoutPresentation.Overlay;
        DimDetail = true;
        ScrimColor = DimColor;

        Flyout = BuildFlyout();
        Detail = new NavigationPage(BuildDetail()) { BarBackgroundColor = Colors.White, BarTextColor = Colors.Black };

        Select(0);
        UpdateStatus();
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(IsWideLayout) or nameof(Hinge))
            {
                UpdateStatus();
            }
        };
    }

    private ContentPage BuildFlyout()
    {
        var list = new VerticalStackLayout { Spacing = 4, Margin = new Thickness(0, 12, 0, 0) };

        for (var i = 0; i < Items.Length; i++)
        {
            var index = i;
            var row = new HorizontalStackLayout
            {
                Spacing = 14,
                Padding = new Thickness(16, 14),
                Children =
                {
                    new Label { Text = Items[i].Glyph, FontSize = 22, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center },
                    new Label { Text = Items[i].Title, FontSize = 20, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center },
                },
            };
            row.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Select(index, closeFlyout: true)) });
            list.Add(row);
        }

        return new ContentPage
        {
            Title = "Menu",
            IconImageSource = new FontImageSource { Glyph = "☰", Size = 24, Color = Colors.Black },
            BackgroundColor = Color.FromArgb("#0D47A1"),
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(12, 56, 12, 12),
                Children =
                {
                    new Label { Text = "DSoft", FontSize = 30, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, Margin = new Thickness(16, 0) },
                    list,
                },
            },
        };
    }

    private ContentPage BuildDetail()
    {
        var side = new Picker { Title = "Menu side", ItemsSource = new[] { "Left", "Right" }, SelectedIndex = 0 };
        side.SelectedIndexChanged += (_, _) =>
        {
            FlyoutSide = side.SelectedIndex == 1 ? FlyoutSide.Right : FlyoutSide.Left;
            UpdateStatus();
        };

        var presentation = new Picker { Title = "Presentation", ItemsSource = new[] { "Overlay (slides over)", "Push (moves content)" }, SelectedIndex = 0 };
        presentation.SelectedIndexChanged += (_, _) =>
        {
            FlyoutPresentation = presentation.SelectedIndex == 1 ? FlyoutPresentation.Push : FlyoutPresentation.Overlay;
            UpdateStatus();
        };

        var scrim = new Picker { Title = "Dim color", ItemsSource = ScrimChoices.Select(c => c.Name).ToList(), SelectedIndex = 0 };
        var dim = new Switch { IsToggled = DimDetail, VerticalOptions = LayoutOptions.Center };
        dim.Toggled += (_, e) => { DimDetail = e.Value; scrim.IsEnabled = e.Value; ScrimColor = e.Value ? ScrimChoices[scrim.SelectedIndex].Color : null; UpdateStatus(); };
        scrim.SelectedIndexChanged += (_, _) => { if (DimDetail) ScrimColor = ScrimChoices[scrim.SelectedIndex].Color; };

        var hinge = new Switch { IsToggled = FollowHinge, VerticalOptions = LayoutOptions.Center };
        hinge.Toggled += (_, e) => { FollowHinge = e.Value; UpdateStatus(); };

        var dock = new Switch { IsToggled = false, VerticalOptions = LayoutOptions.Center };
        dock.Toggled += (_, e) => { SplitThreshold = e.Value ? DockWidth : 0; UpdateStatus(); };

        var close = new Button { Text = "Close demo", HorizontalOptions = LayoutOptions.Start, Margin = new Thickness(0, 8, 0, 0) };
        close.Clicked += async (_, _) => await Navigation.PopModalAsync();

        return new ContentPage
        {
            Title = "Flyout demo",
            BackgroundColor = Colors.White,
            // The page's own buttons, to show that the menu button stays first among them.
            ToolbarItems =
            {
                new ToolbarItem { Text = "Sort", IconImageSource = new FontImageSource { Glyph = "⇅", Size = 22, Color = Colors.Black } },
                new ToolbarItem { Text = "Scan", IconImageSource = new FontImageSource { Glyph = "⊞", Size = 22, Color = Colors.Black } },
            },
            Content = new ScrollView
            {
                Content = new VerticalStackLayout
                {
                    Padding = 28,
                    Spacing = 12,
                    Children =
                    {
                        _heading,
                        _blurb,
                        new Label { Text = "Options", FontAttributes = FontAttributes.Bold, Margin = new Thickness(0, 12, 0, 0) },
                        side,
                        presentation,
                        SwitchRow(dim, "Dim the content while the menu is open"),
                        scrim,
                        SwitchRow(dock, $"Dock the menu when the page is {DockWidth:0}+ wide (dual screen spanned)"),
                        SwitchRow(hinge, "Half page when a foldable is partly open (off: always 320 when spanned)"),
                        _status,
                        close,
                    },
                },
            },
        };
    }

    private static View SwitchRow(Switch toggle, string text)
    {
        var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 12 };
        row.Add(toggle, 0);
        row.Add(new Label { Text = text, VerticalOptions = LayoutOptions.Center }, 1);
        return row;
    }

    private void Select(int index, bool closeFlyout = false)
    {
        _heading.Text = Items[index].Title;
        _blurb.Text = Items[index].Blurb;

        if (closeFlyout && !IsWideLayout)
        {
            IsPresented = false;
        }
    }

    private void UpdateStatus()
    {
        var side = FlyoutSide == FlyoutSide.Right ? "right" : "left";
        var hinge = $"Hinge: {Hinge}.";

        if (IsWideLayout)
        {
            var width = Hinge switch
            {
                HingeState.PartiallyOpen => "half the page (partly open)",
                HingeState.FullyOpen => "a fixed 320 (fully open)",
                _ => "half the page on a dual-screen phone, 320 on a tablet",
            };
            _status.Text = $"{hinge} Docked: the menu stays open on the {side}, {width}. Presentation and dim only apply to the drawer.";
        }
        else
        {
            var how = FlyoutPresentation == FlyoutPresentation.Push ? "pushes the content" : "slides over the content";
            _status.Text = $"{hinge} Drawer: the menu opens from the {side} and {how}. Dim is {(DimDetail ? "on" : "off")}.";
        }
    }
}
