using System.Drawing.Drawing2D;
using FlappyBird.Engine;
using FlappyBird.Models;

namespace FlappyBird.UI;

/// <summary>
/// Ana menü: hareketli başlık, yıldızlı zorluk kartları, oyna / mağaza / ses butonları
/// ve en iyi skor kartı.
/// </summary>
internal sealed class MenuView : IDisposable
{
    private static readonly RectangleF[] DifficultyAreas =
    {
        new(40, 288, 124, 70), new(178, 288, 124, 70), new(316, 288, 124, 70)
    };

    public static readonly UiButton[] Buttons =
    {
        new(UiAction.Easy, "Kolay", DifficultyAreas[0]),
        new(UiAction.Normal, "Normal", DifficultyAreas[1]),
        new(UiAction.Hard, "Zor", DifficultyAreas[2]),
        new(UiAction.StartGame, "OYNA", new RectangleF(100, 380, 280, 66)),
        new(UiAction.Shop, "MAĞAZA", new RectangleF(100, 464, 212, 52)),
        new(UiAction.Mute, "Ses", new RectangleF(324, 464, 56, 52))
    };

    private static readonly Color[] DifficultyColors =
    {
        Color.FromArgb(92, 196, 78), Color.FromArgb(250, 172, 36), Color.FromArgb(232, 78, 66)
    };

    private readonly GameEngine _engine;
    private readonly SolidBrush _brush = new(Color.White);
    private readonly Pen _pen = new(Color.White, 3f)
    {
        StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
    };

    public MenuView(GameEngine engine) => _engine = engine;

    public void Draw(Graphics g, UiPainter ui, PointF pointer, bool muted)
    {
        float time = _engine.Time;

        ui.Title(g, "FLAPPY BIRD", 56, 100 + MathF.Sin(time * 2.2f) * 4f, UiPainter.Gold);
        DrawSubtitle(g, ui);
        ui.CoinCounter(g, _engine.Profile.Coins, new RectangleF(352, 14, 116, 34));
        ui.ShadowText(g, "ZORLUK", ui.Small, 268);

        for (int i = 0; i < 3; i++)
            DrawDifficulty(g, ui, i, pointer, (int)_engine.SelectedDifficulty == i);

        DrawPlay(g, ui, Buttons[3].Bounds, pointer, time);
        DrawShop(g, ui, Buttons[4].Bounds, pointer);
        DrawSound(g, ui, Buttons[5].Bounds, pointer, muted);
        DrawInfoCard(g, ui);

        if (_engine.StorageError is { } error) ui.ShadowText(g, error, ui.Small, 700);
    }

    public void Dispose()
    {
        _brush.Dispose();
        _pen.Dispose();
    }

    private void DrawSubtitle(Graphics g, UiPainter ui)
    {
        var pill = new RectangleF(92, 148, 296, 28);
        _brush.Color = Color.FromArgb(150, 20, 28, 50);
        Shapes.FillRounded(g, _brush, pill, 14);
        ui.Label(g, "YMH 219 · Nesne Tabanlı Programlama", ui.Small, ui.White, pill);
    }

    private void DrawDifficulty(Graphics g, UiPainter ui, int index, PointF pointer, bool selected)
    {
        RectangleF area = DifficultyAreas[index];
        // Seçili kart büyür ve rengini alır; diğerleri sade kalır.
        RectangleF r = selected ? RectangleF.Inflate(area, 4, 4) : area;
        Color accent = DifficultyColors[index];
        RectangleF face = ui.ButtonBase(g, r, selected ? accent : UiPainter.Cream, area.Contains(pointer));

        string name = Buttons[index].Text;
        var nameArea = new RectangleF(face.X, face.Y + 8, face.Width, 30);
        if (selected) ui.ShadowLabel(g, name, ui.Strong, nameArea);
        else ui.Label(g, name, ui.Strong, nameArea);

        // Zorluk kadar dolu yıldız.
        for (int star = 0; star < 3; star++)
        {
            PointF[] points = Shapes.Star(new PointF(face.X + face.Width / 2 + (star - 1) * 22, face.Y + 50), 9);
            bool filled = star <= index;
            _brush.Color = !filled ? Color.FromArgb(60, 60, 40, 20) : selected ? Color.White : accent;
            g.FillPolygon(_brush, points);
        }

        if (selected) DrawCheck(g, face.Right - 6, face.Top + 4);
    }

    private void DrawCheck(Graphics g, float x, float y)
    {
        _brush.Color = Color.White;
        g.FillEllipse(_brush, x - 11, y - 11, 22, 22);
        _pen.Color = Color.FromArgb(84, 56, 40);
        _pen.Width = 2f;
        g.DrawEllipse(_pen, x - 11, y - 11, 22, 22);
        _pen.Width = 3f;
        g.DrawLines(_pen, new PointF[] { new(x - 5, y), new(x - 1, y + 4), new(x + 5, y - 4) });
    }

