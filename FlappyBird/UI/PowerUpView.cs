using System.Drawing.Drawing2D;
using FlappyBird.Engine;
using FlappyBird.Models;

namespace FlappyBird.UI;

/// <summary>
/// Güçlendirmelerin görsel etkileri: kuşun çevresi, ekran tonu, süre göstergeleri ve
/// toplama yazısı. Zaman motordan okunduğu için oyun duraklayınca efektler de durur.
/// </summary>
internal sealed class PowerUpView : IDisposable
{
    private const float WarningTime = 2f;

    private static readonly PickupType[] Timed =
        { PickupType.Shield, PickupType.Magnet, PickupType.Slow, PickupType.Shrink };

    private readonly GameEngine _engine;
    private readonly SolidBrush _brush = new(Color.White);
    private readonly Pen _pen = new(Color.White, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

    public PowerUpView(GameEngine engine) => _engine = engine;

    /// <summary>Kuşun arkasında kalan etkiler (dünya koordinatında).</summary>
    public void DrawBehindBird(Graphics g)
    {
        if (!_engine.Bird.IsAlive) return;
        PointF c = _engine.Bird.Center;
        float time = _engine.Time;

        if (Visible(PickupType.Slow)) DrawClockAura(g, c, time);
        if (Visible(PickupType.Magnet)) DrawMagnetField(g, c, time);
        if (Visible(PickupType.Shrink)) DrawShrinkTrail(g, c, time);
    }

    /// <summary>Kuşun önünde kalan etkiler.</summary>
    public void DrawInFrontOfBird(Graphics g)
    {
        if (!_engine.Bird.IsAlive) return;
        PowerUps powers = _engine.PowerUps;

        // Dokunulmazlıkta kalkan yanıp söner.
        bool blinking = powers.Invulnerability > 0 && (int)(powers.Invulnerability * 10) % 2 == 0;
        if (Visible(PickupType.Shield) || blinking) DrawShieldBubble(g, _engine.Bird.Center, _engine.Time);
    }

    /// <summary>Yavaşlatma sırasında ekranın hafif mor tonu.</summary>
    public void DrawScreenTint(Graphics g)
    {
        float remaining = _engine.PowerUps.Remaining(PickupType.Slow);
        if (remaining <= 0) return;

        int alpha = (int)(38 * Math.Min(1f, remaining));
        _brush.Color = Color.FromArgb(alpha, Pickup.ColorOf(PickupType.Slow));
        g.FillRectangle(_brush, 0, 0, World.Width, World.Height);
    }

    /// <summary>Aktif güçlendirmeler: simge, ad, kalan saniye ve azalan halka.</summary>
    public void DrawHud(Graphics g, UiPainter ui)
    {
        float y = 54;
        foreach (PickupType type in Timed)
        {
            float remaining = _engine.PowerUps.Remaining(type);
            if (remaining <= 0) continue;

            Color color = Pickup.ColorOf(type);
            float fraction = remaining / PowerUps.DurationOf(type);
            bool warning = remaining < WarningTime && (int)(remaining * 6) % 2 == 0;
            var pill = new RectangleF(12, y, 150, 40);

            _brush.Color = Color.FromArgb(165, 20, 28, 50);
            Shapes.FillRounded(g, _brush, pill, 20);
            _brush.Color = Color.FromArgb(warning ? 200 : 110, color);
            Shapes.FillRounded(g, _brush, new RectangleF(pill.X, pill.Y, 40 + 110 * fraction, pill.Height), 20);
            _pen.Color = warning ? Color.White : color;
            _pen.Width = 2f;
            Shapes.DrawRounded(g, _pen, pill, 20);

            var center = new PointF(pill.X + 20, pill.Y + 20);
            Pickup.DrawIcon(g, type, center, 13);
            _pen.Color = Color.White;
            _pen.Width = 3f;
            g.DrawArc(_pen, center.X - 17, center.Y - 17, 34, 34, -90, 360 * fraction);

            ui.Label(g, Pickup.NameOf(type), ui.Small, ui.White, new RectangleF(pill.X + 36, y, 80, 40));
            ui.Label(g, $"{MathF.Ceiling(remaining):0}", ui.Strong, ui.White, new RectangleF(pill.Right - 38, y, 38, 40));
            y += 46;
        }
    }

    /// <summary>Güçlendirme alınınca kuşun yanında yükselen isim yazısı.</summary>
    public void DrawPickupToast(Graphics g, UiPainter ui)
    {
        const float duration = 1.2f;
        float t = _engine.TimeSincePowerUp;
        if (t >= duration || _engine.State != GameState.Playing) return;

        PickupType type = _engine.LastPowerUp;
        float appear = Math.Min(1f, t / 0.15f);
        int alpha = (int)(255 * Math.Min(1f, (duration - t) / 0.35f));
        float y = 190 - t * 22;

        // Alındığı anda kuştan yayılan halka.
        if (t < 0.45f)
        {
            float radius = 18 + t * 150;
            _pen.Color = Color.FromArgb((int)(220 * (1 - t / 0.45f)), Pickup.ColorOf(type));
            _pen.Width = 5f;
            PointF c = _engine.Bird.Center;
            g.DrawEllipse(_pen, c.X - radius, c.Y - radius, radius * 2, radius * 2);
        }

        float width = 156 * (0.7f + 0.3f * appear); // soldaki göstergelere binmez
        var banner = new RectangleF((World.Width - width) / 2, y - 22, width, 44);
        _brush.Color = Color.FromArgb(alpha * 220 / 255, Shapes.Shade(Pickup.ColorOf(type), -0.15f));
        Shapes.FillRounded(g, _brush, banner, 22);
        _pen.Color = Color.FromArgb(alpha, Color.White);
        _pen.Width = 2.5f;
        Shapes.DrawRounded(g, _pen, banner, 22);

        _brush.Color = Color.FromArgb(alpha, Color.White);
        ui.Label(g, Pickup.NameOf(type).ToUpper(new System.Globalization.CultureInfo("tr-TR")) + "!",
            ui.Strong, _brush, banner);
    }

    public void Dispose()
    {
        _brush.Dispose();
        _pen.Dispose();
    }

    /// <summary>Süre biterken efekt yanıp sönerek uyarır.</summary>
    private bool Visible(PickupType type)
    {
        float remaining = _engine.PowerUps.Remaining(type);
        return remaining > 0 && (remaining >= WarningTime || (int)(remaining * 8) % 2 == 0);
    }

    private void DrawShieldBubble(Graphics g, PointF c, float time)
    {
        Color color = Pickup.ColorOf(PickupType.Shield);
        float r = 29 + MathF.Sin(time * 6f) * 1.5f;
        var bubble = new RectangleF(c.X - r, c.Y - r, r * 2, r * 2);

        using (var path = new GraphicsPath())
        {
            path.AddEllipse(bubble);
            using var fill = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(0, color),
                SurroundColors = new[] { Color.FromArgb(150, color) },
                FocusScales = new PointF(0.35f, 0.35f)
            };
            g.FillPath(fill, path);
        }

        _pen.Color = Color.FromArgb(230, 170, 225, 255);
        _pen.Width = 2.5f;
        g.DrawEllipse(_pen, bubble);

        // Yüzeyde dolanan parıltı yayları.
        _pen.Color = Color.White;
        _pen.Width = 3.5f;
        float spin = time * 140f % 360f;
        g.DrawArc(_pen, c.X - r + 4, c.Y - r + 4, r * 2 - 8, r * 2 - 8, spin, 55);
        g.DrawArc(_pen, c.X - r + 4, c.Y - r + 4, r * 2 - 8, r * 2 - 8, spin + 180, 22);
    }

