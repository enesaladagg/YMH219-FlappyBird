using FlappyBird.Models;

namespace FlappyBird.Engine;

/// <summary>
/// Oyunun kuralları ve durum makinesi. WinForms'tan habersizdir; bu sayede
/// pencere açmadan test edilebilir.
///
/// Menu ⇄ Shop
/// Menu → Ready → Playing ⇄ Paused
///                   ↓ çarpışma
///                 Dying → GameOver → Ready / Menu
/// </summary>
public sealed class GameEngine : IDisposable
{
    public const int PipeCount = 4;
    public const int PickupCapacity = 20;
    public const float BirdStartX = 130f;
    public const float BirdStartY = 300f;
    public const float SlowFactor = 0.65f;

    private const float MaxFrameTime = 0.1f;        // pencere takılırsa dev sıçramayı önler
    private const float MaxStep = 1f / 120f;        // çarpışma kaçırmamak için alt adım
    private const float FirstPipeX = World.Width + 160f;
    private const float GapMargin = 55f;
    private const float MinDyingTime = 0.55f;
    private const float MenuScrollSpeed = 60f;
    public const float MagnetRange = 170f;
    private const float MagnetPull = 520f;
    private const int PipesPerPowerUp = 6;

    private readonly IScoreRepository _scores;
    private readonly IProfileRepository _profiles;
    private readonly Random _random;
    private readonly Random _itemRandom;            // eşyalar boru dizilişini etkilemesin
    private readonly PipeObstacle[] _pipes = new PipeObstacle[PipeCount];
    private readonly Pickup[] _pickups = new Pickup[PickupCapacity];
    private PipeSkin _pipeSkin;
    private GameState _stateBeforePause;
    private float _lastGapCenter;
    private int _pipesUntilPowerUp;

    public GameEngine(IScoreRepository scores, IProfileRepository profiles, int? seed = null)
    {
        _scores = scores;
        _profiles = profiles;
        _random = seed is null ? new Random() : new Random(seed.Value);
        _itemRandom = seed is null ? new Random() : new Random(seed.Value * 31 + 7);
        _pipeSkin = new PipeSkin(Catalog.Pipes[0]);
        for (int i = 0; i < PipeCount; i++) _pipes[i] = new PipeObstacle();
        for (int i = 0; i < PickupCapacity; i++) _pickups[i] = new Pickup();
        SelectedDifficulty = Difficulty.Normal;
        ApplyCosmetics();
        ResetWorld();
        PlaceBirdForMenu();
    }

    // Olaylar: ses gibi yan etkiler motorun dışında kalır (Observer deseni).
    public event EventHandler? Flapped;
    public event EventHandler? Scored;
    public event EventHandler? Crashed;
    public event EventHandler? CoinCollected;
    public event EventHandler? PowerUpCollected;
    public event EventHandler? ShieldBroken;

    public PlayerBird Bird { get; } = new();
    public ParallaxBackground Background { get; } = new();
    public Ground Ground { get; } = new();
    public ParticleSystem Particles { get; } = new();
    public PowerUps PowerUps { get; } = new();
    public IReadOnlyList<PipeObstacle> Pipes => _pipes;
    public IReadOnlyList<Pickup> Pickups => _pickups;
    public PlayerProfile Profile => _profiles.Profile;

    /// <summary>Para ve güçlendirmeler üretilsin mi? (testlerde kapatılabilir)</summary>
    public bool PickupsEnabled { get; set; } = true;

    public GameState State { get; private set; } = GameState.Menu;
    public Difficulty SelectedDifficulty { get; private set; }
    public DifficultySettings Settings => DifficultySettings.For(SelectedDifficulty);

    public int Score { get; private set; }
    public int RunCoins { get; private set; }
    public int Level => Settings.LevelFor(Score);

    /// <summary>Dünyanın kayma hızı; yavaşlatma güçlendirmesi bunu düşürür.</summary>
    public float Speed => Settings.SpeedFor(Score) * (PowerUps.IsActive(PickupType.Slow) ? SlowFactor : 1f);

    /// <summary>Şu an ekranda olan harita (turda skorla değişir).</summary>
    public MapTheme CurrentMap { get; private set; } = Catalog.Maps[0];

    /// <summary>Turda harita en son ne zaman değişti (geçiş efekti için).</summary>
    public float TimeSinceMapChange { get; private set; } = float.MaxValue;

    /// <summary>Mevcut duruma girildiğinden beri geçen süre (animasyonlar için).</summary>
    public float StateTime { get; private set; }

