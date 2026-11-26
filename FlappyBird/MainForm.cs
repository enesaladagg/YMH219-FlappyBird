using System.Diagnostics;
using FlappyBird.Engine;
using FlappyBird.Models;
using FlappyBird.UI;

namespace FlappyBird;

/// <summary>
/// Pencere katmanı: oyun döngüsü ve girdi olayları. Kurallar <see cref="GameEngine"/>,
/// çizim <see cref="GameRenderer"/> içindedir.
/// </summary>
public partial class MainForm : Form
{
    private readonly GameEngine _engine;
    private readonly GameRenderer _renderer;
    private readonly SoundEffects _sounds = new();
    private readonly Stopwatch _clock = new();
    private readonly HashSet<Keys> _heldKeys = new();

    private long _lastTicks;
    private float _fpsTime;
    private int _fpsFrames;

    public MainForm(GameEngine engine)
    {
        InitializeComponent();

        _engine = engine;
        _renderer = new GameRenderer(engine);
        gamePanel.Renderer = _renderer;

        _engine.Flapped += (_, _) => _sounds.PlayFlap();
        _engine.Scored += (_, _) => _sounds.PlayScore();
        _engine.Crashed += (_, _) => _sounds.PlayCrash();
        _engine.CoinCollected += (_, _) => _sounds.PlayCoin();
        _engine.PowerUpCollected += (_, _) => _sounds.PlayPowerUp();
        _engine.ShieldBroken += (_, _) => _sounds.PlayShieldBreak();
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        FitWindowToScreen();
        _clock.Start();
        gameTimer.Start();
    }

    private void MainForm_Shown(object sender, EventArgs e) => gamePanel.Focus();

    /// <summary>Oyun döngüsü: Timer tetikler, süreyi Stopwatch ölçer (Δt).</summary>
    private void gameTimer_Tick(object sender, EventArgs e)
    {
        long now = _clock.ElapsedTicks;
        float deltaTime = (now - _lastTicks) / (float)Stopwatch.Frequency;
        _lastTicks = now;

        _engine.Update(deltaTime);
        MeasureFps(deltaTime);
        gamePanel.Invalidate();
    }

    private void gamePanel_KeyDown(object sender, KeyEventArgs e)
    {
        e.Handled = true;
        e.SuppressKeyPress = true;

        // Basılı tutulan tuşun otomatik tekrarı yeni zıplama sayılmaz.
        if (!_heldKeys.Add(e.KeyCode)) return;

        if (_engine.State == GameState.Shop)
        {
            HandleShopKey(e.KeyCode);
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.S:
                OpenShop();
                break;

            case Keys.Space:
            case Keys.Up:
                if (_engine.State == GameState.Menu) _engine.StartNewGame();
                else if (_engine.State == GameState.GameOver) TryRestart();
                else _engine.Flap();
                break;

            case Keys.Enter:
                if (_engine.State == GameState.Menu) _engine.StartNewGame();
                else if (_engine.State == GameState.GameOver) TryRestart();
                else if (_engine.State == GameState.Paused) _engine.TogglePause();
                break;

            case Keys.P:
                _engine.TogglePause();
                break;

            case Keys.R:
                if (_engine.State is GameState.Paused or GameState.GameOver) _engine.StartNewGame();
                break;

            case Keys.Escape:
                if (_engine.State is GameState.Playing) _engine.Pause();
                else if (_engine.State is not (GameState.Menu or GameState.Dying)) _engine.ReturnToMenu();
                break;

            case Keys.D1 or Keys.NumPad1: _engine.SelectDifficulty(Difficulty.Easy); break;
            case Keys.D2 or Keys.NumPad2: _engine.SelectDifficulty(Difficulty.Normal); break;
            case Keys.D3 or Keys.NumPad3: _engine.SelectDifficulty(Difficulty.Hard); break;
            case Keys.Left: ShiftDifficulty(-1); break;
            case Keys.Right: ShiftDifficulty(+1); break;

            case Keys.M:
                ToggleMute();
                break;

            case Keys.F3:
                _renderer.ShowDebug = !_renderer.ShowDebug;
                break;
        }
    }

    private void gamePanel_KeyUp(object sender, KeyEventArgs e) => _heldKeys.Remove(e.KeyCode);

    private void gamePanel_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;

