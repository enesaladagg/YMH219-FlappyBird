using System.Drawing.Drawing2D;

namespace FlappyBird.Models;

/// <summary>
/// Bir boru stilinin GDI+ nesneleri. Stil seçilince bir kez oluşturulur ve
/// tüm borular tarafından paylaşılır.
/// </summary>
public sealed class PipeSkin : IDisposable
{
    private const float CapHeight = 28f;
    private const float CapOverhang = 5f;

    private readonly LinearGradientBrush _body;
    private readonly LinearGradientBrush _cap;
    private readonly SolidBrush _shine = new(Color.FromArgb(70, 255, 255, 255));
    private readonly SolidBrush _shadow = new(Color.FromArgb(55, 0, 0, 0));
    private readonly Pen _outline;
    private readonly Pen _detail;

    public PipeSkin(PipeStyle style)
    {
        Style = style;
        _body = CreateGradient(style, 0, PipeObstacle.PipeWidth);
        _cap = CreateGradient(style, -CapOverhang, PipeObstacle.PipeWidth + CapOverhang);
        _outline = new Pen(style.Edge, 2.5f);
        _detail = new Pen(Color.FromArgb(150, style.Edge), 2f);
    }

    public PipeStyle Style { get; }

    /// <summary>Boruyu x = 0 konumunda çizer; boşluk <paramref name="gapTop"/> ile alt kenar arasıdır.</summary>
    public void Draw(Graphics g, float gapTop, float gapBottom)
    {
        DrawSegment(g, -2, gapTop - CapHeight + 2, gapTop);
        DrawCap(g, gapTop - CapHeight);

        DrawSegment(g, gapBottom + CapHeight, World.FloorY - gapBottom - CapHeight + 2, gapBottom);
        DrawCap(g, gapBottom);
    }

    public void Dispose()
    {
        _body.Dispose();
        _cap.Dispose();
        _shine.Dispose();
        _shadow.Dispose();
        _outline.Dispose();
        _detail.Dispose();
    }

    /// <param name="anchor">Desen boşluk kenarına göre hizalanır; boruyla birlikte sabit durur.</param>
    private void DrawSegment(Graphics g, float y, float height, float anchor)
    {
        if (height <= 0) return;
        const float width = PipeObstacle.PipeWidth;
        g.FillRectangle(_body, 0, y, width, height);
        DrawPattern(g, y, y + height, anchor);
        g.FillRectangle(_shine, 10, y, 8, height);
        g.FillRectangle(_shadow, width - 14, y, 6, height);
        g.DrawRectangle(_outline, 0, y, width, height);
    }

    private void DrawPattern(Graphics g, float top, float bottom, float anchor)
    {
        const float width = PipeObstacle.PipeWidth;
        float period = Style.Pattern switch
        {
            PipePattern.Bricks => 18f,
            PipePattern.Bamboo => 54f,
            PipePattern.Crystal => 46f,
            _ => 0f
        };
        if (period == 0) return;

        float start = anchor + MathF.Floor((top - anchor) / period) * period;
        for (float y = start; y < bottom; y += period)
        {
            int row = (int)MathF.Round((y - anchor) / period);
            switch (Style.Pattern)
            {
                case PipePattern.Bricks:
                    Line(g, 0, y, width, y, top, bottom);
                    float offset = (row & 1) == 0 ? 24 : 12;
                    for (float x = offset; x < width; x += 26) Line(g, x, y, x, y + period, top, bottom);
                    break;
                case PipePattern.Bamboo:
                    Line(g, 0, y, width, y, top, bottom);
                    Line(g, 0, y + 6, width, y + 6, top, bottom);
                    break;
                default:
                    Line(g, 4, y + period, width / 2, y, top, bottom);
                    Line(g, width / 2, y, width - 4, y + period / 2, top, bottom);
                    break;
            }
        }
    }

    // Çizgiler gövdenin dışına taşmasın diye dikeyde kırpılır.
    private void Line(Graphics g, float x1, float y1, float x2, float y2, float top, float bottom)
    {
        if (Math.Max(y1, y2) < top || Math.Min(y1, y2) > bottom) return;
        g.DrawLine(_detail, x1, Math.Clamp(y1, top, bottom), x2, Math.Clamp(y2, top, bottom));
    }

    private void DrawCap(Graphics g, float y)
    {
        const float width = PipeObstacle.PipeWidth + CapOverhang * 2;
        g.FillRectangle(_cap, -CapOverhang, y, width, CapHeight);
        g.FillRectangle(_shine, 6, y, 9, CapHeight);
        g.FillRectangle(_shadow, -CapOverhang, y + CapHeight - 6, width, 6);
        g.DrawRectangle(_outline, -CapOverhang, y, width, CapHeight);
    }

    private static LinearGradientBrush CreateGradient(PipeStyle style, float left, float right)
    {
        var brush = new LinearGradientBrush(
            new PointF(left - 1, 0), new PointF(right + 1, 0), Color.Black, Color.Black);
        brush.InterpolationColors = new ColorBlend
        {
            Colors = new[] { style.Mid, style.Light, style.Mid, style.Dark },
            Positions = new[] { 0f, 0.28f, 0.62f, 1f }
        };
        return brush;
    }
}
