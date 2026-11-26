using FlappyBird.Engine;
using FlappyBird.Models;

namespace FlappyBird.UI;

/// <summary>Mağaza ekranı: sekmeler, 2 sütunlu kartlar ve her görünümün canlı önizlemesi.</summary>
internal sealed class ShopView : IDisposable
{
    private static readonly UiButton[] Tabs =
    {
        new(UiAction.TabBirds, "Kuşlar", new RectangleF(30, 128, 136, 44)),
        new(UiAction.TabMaps, "Haritalar", new RectangleF(172, 128, 136, 44)),
        new(UiAction.TabPipes, "Borular", new RectangleF(314, 128, 136, 44))
    };

    private static readonly UiButton Back = new(UiAction.CloseShop, "Geri", new RectangleF(150, 646, 180, 50));

    private readonly GameEngine _engine;
    private readonly PlayerBird _previewBird = new();
    private readonly Dictionary<string, PipeSkin> _pipeSkins = new();
    private readonly SolidBrush _brush = new(Color.White);
    private CosmeticKind _tab;
    private UiButton[]? _buttons;

    public ShopView(GameEngine engine) => _engine = engine;

    public CosmeticKind Tab
    {
        get => _tab;
        set
        {
            _tab = value;
            _buttons = null;
            Message = "";
        }
    }

    /// <summary>Alt kısımda gösterilen geri bildirim (ör. "12 para daha gerekli").</summary>
    public string Message { get; set; } = "";

    public IReadOnlyList<UiButton> Buttons => _buttons ??= BuildButtons();

    public void Draw(Graphics g, UiPainter ui, PointF pointer)
    {
        ui.Dim(g);
        ui.Title(g, "MAĞAZA", 44, 56, Color.FromArgb(255, 200, 50));
        ui.CoinCounter(g, _engine.Profile.Coins, new RectangleF(170, 88, 140, 30));

        foreach (UiButton tab in Tabs) ui.Button(g, tab, pointer, selected: TabOf(tab.Action) == Tab);

        foreach (UiButton card in Buttons.Where(b => b.Action == UiAction.Item))
            DrawCard(g, ui, card, pointer);

        ui.Button(g, Back, pointer);
        ui.ShadowText(g, Message.Length > 0 ? Message : "Paralar oyun içinde toplanır", ui.Text, 622);
    }

    public static CosmeticKind TabOf(UiAction action) => action switch
    {
        UiAction.TabMaps => CosmeticKind.Map,
        UiAction.TabPipes => CosmeticKind.Pipe,
        _ => CosmeticKind.Bird
    };

    public void Dispose()
    {
        _previewBird.Dispose();
        _brush.Dispose();
        foreach (PipeSkin skin in _pipeSkins.Values) skin.Dispose();
    }

    private UiButton[] BuildButtons()
    {
        var cards = Catalog.ItemsOf(Tab).Select((item, i) => new UiButton(
            UiAction.Item, item.Name,
            new RectangleF(30 + i % 2 * 216, 184 + i / 2 * 138, 204, 128), item));
        return Tabs.Concat(cards).Append(Back).ToArray();
    }

    private void DrawCard(Graphics g, UiPainter ui, UiButton card, PointF pointer)
    {
        Cosmetic item = card.Item!;
        RectangleF r = card.Bounds;
        bool equipped = _engine.Profile.IsEquipped(item);

        ui.Panel(g, r, equipped || r.Contains(pointer));
        DrawPreview(g, item, new RectangleF(r.X + 10, r.Y + 8, r.Width - 20, 62));
        ui.Label(g, item.Name, ui.Text, new RectangleF(r.X, r.Y + 72, r.Width, 24));

        var status = new RectangleF(r.X, r.Y + 98, r.Width, 24);
        if (equipped) ui.Label(g, "✔ Seçili", ui.Small, status, accent: true);
        else if (_engine.Profile.Owns(item)) ui.Label(g, "Seçmek için tıkla", ui.Small, status);
        else ui.CoinCounter(g, item.Price, status, dark: true);
    }

    private void DrawPreview(Graphics g, Cosmetic item, RectangleF area)
    {
        var saved = g.Save();
        g.SetClip(area, System.Drawing.Drawing2D.CombineMode.Intersect);

        switch (item)
        {
            case BirdSkin bird:
                Fill(g, Color.FromArgb(150, 210, 235), area);
                _previewBird.Skin = bird;
                _previewBird.Reset(area.X + area.Width / 2 + 4, area.Y + area.Height / 2 + 3);
                _previewBird.Render(g);
                break;

            case MapTheme map when map.Id == Catalog.TourMapId:
                // Tur: tüm haritalardan birer dilim.
                float slice = area.Width / Catalog.Maps.Count;
                for (int i = 0; i < Catalog.Maps.Count; i++)
                    DrawMapSwatch(g, Catalog.Maps[i], new RectangleF(area.X + i * slice, area.Y, slice + 1, area.Height));
                break;

            case MapTheme map:
                DrawMapSwatch(g, map, area);
                break;

            case PipeStyle style:
                Fill(g, Color.FromArgb(150, 210, 235), area);
                if (!_pipeSkins.TryGetValue(style.Id, out PipeSkin? skin))
                    _pipeSkins[style.Id] = skin = new PipeSkin(style);
                g.TranslateTransform(area.X + area.Width / 2 - PipeObstacle.PipeWidth * 0.3f, area.Y);
                g.ScaleTransform(0.6f, 0.6f);
                skin.Draw(g, 52, 64);
                break;
        }

        g.Restore(saved);
    }

    private void DrawMapSwatch(Graphics g, MapTheme map, RectangleF area)
    {
        Fill(g, map.SkyTop, new RectangleF(area.X, area.Y, area.Width, area.Height * 0.35f));
        Fill(g, map.SkyBottom, new RectangleF(area.X, area.Y + area.Height * 0.35f, area.Width, area.Height * 0.65f));
        for (int i = 0; i * 26 < area.Width; i++)
        {
            float height = 18 + i * 7 % 4 * 7;
            float x = area.X + i * 26;
            _brush.Color = map.NearLayer;
            if (map.Scenery == Scenery.City) g.FillRectangle(_brush, x, area.Bottom - 12 - height, 22, height);
            else g.FillPolygon(_brush, new PointF[]
                { new(x - 6, area.Bottom - 12), new(x + 13, area.Bottom - 12 - height), new(x + 32, area.Bottom - 12) });
        }

        Fill(g, map.GrassDark, new RectangleF(area.X, area.Bottom - 12, area.Width, 6));
        Fill(g, map.Soil, new RectangleF(area.X, area.Bottom - 6, area.Width, 6));
    }

    private void Fill(Graphics g, Color color, RectangleF area)
    {
        _brush.Color = color;
        g.FillRectangle(_brush, area);
    }
}
