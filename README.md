# 🐤 YMH219 Flappy Bird

> **YMH 219 – Nesne Tabanlı Programlama** dersi için C# / .NET 8 Windows Forms ve saf GDI+ ile
> geliştirilmiş, küçük bir 2D oyun motoru mimarisine sahip Flappy Bird benzeri masaüstü oyunu.

**Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128

## 🛠 Kullanılan Teknolojiler / NuGet Paketleri
- C# 12, .NET 8, Windows Forms
- `System.Drawing` (GDI+): `Graphics`, `LinearGradientBrush`, `GraphicsPath`
- `System.Diagnostics.Stopwatch` (Δt), `System.Text.Json` (skor ve profil), Windows `winmm` `waveOut` (ses)
- **NuGet paketi, harici oyun motoru, resim veya ses dosyası yoktur.** Tüm grafikler ve sesler kodla üretilir.

## 🚀 Kurulum ve Çalıştırma
**Gereksinimler:** Windows 10/11, .NET 8 SDK veya üstü (.NET 8 Desktop Runtime ile),
Visual Studio 2022 (*.NET masaüstü geliştirme* iş yükü).

**Visual Studio:** `YMH219-FlappyBird.sln` dosyasını açın, başlangıç projesi olarak **FlappyBird** seçili iken `F5`.

**Komut satırı:**
```powershell
dotnet run --project FlappyBird
```

**Testler:**
```powershell
dotnet run --project tests/FlappyBird.Tests
```

## 🎮 Kontroller
| Tuş | İşlem |
|---|---|
| `Space` / `↑` / sol tık | Zıpla (menüde oyunu başlatır) |
| `Enter` | Oyunu başlat / yeniden başlat / devam et |
| `P` | Duraklat / devam et |
| `R` | Yeniden başlat (duraklatma ve Game Over ekranında) |
| `Esc` | Oyunda duraklat, diğer ekranlarda ana menü |
| `1` `2` `3` veya `←` `→` | Zorluk seçimi |
| `S` | Mağaza (ana menüde); `←` `→` sekme, `Esc` geri |
| `M` | Sesi aç / kapat |
| `F3` | Hata ayıklama: FPS ve çarpışma kutuları |

## ✨ Temel Özellikler
- Yer çekimi, zıplama itkisi, azami düşüş hızı ve hıza bağlı burun açısı
- Sağdan sola akan, ekrandan çıkınca yeniden konumlanan 4 boru çifti (**Object Pooling**)
- Boru, zemin çarpışması ve Game Over ekranı; daire–dikdörtgen testiyle affedici çarpışma kutusu
- Geçilen her boru için skor; 10 / 20 / 30 / 40 puanda bronz, gümüş, altın, platin madalya
- **Kolay / Normal / Zor** mod; her 5 puanda kademeli hız artışı
- **Δt tabanlı fizik**: 30, 60 ve 144 FPS'te aynı sonuç
- Titreşimsiz, çift tamponlu özel `GamePanel`; pencereye göre ölçekleme (yüksek DPI uyumlu)
- Paralaks arka plan (bulut, iki şehir katmanı, zemin), kanat animasyonu
- Parçacık efektleri, çarpışmada ekran flaşı ve sarsıntısı
- En iyi 5 skor: `%AppData%\YMH219-FlappyBird\highscores.json`
- Pencere odağı kaybolunca otomatik duraklatma
- Birbirini kesmeyen ses efektleri (her efekt ayrı ses kanalında)

### 🪙 Para, mağaza ve güçlendirmeler
Oyun içinde toplanan paralar birikir ve `profile.json` dosyasında saklanır. Mağazadan alınanlar:

| Tür | Seçenekler (fiyat) |
|---|---|
| Kuş | Sarı (ücretsiz), Kardinal 30, Mavi Alakarga 60, Papağan 90, Baykuş 120, Ninja 180 |
| Harita | Gündüz (ücretsiz), Gün Batımı 40, Gece 70, Çöl 100, Karlı Dağlar 130, Dünya Turu 50 |
| Boru | Klasik (ücretsiz), Tuğla 25, Bambu 50, Buz 80, Altın 150 |

**Dünya Turu** seçiliyken harita her 10 puanda değişir. Karakterler yalnızca görünüş değiştirir.

Her 6 boruda bir güçlendirme çıkar:

| Güçlendirme | Süre | Etki |
|---|---|---|
| Kalkan | 12 sn | Bir çarpışmayı karşılar, ardından 1,5 sn dokunulmazlık |
| Mıknatıs | 8 sn | Yakındaki paraları çeker |
| Yavaşlatma | 6 sn | Dünya hızı %35 azalır |
| Küçülme | 8 sn | Kuş ve çarpışma kutusu %35 küçülür |

## 🖼 Ekran Görüntüleri
| Ana Menü | Oyun |
|---|---|
| ![Ana menü](docs/screenshots/menu.png) | ![Oyun](docs/screenshots/gameplay.png) |

