using FlappyBird.Models;

namespace FlappyBird.Engine;

/// <summary>Skor saklama sözleşmesi; motor verinin nerede tutulduğunu bilmez.</summary>
public interface IScoreRepository
{
    /// <summary>En iyi skorlar, büyükten küçüğe.</summary>
    IReadOnlyList<ScoreEntry> TopScores { get; }

    /// <summary>Son dosya işleminde hata olduysa kullanıcıya gösterilecek açıklama.</summary>
    string? LastError { get; }

    /// <returns>Tabloya girdiyse sırası (0 tabanlı), girmediyse -1.</returns>
    int TryAdd(ScoreEntry entry);
}

/// <summary>En iyi 5 skoru <c>highscores.json</c> dosyasında saklar.</summary>
public sealed class ScoreRepository : IScoreRepository
{
    public const int MaxEntries = 5;

    private readonly JsonFile<List<ScoreEntry?>> _file;
    private readonly List<ScoreEntry> _scores = new();

    public ScoreRepository(string path)
    {
        _file = new JsonFile<List<ScoreEntry?>>(path);
        _scores.AddRange((_file.Read() ?? new())
            .OfType<ScoreEntry>()
            .Where(s => s.Score > 0 && Enum.IsDefined(s.Difficulty))
            .OrderByDescending(s => s.Score)
            .Take(MaxEntries));
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YMH219-FlappyBird", "highscores.json");

    public IReadOnlyList<ScoreEntry> TopScores => _scores;

    public string? LastError => _file.LastError;

    public int TryAdd(ScoreEntry entry)
    {
        if (entry.Score <= 0) return -1;

        // Eşit skorda eski kayıt üstte kalır.
        int index = _scores.FindIndex(s => entry.Score > s.Score);
        if (index < 0) index = _scores.Count;
        if (index >= MaxEntries) return -1;

        _scores.Insert(index, entry);
        if (_scores.Count > MaxEntries) _scores.RemoveAt(MaxEntries);
        _file.Write(_scores.Cast<ScoreEntry?>().ToList());
        return index;
    }
}
