namespace FlappyBird.Models;

public enum CosmeticKind
{
    Bird,
    Map,
    Pipe
}

/// <summary>Mağazada satılan her görünümün ortak bilgileri.</summary>
public abstract record Cosmetic(string Id, string Name, int Price)
{
    public abstract CosmeticKind Kind { get; }
}

public enum BirdFeature
{
    None,
    Crest,
    Ears,
    LongTail,
    Mask
}

/// <summary>Karakterler yalnızca görünüşte farklıdır; skor tablosu adil kalır.</summary>
public sealed record BirdSkin(
    string Id, string Name, int Price,
    Color Body, Color Belly, Color Wing, Color Beak, Color Outline, BirdFeature Feature)
    : Cosmetic(Id, Name, Price)
{
    public override CosmeticKind Kind => CosmeticKind.Bird;
}

public enum Scenery
{
    City,
    Desert,
    Mountains
}

public sealed record MapTheme(
    string Id, string Name, int Price,
    Color SkyTop, Color SkyBottom, Color FarLayer, Color NearLayer, Color Window, Color Bush,
    Color Cloud, Color Soil, Color GrassLight, Color GrassDark,
    Scenery Scenery, bool HasStars, bool HasSnow)
    : Cosmetic(Id, Name, Price)
{
    public override CosmeticKind Kind => CosmeticKind.Map;
}

public enum PipePattern
{
    Smooth,
    Bricks,
    Bamboo,
    Crystal
}

public sealed record PipeStyle(
    string Id, string Name, int Price,
    Color Light, Color Mid, Color Dark, Color Edge, PipePattern Pattern)
    : Cosmetic(Id, Name, Price)
{
    public override CosmeticKind Kind => CosmeticKind.Pipe;
}

/// <summary>Oyundaki tüm görünümlerin listesi. Yeni içerik eklemek için yalnızca burası değişir.</summary>
public static class Catalog
{
    /// <summary>Belirli bir harita yerine, skor ilerledikçe haritaları sırayla gezen seçenek.</summary>
    public const string TourMapId = "map.tour";

    public const int TourStageScore = 10;

    public static IReadOnlyList<BirdSkin> Birds { get; } = new BirdSkin[]
    {
        new("bird.classic", "Sarı Kuş", 0, Rgb(255, 205, 40), Rgb(255, 238, 160), Rgb(255, 245, 205),
            Rgb(240, 100, 40), Rgb(90, 55, 20), BirdFeature.None),
        new("bird.red", "Kardinal", 30, Rgb(224, 62, 52), Rgb(255, 160, 140), Rgb(180, 40, 40),
            Rgb(250, 170, 40), Rgb(80, 20, 20), BirdFeature.Crest),
        new("bird.blue", "Mavi Alakarga", 60, Rgb(70, 140, 230), Rgb(215, 235, 255), Rgb(40, 95, 185),
            Rgb(70, 70, 80), Rgb(20, 40, 85), BirdFeature.Crest),
        new("bird.parrot", "Papağan", 90, Rgb(60, 185, 80), Rgb(250, 225, 80), Rgb(40, 125, 215),
            Rgb(235, 75, 45), Rgb(20, 70, 35), BirdFeature.LongTail),
        new("bird.owl", "Baykuş", 120, Rgb(150, 108, 74), Rgb(225, 200, 165), Rgb(112, 78, 52),
            Rgb(240, 180, 50), Rgb(60, 38, 22), BirdFeature.Ears),
        new("bird.ninja", "Ninja", 180, Rgb(62, 62, 78), Rgb(110, 110, 130), Rgb(40, 40, 52),
            Rgb(235, 150, 45), Rgb(12, 12, 18), BirdFeature.Mask)
    };

