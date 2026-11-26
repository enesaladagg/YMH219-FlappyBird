namespace FlappyBird.Models;

/// <summary>
/// Oyundaki her varlığın ortak atası. Oyun döngüsü yalnızca bu sözleşmeyi bilir:
/// önce <see cref="Update"/> ile durum ilerletilir, sonra <see cref="Render"/> ile çizilir.
/// GDI+ nesnesi tutan alt sınıflar <see cref="Dispose(bool)"/> metodunu ezer.
/// </summary>
public abstract class GameEntity : IDisposable
{
    private bool _disposed;

    /// <summary>Varlığın dünya koordinatlarındaki sınır kutusu.</summary>
    public RectangleF Bounds { get; protected set; }

    /// <param name="deltaTime">Son güncellemeden bu yana geçen süre (saniye).</param>
    public abstract void Update(float deltaTime);

    public abstract void Render(Graphics g);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
    }
}
