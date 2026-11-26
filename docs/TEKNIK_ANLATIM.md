# Teknik Anlatım (Sözlü Değerlendirme İçin)

## 1. Oyun döngüsü
```
gameTimer.Tick
  ├─ Δt = Stopwatch farkı / Stopwatch.Frequency
  ├─ engine.Update(Δt)     → fizik, çarpışma, skor
  └─ gamePanel.Invalidate()
        └─ OnPaint → renderer.Draw → engine.RenderWorld + arayüz
```
- Timer yalnızca "uyandırır"; geçen süreyi `Stopwatch` ölçer. Timer geç tetiklense de kuş aynı hızda düşer.
- `Update`, Δt'yi en fazla 1/120 sn'lik eşit alt adımlara böler; hızlı nesne borunun içinden atlayamaz.
- Konum formülü: `y += v·Δt + ½·g·Δt²`, ardından `v += g·Δt`.
- Δt en fazla 0,1 sn alınır; pencere takılırsa kuş ışınlanmaz.

## 2. Sınıf hiyerarşisi
```
GameEntity (abstract: Bounds, Update, Render, Dispose)
 ├── PlayerBird
 ├── PipeObstacle
 ├── Pickup
 ├── ParticleSystem
 ├── ParallaxBackground
 └── Ground

Cosmetic (abstract record: Id, Name, Price, Kind)
 ├── BirdSkin
 ├── MapTheme
 └── PipeStyle

GameEngine ──has──> PlayerBird, PipeObstacle[4], Pickup[20], PowerUps, ParticleSystem, ...
GameEngine ──uses─> IScoreRepository <|.. ScoreRepository
GameEngine ──uses─> IProfileRepository <|.. ProfileRepository
MainForm ──has──> GameEngine, GameRenderer, SoundEffects, GamePanel
```

## 3. Durum makinesi
`Menu ⇄ Shop`, `Menu → Ready → Playing ⇄ Paused`, `Playing → Dying → GameOver → Ready / Menu`
(`Ready` de duraklatılabilir.)

## 4. OOP ilkeleri nerede?
| İlke / desen | Yer |
|---|---|
| Soyutlama, kalıtım | `GameEntity` ve alt sınıfları |
| Çok biçimlilik | Her varlık `Update` / `Render` metodunu farklı uygular |
| Kapsülleme | `private set` özellikler; kuşun durumu yalnızca `Flap`, `Kill`, `Reset`, `Update` ile değişir |
| Kompozisyon | `GameEngine` varlıkları barındırır |
| Arayüz + DIP | `GameEngine` somut depoyu değil `IScoreRepository`'yi tanır |
| Observer | `Flapped`, `Scored`, `Crashed` olayları; motor sesten habersizdir |
| Object Pool | `PipeObstacle.Reset`; parçacıklarda sabit struct dizisi |
| Sorumlulukların ayrılması | Kural (`Engine`), çizim (`UI`), girdi (`MainForm`) |

## 5. Olası sorular
**Titreşim nasıl önlendi?** `OptimizedDoubleBuffer | AllPaintingInWmPaint | UserPaint`: arka plan ayrıca
silinmez, kare bellekte çizilip tek seferde ekrana basılır.

**Neden PictureBox yok?** Her kontrol ayrı bir Windows penceresidir ve ayrı boyanır. Tek tuvale çizmek hem
titreşimi önler hem döndürme ve saydamlığa izin verir.

**Object pooling ne kazandırır?** Boru için her seferinde `new` çağrılmaz; çöp toplayıcıya iş çıkmaz.
Fırça ve kalemler de bir kez oluşturulur.

**Skor iki kez nasıl artmıyor?** `IsScored` bayrağı; `Reset` ile sıfırlanır.

**Çarpışma nasıl hesaplanıyor?** Kuş bir daire (yarıçap 12,5; görselden küçük). Dikdörtgenin daire merkezine
en yakın noktası `Math.Clamp` ile bulunur; uzaklık yarıçaptan küçükse çarpışma vardır.

**Her boru geçilebilir mi?** Ardışık boşluk merkezleri arasındaki fark `MaxGapShift` ile sınırlıdır.
Testlerde otomatik pilot, her modda 30 farklı dizilişte 60 boru geçer.

**Basılı tutunca neden sürekli zıplamıyor?** `HashSet<Keys>` basılı tuşları tutar; `KeyUp` gelmeden
ikinci `KeyDown` yok sayılır.

**Sesler neden karışıyordu, nasıl çözüldü?** `SoundPlayer` aynı anda tek ses çalabilir; yeni ses öncekini
keser. Artık her efektin ayrı bir `waveOut` kanalı var (`WaveVoice`), Windows hepsini birlikte çalar.
Ses verisi `Marshal.AllocHGlobal` ile ayrılır, çünkü sürücü okurken GC belleği taşımamalıdır;
`Dispose` ile serbest bırakılır.

**Yeni bir kuş veya harita nasıl eklenir?** `Models/Cosmetics.cs` listesine bir satır eklemek yeterli.
Mağaza kartları listeden üretilir (kuş ve boru sekmesi en çok 8 kart sığdırır).

**Para ve güçlendirme nasıl çalışıyor?** `Pickup` nesneleri havuzdan alınır ve boruyla birlikte yerleştirilir.
`PowerUps` her güçlendirmenin kalan süresini tutar; motor hız, çarpışma ve boyutu buna göre belirler.

**Arayüz nasıl bölündü?** `GameRenderer` ölçekleme yapar ve duruma göre ilgili görünümü çağırır:
`MenuView` (ana menü), `ShopView` (mağaza), `PowerUpView` (güçlendirme etkileri). Ortak buton ve panel
çizimi `UiPainter` içindedir.

**Efektler duraklatınca neden duruyor?** Animasyon zamanı `engine.Time` değerinden okunur; bu değer yalnızca
`Update` çalışırken artar.

## 6. Küçük değişiklik istenirse
| İstek | Değiştirilecek yer |
|---|---|
| Yer çekimi, hız, boşluk genişliği | `Models/GameTypes.cs` → `DifficultySettings` |
| Madalya eşikleri | `Models/GameTypes.cs` → `Medals.ForScore` |
| Kaç puanda hız artsın | `DifficultySettings.PointsPerLevel` |
| Yeni tuş | `MainForm.cs` → `gamePanel_KeyDown` |
| Kuş, harita, boru renkleri ve fiyatları | `Models/Cosmetics.cs` → `Catalog` |
| Güçlendirme süreleri | `Engine/PowerUps.cs` → `DurationOf` |
| Güçlendirme sıklığı | `GameEngine.PipesPerPowerUp` |
| Güçlendirme rengi ve adı | `Models/Pickup.cs` → `ColorOf`, `NameOf` |
| Menü butonlarının yeri | `UI/MenuView.cs` → `Buttons` |
| Tabloda daha çok satır | `ScoreRepository.MaxEntries` (panel yüksekliği de ayarlanmalı) |
