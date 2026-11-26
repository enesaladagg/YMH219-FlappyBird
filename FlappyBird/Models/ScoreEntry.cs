namespace FlappyBird.Models;

/// <summary>Yüksek skor tablosundaki tek bir satır.</summary>
public sealed record ScoreEntry(int Score, Difficulty Difficulty, DateTime Date);