| Duraklatma | Game Over ve Skor Tablosu |
|---|---|
| ![Duraklatma](docs/screenshots/pause.png) | ![Game Over](docs/screenshots/gameover.png) |

| Kalkan | Mıknatıs | Yavaşlatma | Küçülme |
|---|---|---|---|
| ![Kalkan](docs/screenshots/power-shield.png) | ![Mıknatıs](docs/screenshots/power-magnet.png) | ![Yavaşlatma](docs/screenshots/power-slow.png) | ![Küçülme](docs/screenshots/power-shrink.png) |

| Mağaza: Kuşlar | Mağaza: Haritalar |
|---|---|
| ![Kuşlar](docs/screenshots/shop-birds.png) | ![Haritalar](docs/screenshots/shop-maps.png) |

| Yıldızlı Gece | Çöl | Karlı Dağlar |
|---|---|---|
| ![Gece](docs/screenshots/map-night.png) | ![Çöl](docs/screenshots/map-desert.png) | ![Kış](docs/screenshots/map-winter.png) |

> Görüntüler oyunun çizim sınıfıyla, test programındaki otomatik pilot oynarken üretilmiştir;
> tablodaki skorlar örnektir. Yeniden üretmek için:
> `dotnet run --project tests/FlappyBird.Tests -- --screenshots docs/screenshots`

## 🏛 Mimari
```
FlappyBird/
├── Program.cs                 Bağımlılıkların kurulduğu giriş noktası
├── MainForm(.Designer).cs     Timer döngüsü, klavye ve fare olayları
├── Models/                    Oyun varlıkları
│   ├── GameEntity.cs          Soyut taban sınıf
│   ├── PlayerBird.cs  PipeObstacle.cs  Pickup.cs  ParticleSystem.cs
│   ├── ParallaxBackground.cs  Ground.cs  PipeSkin.cs
│   ├── Cosmetics.cs           Kuş, harita, boru kataloğu
│   └── World.cs  GameTypes.cs  ScoreEntry.cs  PlayerProfile.cs
├── Engine/
│   ├── GameEngine.cs          Kurallar ve durum makinesi (WinForms bilmez)
│   ├── PowerUps.cs            Güçlendirme süreleri
│   ├── ScoreRepository.cs     IScoreRepository + JSON deposu
│   ├── ProfileRepository.cs   IProfileRepository (cüzdan, mağaza)
│   └── JsonFile.cs            Ortak güvenli dosya okuma/yazma
└── UI/
    ├── GamePanel.cs           Çift tamponlu tuval
    ├── GameRenderer.cs        Ölçekleme, menüler, HUD, Game Over
    ├── MenuView.cs  ShopView.cs  PowerUpView.cs
    ├── UiPainter.cs  UiButton.cs  Shapes.cs
    └── SoundEffects.cs  WaveVoice.cs
tests/FlappyBird.Tests/        NuGet gerektirmeyen test koşucusu
```
Ayrıntılı açıklama: [docs/TEKNIK_ANLATIM.md](docs/TEKNIK_ANLATIM.md)

## 🔎 İncelenen Örnekler
| Kaynak | Alınan / kaçınılan |
|---|---|
| [sourabhv/FlapPyBird](https://github.com/sourabhv/FlapPyBird) (Python) | Karşılama → oyun → düşüş akışı, azami düşüş hızı, kanat döngüsü, kuş yere inmeden yeniden başlatmama |
| [Flappy Bird – Wikipedia](https://en.wikipedia.org/wiki/Flappy_Bird) | Madalya eşikleri |
| [WinForms eğitimi (dev.to)](https://dev.to/christinecdev/lets-make-flappy-bird-in-a-windows-form-app-using-c-488n) | Kaçınılanlar: Δt'siz sabit hız, tek boru, kontrol sınırlarıyla çarpışma, her tikte artan hız |

Hiçbir kaynaktan kod veya görsel kopyalanmamıştır.

## ⚠ Bilinen Sınırlamalar / Geliştirme Notları
- Yalnızca Windows'ta çalışır.
- Döngü `System.Windows.Forms.Timer` ile tetiklenir (test edilen bilgisayarda yaklaşık 63 FPS).
  Süre `Stopwatch` ile ölçüldüğü için gecikmeler oyun hızını değiştirmez; yine de çok yoğun sistemde
  kare atlamaları görülebilir. 0,1 saniyeden uzun takılmalarda oyun bilinçli olarak yavaşlar.
- Aynı efekt art arda istenirse yalnızca kendisi baştan başlar.
- Skor tablosu tüm zorluk seviyeleri için ortaktır; skor ve profil dosyaları şifrelenmez
  (elle değiştirilebilir).
- Güçlendirmeler skoru kolaylaştırabilir; tablo bunları ayrıca belirtmez.
- Pencere boyutu sabittir; tam ekran modu yoktur.

---

**Ders:** YMH 219 – Nesne Tabanlı Programlama  ·  **Öğrenci:** Enes ALADAĞ  ·  **Öğrenci No:** 250541128
