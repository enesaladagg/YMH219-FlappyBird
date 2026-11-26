namespace FlappyBird.Models;

public enum GameState
{
    Menu,
    Shop,
    Ready,
    Playing,
    Paused,
    Dying,
    GameOver
}

public enum Difficulty
{
    Easy,
    Normal,
    Hard
}

public enum Medal
{
    None,
    Bronze,
    Silver,
    Gold,
    Platinum
}

public static class Medals
{
    /// <summary>Orijinal oyundaki eşikler: 10 / 20 / 30 / 40.</summary>
    public static Medal ForScore(int score) => score switch
    {
        >= 40 => Medal.Platinum,
        >= 30 => Medal.Gold,
        >= 20 => Medal.Silver,
        >= 10 => Medal.Bronze,
        _ => Medal.None
    };
}

/// <summary>Bir zorluk seviyesinin tüm ayarları. Değiştirilemez (immutable) kayıt.</summary>
public sealed record DifficultySettings(
    string DisplayName,
    float Gravity,
    float FlapVelocity,
    float MaxFallSpeed,
    float BaseSpeed,
    float SpeedStep,
    float MaxSpeed,
    float PipeGap,
    float PipeSpacing,
    float MaxGapShift)
{
    /// <summary>Kaç puanda bir hız kademesi artar.</summary>
    public const int PointsPerLevel = 5;

    private static readonly DifficultySettings Easy =
        new("Kolay", 1250f, -390f, 540f, 150f, 8f, 215f, 195f, 270f, 170f);

    private static readonly DifficultySettings Normal =
        new("Normal", 1400f, -420f, 600f, 180f, 9f, 250f, 170f, 270f, 170f);

    private static readonly DifficultySettings Hard =
        new("Zor", 1500f, -430f, 640f, 210f, 10f, 280f, 152f, 280f, 150f);

    public static DifficultySettings For(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Easy => Easy,
        Difficulty.Hard => Hard,
        _ => Normal
    };

    public int LevelFor(int score) => 1 + score / PointsPerLevel;

    /// <summary>Skor arttıkça hız kademeli artar, <see cref="MaxSpeed"/> ile sınırlanır.</summary>
    public float SpeedFor(int score) =>
        Math.Min(MaxSpeed, BaseSpeed + SpeedStep * (score / PointsPerLevel));
}
