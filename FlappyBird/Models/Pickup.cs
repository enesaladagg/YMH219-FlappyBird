using System.Drawing.Drawing2D;

namespace FlappyBird.Models;

public enum PickupType
{
    Coin,
    Shield,
    Magnet,
    Slow,
    Shrink
}

/// <summary>Toplanabilir nesne: para veya kısa süreli güçlendirme. Havuzdan yeniden kullanılır.</summary>
public sealed class Pickup : GameEntity
{
    public const float CoinRadius = 11f;
    public const float PowerRadius = 17f;

    private static readonly SolidBrush CoinDark = new(Color.FromArgb(222, 150, 20));
    private static readonly SolidBrush CoinFace = new(Color.FromArgb(255, 205, 45));
    private static readonly SolidBrush CoinLight = new(Color.FromArgb(255, 242, 160));
    private static readonly SolidBrush White = new(Color.White);
    private static readonly SolidBrush Gloss = new(Color.FromArgb(110, 255, 255, 255));
    private static readonly SolidBrush Ray = new(Color.White);
    private static readonly Pen CoinEdge = new(Color.FromArgb(140, 88, 8), 2f);
    private static readonly Pen Ring = new(Color.White, 2.4f);
    private static readonly Pen Symbol = CreateSymbolPen(Color.White, 3.2f);
    private static readonly Pen SymbolShadow = CreateSymbolPen(Color.FromArgb(80, 0, 0, 0), 3.6f);

    // Küre ve hale fırçaları birim koordinatlarda bir kez üretilir; dönüşümle taşınır.
    private static readonly PathGradientBrush?[] Orbs = new PathGradientBrush?[5];
    private static readonly PathGradientBrush?[] Halos = new PathGradientBrush?[5];

    private float _time;

    public PickupType Type { get; private set; }
    public PointF Center { get; private set; }
    public bool IsActive { get; private set; }
    public float Radius => Type == PickupType.Coin ? CoinRadius : PowerRadius;

    /// <summary>Güçlendirmenin tema rengi; simge, etki ve göstergede aynı renk kullanılır.</summary>
    public static Color ColorOf(PickupType type) => type switch
    {
        PickupType.Shield => Color.FromArgb(40, 150, 255),
        PickupType.Magnet => Color.FromArgb(235, 60, 85),
        PickupType.Slow => Color.FromArgb(150, 90, 235),
        PickupType.Shrink => Color.FromArgb(35, 190, 110),
        _ => Color.FromArgb(255, 200, 40)
    };

    public static string NameOf(PickupType type) => type switch
    {
        PickupType.Shield => "Kalkan",
        PickupType.Magnet => "Mıknatıs",
        PickupType.Slow => "Yavaşlatma",
        PickupType.Shrink => "Küçülme",
        _ => "Para"
    };

    public void Spawn(PickupType type, float x, float y)
    {
        Type = type;
        IsActive = true;
        _time = x / 90f; // paralar aynı fazda dönmesin
        MoveTo(x, y);
    }

    public void Deactivate() => IsActive = false;

    public void MoveBy(float dx, float dy) => MoveTo(Center.X + dx, Center.Y + dy);

    public override void Update(float deltaTime)
    {
        if (IsActive) _time += deltaTime;
    }

    public override void Render(Graphics g)
    {
        if (!IsActive || Center.X < -40 || Center.X > World.Width + 40) return;
        if (Type == PickupType.Coin) DrawCoin(g);
        else DrawPower(g);
    }

    /// <summary>Parlak küre simgesi; hem oyunda hem durum göstergesinde kullanılır.</summary>
    public static void DrawIcon(Graphics g, PickupType type, PointF c, float r)
    {
        GraphicsState saved = g.Save();
        g.TranslateTransform(c.X, c.Y);
        g.ScaleTransform(r / PowerRadius, r / PowerRadius);

        g.FillEllipse(OrbOf(type), -17, -17, 34, 34);
        g.FillEllipse(Gloss, -11, -15, 22, 12);
        g.DrawEllipse(Ring, -17, -17, 34, 34);

        // Önce gölge, sonra beyaz simge: açık zeminde de okunur.
        g.TranslateTransform(0, 1.5f);
        DrawSymbol(g, type, SymbolShadow);
        g.TranslateTransform(0, -1.5f);
        DrawSymbol(g, type, Symbol);

        g.Restore(saved);
    }

    private void DrawCoin(Graphics g)
    {
        // Genişlik kosinüsle değişir: dönen madeni para etkisi.
        float turn = Math.Abs(MathF.Cos(_time * 3.5f));
        float width = CoinRadius * 2 * (0.2f + 0.8f * turn);
        var coin = new RectangleF(Center.X - width / 2, Center.Y - CoinRadius, width, CoinRadius * 2);

        g.FillEllipse(CoinDark, coin.X + 2, coin.Y, coin.Width, coin.Height); // kenar kalınlığı
        g.FillEllipse(CoinFace, coin);
        g.DrawEllipse(CoinEdge, coin);
        g.DrawEllipse(CoinEdge, Center.X - width * 0.3f, Center.Y - 6.5f, width * 0.6f, 13);
        g.FillEllipse(CoinLight, Center.X - width * 0.28f, Center.Y - 8, width * 0.22f, 7);

        // Ara sıra parlama.
        float glint = MathF.Sin(_time * 2.3f);
        if (glint > 0.9f) Sparkle(g, Center.X + 8, Center.Y - 9, (glint - 0.9f) * 60f);
    }

