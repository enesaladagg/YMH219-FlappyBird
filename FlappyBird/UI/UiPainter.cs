using System.Drawing.Drawing2D;
using FlappyBird.Models;

namespace FlappyBird.UI;

/// <summary>Ekranların ortak çizim parçaları (panel, buton, yazı, para sayacı) ve GDI+ kaynakları.</summary>
internal sealed class UiPainter : IDisposable
{
    public static readonly Color Orange = Color.FromArgb(245, 128, 38);
    public static readonly Color Gold = Color.FromArgb(255, 200, 55);
    public static readonly Color Cream = Color.FromArgb(252, 248, 232);

    private const float Depth = 5f;

    public Font Heading { get; } = CreateFont(38, FontStyle.Bold);
    public Font Big { get; } = CreateFont(30, FontStyle.Bold);
    public Font Large { get; } = CreateFont(25, FontStyle.Bold);
    public Font Strong { get; } = CreateFont(20, FontStyle.Bold);
    public Font Text { get; } = CreateFont(17, FontStyle.Regular);
    public Font Small { get; } = CreateFont(14, FontStyle.Regular);

    public SolidBrush White { get; } = new(Color.White);
    public SolidBrush Ink { get; } = new(Color.FromArgb(84, 56, 40));
    public SolidBrush Muted { get; } = new(Color.FromArgb(150, 120, 90));
    public SolidBrush Primary { get; } = new(Color.FromArgb(240, 128, 45));
    public SolidBrush Shadow { get; } = new(Color.FromArgb(70, 0, 0, 0));
    public SolidBrush Highlight { get; } = new(Color.FromArgb(255, 205, 90));
    public Pen Border { get; } = new(Color.FromArgb(84, 56, 40), 3f);

    private readonly SolidBrush _dim = new(Color.FromArgb(110, 10, 20, 35));
    private readonly SolidBrush _effect = new(Color.White);

    private readonly StringFormat _center = new()
    {
        Alignment = StringAlignment.Center,
        LineAlignment = StringAlignment.Center,
        FormatFlags = StringFormatFlags.NoWrap
    };

    // Başlık ve skor yazıları GraphicsPath olarak bir kez üretilip saklanır.
    private readonly Dictionary<(string Text, float Size), GraphicsPath> _textPaths = new();
    private readonly Pen _textOutline = new(Color.FromArgb(84, 56, 40), 7f) { LineJoin = LineJoin.Round };
    private readonly FontFamily _titleFamily = new("Segoe UI");

    public void Dim(Graphics g) => g.FillRectangle(_dim, 0, 0, World.Width, World.Height);

    public void Overlay(Graphics g, Color color)
    {
        _effect.Color = color;
        g.FillRectangle(_effect, 0, 0, World.Width, World.Height);
    }

    public void Panel(Graphics g, RectangleF r, bool highlighted = false)
    {
        Shapes.FillRounded(g, Shadow, new RectangleF(r.X + 2, r.Y + 7, r.Width, r.Height), 18);
        using (var fill = Vertical(r,
                   highlighted ? Color.FromArgb(255, 252, 228) : Color.FromArgb(250, 240, 200),
                   highlighted ? Color.FromArgb(255, 232, 160) : Color.FromArgb(236, 217, 160)))
        {
            Shapes.FillRounded(g, fill, r, 18);
        }

        Shapes.DrawRounded(g, Border, r, 18);
        using var inner = new Pen(Color.FromArgb(150, 255, 255, 255), 2f);
        Shapes.DrawRounded(g, inner, RectangleF.Inflate(r, -4, -4), 14);
    }

