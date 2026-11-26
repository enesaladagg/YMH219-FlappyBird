namespace FlappyBird.Models;

/// <summary>
/// Hafif parçacık sistemi. Parçacıklar sabit boyutlu bir struct dizisinde tutulur;
/// çalışma sırasında bellek ayrılmaz (GC duraksaması olmaz).
/// </summary>
public sealed class ParticleSystem : GameEntity
{
    private const int Capacity = 160;

    private struct Particle
    {
        public float X, Y, VelocityX, VelocityY, Life, MaxLife, Size, Gravity;
        public Color Color;
    }

    private static readonly Color[] ExplosionColors =
    {
        Color.FromArgb(255, 205, 40), Color.FromArgb(240, 100, 40), Color.White, Color.FromArgb(255, 238, 160)
    };

    private readonly Particle[] _particles = new Particle[Capacity];
    private readonly SolidBrush _brush = new(Color.White);
    private readonly Random _random = new();
    private int _next;

    public ParticleSystem() => Bounds = new RectangleF(0, 0, World.Width, World.Height);

    public int ActiveCount
    {
        get
        {
            int count = 0;
            foreach (ref readonly Particle p in _particles.AsSpan())
                if (p.Life > 0) count++;
            return count;
        }
    }

    /// <summary>Zıplamada kuşun arkasından çıkan hava / tüy parçacıkları.</summary>
    public void EmitFlap(PointF origin)
    {
        for (int i = 0; i < 6; i++)
        {
            Spawn(origin.X - 16, origin.Y + 6,
                Range(-150, -50), Range(20, 130),
                Range(0.25f, 0.5f), Range(4, 8), 120f,
                i % 3 == 0 ? Color.FromArgb(255, 235, 150) : Color.White);
        }
    }

    /// <summary>Çarpışma anındaki patlama efekti.</summary>
    public void EmitExplosion(PointF origin)
    {
        for (int i = 0; i < 48; i++)
        {
            float angle = Range(0, MathF.Tau);
            float speed = Range(60, 330);
            Spawn(origin.X, origin.Y,
                MathF.Cos(angle) * speed, MathF.Sin(angle) * speed - 60,
                Range(0.4f, 0.95f), Range(4, 11), 520f,
                ExplosionColors[i % ExplosionColors.Length]);
        }
    }

    /// <summary>Eşya toplanınca çıkan küçük parıltı.</summary>
    public void EmitSparkle(PointF origin)
    {
        for (int i = 0; i < 10; i++)
        {
            float angle = i * MathF.Tau / 10;
            Spawn(origin.X, origin.Y, MathF.Cos(angle) * 90, MathF.Sin(angle) * 90,
                0.35f, 6, 0, i % 2 == 0 ? Color.White : Color.FromArgb(255, 225, 70));
        }
    }

    public void Clear() => Array.Clear(_particles);

    public override void Update(float deltaTime)
    {
        foreach (ref Particle p in _particles.AsSpan())
        {
            if (p.Life <= 0) continue;
            p.Life -= deltaTime;
            p.VelocityY += p.Gravity * deltaTime;
            p.X += p.VelocityX * deltaTime;
            p.Y += p.VelocityY * deltaTime;
        }
    }

    public override void Render(Graphics g)
    {
        foreach (ref readonly Particle p in _particles.AsSpan())
        {
            if (p.Life <= 0) continue;
            float t = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
            _brush.Color = Color.FromArgb((int)(230 * t), p.Color);
            float size = p.Size * (0.4f + 0.6f * t);
            g.FillEllipse(_brush, p.X - size / 2, p.Y - size / 2, size, size);
        }
    }

    protected override void Dispose(bool disposing) => _brush.Dispose();

    private void Spawn(float x, float y, float vx, float vy, float life, float size, float gravity, Color color)
    {
        // Halka tamponu: dolunca en eski parçacığın yeri yeniden kullanılır.
        _particles[_next] = new Particle
        {
            X = x, Y = y, VelocityX = vx, VelocityY = vy,
            Life = life, MaxLife = life, Size = size, Gravity = gravity, Color = color
        };
        _next = (_next + 1) % Capacity;
    }

    private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
}
