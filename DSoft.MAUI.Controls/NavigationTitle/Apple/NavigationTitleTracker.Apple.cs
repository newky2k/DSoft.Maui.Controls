#if IOS || MACCATALYST
using CoreGraphics;
using Foundation;
using Microsoft.Maui.Platform;
using UIKit;
using MauiFont = Microsoft.Maui.Font;

namespace DSoft.Maui.Controls.Platforms;

internal partial class NavigationTitleTracker
{
    // The standard sizes of the inline title and subtitle. The bar does not scale them with the text size setting.
    private const float TitleSize = 17;
    private const float SubtitleSize = 12;

    private const float IconHeight = 20;

    private partial void UpdatePlatformTitle(TitleContent content)
    {
        // There is no native subtitle or attributed title before iOS 26, so only the title is shown.
        if (!OperatingSystem.IsIOSVersionAtLeast(26) && !OperatingSystem.IsMacCatalystVersionAtLeast(26))
            return;

        if (FindNavigationItem() is not UINavigationItem item)
            return;

        // A plain value and its attributed version share storage, so only one of each pair is set. Setting the other one to
        // null afterwards would remove the text.
        if (content is not null && CreateTitle(content) is NSAttributedString title)
        {
            item.AttributedTitle = title;

            // Otherwise the back button of the next page shows placeholder characters for the icon and badge.
            item.BackButtonTitle = content.Title;
        }
        else
        {
            item.Title = content?.Title ?? _page.Title;
            item.BackButtonTitle = null;
        }

        if (content is not null && CreateSubtitle(content) is NSAttributedString subtitle)
            item.AttributedSubtitle = subtitle;
        else
            item.Subtitle = content?.Subtitle;
    }

    /// <summary>Null when the plain title is enough.</summary>
    private NSAttributedString CreateTitle(TitleContent content)
    {
        if (content.Icon is null && content.Badge is null && content.FontFamily is null)
            return null;

        var font = GetFont(content.FontFamily, TitleSize) ?? UIFont.SystemFontOfSize(TitleSize, UIFontWeight.Semibold);
        var title = new NSMutableAttributedString();

        if (content.Icon is UIImage icon)
        {
            var mode = content.TintIcon ? UIImageRenderingMode.AlwaysTemplate : UIImageRenderingMode.AlwaysOriginal;
            var width = icon.Size.Height > 0 ? icon.Size.Width * IconHeight / icon.Size.Height : IconHeight;

            title.Append(CreateAttachment(icon.ImageWithRenderingMode(mode), new CGSize(width, IconHeight), font, null));
            title.Append(new NSAttributedString(" "));
        }

        title.Append(new NSAttributedString(content.Title));

        if (content.Badge is not null)
        {
            title.Append(new NSAttributedString("  "));
            title.Append(CreateBadge(content.Badge, content.BadgeColor, font, isPill: false));
        }

        return Finish(title, font, content.TextColor);
    }

    /// <summary>Null when the plain subtitle is enough.</summary>
    private NSAttributedString CreateSubtitle(TitleContent content)
    {
        if (content.SubtitleBadge is null && (content.Subtitle is null || (content.FontFamily is null && content.TextColor is null)))
            return null;

        var font = GetFont(content.FontFamily, SubtitleSize) ?? UIFont.SystemFontOfSize(SubtitleSize);
        var subtitle = new NSMutableAttributedString();

        if (content.SubtitleBadge is not null)
        {
            subtitle.Append(CreateBadge(content.SubtitleBadge, content.SubtitleBadgeColor, font, isPill: true));

            if (content.Subtitle is not null)
                subtitle.Append(new NSAttributedString("  "));
        }

        if (content.Subtitle is not null)
            subtitle.Append(new NSAttributedString(content.Subtitle));

        return Finish(subtitle, font, content.TextColor);
    }

    private UIFont GetFont(string fontFamily, float size) =>
        fontFamily is null ? null : GetFontManager()?.GetFont(MauiFont.OfSize(fontFamily, size, enableScaling: false));

    private static NSAttributedString Finish(NSMutableAttributedString text, UIFont font, Color color)
    {
        var range = new NSRange(0, text.Length);
        text.AddAttribute(UIStringAttributeKey.Font, font, range);

        if (color is not null)
            text.AddAttribute(UIStringAttributeKey.ForegroundColor, color.ToPlatform(), range);

        return text;
    }

    /// <summary>An outline with text in it, drawn as one image. Without a color it takes the color of the surrounding text.</summary>
    private static NSAttributedString CreateBadge(string text, Color color, UIFont titleFont, bool isPill)
    {
        const float lineWidth = 1;

        var font = titleFont.WithSize(titleFont.PointSize * 0.8f);
        var drawColor = color?.ToPlatform() ?? UIColor.Black;
        var label = new NSAttributedString(text, font: font, foregroundColor: drawColor);
        var labelSize = label.Size;
        var height = (nfloat)Math.Ceiling(font.CapHeight + titleFont.PointSize * 0.5f);
        var radius = isPill ? height / 2 : height / 4;
        var size = new CGSize(Math.Ceiling(Math.Max(labelSize.Width + height * 0.7f, height)), height);

        var image = new UIGraphicsImageRenderer(size).CreateImage(_ =>
        {
            var outline = UIBezierPath.FromRoundedRect(new CGRect(CGPoint.Empty, size).Inset(lineWidth / 2, lineWidth / 2), radius);
            outline.LineWidth = lineWidth;
            drawColor.SetStroke();
            outline.Stroke();

            // Centers the capital letters, not the line, which has more room below than above.
            label.DrawString(new CGPoint((size.Width - labelSize.Width) / 2, (height + font.CapHeight) / 2 - font.Ascender));
        });

        var mode = color is null ? UIImageRenderingMode.AlwaysTemplate : UIImageRenderingMode.AlwaysOriginal;

        return CreateAttachment(image.ImageWithRenderingMode(mode), size, titleFont, text);
    }

    private static NSAttributedString CreateAttachment(UIImage image, CGSize size, UIFont font, string description)
    {
        image.AccessibilityLabel = description;

        return NSAttributedString.FromAttachment(new NSTextAttachment
        {
            Image = image,
            // Centers the image on the capital letters of the text.
            Bounds = new CGRect(0, (font.CapHeight - size.Height) / 2, size.Width, size.Height)
        });
    }

    /// <summary>MAUI wraps each page in its own view controller, and the wrapper on the navigation stack owns the item.</summary>
    private UINavigationItem FindNavigationItem()
    {
        var controller = (_page.Handler as IPlatformViewHandler)?.ViewController;

        while (controller is not null && controller.ParentViewController is not UINavigationController)
            controller = controller.ParentViewController;

        return controller?.NavigationItem;
    }
}
#endif