    private void DrawPower(Graphics g)
    {
        float bob = MathF.Sin(_time * 3.2f) * 3f;
        var c = new PointF(Center.X, Center.Y + bob);
        float pulse = 1f + MathF.Sin(_time * 5f) * 0.06f;

        GraphicsState saved = g.Save();
        g.TranslateTransform(c.X, c.Y);

        // Nabız gibi atan renkli hale.
        float halo = (1f + MathF.Sin(_time * 4f) * 0.12f) * 1.05f;
        g.ScaleTransform(halo, halo);
        g.FillEllipse(HaloOf(Type), -32, -32, 64, 64);
        g.ScaleTransform(1 / halo, 1 / halo);

        // Dönen ışınlar.
        g.RotateTransform(_time * 50f % 360f);
        Ray.Color = Color.FromArgb(120, 255, 255, 255);
        for (int i = 0; i < 6; i++)
        {
            g.RotateTransform(60);
            g.FillPie(Ray, -29, -29, 58, 58, -7, 14);
        }

        g.Restore(saved);

        DrawIcon(g, Type, c, PowerRadius * pulse);

        // Küre çevresinde dolanan iki kıvılcım.
        for (int i = 0; i < 2; i++)
        {
            float angle = _time * 3f + i * MathF.PI;
            Sparkle(g, c.X + MathF.Cos(angle) * 24, c.Y + MathF.Sin(angle) * 24, 4.5f);
        }
    }

    private static void Sparkle(Graphics g, float x, float y, float size)
    {
        g.FillEllipse(White, x - size / 6, y - size, size / 3, size * 2);
        g.FillEllipse(White, x - size, y - size / 6, size * 2, size / 3);
    }

    private static void DrawSymbol(Graphics g, PickupType type, Pen pen)
    {
        switch (type)
        {
            case PickupType.Shield:
                g.DrawPolygon(pen, new PointF[] { new(-8, -7), new(0, -10), new(8, -7), new(6, 4), new(0, 10), new(-6, 4) });
                g.DrawLines(pen, new PointF[] { new(-3.5f, -0.5f), new(-0.5f, 3), new(4, -3.5f) });
                break;
            case PickupType.Magnet:
                g.DrawArc(pen, -7, -5, 14, 14, 0, 180);
                g.DrawLine(pen, -7, 2, -7, -7);
                g.DrawLine(pen, 7, 2, 7, -7);
                g.DrawLine(pen, -10, -9, -4, -9);
                g.DrawLine(pen, 4, -9, 10, -9);
                break;
            case PickupType.Slow:
                g.DrawLine(pen, -7, -10, 7, -10); // kum saati
                g.DrawLine(pen, -7, 10, 7, 10);
                g.DrawLines(pen, new PointF[] { new(-5, -9), new(-5, -5), new(5, 5), new(5, 9) });
                g.DrawLines(pen, new PointF[] { new(5, -9), new(5, -5), new(-5, 5), new(-5, 9) });
                break;
            case PickupType.Shrink:
                g.DrawLine(pen, -10, -10, -4, -4);
                g.DrawLine(pen, 10, 10, 4, 4);
                g.DrawLines(pen, new PointF[] { new(-3, -9), new(-3, -3), new(-9, -3) });
                g.DrawLines(pen, new PointF[] { new(3, 9), new(3, 3), new(9, 3) });
                break;
        }
    }

    private static PathGradientBrush OrbOf(PickupType type)
    {
        Color color = ColorOf(type);
        return Orbs[(int)type] ??= Radial(17, Blend(color, Color.White, 0.55f), Blend(color, Color.Black, 0.25f),
            new PointF(-5, -6));
    }

    private static PathGradientBrush HaloOf(PickupType type)
    {
        Color color = ColorOf(type);
        return Halos[(int)type] ??= Radial(32, Color.FromArgb(230, color), Color.FromArgb(0, color), PointF.Empty);
    }

    private static PathGradientBrush Radial(float radius, Color center, Color edge, PointF focus)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(-radius, -radius, radius * 2, radius * 2);
        return new PathGradientBrush(path)
        {
            CenterPoint = focus,
            CenterColor = center,
            SurroundColors = new[] { edge }
        };
    }

    private static Color Blend(Color from, Color to, float amount) => Color.FromArgb(
        (int)(from.R + (to.R - from.R) * amount),
        (int)(from.G + (to.G - from.G) * amount),
        (int)(from.B + (to.B - from.B) * amount));

    private static Pen CreateSymbolPen(Color color, float width) => new(color, width)
    {
        StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
    };

    private void MoveTo(float x, float y)
    {
        Center = new PointF(x, y);
        float r = Radius;
        Bounds = new RectangleF(x - r, y - r, r * 2, r * 2);
    }
}
