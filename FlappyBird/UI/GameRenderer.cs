using System.Drawing.Drawing2D;
using System.Drawing.Text;
using FlappyBird.Engine;
using FlappyBird.Models;

namespace FlappyBird.UI;

/// <summary>
/// Dünyayı pencereye ölçekler ve üstüne arayüzü (skor, menü, Game Over) çizer.
/// Oyun kuralı içermez; yalnızca <see cref="GameEngine"/> durumunu okur.
/// </summary>
public sealed class GameRenderer : IDisposable
{
    private static readonly UiButton[] NoButtons = Array.Empty<UiButton>();

    private static readonly UiButton[] PauseButtons =
    {
        new(UiAction.Resume, "Devam Et", new RectangleF(140, 340, 200, 52)),
        new(UiAction.Restart, "Yeniden Başlat", new RectangleF(140, 406, 200, 52)),
        new(UiAction.Menu, "Ana Menü", new RectangleF(140, 472, 200, 52))
    };

    private static readonly UiButton[] GameOverButtons =
    {
        new(UiAction.Restart, "Yeniden Başlat", new RectangleF(52, 628, 184, 54)),
        new(UiAction.Menu, "Ana Menü", new RectangleF(244, 628, 184, 54))
    };

    private readonly GameEngine _engine;
    private readonly UiPainter _ui = new();
    private readonly ShopView _shop;
    private readonly Pen _hitbox = new(Color.Red, 1f);
    private readonly MenuView _menu;
    private readonly PowerUpView _powers;

    private float _scale = 1f;
    private PointF _offset;

    public GameRenderer(GameEngine engine)
    {
        _engine = engine;
        _shop = new ShopView(engine);
        _menu = new MenuView(engine);
        _powers = new PowerUpView(engine);
    }

    /// <summary>Fare konumu (dünya koordinatı), buton vurgusu için.</summary>
    public PointF Pointer { get; set; } = new(-1, -1);

    public bool ShowDebug { get; set; }
    public bool Muted { get; set; }
    public float FramesPerSecond { get; set; }

    public CosmeticKind ShopTab
    {
        get => _shop.Tab;
        set => _shop.Tab = value;
    }

    public string ShopMessage
    {
        set => _shop.Message = value;
    }

    /// <summary>Şu anki duruma ait tıklanabilir butonlar.</summary>
    public IReadOnlyList<UiButton> Buttons => _engine.State switch
    {
        GameState.Menu => MenuView.Buttons,
        GameState.Shop => _shop.Buttons,
        GameState.Paused => PauseButtons,
        GameState.GameOver => GameOverButtons,
        _ => NoButtons
    };

    public PointF ToWorld(Point client) =>
        new((client.X - _offset.X) / _scale, (client.Y - _offset.Y) / _scale);

    public UiButton? HitTest(PointF world) => Buttons.FirstOrDefault(b => b.Bounds.Contains(world));

    public void Draw(Graphics g, Size client)
    {
        if (client.Width <= 0 || client.Height <= 0) return;

        // En-boy oranını koru, kalan alanı siyah bırak (letterbox).
        _scale = Math.Min(client.Width / World.Width, client.Height / World.Height);
        _offset = new PointF(
            (client.Width - World.Width * _scale) / 2,
            (client.Height - World.Height * _scale) / 2);

        g.Clear(Color.Black);
        GraphicsState saved = g.Save();
        g.TranslateTransform(_offset.X, _offset.Y);
        g.ScaleTransform(_scale, _scale);
        g.SetClip(new RectangleF(0, 0, World.Width, World.Height));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        DrawWorld(g);

        switch (_engine.State)
        {
            case GameState.Menu: _menu.Draw(g, _ui, Pointer, Muted); break;
            case GameState.Shop: _shop.Draw(g, _ui, Pointer); break;
            case GameState.Ready: DrawReady(g); break;
            case GameState.Playing:
            case GameState.Dying: DrawHud(g); break;
            case GameState.Paused: DrawPause(g); break;
            case GameState.GameOver: DrawGameOver(g); break;
        }

        if (ShowDebug) DrawDebug(g);
        g.Restore(saved);
    }

    public void Dispose()
    {
        _ui.Dispose();
        _shop.Dispose();
        _hitbox.Dispose();
        _menu.Dispose();
        _powers.Dispose();
    }

