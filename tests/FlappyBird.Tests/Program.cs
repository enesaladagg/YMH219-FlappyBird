using System.Drawing.Imaging;
using FlappyBird.Engine;
using FlappyBird.Models;
using FlappyBird.UI;

// NuGet gerektirmeyen küçük test koşucusu.
//   dotnet run --project tests/FlappyBird.Tests
//   dotnet run --project tests/FlappyBird.Tests -- --screenshots docs/screenshots

const float Frame = 1f / 60f;
int passed = 0, failed = 0;
string temp = Path.Combine(Path.GetTempPath(), "flappy-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(temp);

void Check(string name, bool condition, string detail = "")
{
    if (condition) passed++;
    else failed++;
    Console.WriteLine($"{(condition ? "GEÇTİ " : "KALDI ")} {name} {detail}");
}

string TempFile() => Path.Combine(temp, Guid.NewGuid().ToString("N") + ".json");

// Fizik ve geçilebilirlik testleri güçlendirmelerden etkilenmesin diye eşyalar kapalıdır.
GameEngine NewEngine(int seed = 1, string? file = null, string? profile = null, bool pickups = false)
{
    var engine = new GameEngine(
        new ScoreRepository(file ?? TempFile()), new ProfileRepository(profile ?? TempFile()), seed)
    {
        PickupsEnabled = pickups
    };
    engine.ReturnToMenu(); // eşya ayarı ilk dizilişe de uygulanır
    return engine;
}

void Run(GameEngine engine, float seconds, float step = Frame)
{
    for (float t = 0; t < seconds - 1e-4f; t += step) engine.Update(step);
}

// Basit otomatik pilot: sıradaki boşluğun alt kısmının altına düşünce zıplar.
void AutoPilot(GameEngine engine)
{
    PipeObstacle next = engine.Pipes
        .Where(p => p.Right + PlayerBird.HitRadius > engine.Bird.Center.X)
        .MinBy(p => p.X)!;
    // Hedefin çok altındaysa yükselirken de art arda zıplar (insan oyuncu gibi).
    float error = engine.Bird.Center.Y - (next.GapBottom - 32);
    if (error > 0 && (engine.Bird.VelocityY >= 0 || (error > 60 && engine.Bird.VelocityY > -250))) engine.Flap();
}

void PlayUntilScore(GameEngine engine, int target)
{
    engine.StartNewGame();
    engine.Flap();
    for (int i = 0; i < 60 * 600 && engine.State == GameState.Playing && engine.Score < target; i++)
    {
        AutoPilot(engine);
        engine.Update(Frame);
    }
}

// --- Fizik ---
{
    using var e = NewEngine();
    e.StartNewGame();
    float y = e.Bird.Center.Y;
    Run(e, 2f);
    Check("Ready durumunda kuş düşmez", e.State == GameState.Ready && Math.Abs(e.Bird.Center.Y - y) < 8);

    e.Flap();
    Check("İlk zıplama oyunu başlatır", e.State == GameState.Playing);
    float start = e.Bird.Center.Y;
    Run(e, 0.15f);
    Check("Zıplayınca yükselir", e.Bird.Center.Y < start);
    Check("Yükselirken burun yukarı", e.Bird.Angle < 0, $"açı={e.Bird.Angle:0}");
    Run(e, 0.6f);
    Check("Yer çekimiyle düşer", e.Bird.VelocityY > 0 && e.Bird.Center.Y > start);
    Check("Düşerken burun aşağı", e.Bird.Angle > 0, $"açı={e.Bird.Angle:0}");
    Check("Azami düşüş hızı aşılmaz", e.Bird.VelocityY <= e.Settings.MaxFallSpeed);
}

// --- Δt: farklı kare hızlarında aynı sonuç ---
{
    var results = new List<float>();
    foreach (float fps in new[] { 30f, 60f, 144f })
    {
        using var e = NewEngine();
        e.StartNewGame();
        e.Flap();
        int frames = (int)(fps / 2);
        for (int i = 0; i < frames; i++) e.Update(1f / fps);
        results.Add(e.Bird.Center.Y);
    }
    Check("30/60/144 FPS'te aynı konum", results.Max() - results.Min() < 1f,
        string.Join(" / ", results.Select(r => r.ToString("0.00"))));

    using var spike = NewEngine();
    spike.StartNewGame();
    spike.Flap();
    float before = spike.Bird.Center.Y;
    spike.Update(5f);
    Check("5 sn'lik takılma sıçrama yaratmaz", Math.Abs(spike.Bird.Center.Y - before) < 60);
}

// --- Tavan, zemin, durum makinesi ---
{
    using var e = NewEngine();
    e.StartNewGame();
    for (int i = 0; i < 60; i++) { e.Flap(); e.Update(Frame); }
    Check("Tavanda sınırlanır", e.Bird.Center.Y >= PlayerBird.HitRadius - 0.01f && e.State == GameState.Playing);

    int crashes = 0;
    e.Crashed += (_, _) => crashes++;
    e.StartNewGame();
    e.Flap();
    Run(e, 4f);
    Check("Zemine çarpınca Game Over", e.State == GameState.GameOver && e.Bird.IsOnGround);
    Check("Çarpışma olayı bir kez tetiklenir", crashes == 1);

    float x = e.Pipes[0].X;
    Run(e, 1f);
    Check("Game Over'da borular durur", e.Pipes[0].X == x);
    e.Flap();
    Check("Game Over'da zıplama yok sayılır", e.State == GameState.GameOver);

    e.StartNewGame();
    Check("Yeniden başlatma sıfırlar",
        e.State == GameState.Ready && e.Score == 0 && e.Bird.IsAlive && e.Particles.ActiveCount == 0
        && e.Pipes.All(p => !p.IsScored && p.X > World.Width));
}

// --- Duraklatma ---
{
    using var e = NewEngine();
    e.StartNewGame();
    e.Flap();
    Run(e, 0.2f);
    e.TogglePause();
    var snapshot = (e.Bird.Center, e.Pipes[0].X);
    Run(e, 3f);
    e.Flap();
    Check("Pause dünyayı dondurur", e.State == GameState.Paused && snapshot == (e.Bird.Center, e.Pipes[0].X));
    e.TogglePause();
    Check("Pause'dan devam edilir", e.State == GameState.Playing);
    e.SelectDifficulty(Difficulty.Hard);
    Check("Oyun içinde zorluk değişmez", e.SelectedDifficulty == Difficulty.Normal);
}

// --- Borular, skor, havuz, geçilebilirlik (otomatik pilot) ---
foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
{
    using var e = NewEngine(seed: 7);
    e.SelectDifficulty(difficulty);
    var pool = e.Pipes.ToArray();
    int events = 0;
    e.Scored += (_, _) => events++;
    PlayUntilScore(e, 60);
    Check($"{difficulty}: pilot 60 boru geçer", e.Score == 60, $"skor={e.Score} durum={e.State}");
    Check($"{difficulty}: her boru tek puan", events == e.Score);
    Check($"{difficulty}: boru nesneleri yeniden kullanılır", e.Pipes.SequenceEqual(pool));
    Check($"{difficulty}: hız artar ve sınırlanır",
        e.Speed > e.Settings.BaseSpeed && e.Speed <= e.Settings.MaxSpeed, $"hız={e.Speed}");
}

// Geçilebilirlik: her modda 30 farklı boru dizilişi, azami hıza ulaşılacak kadar uzun.
foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
{
    var scores = new List<int>();
    for (int seed = 100; seed < 130; seed++)
    {
        using var e = NewEngine(seed);
        e.SelectDifficulty(difficulty);
        PlayUntilScore(e, 60);
        scores.Add(e.Score);
    }
    Check($"{difficulty}: 30 dizilişin hepsi geçilebilir", scores.All(s => s == 60),
        $"en düşük={scores.Min()} başarılı={scores.Count(s => s == 60)}/30");
}

{
    // Farklı tohumlarla boru yerleşimi her zaman ekran içinde.
    bool inside = true;
    for (int seed = 0; seed < 200; seed++)
    {
        using var e = NewEngine(seed);
        e.SelectDifficulty(Difficulty.Easy);
        e.StartNewGame();
        inside &= e.Pipes.All(p => p.GapTop >= 50 && p.GapBottom <= World.FloorY - 50);
    }
    Check("Boşluklar ekran sınırları içinde (200 tohum)", inside);
}

// --- Çarpışma kutusu ---
{
    var bird = new PlayerBird();
    bird.Reset(100, 100);
    float r = PlayerBird.HitRadius;
    Check("Kenar teması çarpışmadır", bird.Intersects(new RectangleF(100 + r - 1, 90, 20, 20)));
    Check("Görsel ucu hafif değerse affeder", !bird.Intersects(new RectangleF(100 + r + 2, 90, 20, 20)));
    Check("Köşede daire testi adil", !bird.Intersects(new RectangleF(100 + r - 2, 100 + r - 2, 20, 20)));
}

// --- Skor deposu ---
{
    string file = Path.Combine(temp, "nested", "highscores.json");
    var repo = new ScoreRepository(file);
    foreach (int s in new[] { 3, 9, 1, 7, 5, 8 }) repo.TryAdd(new ScoreEntry(s, Difficulty.Hard, DateTime.Now));
    Check("Yalnızca en iyi 5, sıralı", repo.TopScores.Select(s => s.Score).SequenceEqual(new[] { 9, 8, 7, 5, 3 }));
    Check("Sıfır puan kaydedilmez", repo.TryAdd(new ScoreEntry(0, Difficulty.Easy, DateTime.Now)) == -1);
    Check("Düşük skor tabloya girmez", repo.TryAdd(new ScoreEntry(2, Difficulty.Easy, DateTime.Now)) == -1);

    var reloaded = new ScoreRepository(file);
    Check("JSON'dan geri yüklenir",
        reloaded.TopScores.SequenceEqual(repo.TopScores) && File.ReadAllText(file).Contains("\"Hard\""));

    File.WriteAllText(file, "{ bozuk");
    var corrupt = new ScoreRepository(file);
    Check("Bozuk dosya çökertmez, yedeklenir",
        corrupt.TopScores.Count == 0 && File.Exists(file + ".corrupt") && corrupt.LastError is not null);

    File.WriteAllText(file, "[null, {\"Score\":-4}, {\"Score\":6,\"Difficulty\":\"Easy\",\"Date\":\"2026-01-01\"}]");
    Check("Geçersiz satırlar elenir", new ScoreRepository(file).TopScores.Single().Score == 6);

    var blocked = new ScoreRepository(temp); // klasörün üzerine dosya yazılamaz
    blocked.TryAdd(new ScoreEntry(4, Difficulty.Easy, DateTime.Now));
    Check("Yazma hatası bildirilir, çökmez", blocked.LastError is not null);
}

// --- Madalyalar ---
Check("Madalya eşikleri",
    Medals.ForScore(9) == Medal.None && Medals.ForScore(10) == Medal.Bronze && Medals.ForScore(20) == Medal.Silver
    && Medals.ForScore(30) == Medal.Gold && Medals.ForScore(40) == Medal.Platinum);

// --- Ses: zıplama puan sesini kesmez ---
{
    using var sounds = new SoundEffects();
    (bool available, bool overlapping) = sounds.ProbeOverlap();
    if (available) Check("Puan ve zıplama sesi aynı anda çalar", overlapping);
    else Console.WriteLine("ATLANDI Ses aygıtı yok");
    for (int i = 0; i < 200; i++) { sounds.PlayFlap(); sounds.PlayScore(); sounds.PlayCoin(); }
    Check("Art arda 600 ses isteği hata vermez", true);
}

// Otomatik pilotla oynarken belirli bir eşyayı kuşun önüne koyar.
Pickup Place(GameEngine e, PickupType type)
{
    Pickup pickup = e.Pickups.First(p => !p.IsActive);
    pickup.Spawn(type, e.Bird.Center.X, e.Bird.Center.Y);
    return pickup;
}

// --- Para ve güçlendirmeler ---
{
    string profileFile = TempFile();
    using var e = NewEngine(profile: profileFile);
    int coins = 0, broken = 0;
    e.CoinCollected += (_, _) => coins++;
    e.ShieldBroken += (_, _) => broken++;
    e.StartNewGame();
    e.Flap();

    Place(e, PickupType.Coin);
    e.Update(Frame);
    Check("Para toplanır, cüzdana eklenir", coins == 1 && e.RunCoins == 1 && e.Profile.Coins == 1);
    e.Update(Frame);
    Check("Aynı para iki kez sayılmaz", e.Profile.Coins == 1);

    Place(e, PickupType.Shrink);
    e.Update(Frame);
    e.Update(Frame);
    Check("Küçülme çarpışma kutusunu küçültür", e.Bird.Radius < PlayerBird.HitRadius);

    float normal = e.Speed;
    Place(e, PickupType.Slow);
    e.Update(Frame);
    Check("Yavaşlatma dünya hızını düşürür", e.Speed < normal * 0.7f);
    for (int i = 0; i < 60 * 9; i++) { AutoPilot(e); e.Update(Frame); }
    Check("Güçlendirmeler süreyle biter",
        e.Speed >= normal && e.Bird.Radius == PlayerBird.HitRadius, $"durum={e.State}");

    // Temiz turda borular henüz uzaktadır.
    e.StartNewGame();
    e.Flap();
    Pickup far = e.Pickups.First(p => !p.IsActive);
    far.Spawn(PickupType.Coin, e.Bird.Center.X + 120, e.Bird.Center.Y - 40);
    Place(e, PickupType.Magnet);
    for (int i = 0; i < 25; i++) e.Update(Frame);
    Check("Mıknatıs uzaktaki parayı çeker", !far.IsActive && e.Profile.Coins == 2);

    e.StartNewGame();
    e.Flap();
    Place(e, PickupType.Shield);
    e.Update(Frame);
    // Kuşu bırak: zemine düşünce kalkan kurtarır.
    for (int i = 0; i < 60 * 4 && broken == 0 && e.State == GameState.Playing; i++) e.Update(Frame);
    Check("Kalkan ilk çarpışmayı karşılar", broken == 1 && e.State == GameState.Playing, $"durum={e.State}");
    Run(e, 5f);
    Check("Kalkan tek kullanımlıktır", e.State == GameState.GameOver && broken == 1);
    Check("Para diske kaydedilir", new ProfileRepository(profileFile).Profile.Coins == 2);
}

{
    // Normal oyunda eşyalar üretilir, boruların içine girmez, havuz taşmaz.
    using var e = NewEngine(seed: 5, pickups: true);
    var pool = e.Pickups.ToArray();
    var seen = new HashSet<PickupType>();
    bool insidePipe = false;
    for (int run = 0; run < 6; run++)
    {
        e.StartNewGame();
        e.Flap();
        for (int i = 0; i < 60 * 60 && e.State == GameState.Playing; i++)
        {
            AutoPilot(e);
            e.Update(Frame);
            foreach (Pickup p in e.Pickups.Where(p => p.IsActive))
            {
                seen.Add(p.Type);
                if (e.PowerUps.IsActive(PickupType.Magnet)) continue;
                insidePipe |= e.Pipes.Any(pipe => p.Bounds.IntersectsWith(pipe.TopRect)
                                                  || p.Bounds.IntersectsWith(pipe.BottomRect));
            }
        }
    }
    Check("Para ve dört güçlendirme de çıkar", seen.Count == 5, string.Join(",", seen));
    Check("Eşyalar borunun içine yerleşmez", !insidePipe);
    Check("Eşya havuzu yeniden kullanılır", e.Pickups.SequenceEqual(pool));
    Check("Oynayarak para kazanılır", e.Profile.Coins > 20, $"para={e.Profile.Coins}");
}

// --- Mağaza ve profil ---
{
    string profileFile = TempFile();
    using var e = NewEngine(profile: profileFile);
    BirdSkin red = Catalog.Birds[1];
    Check("Mağaza kapalıyken alım yapılmaz", !e.SelectCosmetic(Catalog.Birds[0]));
    e.OpenShop();
    e.StartNewGame();
    Check("Mağazadayken oyun başlamaz", e.State == GameState.Shop);
    Check("Para yetmezse satın alınamaz", !e.SelectCosmetic(red) && e.Bird.Skin == Catalog.Birds[0]);

    e.Profile.Coins = 500;
    Check("Satın alınca para düşer ve kuşanılır",
        e.SelectCosmetic(red) && e.Profile.Coins == 500 - red.Price && e.Bird.Skin == red);
    e.SelectCosmetic(Catalog.Birds[0]);
    e.SelectCosmetic(red);
    Check("Sahip olunan tekrar ücretlendirilmez", e.Profile.Coins == 500 - red.Price);
    e.SelectCosmetic(Catalog.Maps[2]);
    e.SelectCosmetic(Catalog.Pipes[3]);
    Check("Harita ve boru değişir",
        e.CurrentMap == Catalog.Maps[2] && e.Pipes.All(p => p.Skin!.Style == Catalog.Pipes[3]));

    var saved = new ProfileRepository(profileFile).Profile;
    Check("Seçimler kalıcıdır", saved.Bird == red.Id && saved.Map == "map.night" && saved.Pipe == "pipe.ice");

    File.WriteAllText(profileFile, "{\"Coins\":-50,\"Owned\":[\"yok\",null],\"Bird\":\"bird.ninja\",\"Map\":null,\"Pipe\":\"x\"}");
    var fixedUp = new ProfileRepository(profileFile).Profile;
    Check("Elle bozulan profil düzeltilir",
        fixedUp.Coins == 0 && fixedUp.Owned.Count == 0 && fixedUp.Bird == "bird.classic"
        && fixedUp.Map == "map.day" && fixedUp.Pipe == "pipe.green");
}

{
    using var e = NewEngine(seed: 9);
    e.Profile.Coins = 100;
    e.OpenShop();
    e.SelectCosmetic(Catalog.Tour);
    e.CloseShop();
    PlayUntilScore(e, 10);
    Check("Dünya Turu 10 puanda harita değiştirir", e.CurrentMap == Catalog.Maps[1], e.CurrentMap.Name);
    e.StartNewGame();
    Check("Yeni oyunda tur baştan başlar", e.CurrentMap == Catalog.Maps[0]);
}

// --- Çizim: her durumda hata vermeden kare üretilir ---
{
    string? output = args is ["--screenshots", var dir] ? Path.GetFullPath(dir) : null;
    if (output is not null) Directory.CreateDirectory(output);

    string file = Path.Combine(temp, "shots.json");
    using var e = NewEngine(11, file);
    using var renderer = new GameRenderer(e);
    using var bitmap = new Bitmap(480, 720);
    using var g = Graphics.FromImage(bitmap);

    void Shot(string name)
    {
        renderer.Draw(g, bitmap.Size);
        if (output is not null) bitmap.Save(Path.Combine(output, name + ".png"), ImageFormat.Png);
    }

    e.PickupsEnabled = true;

    // Tabloda örnek görünsün diye önce birkaç tur oynanır.
    foreach ((Difficulty d, int target) in new[] { (Difficulty.Easy, 8), (Difficulty.Hard, 5), (Difficulty.Normal, 14) })
    {
        e.ReturnToMenu();
        e.SelectDifficulty(d);
        PlayUntilScore(e, target);
        Run(e, 5f);
    }

    e.ReturnToMenu();
    e.SelectDifficulty(Difficulty.Normal);
    Run(e, 1f);
    Shot("menu");
    e.StartNewGame();
    Run(e, 0.5f);
    Shot("ready");

    PlayUntilScore(e, 12);
    for (int i = 0; i < 40; i++) { AutoPilot(e); e.Update(Frame); }
    e.Flap();
    Run(e, 0.1f);
    Shot("gameplay");
    renderer.ShowDebug = true;
    Shot("debug");
    renderer.ShowDebug = false;
    e.TogglePause();
    Shot("pause");
    e.TogglePause();
    while (e.Score < 22 && e.State == GameState.Playing) { AutoPilot(e); e.Update(Frame); }
    while (e.State == GameState.Playing) e.Update(Frame);
    Run(e, 0.08f);
    Shot("crash");
    Run(e, 3f);
    Shot("gameover");

    // Mağaza sekmeleri.
    e.ReturnToMenu();
    e.Profile.Coins = 640;
    e.OpenShop();
    foreach ((CosmeticKind kind, string name) in new[]
        { (CosmeticKind.Bird, "shop-birds"), (CosmeticKind.Map, "shop-maps"), (CosmeticKind.Pipe, "shop-pipes") })
    {
        renderer.ShopTab = kind;
        Shot(name);
    }

    // Her harita, farklı bir kuş ve boruyla.
    e.Profile.Coins = 2000;
    for (int i = 0; i < Catalog.Maps.Count; i++)
    {
        e.ReturnToMenu();
        e.OpenShop();
        e.SelectCosmetic(Catalog.Maps[i]);
        e.SelectCosmetic(Catalog.Birds[(i + 1) % Catalog.Birds.Count]);
        e.SelectCosmetic(Catalog.Pipes[i % Catalog.Pipes.Count]);
        e.CloseShop();
        e.PickupsEnabled = true;
        PlayUntilScore(e, 4);
        Place(e, PickupType.Shield);
        for (int f = 0; f < 20; f++) { AutoPilot(e); e.Update(Frame); }
        Shot("map-" + Catalog.Maps[i].Id.Split('.')[1]);
    }

    // Dört güçlendirmenin görsel etkisi.
    e.ReturnToMenu();
    e.OpenShop();
    e.SelectCosmetic(Catalog.Maps[0]);
    e.SelectCosmetic(Catalog.Birds[0]);
    e.SelectCosmetic(Catalog.Pipes[0]);
    e.CloseShop();
    foreach (PickupType type in new[] { PickupType.Shield, PickupType.Magnet, PickupType.Slow, PickupType.Shrink })
    {
        PlayUntilScore(e, 2);
        Place(e, type);
        for (int f = 0; f < 18; f++) { AutoPilot(e); e.Update(Frame); }
        if (type == PickupType.Magnet)
        {
            e.Pickups.First(p => !p.IsActive).Spawn(PickupType.Coin, e.Bird.Center.X + 130, e.Bird.Center.Y - 60);
            e.Pickups.First(p => !p.IsActive).Spawn(PickupType.Coin, e.Bird.Center.X + 110, e.Bird.Center.Y + 80);
        }
        Shot("power-" + type.ToString().ToLowerInvariant());
    }

    // Dört güçlendirme yerde ve hepsi birden aktifken.
    PlayUntilScore(e, 2);
    foreach (PickupType type in new[] { PickupType.Shield, PickupType.Magnet, PickupType.Slow, PickupType.Shrink })
    {
        Place(e, type);
        e.Update(Frame);
    }
    int slot = 0;
    foreach (PickupType type in new[] { PickupType.Shield, PickupType.Magnet, PickupType.Slow, PickupType.Shrink })
        e.Pickups.First(p => !p.IsActive).Spawn(type, 230 + slot++ * 66, e.Bird.Center.Y + 90);
    for (int f = 0; f < 6; f++) e.Update(Frame);
    Shot("power-all");

    var watch = System.Diagnostics.Stopwatch.StartNew();
    e.StartNewGame();
    e.Flap();
    for (int i = 0; i < 300; i++) { AutoPilot(e); e.Update(Frame); renderer.Draw(g, bitmap.Size); }
    double ms = watch.Elapsed.TotalMilliseconds / 300;
    Check("Tüm durumlar çizilir", true);
    Check("Kare çizimi 60 FPS bütçesinde (<16,7 ms)", ms < 16.7, $"ortalama {ms:0.0} ms");
}

Directory.Delete(temp, true);
Console.WriteLine($"\n{passed} geçti, {failed} kaldı.");
return failed == 0 ? 0 : 1;