        UiButton? button = _renderer.HitTest(_renderer.ToWorld(e.Location));
        if (button is not null) Execute(button);
        else if (_engine.State is GameState.Ready or GameState.Playing) _engine.Flap();
    }

    private void gamePanel_MouseMove(object sender, MouseEventArgs e)
    {
        _renderer.Pointer = _renderer.ToWorld(e.Location);
        gamePanel.Cursor = _renderer.HitTest(_renderer.Pointer) is null ? Cursors.Default : Cursors.Hand;
    }

    /// <summary>Başka pencereye geçilirse oyun kendiliğinden duraklar.</summary>
    private void MainForm_Deactivate(object sender, EventArgs e)
    {
        _heldKeys.Clear();
        _engine.Pause();
    }

    private void MainForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        gameTimer.Stop();
        gamePanel.Renderer = null;
        _renderer.Dispose();
        _sounds.Dispose();
        _engine.Dispose();
    }

    private void HandleShopKey(Keys key)
    {
        switch (key)
        {
            case Keys.Escape or Keys.S: _engine.CloseShop(); break;
            case Keys.Left: _renderer.ShopTab = (CosmeticKind)Math.Max(0, (int)_renderer.ShopTab - 1); break;
            case Keys.Right: _renderer.ShopTab = (CosmeticKind)Math.Min(2, (int)_renderer.ShopTab + 1); break;
            case Keys.M: ToggleMute(); break;
        }
    }

    private void OpenShop()
    {
        _engine.OpenShop();
        _renderer.ShopMessage = "";
    }

    private void ToggleMute()
    {
        _sounds.Muted = !_sounds.Muted;
        _renderer.Muted = _sounds.Muted;
    }

    private void BuyOrEquip(Cosmetic item)
    {
        bool owned = _engine.Profile.Owns(item);
        if (_engine.SelectCosmetic(item))
        {
            _renderer.ShopMessage = owned ? $"{item.Name} seçildi" : $"{item.Name} satın alındı!";
            _sounds.PlayPowerUp();
        }
        else
        {
            _renderer.ShopMessage = $"{item.Price - _engine.Profile.Coins} para daha gerekli";
        }
    }

    private void Execute(UiButton button)
    {
        switch (button.Action)
        {
            case UiAction.Shop: OpenShop(); break;
            case UiAction.Mute: ToggleMute(); break;
            case UiAction.CloseShop: _engine.CloseShop(); break;
            case UiAction.TabBirds or UiAction.TabMaps or UiAction.TabPipes:
                _renderer.ShopTab = ShopView.TabOf(button.Action);
                break;
            case UiAction.Item: BuyOrEquip(button.Item!); break;
            case UiAction.StartGame:
            case UiAction.Restart: _engine.StartNewGame(); break;
            case UiAction.Menu: _engine.ReturnToMenu(); break;
            case UiAction.Resume: _engine.TogglePause(); break;
            case UiAction.Easy: _engine.SelectDifficulty(Difficulty.Easy); break;
            case UiAction.Normal: _engine.SelectDifficulty(Difficulty.Normal); break;
            case UiAction.Hard: _engine.SelectDifficulty(Difficulty.Hard); break;
        }
    }

    // Zıplamaya devam ederken Game Over ekranı yanlışlıkla geçilmesin.
    private void TryRestart()
    {
        if (_engine.StateTime >= 0.5f) _engine.StartNewGame();
    }

    private void ShiftDifficulty(int direction)
    {
        int next = Math.Clamp((int)_engine.SelectedDifficulty + direction, 0, 2);
        _engine.SelectDifficulty((Difficulty)next);
    }

    private void MeasureFps(float deltaTime)
    {
        _fpsTime += deltaTime;
        _fpsFrames++;
        if (_fpsTime < 0.5f) return;
        _renderer.FramesPerSecond = _fpsFrames / _fpsTime;
        _fpsTime = 0;
        _fpsFrames = 0;
    }

    /// <summary>DPI ölçeğine göre büyütür ama ekranın çalışma alanını taşırmaz.</summary>
    private void FitWindowToScreen()
    {
        Rectangle area = Screen.FromControl(this).WorkingArea;
        int chrome = Height - ClientSize.Height;
        float scale = Math.Min(DeviceDpi / 96f, (area.Height - chrome - 16) / World.Height);

        ClientSize = new Size((int)(World.Width * scale), (int)(World.Height * scale));
        Location = new Point(
            area.Left + (area.Width - Width) / 2,
            area.Top + (area.Height - Height) / 2);
    }
}
