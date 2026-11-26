using System.Drawing.Drawing2D;

namespace FlappyBird.Models;

/// <summary>
/// Gökyüzü + üç paralaks katman. Renkler ve manzara (şehir, çöl, dağ) seçilen
/// <see cref="MapTheme"/> ile belirlenir. Uzaktaki katman daha yavaş kayar.
/// </summary>
public sealed class ParallaxBackground : GameEntity
{
    private const float CloudFactor = 0.12f;
    private const float FarFactor = 0.25f;
    private const float NearFactor = 0.5f;
    private const float TileWidth = 480f;

    private readonly LinearGradientBrush _sky = new(
        new PointF(0, 0), new PointF(0, World.FloorY), Color.SkyBlue, Color.White);

    private readonly SolidBrush _cloud = new(Color.White);
    private readonly SolidBrush _far = new(Color.Gray);
    private readonly SolidBrush _near = new(Color.DimGray);
    private readonly SolidBrush _window = new(Color.White);
    private readonly SolidBrush _bush = new(Color.Green);
    private readonly SolidBrush _white = new(Color.White);
    private readonly GraphicsPath _cloudPath = new() { FillMode = FillMode.Winding };
    private readonly PointF[] _triangle = new PointF[3];
    private readonly GraphicsPath _moonShadow = new();

    private readonly RectangleF[] _farBuildings;
    private readonly RectangleF[] _nearBuildings;
    private readonly RectangleF[] _windows;
    private readonly PointF[] _stars;

    private MapTheme _theme = null!;
    private float _cloudOffset;
    private float _farOffset;
    private float _nearOffset;
    private float _time;

    public ParallaxBackground()
    {
        Bounds = new RectangleF(0, 0, World.Width, World.FloorY);

        _cloudPath.AddEllipse(0, 18, 46, 30);
        _cloudPath.AddEllipse(22, 0, 50, 46);
        _cloudPath.AddEllipse(52, 12, 42, 36);
        _cloudPath.AddEllipse(74, 22, 36, 26);
        _moonShadow.AddEllipse(354, 120, 50, 50);

        var random = new Random(219); // sabit tohum: silüet her açılışta aynı
        _farBuildings = BuildSkyline(random, 90, 175);
        _nearBuildings = BuildSkyline(random, 45, 115);
        _windows = BuildWindows(_nearBuildings, random);
        _stars = Enumerable.Range(0, 70)
            .Select(_ => new PointF(random.Next((int)World.Width), random.Next(360)))
            .ToArray();

        Theme = Catalog.Maps[0];
    }

