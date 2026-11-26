using System.Drawing.Drawing2D;

namespace FlappyBird.Models;

/// <summary>Borularla aynı hızda kayan çizgili zemin (en öndeki paralaks katmanı).</summary>
public sealed class Ground : GameEntity
{
    private const float StripeWidth = 24f;

    private readonly SolidBrush _soil = new(Color.Tan);
    private readonly SolidBrush _grassLight = new(Color.LightGreen);
    private readonly SolidBrush _grassDark = new(Color.Green);
    private readonly SolidBrush _soilShade = new(Color.FromArgb(28, 0, 0, 0));
    private readonly Pen _edge = new(Color.FromArgb(80, 56, 40), 3f);
    private readonly PointF[] _stripe = new PointF[4];

    private float _offset;

    public Ground()
    {
        Bounds = new RectangleF(0, World.FloorY, World.Width, World.GroundHeight);
        Theme = Catalog.Maps[0];
    }

    public MapTheme Theme
    {
        set
        {
            _soil.Color = value.Soil;
            _grassLight.Color = value.GrassLight;
            _grassDark.Color = value.GrassDark;
        }
    }

    public float ScrollSpeed { get; set; }

    public override void Update(float deltaTime) =>
        _offset = (_offset + ScrollSpeed * deltaTime) % (StripeWidth * 2);

    public override void Render(Graphics g)
    {
        float top = World.FloorY;
        g.FillRectangle(_soil, Bounds);
        g.FillRectangle(_grassDark, 0, top, World.Width, 20);

        GraphicsState saved = g.Save();
        g.SetClip(new RectangleF(0, top, World.Width, 20), CombineMode.Intersect);
        for (float x = -_offset - StripeWidth; x < World.Width + StripeWidth; x += StripeWidth * 2)
        {
            _stripe[0] = new PointF(x + 10, top);
            _stripe[1] = new PointF(x + 10 + StripeWidth, top);
            _stripe[2] = new PointF(x + StripeWidth, top + 20);
            _stripe[3] = new PointF(x, top + 20);
            g.FillPolygon(_grassLight, _stripe);
        }
        g.Restore(saved);

        g.FillRectangle(_soilShade, 0, top + 20, World.Width, 7);
        g.DrawLine(_edge, 0, top, World.Width, top);
        g.DrawLine(_edge, 0, top + 20, World.Width, top + 20);
    }

    protected override void Dispose(bool disposing)
    {
        _soil.Dispose();
        _grassLight.Dispose();
        _grassDark.Dispose();
        _soilShade.Dispose();
        _edge.Dispose();
    }
}