    private void DrawWorld(Graphics g)
    {
        GraphicsState saved = g.Save();

        // Çarpışmada kısa ekran sarsıntısı.
        float since = _engine.TimeSinceCrash;
        if (since < 0.3f)
        {
            float power = (1 - since / 0.3f) * 7f;
            g.TranslateTransform(MathF.Sin(since * 90f) * power, MathF.Cos(since * 70f) * power);

            // Dünya hafifçe büyütülür; sarsıntıda kenarlarda siyah boşluk görünmez.
            const float zoom = 1.04f;
            g.TranslateTransform(World.Width * (1 - zoom) / 2, World.Height * (1 - zoom) / 2);
            g.ScaleTransform(zoom, zoom);
        }

        _engine.RenderWorld(g, _powers.DrawBehindBird);
        _powers.DrawInFrontOfBird(g);
        g.Restore(saved);
        _powers.DrawScreenTint(g);

        // Beyaz flaş: çarpışmada ve turda harita değişirken.
        if (since < 0.18f) _ui.Overlay(g, Color.FromArgb((int)(200 * (1 - since / 0.18f)), Color.White));
        float mapChange = _engine.TimeSinceMapChange;
        if (mapChange < 0.6f) _ui.Overlay(g, Color.FromArgb((int)(220 * (1 - mapChange / 0.6f)), Color.White));
    }

    private void DrawReady(Graphics g)
    {
        _ui.Title(g, "0", 64, 90, Color.White);
        _ui.Title(g, "HAZIR OL!", 40, 200, Color.FromArgb(130, 220, 80));
        _ui.ShadowText(g, $"{_engine.Settings.DisplayName} mod · {_engine.CurrentMap.Name}", _ui.Text, 245);
        _ui.ShadowText(g, "Başlamak için Space / ↑ / tıkla", _ui.Strong, 400);
        _ui.CoinCounter(g, _engine.Profile.Coins, new RectangleF(356, 12, 112, 32));
    }

    private void DrawHud(Graphics g)
    {
        _ui.Title(g, _engine.Score.ToString(), 64, 90, Color.White);

        var badge = new RectangleF(12, 12, 150, 32);
        g.FillRectangle(_ui.Shadow, badge);
        _ui.Label(g, $"{_engine.Settings.DisplayName} · Seviye {_engine.Level}", _ui.Small, _ui.White, badge);
        _ui.CoinCounter(g, _engine.Profile.Coins, new RectangleF(356, 12, 112, 32));

        _powers.DrawHud(g, _ui);
        _powers.DrawPickupToast(g, _ui);

        if (_engine.TimeSinceMapChange < 1.8f)
            _ui.ShadowText(g, $"Yeni bölge: {_engine.CurrentMap.Name}", _ui.Strong, 160);
    }

    private void DrawPause(Graphics g)
    {
        DrawHud(g);
        _ui.Dim(g);
        _ui.Title(g, "DURAKLATILDI", 40, 270, Color.White);
        for (int i = 0; i < PauseButtons.Length; i++) _ui.Button(g, PauseButtons[i], Pointer, primary: i == 0);
        _ui.ShadowText(g, "Devam etmek için P", _ui.Text, 556);
    }

    private void DrawGameOver(Graphics g)
    {
        _ui.Dim(g);

        // Panel aşağıdan kayarak gelir (ease-out).
        float t = Math.Clamp(_engine.StateTime / 0.35f, 0f, 1f);
        float slide = (1 - t) * (1 - t) * 300f;

        _ui.Title(g, "GAME OVER", 48, 74, Color.FromArgb(240, 120, 60));

        GraphicsState saved = g.Save();
        g.TranslateTransform(0, slide);

        _ui.Panel(g, new RectangleF(40, 130, 400, 162));
        DrawMedal(g, new RectangleF(70, 158, 86, 86), Medals.ForScore(_engine.Score));

        _ui.Label(g, "SKOR", _ui.Small, _ui.Muted, new RectangleF(180, 138, 110, 22));
        _ui.Label(g, _engine.Score.ToString(), _ui.Heading, new RectangleF(180, 158, 110, 52));
        _ui.Label(g, "EN İYİ", _ui.Small, _ui.Muted, new RectangleF(300, 138, 110, 22));
        _ui.Label(g, _engine.BestScore.ToString(), _ui.Heading, new RectangleF(300, 158, 110, 52));

        string note = _engine.IsNewRecord ? "★ YENİ REKOR! ★"
            : _engine.LastRank > 0 ? $"Tabloya {_engine.LastRank + 1}. sıradan girdin"
            : _engine.Score < 10 ? "İlk madalya 10 puanda"
            : $"{_engine.Settings.DisplayName} mod";
        _ui.Label(g, note, _ui.Strong, new RectangleF(170, 214, 260, 32), _engine.IsNewRecord);
        _ui.Label(g, $"+{_engine.RunCoins} para  ·  Toplam {_engine.Profile.Coins}", _ui.Text,
            new RectangleF(170, 248, 260, 28));

        DrawLeaderboard(g, new RectangleF(40, 308, 400, 300));
        g.Restore(saved);

        foreach (UiButton button in GameOverButtons)
            _ui.Button(g, button, Pointer, primary: button.Action == UiAction.Restart);
    }

