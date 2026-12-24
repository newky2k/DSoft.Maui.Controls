#if ANDROID
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text.Style;
using Java.Lang;
using Microsoft.Maui.Platform;
using Color = Microsoft.Maui.Graphics.Color;
using Math = System.Math;
using Paint = Android.Graphics.Paint;
using RectF = Android.Graphics.RectF;

namespace DSoft.Maui.Controls.Platforms;

/// <summary>Draws the title icon in the line, as high as the text. It takes the text color when it is tinted.</summary>
internal sealed class IconSpan(Drawable icon, bool tint) : ReplacementSpan
{
    private readonly Drawable _icon = icon.Mutate();

    public override int GetSize(Paint paint, ICharSequence text, int start, int end, Paint.FontMetricsInt metrics)
    {
        paint.GetFontMetricsInt(metrics);

        var height = GetHeight(paint);

        return _icon.IntrinsicHeight > 0 ? _icon.IntrinsicWidth * height / _icon.IntrinsicHeight : height;
    }

    public override void Draw(Canvas canvas, ICharSequence text, int start, int end, float x, int top, int y, int bottom, Paint paint)
    {
        var height = GetHeight(paint);
        var width = GetSize(paint, text, start, end, null);
        var iconTop = (int)(SpanMetrics.GetCapitalCenter(paint, y) - height / 2f);

        if (tint)
            _icon.SetTint(paint.Color);

        _icon.SetBounds((int)x, iconTop, (int)x + width, iconTop + height);
        _icon.Draw(canvas);
    }

    private static int GetHeight(Paint paint) => (int)(paint.TextSize * 1.15f);
}

/// <summary>A space with a fixed width in pixels.</summary>
internal sealed class GapSpan(int width) : ReplacementSpan
{
    public override int GetSize(Paint paint, ICharSequence text, int start, int end, Paint.FontMetricsInt metrics)
    {
        paint.GetFontMetricsInt(metrics);

        return width;
    }

    public override void Draw(Canvas canvas, ICharSequence text, int start, int end, float x, int top, int y, int bottom, Paint paint)
    {
    }
}

/// <summary>
/// Draws its text smaller, in a rounded shape. The text stays in the title, so screen readers still read it.
/// </summary>
internal sealed class BadgeSpan(NavigationTitleTracker.Badge badge, float density) : ReplacementSpan
{
    public override int GetSize(Paint paint, ICharSequence text, int start, int end, Paint.FontMetricsInt metrics)
    {
        paint.GetFontMetricsInt(metrics);

        using var badgePaint = CreatePaint(paint);

        return (int)Math.Ceiling(GetWidth(badgePaint, paint, text, start, end));
    }

    public override void Draw(Canvas canvas, ICharSequence text, int start, int end, float x, int top, int y, int bottom, Paint paint)
    {
        using var badgePaint = CreatePaint(paint);

        var height = GetHeight(paint);
        var width = GetWidth(badgePaint, paint, text, start, end);
        var center = SpanMetrics.GetCapitalCenter(paint, y);
        var standardRadius = badge.IsPill ? height / 2 : height / 4;
        var radius = badge.CornerRadius < 0 ? standardRadius : Math.Min((float)badge.CornerRadius * density, Math.Min(width, height) / 2);
        var textX = x + (width - badgePaint.MeasureText(text, start, end)) / 2;
        var textY = center + SpanMetrics.GetCapitalHeight(badgePaint) / 2;

        using var shapePaint = new Paint(badgePaint);
        shapePaint.Color = badge.Color?.ToPlatform() ?? paint.Color;

        using var bounds = new RectF(x, center - height / 2, x + width, center + height / 2);

        if (badge.IsSolid)
        {
            // Without a text color the text is cut out of the shape, which needs a layer so only the shape is erased.
            var isCutOut = badge.TextColor is null;
            var layer = isCutOut ? canvas.SaveLayer(bounds, null) : 0;

            canvas.DrawRoundRect(bounds, radius, radius, shapePaint);

            using var cutOut = isCutOut ? new PorterDuffXfermode(PorterDuff.Mode.DstOut) : null;

            if (isCutOut)
            {
                badgePaint.Color = global::Android.Graphics.Color.Black;
                badgePaint.SetXfermode(cutOut);
            }

            canvas.DrawText(text, start, end, textX, textY, badgePaint);

            if (isCutOut)
                canvas.RestoreToCount(layer);

            return;
        }

        canvas.DrawText(text, start, end, textX, textY, badgePaint);

        var line = paint.TextSize / 16;
        var outlineRadius = Math.Max(radius - line / 2, 0);

        shapePaint.SetStyle(Paint.Style.Stroke);
        shapePaint.StrokeWidth = line;
        bounds.Inset(line / 2, line / 2);
        canvas.DrawRoundRect(bounds, outlineRadius, outlineRadius, shapePaint);
    }

    private Paint CreatePaint(Paint paint)
    {
        var badgePaint = new Paint(paint) { TextSize = paint.TextSize * 0.8f };

        if (badge.TextColor is Color textColor)
            badgePaint.Color = textColor.ToPlatform();

        return badgePaint;
    }

    private static float GetHeight(Paint paint) => paint.TextSize * 1.1f;

    private float GetWidth(Paint badgePaint, Paint paint, ICharSequence text, int start, int end)
    {
        var textWidth = badgePaint.MeasureText(text, start, end);

        return badge.Padding < 0
            ? Math.Max(textWidth + GetHeight(paint) * 0.7f, GetHeight(paint))
            : textWidth + (float)badge.Padding * density * 2;
    }
}

internal static class SpanMetrics
{
    internal static float GetCapitalHeight(Paint paint)
    {
        using var bounds = new global::Android.Graphics.Rect();
        paint.GetTextBounds("H", 0, 1, bounds);

        return bounds.Height();
    }

    /// <summary>The middle of the capital letters of the line, for lining icons and badges up with the text.</summary>
    internal static float GetCapitalCenter(Paint paint, int baseline) => baseline - GetCapitalHeight(paint) / 2;
}
#endif
