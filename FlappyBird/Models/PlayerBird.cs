using System.Drawing.Drawing2D;

namespace FlappyBird.Models;

/// <summary>Oyuncu kuşu: yer çekimi, zıplama itkisi, burun açısı, kanat animasyonu.</summary>
public sealed class PlayerBird : GameEntity
{
    public const float VisualWidth = 42f;
    public const float VisualHeight = 32f;

    /// <summary>Çarpışma dairesi görselden küçüktür; "değmedim ki!" hissini önler.</summary>
    public const float HitRadius = 12.5f;

    public const float ShrinkScale = 0.65f;

    private const float MaxUpAngle = -25f;
    private const float MaxDownAngle = 90f;
    private const float TiltStartSpeed = 120f;

    private readonly SolidBrush _body = new(Color.Yellow);
    private readonly SolidBrush _belly = new(Color.White);
    private readonly SolidBrush _wing = new(Color.White);
    private readonly SolidBrush _eyeWhite = new(Color.White);
    private readonly SolidBrush _pupil = new(Color.FromArgb(40, 30, 30));
    private readonly SolidBrush _beak = new(Color.Orange);
    private readonly SolidBrush _band = new(Color.FromArgb(215, 45, 55));
    private readonly Pen _outline = new(Color.Black, 2.2f) { LineJoin = LineJoin.Round };
    private readonly GraphicsPath _beakPath = new();
    private readonly PointF[] _triangle = new PointF[3];

    private BirdSkin _skin = null!;
    private bool _isShrunk;
    private float _animationTime;
    private float _hoverTime;
    private float _hoverBaseY;

    public PlayerBird()
    {
        _beakPath.AddPolygon(new[]
        {
            new PointF(10, -1), new PointF(25, 3), new PointF(22, 7), new PointF(24, 10), new PointF(9, 11)
        });
        Skin = Catalog.Birds[0];
        Reset(0, 0);
    }

    /// <summary>Kuşun görünümü. Fizik ve çarpışma tüm karakterlerde aynıdır.</summary>
    public BirdSkin Skin
    {
        get => _skin;
        set
        {
            _skin = value;
            _body.Color = value.Body;
            _belly.Color = value.Belly;
            _wing.Color = value.Wing;
            _beak.Color = value.Beak;
            _outline.Color = value.Outline;
        }
    }

    /// <summary>Küçülme güçlendirmesi: hem görsel hem çarpışma kutusu küçülür.</summary>
    public bool IsShrunk
    {
        get => _isShrunk;
        set
        {
            _isShrunk = value;
            MoveTo(Center.X, Center.Y);
        }
    }

    public float Radius => IsShrunk ? HitRadius * ShrinkScale : HitRadius;

    /// <summary>Kuşun merkez noktası.</summary>
    public PointF Center { get; private set; }

    /// <summary>Dikey hız (piksel/sn). Negatif değer yukarı yöndür.</summary>
    public float VelocityY { get; private set; }

    /// <summary>Derece cinsinden burun açısı.</summary>
    public float Angle { get; private set; }

    public float Gravity { get; set; } = 1400f;
    public float FlapVelocity { get; set; } = -420f;
    public float MaxFallSpeed { get; set; } = 600f;

    /// <summary>Başlamadan önce kuş yer çekimsiz, yerinde salınır.</summary>
    public bool IsHovering { get; set; }

    public bool IsAlive { get; private set; } = true;

    public bool IsOnGround => Center.Y + Radius >= World.FloorY - 0.01f;

    public void Reset(float x, float y)
    {
        _hoverBaseY = y;
        _hoverTime = 0;
        _animationTime = 0;
        _isShrunk = false;
        VelocityY = 0;
        Angle = 0;
        IsAlive = true;
        IsHovering = true;
        MoveTo(x, y);
    }

    public void Flap()
    {
        if (!IsAlive) return;
        IsHovering = false;
        VelocityY = FlapVelocity;
    }

    /// <summary>Çarpışma sonrası: kontrol kapanır, kuş serbest düşer.</summary>
    public void Kill()
    {
        if (!IsAlive) return;
        IsAlive = false;
        IsHovering = false;
        VelocityY = Math.Max(VelocityY, -120f);
    }

    public override void Update(float deltaTime)
    {
        if (IsHovering)
        {
            _hoverTime += deltaTime;
            _animationTime += deltaTime;
            MoveTo(Center.X, _hoverBaseY + MathF.Sin(_hoverTime * 5f) * 7f);
            return;
        }

        if (IsOnGround && !IsAlive) return;

        // Δt'ye bağlı hareket: y += v·Δt + ½·g·Δt²  (kare hızından bağımsız sonuç)
        float y = Center.Y + VelocityY * deltaTime + 0.5f * Gravity * deltaTime * deltaTime;
        VelocityY = Math.Min(MaxFallSpeed, VelocityY + Gravity * deltaTime);

        // Tavan: ölüm yok, sadece sınırlanır.
        if (y - Radius < 0)
        {
            y = Radius;
            VelocityY = Math.Max(0, VelocityY);
        }

        if (y + Radius >= World.FloorY)
        {
            y = World.FloorY - Radius;
            VelocityY = 0;
        }

        MoveTo(Center.X, y);
        UpdateAngle(deltaTime);

        // Yükselirken hızlı kanat çırpar, dalışta kanat sabit kalır.
        if (IsAlive) _animationTime += deltaTime * (VelocityY < 0 ? 2f : 1f);
    }