    private void DrawLeaderboard(Graphics g, RectangleF area)
    {
        _ui.Panel(g, area);
        _ui.Label(g, "EN İYİ 5", _ui.Strong, new RectangleF(area.X, area.Y + 10, area.Width, 30));
        DrawRow(g, area.Y + 48, "#", "Skor", "Zorluk", "Tarih", _ui.Muted);

        IReadOnlyList<ScoreEntry> scores = _engine.TopScores;
        for (int i = 0; i < ScoreRepository.MaxEntries; i++)
        {
            float y = area.Y + 80 + i * 38;
            if (i == _engine.LastRank)
                g.FillRectangle(_ui.Highlight, area.X + 12, y, area.Width - 24, 32);

            if (i < scores.Count)
            {
                ScoreEntry s = scores[i];
                DrawRow(g, y, $"{i + 1}.", s.Score.ToString(),
                    DifficultySettings.For(s.Difficulty).DisplayName, s.Date.ToString("dd.MM.yyyy"), _ui.Ink);
            }
            else
            {
                DrawRow(g, y, $"{i + 1}.", "—", "—", "—", _ui.Muted);
            }
        }

        if (_engine.StorageError is { } error)
            _ui.Label(g, error, _ui.Small, _ui.Primary, new RectangleF(area.X, area.Bottom - 28, area.Width, 24));
    }

    private void DrawRow(Graphics g, float y, string rank, string score, string difficulty, string date, Brush brush)
    {
        _ui.Label(g, rank, _ui.Text, brush, new RectangleF(60, y, 40, 32));
        _ui.Label(g, score, _ui.Text, brush, new RectangleF(110, y, 70, 32));
        _ui.Label(g, difficulty, _ui.Text, brush, new RectangleF(190, y, 100, 32));
        _ui.Label(g, date, _ui.Text, brush, new RectangleF(295, y, 130, 32));
    }

    private void DrawMedal(Graphics g, RectangleF r, Medal medal)
    {
        if (medal == Medal.None)
        {
            g.FillEllipse(_ui.Shadow, r);
            _ui.Label(g, "—", _ui.Big, _ui.Muted, r);
            return;
        }

        (Color color, string name) = medal switch
        {
            Medal.Bronze => (Color.FromArgb(205, 127, 50), "Bronz"),
            Medal.Silver => (Color.FromArgb(195, 200, 210), "Gümüş"),
            Medal.Gold => (Color.FromArgb(245, 195, 40), "Altın"),
            _ => (Color.FromArgb(205, 235, 240), "Platin")
        };

        using var fill = new SolidBrush(color);
        g.FillEllipse(fill, r);
        g.DrawEllipse(_ui.Border, r);
        g.DrawEllipse(_ui.Border, r.X + 9, r.Y + 9, r.Width - 18, r.Height - 18);
        _ui.Label(g, "★", _ui.Big, _ui.White, r);
        _ui.Label(g, name, _ui.Small, new RectangleF(r.X - 10, r.Bottom + 6, r.Width + 20, 22));
    }

    private void DrawDebug(Graphics g)
    {
        PlayerBird bird = _engine.Bird;
        g.DrawEllipse(_hitbox, bird.Bounds);
        foreach (PipeObstacle pipe in _engine.Pipes)
        {
            g.DrawRectangle(_hitbox, pipe.X, -2, PipeObstacle.PipeWidth, pipe.GapTop + 2);
            g.DrawRectangle(_hitbox, pipe.X, pipe.GapBottom, PipeObstacle.PipeWidth, World.FloorY - pipe.GapBottom);
        }

        var box = new RectangleF(8, 682, 330, 28);
        g.FillRectangle(_ui.Shadow, box);
        _ui.Label(g, $"FPS {FramesPerSecond:0}  hız {_engine.Speed:0}  vy {bird.VelocityY:0}  {_engine.State}",
            _ui.Small, _ui.White, box);
    }
}
