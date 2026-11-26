using System.ComponentModel;

namespace FlappyBird.UI;

/// <summary>
/// Titreşimsiz oyun tuvali. Arka plan ayrıca silinmez, tüm kare bellekteki tampona
/// çizilip tek seferde ekrana basılır.
/// </summary>
public class GamePanel : Panel
{
    private GameRenderer? _renderer;

    public GamePanel()
    {
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);
        TabStop = true;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public GameRenderer? Renderer
    {
        get => _renderer;
        set
        {
            _renderer = value;
            Invalidate();
        }
    }

    /// <summary>Yön tuşları odak gezintisine gitmesin, KeyDown olayına gelsin.</summary>
    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Enter or Keys.Space
        || base.IsInputKey(keyData);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        _renderer?.Draw(e.Graphics, ClientSize);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        Focus();
        base.OnMouseDown(e);
    }
}
