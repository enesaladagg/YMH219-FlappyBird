using System.Text.Json;
using System.Text.Json.Serialization;

namespace FlappyBird.Engine;

/// <summary>
/// Skor ve profil depolarının ortak dosya işlemleri. Dosya hataları oyunu çökertmez:
/// bozuk dosya <c>.corrupt</c> olarak yedeklenir, yazma geçici dosya üzerinden yapılır.
/// </summary>
internal sealed class JsonFile<T> where T : class
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path;

    public JsonFile(string path) => _path = path;

    public string? LastError { get; private set; }

    /// <returns>Dosya yoksa veya okunamıyorsa null.</returns>
    public T? Read()
    {
        try
        {
            return File.Exists(_path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Options) : null;
        }
        catch (JsonException)
        {
            Quarantine();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastError = "Kayıt dosyası okunamadı.";
        }

        return null;
    }

    public void Write(T value)
    {
        try
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(_path));
            if (directory is not null) Directory.CreateDirectory(directory);

            // Önce geçici dosyaya yaz, sonra yer değiştir: yarım dosya kalmaz.
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(value, Options));
            File.Move(temp, _path, overwrite: true);
            LastError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastError = "Kayıt dosyası yazılamadı.";
        }
    }

    private void Quarantine()
    {
        try
        {
            File.Move(_path, _path + ".corrupt", overwrite: true);
            LastError = "Kayıt dosyası bozuktu; yedeklendi.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LastError = "Kayıt dosyası bozuk ve yedeklenemedi.";
        }
    }
}