    public static IReadOnlyList<MapTheme> Maps { get; } = new MapTheme[]
    {
        new("map.day", "Gündüz Şehri", 0,
            Rgb(78, 180, 225), Rgb(205, 240, 235), Rgb(150, 196, 214), Rgb(112, 170, 188),
            Argb(170, 235, 248, 250), Rgb(116, 196, 108), Argb(215, 255, 255, 255),
            Rgb(222, 210, 142), Rgb(150, 222, 80), Rgb(112, 188, 52), Scenery.City, false, false),
        new("map.sunset", "Gün Batımı", 40,
            Rgb(95, 72, 150), Rgb(255, 170, 110), Rgb(170, 100, 130), Rgb(112, 68, 112),
            Argb(220, 255, 214, 120), Rgb(96, 100, 92), Argb(170, 255, 205, 190),
            Rgb(205, 150, 110), Rgb(190, 170, 70), Rgb(145, 128, 55), Scenery.City, false, false),
        new("map.night", "Yıldızlı Gece", 70,
            Rgb(10, 16, 48), Rgb(52, 62, 112), Rgb(36, 46, 86), Rgb(22, 30, 62),
            Argb(235, 255, 220, 105), Rgb(28, 66, 66), Argb(60, 200, 210, 255),
            Rgb(88, 82, 106), Rgb(62, 128, 102), Rgb(44, 96, 80), Scenery.City, true, false),
        new("map.desert", "Çöl", 100,
            Rgb(110, 190, 225), Rgb(252, 230, 180), Rgb(226, 184, 124), Rgb(206, 154, 94),
            Argb(0, 0, 0, 0), Rgb(96, 142, 76), Argb(160, 255, 250, 235),
            Rgb(232, 196, 128), Rgb(245, 214, 140), Rgb(218, 176, 100), Scenery.Desert, false, false),
        new("map.winter", "Karlı Dağlar", 130,
            Rgb(128, 164, 200), Rgb(226, 238, 248), Rgb(164, 186, 212), Rgb(116, 144, 178),
            Argb(0, 0, 0, 0), Rgb(70, 112, 110), Argb(230, 255, 255, 255),
            Rgb(196, 214, 232), Rgb(255, 255, 255), Rgb(212, 230, 244), Scenery.Mountains, false, true)
    };

    /// <summary>Tur seçeneğinin mağazadaki kartı (kendi renkleri yoktur).</summary>
    public static MapTheme Tour { get; } = Maps[0] with { Id = TourMapId, Name = "Dünya Turu", Price = 50 };

    public static IReadOnlyList<PipeStyle> Pipes { get; } = new PipeStyle[]
    {
        new("pipe.green", "Klasik Boru", 0, Rgb(160, 225, 80), Rgb(110, 185, 48), Rgb(60, 112, 30),
            Rgb(45, 80, 25), PipePattern.Smooth),
        new("pipe.brick", "Tuğla Kule", 25, Rgb(214, 112, 76), Rgb(184, 82, 56), Rgb(126, 52, 38),
            Rgb(84, 36, 26), PipePattern.Bricks),
        new("pipe.bamboo", "Bambu", 50, Rgb(224, 212, 112), Rgb(182, 172, 70), Rgb(122, 116, 40),
            Rgb(84, 80, 28), PipePattern.Bamboo),
        new("pipe.ice", "Buz Kristali", 80, Rgb(224, 248, 255), Rgb(140, 208, 240), Rgb(72, 138, 196),
            Rgb(46, 96, 148), PipePattern.Crystal),
        new("pipe.gold", "Altın Sütun", 150, Rgb(255, 238, 140), Rgb(240, 188, 40), Rgb(170, 120, 20),
            Rgb(110, 76, 14), PipePattern.Smooth)
    };

    /// <summary>Mağaza sekmesinde gösterilecek liste.</summary>
    public static IReadOnlyList<Cosmetic> ItemsOf(CosmeticKind kind) => kind switch
    {
        CosmeticKind.Bird => Birds,
        CosmeticKind.Map => Maps.Cast<Cosmetic>().Append(Tour).ToArray(),
        _ => Pipes
    };

    public static Cosmetic? Find(string id) =>
        ItemsOf(CosmeticKind.Bird)
            .Concat(ItemsOf(CosmeticKind.Map))
            .Concat(ItemsOf(CosmeticKind.Pipe))
            .FirstOrDefault(item => item.Id == id);

    private static Color Rgb(int r, int g, int b) => Color.FromArgb(r, g, b);
    private static Color Argb(int a, int r, int g, int b) => Color.FromArgb(a, r, g, b);
}
