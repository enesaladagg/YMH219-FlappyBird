using FlappyBird.Models;

namespace FlappyBird.Engine;

public interface IProfileRepository
{
    PlayerProfile Profile { get; }
    string? LastError { get; }
    void Save();
}

/// <summary>Cüzdan ve mağaza durumunu <c>profile.json</c> dosyasında saklar.</summary>
public sealed class ProfileRepository : IProfileRepository
{
    private readonly JsonFile<PlayerProfile> _file;

    public ProfileRepository(string path)
    {
        _file = new JsonFile<PlayerProfile>(path);
        Profile = _file.Read() ?? new PlayerProfile();
        Profile.Sanitize();
    }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "YMH219-FlappyBird", "profile.json");

    public PlayerProfile Profile { get; }

    public string? LastError => _file.LastError;

    public void Save() => _file.Write(Profile);
}
