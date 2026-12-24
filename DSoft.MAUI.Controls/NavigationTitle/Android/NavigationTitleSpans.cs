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

/// <summary>
/// Draws its text smaller, in a rounded outline. The text stays in the title, so screen readers still read it.
/// </summary>
internal sealed class BadgeSpan(Color color, bool isPill) : ReplacementSpan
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
        var line = paint.TextSize / 16;
        var radius = isPill ? height / 2 : height / 4;

        canvas.DrawText(text, start, end, x + (width - badgePaint.MeasureText(text, start, end)) / 2,
            center + SpanMetrics.GetCapitalHeight(badgePaint) / 2, badgePaint);

        badgePaint.SetStyle(Paint.Style.Stroke);
        badgePaint.StrokeWidth = line;
        using var outline = new RectF(x + line / 2, center - height / 2 + line / 2, x + width - line / 2, center + height / 2 - line / 2);
        canvas.DrawRoundRect(outline, radius, radius, badgePaint);
    }

    private Paint CreatePaint(Paint paint)
    {
        var badgePaint = new Paint(paint) { TextSize = paint.TextSize * 0.8f };

        if (color is not null)
            badgePaint.Color = color.ToPlatform();

        return badgePaint;
    }

    private static float GetHeight(Paint paint) => paint.TextSize * 1.1f;

    private static float GetWidth(Paint badgePaint, Paint paint, ICharSequence text, int start, int end) =>
        Math.Max(badgePaint.MeasureText(text, start, end) + GetHeight(paint) * 0.7f, GetHeight(paint));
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
