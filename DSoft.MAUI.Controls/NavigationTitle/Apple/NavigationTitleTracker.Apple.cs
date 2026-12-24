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

        AppendWithBadge(title, content.Title, content.Badge, font, content.TextColor?.ToPlatform() ?? UIColor.Label);

        return Finish(title, font, content.TextColor);
    }

    /// <summary>Null when the plain subtitle is enough.</summary>
    private NSAttributedString CreateSubtitle(TitleContent content)
    {
        if (content.SubtitleBadge is null && (content.Subtitle is null || (content.FontFamily is null && content.TextColor is null)))
            return null;

        var font = GetFont(content.FontFamily, SubtitleSize) ?? UIFont.SystemFontOfSize(SubtitleSize);
        var subtitle = new NSMutableAttributedString();

        AppendWithBadge(subtitle, content.Subtitle, content.SubtitleBadge, font, content.TextColor?.ToPlatform() ?? UIColor.SecondaryLabel);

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

    private void AppendWithBadge(NSMutableAttributedString line, string text, Badge badge, UIFont font, UIColor lineColor)
    {
        if (badge?.Position == NavigationBadgePosition.Before)
        {
            line.Append(CreateBadge(badge, font, lineColor));

            if (!string.IsNullOrEmpty(text))
                line.Append(CreateGap(badge, font));
        }

        if (!string.IsNullOrEmpty(text))
            line.Append(new NSAttributedString(text));

        if (badge?.Position == NavigationBadgePosition.After)
        {
            if (!string.IsNullOrEmpty(text))
                line.Append(CreateGap(badge, font));

            line.Append(CreateBadge(badge, font, lineColor));
        }
    }

    /// <summary>A space, stretched or shrunk to the wanted width.</summary>
    private static NSAttributedString CreateGap(Badge badge, UIFont font)
    {
        if (badge.Spacing < 0)
            return new NSAttributedString("  ");

        var space = new NSAttributedString(" ", font: font);

        return new NSAttributedString(" ", font: font, kerning: (float)(badge.Spacing - space.Size.Width));
    }

    /// <summary>
    /// A shape with text in it, drawn as one image. Without any color of its own it takes <paramref name="lineColor"/>, the color of the surrounding text.
    /// </summary>
    private NSAttributedString CreateBadge(Badge badge, UIFont lineFont, UIColor lineColor)
    {
        const float lineWidth = 1;

        // A template image follows the bar by itself, but can only have one color.
        var isTemplate = badge.Color is null && badge.TextColor is null;
        var traits = _navigationPage.Handler is IPlatformViewHandler { ViewController.TraitCollection: UITraitCollection current }
            ? current
            : UITraitCollection.CurrentTraitCollection;
        var fallback = isTemplate ? UIColor.Black : lineColor.GetResolvedColor(traits);
        var shapeColor = badge.Color?.ToPlatform() ?? fallback;
        var textColor = badge.TextColor?.ToPlatform() ?? fallback;

        var font = lineFont.WithSize(lineFont.PointSize * 0.8f);
        var label = new NSAttributedString(badge.Text, font: font, foregroundColor: textColor);
        var labelSize = label.Size;
        var height = (nfloat)Math.Ceiling(font.CapHeight + lineFont.PointSize * 0.5f);
        var width = badge.Padding < 0 ? Math.Max(labelSize.Width + height * 0.7f, height) : labelSize.Width + badge.Padding * 2;
        var size = new CGSize(Math.Ceiling(width), height);
        var standardRadius = badge.IsPill ? height / 2 : height / 4;
        var radius = badge.CornerRadius < 0 ? standardRadius : (nfloat)Math.Min(badge.CornerRadius, Math.Min(size.Width, size.Height) / 2);

        var image = new UIGraphicsImageRenderer(size).CreateImage(context =>
        {
            var bounds = new CGRect(CGPoint.Empty, size);

            if (badge.IsSolid)
            {
                shapeColor.SetFill();
                UIBezierPath.FromRoundedRect(bounds, radius).Fill();

                if (isTemplate)
                    context.CGContext.SetBlendMode(CGBlendMode.DestinationOut);
            }
            else
            {
                var outline = UIBezierPath.FromRoundedRect(bounds.Inset(lineWidth / 2, lineWidth / 2), (nfloat)Math.Max(radius - lineWidth / 2, 0));
                outline.LineWidth = lineWidth;
                shapeColor.SetStroke();
                outline.Stroke();
            }

            // Centers the capital letters, not the line, which has more room below than above.
            label.DrawString(new CGPoint((size.Width - labelSize.Width) / 2, (height + font.CapHeight) / 2 - font.Ascender));
        });

        var mode = isTemplate ? UIImageRenderingMode.AlwaysTemplate : UIImageRenderingMode.AlwaysOriginal;

        return CreateAttachment(image.ImageWithRenderingMode(mode), size, lineFont, badge.Text);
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