    /// <summary>Son çarpışmadan beri geçen süre; ekran flaşı ve sarsıntı için.</summary>
    public float TimeSinceCrash { get; private set; } = float.MaxValue;

    /// <summary>Toplam oyun süresi; duraklatınca ilerlemez (görsel efektler için).</summary>
    public float Time { get; private set; }

    /// <summary>Son alınan güçlendirme ve üzerinden geçen süre (ekran yazısı için).</summary>
    public PickupType LastPowerUp { get; private set; }

    public float TimeSincePowerUp { get; private set; } = float.MaxValue;

    /// <summary>Biten turun tablodaki sırası; tabloya girmediyse -1.</summary>
    public int LastRank { get; private set; } = -1;

    public bool IsNewRecord => LastRank == 0;
    public IReadOnlyList<ScoreEntry> TopScores => _scores.TopScores;
    public string? StorageError => _scores.LastError ?? _profiles.LastError;
    public int BestScore => _scores.TopScores.Count > 0 ? _scores.TopScores[0].Score : 0;

    /// <summary>Zorluk yalnızca menüde veya tur bittiğinde değiştirilebilir.</summary>
    public void SelectDifficulty(Difficulty difficulty)
    {
        if (State is not (GameState.Menu or GameState.GameOver)) return;
        SelectedDifficulty = difficulty;
        ApplySettings();
    }

    public void StartNewGame()
    {
        if (State == GameState.Shop) return;
        SaveEarnings();
        ResetWorld();
        ChangeState(GameState.Ready);
    }

    public void ReturnToMenu()
    {
        SaveEarnings();
        ResetWorld();
        PlaceBirdForMenu();
        ChangeState(GameState.Menu);
    }

    public void OpenShop()
    {
        if (State == GameState.Menu) ChangeState(GameState.Shop);
    }

    public void CloseShop()
    {
        if (State == GameState.Shop) ChangeState(GameState.Menu);
    }

    /// <summary>Sahip olunan görünümü kuşanır; sahip olunmayanı parası yetiyorsa satın alır.</summary>
    /// <returns>Görünüm kuşanıldıysa true; para yetmediyse false.</returns>
    public bool SelectCosmetic(Cosmetic item)
    {
        if (State != GameState.Shop) return false;
        if (!Profile.Owns(item) && !Profile.TryBuy(item)) return false;

        Profile.Equip(item);
        _profiles.Save();
        ApplyCosmetics();
        return true;
    }

    public void Flap()
    {
        if (State == GameState.Ready) ChangeState(GameState.Playing);
        if (State != GameState.Playing) return;

        Bird.Flap();
        Particles.EmitFlap(Bird.Center);
        Flapped?.Invoke(this, EventArgs.Empty);
    }