    /// <summary>Daire - dikdörtgen kesişim testi (köşelerde adil sonuç verir).</summary>
    public bool Intersects(RectangleF rect)
    {
        float nearestX = Math.Clamp(Center.X, rect.Left, rect.Right);
        float nearestY = Math.Clamp(Center.Y, rect.Top, rect.Bottom);
        float dx = Center.X - nearestX;
        float dy = Center.Y - nearestY;
        return dx * dx + dy * dy < Radius * Radius;
    }

    public override void Render(Graphics g)
    {
        GraphicsState saved = g.Save();
        g.TranslateTransform(Center.X, Center.Y);
        g.RotateTransform(Angle);
        if (IsShrunk) g.ScaleTransform(ShrinkScale, ShrinkScale);

        DrawFeatureBehind(g);

        // Gövde
        var body = new RectangleF(-VisualWidth / 2, -VisualHeight / 2, VisualWidth - 3, VisualHeight);
        g.FillEllipse(_body, body);
        g.FillEllipse(_belly, -15, 2, 25, 12);
        g.DrawEllipse(_outline, body);

        // Kanat: 4 karelik döngü (yukarı, orta, aşağı, orta)
        int frame = IsAlive ? (int)(_animationTime * 12f) % 4 : 1;
        float wingY = frame switch { 0 => -9f, 2 => 1f, _ => -4f };
        float wingH = frame switch { 0 => 11f, 2 => 12f, _ => 9f };
        g.FillEllipse(_wing, -22, wingY, 19, wingH);
        g.DrawEllipse(_outline, -22, wingY, 19, wingH);

        if (Skin.Feature == BirdFeature.Mask) g.FillRectangle(_band, -17, -12, 36, 10);

        // Göz
        g.FillEllipse(_eyeWhite, 2, -14, 15, 15);
        g.DrawEllipse(_outline, 2, -14, 15, 15);
        if (IsAlive)
        {
            g.FillEllipse(_pupil, 10, -10, 5, 6);
        }
        else
        {
            g.DrawLine(_outline, 7, -10, 13, -4);
            g.DrawLine(_outline, 13, -10, 7, -4);
        }

        // Gaga
        g.FillPath(_beak, _beakPath);
        g.DrawPath(_outline, _beakPath);
        g.DrawLine(_outline, 11, 5, 23, 5);

        g.Restore(saved);
    }

    protected override void Dispose(bool disposing)
    {
        _body.Dispose();
        _belly.Dispose();
        _wing.Dispose();
        _eyeWhite.Dispose();
        _pupil.Dispose();
        _beak.Dispose();
        _band.Dispose();
        _outline.Dispose();
        _beakPath.Dispose();
    }

    // Gövdenin arkasında kalan süsler (tepe tüyü, kulak, kuyruk, bant ucu).
    private void DrawFeatureBehind(Graphics g)
    {
        switch (Skin.Feature)
        {
            case BirdFeature.Crest:
                Triangle(g, _body, new(-10, -11), new(-9, -27), new(2, -15));
                Triangle(g, _body, new(-2, -14), new(2, -25), new(8, -13));
                break;
            case BirdFeature.Ears:
                Triangle(g, _body, new(-14, -8), new(-14, -23), new(-3, -15));
                Triangle(g, _body, new(5, -15), new(14, -23), new(15, -9));
                break;
            case BirdFeature.LongTail:
                Triangle(g, _wing, new(-16, -3), new(-36, -9), new(-30, 3));
                Triangle(g, _beak, new(-16, 3), new(-36, 8), new(-27, 12));
                break;
            case BirdFeature.Mask:
                Triangle(g, _band, new(-16, -8), new(-34, -15), new(-30, -3));
                break;
        }
    }

    private void Triangle(Graphics g, Brush brush, PointF a, PointF b, PointF c)
    {
        _triangle[0] = a;
        _triangle[1] = b;
        _triangle[2] = c;
        g.FillPolygon(brush, _triangle);
        g.DrawPolygon(_outline, _triangle);
    }

    private void UpdateAngle(float deltaTime)
    {
        if (VelocityY < TiltStartSpeed && IsAlive)
        {
            // Zıplayınca burun hızla yukarı döner.
            Angle = Math.Max(MaxUpAngle, Angle - 600f * deltaTime);
        }
        else
        {
            // Düşüş hızlandıkça burun aşağı döner.
            Angle = Math.Min(MaxDownAngle, Angle + (IsAlive ? 260f : 480f) * deltaTime);
        }
    }

    private void MoveTo(float x, float y)
    {
        Center = new PointF(x, y);
        float r = Radius;
        Bounds = new RectangleF(x - r, y - r, r * 2, r * 2);
    }
}