    private void DrawMagnetField(Graphics g, PointF c, float time)
    {
        Color color = Pickup.ColorOf(PickupType.Magnet);

        // İçe doğru daralan alan halkaları: "çekiyor" hissi.
        for (int i = 0; i < 3; i++)
        {
            float phase = 1f - (time * 1.4f + i / 3f) % 1f;
            float radius = 22 + phase * 55;
            _pen.Color = Color.FromArgb((int)(190 * (1 - phase)), color);
            _pen.Width = 3f;
            g.DrawArc(_pen, c.X - radius, c.Y - radius, radius * 2, radius * 2, -60, 120);
            g.DrawArc(_pen, c.X - radius, c.Y - radius, radius * 2, radius * 2, 120, 120);
        }

        // Çekilen paralara uzanan kesik çizgiler.
        _pen.Color = Color.FromArgb(150, 255, 255, 255);
        _pen.Width = 2f;
        _pen.DashStyle = DashStyle.Dash;
        _pen.DashOffset = time * 12f % 4f;
        foreach (Pickup p in _engine.Pickups)
        {
            if (!p.IsActive || p.Type != PickupType.Coin) continue;
            float dx = p.Center.X - c.X;
            float dy = p.Center.Y - c.Y;
            if (dx * dx + dy * dy < GameEngine.MagnetRange * GameEngine.MagnetRange) g.DrawLine(_pen, p.Center, c);
        }
        _pen.DashStyle = DashStyle.Solid;
    }

    private void DrawClockAura(Graphics g, PointF c, float time)
    {
        Color color = Pickup.ColorOf(PickupType.Slow);
        _brush.Color = Color.FromArgb(60, color);
        g.FillEllipse(_brush, c.X - 34, c.Y - 34, 68, 68);

        // Ağır dönen saat kadranı.
        _pen.Color = Color.FromArgb(220, Shapes.Shade(color, 0.45f));
        _pen.Width = 2.5f;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * MathF.Tau / 12 + time * 0.7f;
            float inner = i % 3 == 0 ? 27 : 31;
            g.DrawLine(_pen,
                c.X + MathF.Cos(angle) * inner, c.Y + MathF.Sin(angle) * inner,
                c.X + MathF.Cos(angle) * 35, c.Y + MathF.Sin(angle) * 35);
        }
    }

    private void DrawShrinkTrail(Graphics g, PointF c, float time)
    {
        Color color = Pickup.ColorOf(PickupType.Shrink);
        for (int i = 1; i <= 7; i++)
        {
            float phase = (time * 1.8f + i / 7f) % 1f;
            float size = 7 * (1 - phase) + 2;
            _brush.Color = Color.FromArgb((int)(230 * (1 - phase)), Shapes.Shade(color, 0.3f));
            float x = c.X - 14 - phase * 60;
            float y = c.Y + MathF.Sin(phase * 9f + i) * 9;
            g.FillEllipse(_brush, x - size / 2, y - size / 2, size, size);
        }
    }
}