    public void TogglePause()
    {
        if (State == GameState.Paused)
        {
            ChangeState(_stateBeforePause);
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        if (State is not (GameState.Playing or GameState.Ready)) return;
        _stateBeforePause = State;
        ChangeState(GameState.Paused);
    }

    /// <summary>Kazanılan paraları diske yazar (tur sonunda ve pencere kapanırken).</summary>
    public void SaveEarnings()
    {
        if (RunCoins > 0) _profiles.Save();
    }

    /// <summary>Oyunu gerçek geçen süre (Δt) kadar ilerletir.</summary>
    public void Update(float deltaTime)
    {
        if (State == GameState.Paused || deltaTime <= 0) return;

        deltaTime = Math.Min(deltaTime, MaxFrameTime);
        int steps = (int)MathF.Ceiling(deltaTime / MaxStep);
        float step = deltaTime / steps;
        for (int i = 0; i < steps; i++) Step(step);
    }

    /// <summary>Dünyayı arkadan öne doğru çizer.</summary>
    /// <param name="behindBird">Kuşun hemen altına çizilecek ek efektler.</param>
    public void RenderWorld(Graphics g, Action<Graphics>? behindBird = null)
    {
        Background.Render(g);
        if (State != GameState.Shop)
        {
            foreach (PipeObstacle pipe in _pipes) pipe.Render(g);
            foreach (Pickup pickup in _pickups) pickup.Render(g);
        }

        Ground.Render(g);
        if (State == GameState.Shop) return;
        behindBird?.Invoke(g);
        Bird.Render(g);
        Particles.Render(g);
    }

    public void Dispose()
    {
        SaveEarnings();
        Bird.Dispose();
        Background.Dispose();
        Ground.Dispose();
        Particles.Dispose();
        _pipeSkin.Dispose();
        foreach (PipeObstacle pipe in _pipes) pipe.Dispose();
        foreach (Pickup pickup in _pickups) pickup.Dispose();
    }

    private void Step(float dt)
    {
        StateTime += dt;
        Time += dt;
        if (TimeSincePowerUp < float.MaxValue) TimeSincePowerUp += dt;
        if (TimeSinceCrash < float.MaxValue) TimeSinceCrash += dt;
        if (TimeSinceMapChange < float.MaxValue) TimeSinceMapChange += dt;

        bool worldMoves = State is GameState.Menu or GameState.Shop or GameState.Ready or GameState.Playing;
        float scroll = !worldMoves ? 0 : State is GameState.Menu or GameState.Shop ? MenuScrollSpeed : Speed;
        Background.ScrollSpeed = scroll;
        Ground.ScrollSpeed = scroll;

        Background.Update(dt);
        Ground.Update(dt);
        Particles.Update(dt);
        Bird.Update(dt);
        foreach (Pickup pickup in _pickups) pickup.Update(dt);

        if (State == GameState.Playing) UpdatePlaying(dt);
        else if (State == GameState.Dying && Bird.IsOnGround && StateTime >= MinDyingTime)
            ChangeState(GameState.GameOver);
    }

    private void UpdatePlaying(float dt)
    {
        PowerUps.Update(dt);
        Bird.IsShrunk = PowerUps.IsActive(PickupType.Shrink);

        foreach (PipeObstacle pipe in _pipes)
        {
            pipe.Speed = Speed;
            pipe.Update(dt);

            if (pipe.IsOffScreen) Recycle(pipe);

            if (pipe.CollidesWith(Bird) && !TryAbsorbHit()) return;

            if (!pipe.IsScored && pipe.CenterX <= Bird.Center.X)
            {
                pipe.IsScored = true;
                Score++;
                Scored?.Invoke(this, EventArgs.Empty);
                UpdateTour();
            }
        }

        UpdatePickups(dt);

        if (Bird.IsOnGround)
        {
            // Kalkan zeminden sektirir; dokunulmazlık sürerken de kuş yerden kalkar.
            if (TryAbsorbHit()) Bird.Flap();
        }
    }

    /// <summary>Çarpışmayı kalkan karşılayabiliyorsa true, karşılayamıyorsa oyunu bitirip false.</summary>
    private bool TryAbsorbHit()
    {
        if (PowerUps.Invulnerability > 0) return true;

        if (PowerUps.IsActive(PickupType.Shield))
        {
            PowerUps.BreakShield();
            Particles.EmitExplosion(Bird.Center);
            ShieldBroken?.Invoke(this, EventArgs.Empty);
            return true;
        }

        Crash();
        return false;
    }

    private void UpdatePickups(float dt)
    {
        bool magnet = PowerUps.IsActive(PickupType.Magnet);
        foreach (Pickup pickup in _pickups)
        {
            if (!pickup.IsActive) continue;

            pickup.MoveBy(-Speed * dt, 0);
            float dx = Bird.Center.X - pickup.Center.X;
            float dy = Bird.Center.Y - pickup.Center.Y;
            float distance = MathF.Sqrt(dx * dx + dy * dy);

            if (magnet && pickup.Type == PickupType.Coin && distance < MagnetRange && distance > 1f)
            {
                float move = Math.Min(distance, MagnetPull * dt);
                pickup.MoveBy(dx / distance * move, dy / distance * move);
            }

            if (distance < Bird.Radius + pickup.Radius) Collect(pickup);
            else if (pickup.Center.X < -40) pickup.Deactivate();
        }
    }

    private void Collect(Pickup pickup)
    {
        pickup.Deactivate();
        Particles.EmitSparkle(pickup.Center);

        if (pickup.Type == PickupType.Coin)
        {
            RunCoins++;
            Profile.Coins++;
            CoinCollected?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            PowerUps.Activate(pickup.Type);
            LastPowerUp = pickup.Type;
            TimeSincePowerUp = 0;
            PowerUpCollected?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Crash()
    {
        Bird.Kill();
        PowerUps.Clear();
        Particles.EmitExplosion(Bird.Center);
        TimeSinceCrash = 0;

        // Skor ve paralar çarpışma anında kaydedilir; animasyonda kapatılsa da kaybolmaz.
        LastRank = _scores.TryAdd(new ScoreEntry(Score, SelectedDifficulty, DateTime.Now));
        SaveEarnings();

        ChangeState(GameState.Dying);
        Crashed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ekrandan çıkan boruyu en sağdaki borunun arkasına taşır.</summary>
    private void Recycle(PipeObstacle pipe)
    {
        float rightmost = _pipes.Max(p => p.X);
        PlacePipe(pipe, rightmost + Settings.PipeSpacing);
    }

    private void PlacePipe(PipeObstacle pipe, float x)
    {
        float previousGap = _lastGapCenter;
        pipe.Reset(x, NextGapCenter(), Settings.PipeGap);
        if (PickupsEnabled) SpawnPickups(pipe, previousGap);
    }

    /// <summary>
    /// Boruyla birlikte eşya yerleştirir: ya boşluğun ortasına güçlendirme / para,
    /// ya da önceki boruyla arasındaki açık alana üçlü para dizisi.
    /// </summary>
    private void SpawnPickups(PipeObstacle pipe, float previousGap)
    {
        if (--_pipesUntilPowerUp <= 0)
        {
            _pipesUntilPowerUp = PipesPerPowerUp;
            var type = (PickupType)_itemRandom.Next((int)PickupType.Shield, (int)PickupType.Shrink + 1);
            Spawn(type, pipe.CenterX, pipe.GapCenterY);
            return;
        }

        if (_itemRandom.Next(100) < 55) Spawn(PickupType.Coin, pipe.CenterX, pipe.GapCenterY);

        if (_itemRandom.Next(100) < 30)
        {
            // İki borunun tam ortasındaki boş alan; yükseklik iki boşluğun arası.
            float middle = pipe.CenterX - Settings.PipeSpacing / 2;
            float y = (previousGap + pipe.GapCenterY) / 2;
            for (int i = -1; i <= 1; i++) Spawn(PickupType.Coin, middle + i * 34, y);
        }
    }

    private void Spawn(PickupType type, float x, float y)
    {
        Pickup? free = Array.Find(_pickups, p => !p.IsActive);
        free?.Spawn(type, x, y);
    }

    private float NextGapCenter()
    {
        float half = Settings.PipeGap / 2;
        float min = GapMargin + half;
        float max = World.FloorY - GapMargin - half;

        // Ardışık boşluklar arasındaki fark sınırlanır: her boru geçilebilir kalır.
        min = Math.Max(min, _lastGapCenter - Settings.MaxGapShift);
        max = Math.Min(max, _lastGapCenter + Settings.MaxGapShift);

        _lastGapCenter = min + (float)_random.NextDouble() * (max - min);
        return _lastGapCenter;
    }

    private void ResetWorld()
    {
        Score = 0;
        RunCoins = 0;
        LastRank = -1;
        TimeSinceCrash = float.MaxValue;
        TimeSinceMapChange = float.MaxValue;
        TimeSincePowerUp = float.MaxValue;
        PowerUps.Clear();
        Particles.Clear();
        ApplySettings();
        Bird.Reset(BirdStartX, BirdStartY);
        if (Profile.Map == Catalog.TourMapId) SetMap(Catalog.Maps[0]);

        foreach (Pickup pickup in _pickups) pickup.Deactivate();
        _pipesUntilPowerUp = PipesPerPowerUp;
        _lastGapCenter = BirdStartY;
        for (int i = 0; i < PipeCount; i++)
            PlacePipe(_pipes[i], FirstPipeX + i * Settings.PipeSpacing);
    }

    private void ApplyCosmetics()
    {
        Bird.Skin = Catalog.Birds.First(b => b.Id == Profile.Bird);
        SetMap(Catalog.Maps.FirstOrDefault(m => m.Id == Profile.Map) ?? Catalog.Maps[0]);

        PipeStyle style = Catalog.Pipes.First(p => p.Id == Profile.Pipe);
        if (_pipeSkin.Style != style)
        {
            _pipeSkin.Dispose();
            _pipeSkin = new PipeSkin(style);
        }

        foreach (PipeObstacle pipe in _pipes) pipe.Skin = _pipeSkin;
    }

    private void UpdateTour()
    {
        if (Profile.Map != Catalog.TourMapId || Score % Catalog.TourStageScore != 0) return;
        SetMap(Catalog.Maps[Score / Catalog.TourStageScore % Catalog.Maps.Count]);
        TimeSinceMapChange = 0;
    }

    private void SetMap(MapTheme map)
    {
        CurrentMap = map;
        Background.Theme = map;
        Ground.Theme = map;
    }

    // Menüde kuş başlığın altında, ortada salınır.
    private void PlaceBirdForMenu() => Bird.Reset(World.Width / 2, 228f);

    private void ApplySettings()
    {
        Bird.Gravity = Settings.Gravity;
        Bird.FlapVelocity = Settings.FlapVelocity;
        Bird.MaxFallSpeed = Settings.MaxFallSpeed;
    }

    private void ChangeState(GameState state)
    {
        State = state;
        StateTime = 0;
    }
}