    private void DrawPlay(Graphics g, UiPainter ui, RectangleF r, PointF pointer, float time)
    {
        // Dikkat çeken nabız halkası.
        float pulse = time * 0.9f % 1f;
        _pen.Color = Color.FromArgb((int)(180 * (1 - pulse)), Color.White);
        _pen.Width = 3f;
        Shapes.DrawRounded(g, _pen, RectangleF.Inflate(r, pulse * 12, pulse * 12), 24 + pulse * 10);

        RectangleF face = ui.ButtonBase(g, r, UiPainter.Orange, r.Contains(pointer), 24);

        float cy = face.Y + face.Height / 2;
        float x = face.X + 66;
        _brush.Color = Color.White;
        var triangle = new PointF[] { new(x, cy - 14), new(x + 24, cy), new(x, cy + 14) };
        g.FillPolygon(_brush, triangle);
        _pen.Color = Color.FromArgb(84, 56, 40);
        _pen.Width = 2.5f;
        g.DrawPolygon(_pen, triangle);

        ui.ShadowLabel(g, "OYNA", ui.Heading, new RectangleF(face.X + 40, face.Y - 1, face.Width - 40, face.Height));
    }

    private void DrawShop(Graphics g, UiPainter ui, RectangleF r, PointF pointer)
    {
        RectangleF face = ui.ButtonBase(g, r, Color.FromArgb(66, 156, 222), r.Contains(pointer));

        // Alışveriş çantası simgesi.
        float x = face.X + 34;
        float y = face.Y + face.Height / 2;
        _brush.Color = Color.White;
        Shapes.FillRounded(g, _brush, new RectangleF(x - 12, y - 6, 24, 20), 4);
        _pen.Color = Color.White;
        _pen.Width = 3f;
        g.DrawArc(_pen, x - 7, y - 15, 14, 18, 180, 180);

        ui.ShadowLabel(g, "MAĞAZA", ui.Large, new RectangleF(face.X + 30, face.Y, face.Width - 30, face.Height));
    }

    private void DrawSound(Graphics g, UiPainter ui, RectangleF r, PointF pointer, bool muted)
    {
        Color color = muted ? Color.FromArgb(150, 150, 160) : Color.FromArgb(150, 110, 215);
        RectangleF face = ui.ButtonBase(g, r, color, r.Contains(pointer));

        float x = face.X + face.Width / 2 - 5;
        float y = face.Y + face.Height / 2;
        _brush.Color = Color.White;
        g.FillPolygon(_brush, new PointF[]
        {
            new(x - 11, y - 5), new(x - 5, y - 5), new(x + 3, y - 12),
            new(x + 3, y + 12), new(x - 5, y + 5), new(x - 11, y + 5)
        });

        _pen.Color = Color.White;
        _pen.Width = 2.8f;
        if (muted)
        {
            g.DrawLine(_pen, x + 8, y - 6, x + 18, y + 6);
            g.DrawLine(_pen, x + 18, y - 6, x + 8, y + 6);
        }
        else
        {
            g.DrawArc(_pen, x, y - 7, 11, 14, -60, 120);
            g.DrawArc(_pen, x - 1, y - 12, 18, 24, -60, 120);
        }
    }

    private void DrawInfoCard(Graphics g, UiPainter ui)
    {
        var card = new RectangleF(54, 536, 372, 146);
        ui.Panel(g, card);

        DrawTrophy(g, card.X + 112, card.Y + 28);
        ui.Label(g, $"En iyi skor: {_engine.BestScore}", ui.Strong, new RectangleF(card.X + 40, card.Y + 12, card.Width - 40, 32));

        _brush.Color = Color.FromArgb(60, 120, 80, 40);
        g.FillRectangle(_brush, card.X + 24, card.Y + 50, card.Width - 48, 2);

        DrawKey(g, ui, "Space", 70, card.Y + 62, 62, "Zıpla");
        DrawKey(g, ui, "P", 250, card.Y + 62, 34, "Duraklat");
        DrawKey(g, ui, "S", 70, card.Y + 98, 34, "Mağaza");
        DrawKey(g, ui, "M", 176, card.Y + 98, 34, "Ses");
        DrawKey(g, ui, "Enter", 270, card.Y + 98, 56, "Başla");
    }

    /// <summary>Klavye tuşu görünümünde kısayol ve açıklaması.</summary>
    private void DrawKey(Graphics g, UiPainter ui, string key, float x, float y, float width, string meaning)
    {
        var cap = new RectangleF(x, y, width, 26);
        _brush.Color = Color.FromArgb(150, 120, 90);
        Shapes.FillRounded(g, _brush, new RectangleF(cap.X, cap.Y + 3, cap.Width, cap.Height), 6);
        _brush.Color = Color.White;
        Shapes.FillRounded(g, _brush, cap, 6);
        ui.Label(g, key, ui.Small, cap);
        float textWidth = g.MeasureString(meaning, ui.Small).Width + 4;
        ui.Label(g, meaning, ui.Small, new RectangleF(cap.Right + 6, y, textWidth, 26));
    }

    private void DrawTrophy(Graphics g, float x, float y)
    {
        _brush.Color = Color.FromArgb(240, 175, 25);
        g.FillPie(_brush, x - 11, y - 25, 22, 34, 0, 180);
        g.FillRectangle(_brush, x - 3, y + 6, 6, 6);
        g.FillRectangle(_brush, x - 9, y + 11, 18, 5);
        _pen.Color = _brush.Color;
        _pen.Width = 3f;
        g.DrawArc(_pen, x - 16, y - 8, 12, 11, 90, 180);
        g.DrawArc(_pen, x + 4, y - 8, 12, 11, 270, 180);
    }
}