    public MapTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            _sky.LinearColors = new[] { value.SkyTop, value.SkyBottom };
            _cloud.Color = value.Cloud;
            _far.Color = value.FarLayer;
            _near.Color = value.NearLayer;
            _window.Color = value.Window;
            _bush.Color = value.Bush;
        }
    }

    /// <summary>Zeminin hızı; katmanlar bunun bir oranıyla kayar.</summary>
    public float ScrollSpeed { get; set; }

    public override void Update(float deltaTime)
    {
        _time += deltaTime;
        // Bulutlar oyun dursa bile hafifçe sürüklenir (rüzgâr).
        _cloudOffset = (_cloudOffset + (ScrollSpeed * CloudFactor + 6f) * deltaTime) % (TileWidth * 1.5f);
        _farOffset = (_farOffset + ScrollSpeed * FarFactor * deltaTime) % TileWidth;
        _nearOffset = (_nearOffset + ScrollSpeed * NearFactor * deltaTime) % TileWidth;
    }

    public override void Render(Graphics g)
    {
        g.FillRectangle(_sky, Bounds);
        if (Theme.HasStars) DrawNightSky(g);

        DrawCloud(g, 30, 70, 1.0f);
        DrawCloud(g, 290, 150, 0.7f);
        DrawCloud(g, 470, 55, 0.85f);
        DrawCloud(g, 620, 215, 0.6f);

        // İki karo yan yana çizilir; biri ekrandan çıkarken diğeri girer.
        for (int tile = 0; tile < 2; tile++) DrawFarLayer(g, tile * TileWidth - _farOffset);
        for (int tile = 0; tile < 2; tile++) DrawNearLayer(g, tile * TileWidth - _nearOffset);
        for (int tile = 0; tile < 2; tile++) DrawFrontLayer(g, tile * TileWidth - _nearOffset);

        if (Theme.HasSnow) DrawSnow(g);
    }

    protected override void Dispose(bool disposing)
    {
        _sky.Dispose();
        _cloud.Dispose();
        _far.Dispose();
        _near.Dispose();
        _window.Dispose();
        _bush.Dispose();
        _white.Dispose();
        _cloudPath.Dispose();
        _moonShadow.Dispose();
    }

    private void DrawFarLayer(Graphics g, float x)
    {
        switch (Theme.Scenery)
        {
            case Scenery.City:
                foreach (RectangleF b in _farBuildings)
                    g.FillRectangle(_far, b.X + x, b.Y - 25, b.Width, b.Height + 25);
                break;
            case Scenery.Desert: // piramitler
                Peak(g, _far, x + 100, 150, 190);
                Peak(g, _far, x + 210, 95, 130);
                Peak(g, _far, x + 390, 120, 160);
                break;
            default:
                for (int i = 0; i < 4; i++)
                {
                    float height = i % 2 == 0 ? 250 : 180;
                    Peak(g, _far, x + 60 + i * 120, height, 230);
                    Peak(g, _white, x + 60 + i * 120, height, 230, 0.28f); // karlı zirve
                }
                break;
        }
    }

    private void DrawNearLayer(Graphics g, float x)
    {
        if (Theme.Scenery == Scenery.City)
        {
            foreach (RectangleF b in _nearBuildings)
                g.FillRectangle(_near, b.X + x, b.Y, b.Width, b.Height);
            foreach (RectangleF w in _windows)
                g.FillRectangle(_window, w.X + x, w.Y, w.Width, w.Height);
            return;
        }

        if (Theme.Scenery == Scenery.Desert)
        {
            for (int i = 0; i < 3; i++) g.FillEllipse(_near, x + i * 160 - 30, World.FloorY - 55, 220, 120);
            return;
        }

        for (int i = 0; i < 5; i++) Peak(g, _near, x + 48 + i * 96, i % 2 == 0 ? 130 : 95, 150);
    }

    private void DrawFrontLayer(Graphics g, float x)
    {
        float floor = World.FloorY;
        switch (Theme.Scenery)
        {
            case Scenery.City:
                for (int i = 0; i < 12; i++)
                {
                    float size = 44 + (i * 7 % 5) * 7;
                    g.FillEllipse(_bush, x + i * 40 - 8, floor - size * 0.45f, size, size);
                }
                break;
            case Scenery.Desert: // kaktüsler
                for (int i = 0; i < 3; i++)
                {
                    float cx = x + 70 + i * 160;
                    float h = 55 + i % 2 * 22;
                    g.FillRectangle(_bush, cx, floor - h, 12, h);
                    g.FillRectangle(_bush, cx - 14, floor - h * 0.65f, 14, 8);
                    g.FillRectangle(_bush, cx - 14, floor - h * 0.85f, 8, h * 0.25f);
                    g.FillRectangle(_bush, cx + 12, floor - h * 0.45f, 14, 8);
                    g.FillRectangle(_bush, cx + 18, floor - h * 0.7f, 8, h * 0.28f);
                }
                break;
            default: // çam ağaçları
                for (int i = 0; i < 8; i++)
                {
                    float height = 42 + i * 5 % 3 * 14;
                    Peak(g, _bush, x + 30 + i * 60, height, height * 0.7f);
                }
                break;
        }
    }

    /// <summary>Tabanı zeminde olan üçgen; <paramref name="tip"/> &lt; 1 ise yalnızca üst kısmı çizilir.</summary>
    private void Peak(Graphics g, Brush brush, float centerX, float height, float width, float tip = 1f)
    {
        float top = World.FloorY - height;
        _triangle[0] = new PointF(centerX, top);
        _triangle[1] = new PointF(centerX + width / 2 * tip, top + height * tip);
        _triangle[2] = new PointF(centerX - width / 2 * tip, top + height * tip);
        g.FillPolygon(brush, _triangle);
    }

    private void DrawNightSky(Graphics g)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            float twinkle = 1.5f + MathF.Abs(MathF.Sin(_time * 1.7f + i)) * 1.5f;
            g.FillEllipse(_white, _stars[i].X, _stars[i].Y, twinkle, twinkle);
        }

        // Hilal: dairenin bir kısmı kırpma dışı bırakılır, arkadaki gökyüzü görünür.
        GraphicsState saved = g.Save();
        g.SetClip(_moonShadow, CombineMode.Exclude);
        g.FillEllipse(_white, 370, 130, 52, 52);
        g.Restore(saved);
    }

    private void DrawSnow(Graphics g)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            float speed = 30 + i % 4 * 14;
            float y = (_stars[i].Y * 2 + _time * speed) % World.FloorY;
            float x = _stars[i].X + MathF.Sin(_time + i) * 10;
            float size = 2.5f + i % 3;
            g.FillEllipse(_white, x, y, size, size);
        }
    }

    private void DrawCloud(Graphics g, float baseX, float y, float scale)
    {
        const float loop = TileWidth * 1.5f;
        float x = (baseX - _cloudOffset + loop) % loop - 120;

        GraphicsState saved = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        g.FillPath(_cloud, _cloudPath);
        g.Restore(saved);
    }

    private static RectangleF[] BuildSkyline(Random random, int minHeight, int maxHeight)
    {
        var list = new List<RectangleF>();
        float x = 0;
        while (x < TileWidth)
        {
            float width = Math.Min(random.Next(30, 62), TileWidth - x);
            float height = random.Next(minHeight, maxHeight);
            list.Add(new RectangleF(x, World.FloorY - height, width + 1, height));
            x += width;
        }
        return list.ToArray();
    }

    private static RectangleF[] BuildWindows(RectangleF[] buildings, Random random)
    {
        var list = new List<RectangleF>();
        foreach (RectangleF b in buildings)
        {
            for (float y = b.Top + 8; y < World.FloorY - 30; y += 14)
                for (float x = b.Left + 6; x < b.Right - 10; x += 11)
                    if (random.Next(3) == 0)
                        list.Add(new RectangleF(x, y, 5, 7));
        }
        return list.ToArray();
    }
}
