using DSoft.Maui.Controls;
using DSoft.Maui.Controls.Core.Enums;

namespace MauiSampleApp;

/// <summary>Demo of <see cref="DSoftFlyoutPage"/>: flyout side, width, presentation and split threshold.</summary>
public class FlyoutDemoPage : DSoftFlyoutPage
{
    private readonly Label _status = new() { FontSize = 12, TextColor = Colors.Gray };

    public FlyoutDemoPage()
    {
        FlyoutLayoutBehavior = FlyoutLayoutBehavior.Popover;
        SplitThreshold = 1000;
        FlyoutPresentation = FlyoutPresentation.Push;
        FlyoutWidthRatio = 0.7;

        Flyout = new ContentPage
        {
            Title = "Menu",
            IconImageSource = new FontImageSource { Glyph = "\u2630", Size = 24, Color = Colors.Black },
            BackgroundColor = Color.FromArgb("#1E88E5"),
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 12,
                Children =
                {
                    new Label { Text = "Flyout", FontSize = 24, TextColor = Colors.White },
                    new Label { Text = "Pan from the detail or tap the menu button. Tap outside to close.", TextColor = Colors.White },
                },
            },
        };

        Detail = new NavigationPage(BuildDetail());
        UpdateStatus();
        SizeChanged += (_, _) => UpdateStatus();
        PropertyChanged += (_, e) => { if (e.PropertyName == nameof(FlyoutLayoutBehavior)) UpdateStatus(); };
    }

    private ContentPage BuildDetail()
    {
        var page = new ContentPage { Title = "Flyout demo" };
        page.ToolbarItems.Add(new ToolbarItem { Text = "Close", Command = new Command(async () => await Navigation.PopModalAsync()) });

        var side = new Picker { Title = "Flyout side", ItemsSource = Enum.GetNames<FlyoutSide>(), SelectedIndex = 0 };
        side.SelectedIndexChanged += (_, _) => FlyoutSide = (FlyoutSide)side.SelectedIndex;

        var presentation = new Picker { Title = "Presentation", ItemsSource = Enum.GetNames<FlyoutPresentation>(), SelectedIndex = (int)FlyoutPresentation };
        presentation.SelectedIndexChanged += (_, _) => FlyoutPresentation = (FlyoutPresentation)presentation.SelectedIndex;

        var width = new Slider { Minimum = 0.2, Maximum = 0.9, Value = FlyoutWidthRatio };
        width.ValueChanged += (_, e) => { FlyoutWidthRatio = e.NewValue; UpdateStatus(); };

        var split = new Slider { Minimum = 300, Maximum = 1400, Value = SplitThreshold };
        split.ValueChanged += (_, e) => { SplitThreshold = e.NewValue; UpdateStatus(); };

        page.Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 16,
                Spacing = 8,
                Children =
                {
                    side,
                    presentation,
                    new Label { Text = "Flyout width ratio" },
                    width,
                    new Label { Text = "Split threshold (page width)" },
                    split,
                    _status,
                },
            },
        };

        return page;
    }

    private void UpdateStatus()
        => _status.Text = $"Split at {SplitThreshold:0}, width ratio {FlyoutWidthRatio:0.00}, behavior {FlyoutLayoutBehavior}";
}
