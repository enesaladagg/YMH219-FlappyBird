using System.Drawing.Drawing2D;

namespace FlappyBird.UI;

/// <summary>Arayüzde sık kullanılan şekil ve renk yardımcıları.</summary>
internal static class Shapes
{
    public static GraphicsPath Rounded(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static void FillRounded(Graphics g, Brush brush, RectangleF r, float radius)
    {
        using GraphicsPath path = Rounded(r, radius);
        g.FillPath(brush, path);
    }

    public static void DrawRounded(Graphics g, Pen pen, RectangleF r, float radius)
    {
        using GraphicsPath path = Rounded(r, radius);
        g.DrawPath(pen, path);
    }

    /// <summary>Rengi açar (amount &gt; 0) veya koyulaştırır (amount &lt; 0).</summary>
    public static Color Shade(Color color, float amount)
    {
        int target = amount > 0 ? 255 : 0;
        float t = Math.Abs(amount);
        return Color.FromArgb(color.A,
            (int)(color.R + (target - color.R) * t),
            (int)(color.G + (target - color.G) * t),
            (int)(color.B + (target - color.B) * t));
    }

    public static PointF[] Star(PointF c, float outer)
    {
        var points = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = -MathF.PI / 2 + i * MathF.PI / 5;
            float radius = i % 2 == 0 ? outer : outer * 0.45f;
            points[i] = new PointF(c.X + MathF.Cos(angle) * radius, c.Y + MathF.Sin(angle) * radius);
        }
        return points;
    }
}