    /// <summary>
    /// Yuvarlak köşeli, kabartmalı buton. Fare üzerine gelince hafifçe yükselir.
    /// </summary>
    /// <returns>Yazı ve simgelerin yerleştirileceği buton yüzü.</returns>
    public RectangleF ButtonBase(Graphics g, RectangleF r, Color color, bool hot, float radius = 16)
    {
        Color face = hot ? Shapes.Shade(color, 0.14f) : color;
        var top = new RectangleF(r.X, r.Y - (hot ? 2 : 0), r.Width, r.Height);

        Shapes.FillRounded(g, Shadow, new RectangleF(r.X + 1, r.Y + Depth + 3, r.Width, r.Height), radius);
        using (var side = new SolidBrush(Shapes.Shade(color, -0.35f)))
            Shapes.FillRounded(g, side, new RectangleF(r.X, r.Y + Depth, r.Width, r.Height), radius);
        using (var fill = Vertical(top, Shapes.Shade(face, 0.22f), Shapes.Shade(face, -0.08f)))
            Shapes.FillRounded(g, fill, top, radius);

        // Üstte cam parlaması.
        using (var gloss = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            Shapes.FillRounded(g, gloss,
                new RectangleF(top.X + 5, top.Y + 4, top.Width - 10, top.Height * 0.36f), radius * 0.7f);

        Shapes.DrawRounded(g, Border, top, radius);
        return top;
    }

    public void Button(Graphics g, UiButton button, PointF pointer, bool selected = false, bool primary = false)
    {
        Color color = primary ? Orange : selected ? Gold : Cream;
        RectangleF face = ButtonBase(g, button.Bounds, color, button.Bounds.Contains(pointer));
        if (primary) ShadowLabel(g, button.Text, Strong, face);
        else g.DrawString(button.Text, Strong, Ink, face, _center);
    }

    public void Label(Graphics g, string text, Font font, RectangleF area, bool accent = false) =>
        g.DrawString(text, font, accent ? Primary : Ink, area, _center);

    public void Label(Graphics g, string text, Font font, Brush brush, RectangleF area) =>
        g.DrawString(text, font, brush, area, _center);

    /// <summary>Koyu gölgeli beyaz yazı.</summary>
    public void ShadowLabel(Graphics g, string text, Font font, RectangleF area)
    {
        g.DrawString(text, font, Ink, new RectangleF(area.X + 1.5f, area.Y + 2, area.Width, area.Height), _center);
        g.DrawString(text, font, White, area, _center);
    }

    public void ShadowText(Graphics g, string text, Font font, float centerY) =>
        ShadowLabel(g, text, font, new RectangleF(0, centerY - 20, World.Width, 40));

    public void Coin(Graphics g, float centerX, float centerY, float radius)
    {
        _effect.Color = Gold;
        g.FillEllipse(_effect, centerX - radius, centerY - radius, radius * 2, radius * 2);
        g.DrawEllipse(Border, centerX - radius, centerY - radius, radius * 2, radius * 2);
        _effect.Color = Color.FromArgb(255, 240, 160);
        g.FillEllipse(_effect, centerX - radius * 0.35f, centerY - radius * 0.6f, radius * 0.7f, radius * 1.2f);
    }

    /// <summary>Madeni para simgesi ve yanında miktar, alanın ortasına.</summary>
    public void CoinCounter(Graphics g, int amount, RectangleF area, bool dark = false)
    {
        string text = amount.ToString();
        float textWidth = g.MeasureString(text, Strong).Width;
        float x = area.X + (area.Width - textWidth - 24) / 2;

        if (!dark)
        {
            using var back = new SolidBrush(Color.FromArgb(150, 20, 28, 50));
            Shapes.FillRounded(g, back, area, area.Height / 2);
        }

        Coin(g, x + 9, area.Y + area.Height / 2, 9);
        g.DrawString(text, Strong, dark ? Ink : White,
            new RectangleF(x + 22, area.Y, textWidth + 4, area.Height), _center);
    }

    /// <summary>Dış çizgili, gölgeli ve iki tonlu büyük başlık.</summary>
    public void Title(Graphics g, string text, float size, float centerY, Color color)
    {
        if (!_textPaths.TryGetValue((text, size), out GraphicsPath? path))
        {
            path = new GraphicsPath();
            path.AddString(text, _titleFamily, (int)FontStyle.Bold, size, new PointF(0, 0), _center);
            _textPaths[(text, size)] = path;
        }

        GraphicsState saved = g.Save();
        g.TranslateTransform(World.Width / 2, centerY + size * 0.09f);
        g.DrawPath(_textOutline, path);
        g.TranslateTransform(0, -size * 0.09f);
        g.DrawPath(_textOutline, path);

        RectangleF bounds = path.GetBounds();
        using (var fill = Vertical(bounds, Shapes.Shade(color, 0.55f), Shapes.Shade(color, -0.12f)))
            g.FillPath(fill, path);
        g.Restore(saved);
    }

    public void Dispose()
    {
        foreach (IDisposable resource in new IDisposable[]
        {
            Heading, Big, Large, Strong, Text, Small, White, Ink, Muted, Primary, Shadow, Highlight, Border,
            _dim, _effect, _center, _textOutline, _titleFamily
        })
        {
            resource.Dispose();
        }

        foreach (GraphicsPath path in _textPaths.Values) path.Dispose();
        _textPaths.Clear();
    }

    private static LinearGradientBrush Vertical(RectangleF r, Color top, Color bottom) =>
        new(new PointF(0, r.Top - 1), new PointF(0, r.Bottom + 1), top, bottom);

    // Piksel birimi: yazılar dünya ile birlikte ölçeklenir, DPI ikinci kez uygulanmaz.
    private static Font CreateFont(float size, FontStyle style) => new("Segoe UI", size, style, GraphicsUnit.Pixel);
}
