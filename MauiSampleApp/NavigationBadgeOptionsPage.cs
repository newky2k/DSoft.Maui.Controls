using DSoft.Maui.Controls;

namespace MauiSampleApp;

/// <summary>
/// Demo of the <see cref="NavigationTitle"/> badge options. Every change shows straight away in the bar of this page, and is kept on
/// the page that opened it.
/// </summary>
public class NavigationBadgeOptionsPage : ContentPage
{
    private static readonly (string Name, Color Value)[] ColorChoices =
    [
        ("Not set", null),
        ("Royal blue", Colors.RoyalBlue),
        ("Gold", Colors.Gold),
        ("Crimson", Colors.Crimson),
        ("White", Colors.White)
    ];

    public NavigationBadgeOptionsPage(Page source, bool isSubtitle)
    {
        Title = "Options";

        BindableProperty[] properties = isSubtitle
            ? [NavigationTitle.SubtitleBadgeStyleProperty, NavigationTitle.SubtitleBadgeColorProperty, NavigationTitle.SubtitleBadgeTextColorProperty,
                NavigationTitle.SubtitleBadgePaddingProperty, NavigationTitle.SubtitleBadgeSpacingProperty,
                NavigationTitle.SubtitleBadgeCornerRadiusProperty, NavigationTitle.SubtitleBadgePositionProperty, NavigationTitle.SubtitleBadgeProperty]
            : [NavigationTitle.BadgeStyleProperty, NavigationTitle.BadgeColorProperty, NavigationTitle.BadgeTextColorProperty,
                NavigationTitle.BadgePaddingProperty, NavigationTitle.BadgeSpacingProperty,
                NavigationTitle.BadgeCornerRadiusProperty, NavigationTitle.BadgePositionProperty, NavigationTitle.BadgeProperty];

        foreach (var property in properties)
            SetValue(property, source.GetValue(property));

        NavigationTitle.SetSubtitle(this, "Subtitle");

        void Set(BindableProperty property, object value)
        {
            SetValue(property, value);
            source.SetValue(property, value);
        }

        View CreateToggle<T>(BindableProperty property, string name, T first, T second)
        {
            var button = new Button { Text = $"{name}: {GetValue(property)}" };
            button.Clicked += (s, e) =>
            {
                Set(property, Equals(GetValue(property), first) ? second : first);
                button.Text = $"{name}: {GetValue(property)}";
            };

            return button;
        }

        View CreateColor(BindableProperty property, string name)
        {
            var index = Math.Max(Array.FindIndex(ColorChoices, c => Equals(c.Value, GetValue(property))), 0);
            var button = new Button { Text = $"{name}: {ColorChoices[index].Name}" };
            button.Clicked += (s, e) =>
            {
                index = (index + 1) % ColorChoices.Length;
                Set(property, ColorChoices[index].Value);
                button.Text = $"{name}: {ColorChoices[index].Name}";
            };

            return button;
        }

        View CreateSize(BindableProperty property, string name)
        {
            static string Describe(double value) => value < 0 ? "standard" : $"{value:0}";

            var label = new Label { Text = $"{name}: {Describe((double)GetValue(property))}" };
            var stepper = new Stepper { Minimum = -1, Maximum = 24, Increment = 1, Value = (double)GetValue(property), AutomationId = name };
            stepper.ValueChanged += (s, e) =>
            {
                Set(property, e.NewValue);
                label.Text = $"{name}: {Describe(e.NewValue)}";
            };

            return new HorizontalStackLayout { Spacing = 10, Children = { stepper, label } };
        }

        var text = new Entry { Text = (string)GetValue(properties[7]), Placeholder = "No badge" };
        text.TextChanged += (s, e) => Set(properties[7], e.NewTextValue);

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 20,
                Spacing = 6,
                Children =
                {
                    text,
                    CreateToggle(properties[0], "Style", NavigationBadgeStyle.Outlined, NavigationBadgeStyle.Solid),
                    CreateColor(properties[1], "Color"),
                    CreateColor(properties[2], "Text color"),
                    CreateToggle(properties[6], "Position", NavigationBadgePosition.Before, NavigationBadgePosition.After),
                    CreateSize(properties[3], "Padding"),
                    CreateSize(properties[4], "Spacing"),
                    CreateSize(properties[5], "Corner radius")
                }
            }
        };
    }
}
