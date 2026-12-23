#if ANDROID
using System.Runtime.CompilerServices;
using Android.Content.Res;
using Android.Graphics;
using Android.Text;
using Android.Text.Style;
using Google.Android.Material.AppBar;
using Java.Lang;
using Microsoft.Maui.Platform;
using Color = Microsoft.Maui.Graphics.Color;
using MauiFont = Microsoft.Maui.Font;

namespace DSoft.Maui.Controls.Platforms;

internal partial class NavigationTitleTracker
{
    /// <summary>The tracker that last wrote to a toolbar.</summary>
    private static readonly ConditionalWeakTable<IToolbar, NavigationTitleTracker> ToolbarTrackers = [];

    /// <summary>MAUI replaces the title with plain text whenever it changes, so put the icon, badge and font back.</summary>
    internal static void OnToolbarTitleChanged(IToolbar toolbar)
    {
        if (ToolbarTrackers.TryGetValue(toolbar, out var tracker))
            tracker.Refresh();
    }

    private partial void UpdatePlatformTitle(TitleContent content)
    {
        // Every page shares one toolbar, so this also has to run for a page that sets nothing, to clear the previous one.
        if (!IsShown() || FindToolbar() is not IToolbar toolbar || toolbar.Handler?.PlatformView is not MaterialToolbar platformToolbar)
            return;

        ToolbarTrackers.AddOrUpdate(toolbar, this);

        if (content is null)
        {
            // MAUI has already emptied the title.
            platformToolbar.Subtitle = null;
            return;
        }

        var typeface = content.FontFamily is null ? null : GetFontManager()?.GetTypeface(MauiFont.OfSize(content.FontFamily, 0));

        platformToolbar.TitleCentered = content.IsCentered;
        platformToolbar.SubtitleCentered = content.IsCentered;
        platformToolbar.TitleFormatted = CreateTitle(content, typeface);
        platformToolbar.SubtitleFormatted = CreateSubtitle(content, typeface);

        if (GetSubtitleColor(platformToolbar, content.TextColor) is ColorStateList subtitleColor)
            platformToolbar.SetSubtitleTextColor(subtitleColor);
    }

    private static ICharSequence CreateTitle(TitleContent content, Typeface typeface)
    {
        var title = new SpannableStringBuilder();

        if (content.Icon is not null)
        {
            title.Append(" ", new IconSpan(content.Icon, content.TintIcon), SpanTypes.ExclusiveExclusive);
            title.Append(" ");
        }

        title.Append(content.Title);

        if (content.Badge is not null)
        {
            title.Append("  ");
            title.Append(content.Badge, new BadgeSpan(content.BadgeColor, isPill: false), SpanTypes.ExclusiveExclusive);
        }

        return Finish(title, typeface);
    }

    private static ICharSequence CreateSubtitle(TitleContent content, Typeface typeface)
    {
        if (content.Subtitle is null && content.SubtitleBadge is null)
            return null;

        var subtitle = new SpannableStringBuilder();

        if (content.SubtitleBadge is not null)
        {
            subtitle.Append(content.SubtitleBadge, new BadgeSpan(content.SubtitleBadgeColor, isPill: true), SpanTypes.ExclusiveExclusive);

            if (content.Subtitle is not null)
                subtitle.Append("  ");
        }

        if (content.Subtitle is not null)
            subtitle.Append(content.Subtitle);

        return Finish(subtitle, typeface);
    }

    private static ICharSequence Finish(SpannableStringBuilder text, Typeface typeface)
    {
        if (typeface is not null)
            text.SetSpan(new TypefaceSpan(typeface), 0, text.Length(), SpanTypes.ExclusiveExclusive);

        return text;
    }

    private static ColorStateList GetSubtitleColor(MaterialToolbar toolbar, Color textColor)
    {
        if (textColor is not null)
            return ColorStateList.ValueOf(textColor.ToPlatform());

        using var attributes = toolbar.Context?.ObtainStyledAttributes([global::Android.Resource.Attribute.TextColorSecondary]);

        return attributes?.GetColorStateList(0);
    }

    /// <summary>The toolbar belongs to the outermost page or the window, not always to the navigation page itself.</summary>
    private IToolbar FindToolbar()
    {
        for (Element element = _navigationPage; element is not null; element = element.Parent)
        {
            if (element is IToolbarElement { Toolbar: IToolbar toolbar })
                return toolbar;
        }

        return null;
    }

    /// <summary>False for a navigation page in an unselected tab or in the flyout menu, which must not touch the shared toolbar.</summary>
    private bool IsShown()
    {
        for (Element child = _navigationPage; child.Parent is Element parent; child = parent)
        {
            var hidden = parent switch
            {
                FlyoutPage flyout => flyout.Detail != child,
                TabbedPage tabs => tabs.CurrentPage != child,
                NavigationPage navigation => navigation.CurrentPage != child,
                _ => false
            };

            if (hidden)
                return false;
        }

        return true;
    }
}
#endif
