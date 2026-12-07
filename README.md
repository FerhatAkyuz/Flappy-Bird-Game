# Flappy Bird (C# / .NET 8)

Klasik "kanat çırp, borulardan geç" oyununun C# ile sıfırdan yazılmış bir yeniden yorumu.
Tüm grafikler ve sesler kodla üretilir, harici resim ya da ses dosyası yoktur. Kuş karakteri
("Tüy") bu projeye özgü bir tasarımdır.

| Menü (gece teması) | Oyun |
|---|---|
| ![Menü](docs/menu.png) | ![Oyun](docs/oyun.png) |

## Özellikler

- **Akıcı oyun döngüsü:** Ekranın yenileme hızına uyar (60/120/144 Hz+). Fizik 240 Hz alt adımlarla hesaplanır.
- **Piksel-art grafikler:** Bulanıklaşmadan keskin ölçeklenir, pencere boyutu değiştirilebilir, tam ekran desteklenir (F11).
- **Gündüz ve gece temaları:** Paralaks bulutlar, şehir silueti (gece ışıklı pencereler), çalılar, ay ve parıldayan yıldızlar.
- **Üç kuş rengi:** Sarı, mavi ve kırmızı. İstersen her oyunda rastgele seçilir.
- **Gerçekçi his:** Kanat çırpınca kuş burnunu kaldırır, düşerken dalışa geçer. Çarpışma kutuları görselle birebir örtüşür.
- **İki mod:**
  - **CLASSIC**
  - **HARD:** Daha hızlı oyun, daha dar boşluklar ve yukarı-aşağı hareket eden borular. Her modun rekoru ayrı tutulur.
- **Madalyalar:** Bronz (10), gümüş (20), altın (30) ve platin (40). Oyun sonu panelinde skor sayarak artar, madalya parıldar ve yeni rekorda NEW rozeti çıkar.
- **Oyun hissi:** Çarpışmada ekran sarsılır, beyaz flaş ve kısa bir donma olur, tüyler saçılır, yere düşünce toz kalkar.
- **Ses:** Düşük gecikmeli, çok kanallı mikser. Kanat, puan, çarpma, düşüş, geçiş ve madalya sesleri kodla sentezlenir.
- **Duraklatma:** 3-2-1 geri sayımla devam eder. Pencere odağı kaybedilince oyun otomatik duraklar.
- **Demo modu:** Menüde 12 saniye beklenirse kuş kendi kendine oynar.
- **Kalıcı kayıt:** Rekorlar, istatistikler ve ayarlar `%APPDATA%\FlappyBird\save.json` dosyasında saklanır.

## Kontroller

| Tuş | İşlev |
|---|---|
| Boşluk / Tık / ↑ / W / Enter | Kanat çırp / Başla |
| P veya Esc | Duraklat / Devam et |
| M | Sesi aç/kapat |
| F11 veya Alt+Enter | Tam ekran |
| H | Mod değiştir (Classic / Hard) |
| C | Kuş rengi |
| T | Tema (Auto / Day / Night) |
| R | Oyun sonunda yeniden başla |

## Çalıştırma

Gereken: Windows ve [.NET 8 SDK](https://dotnet.microsoft.com/download) ya da daha yenisi.

```bash
git clone https://github.com/FerhatAkyuz/Flappy-Bird-Game.git
cd Flappy-Bird-Game
dotnet run --project src/FlappyBird -c Release
```

Visual Studio 2022 ile `FlappyBird.sln` dosyasını açıp **F5** ile de çalıştırabilirsin.

Kurulum gerektirmeyen tek dosyalık bir exe üretmek için:

```bash
dotnet publish src/FlappyBird -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

GitHub Actions her push'ta projeyi derler ve `FlappyBird.exe` dosyasını hazır olarak yükler (Actions → Build → Artifacts).

## Proje yapısı

```
src/FlappyBird/
├── Program.cs              Giriş noktası
├── GameForm.cs             Pencere, oyun döngüsü, ölçekleme, girdi
├── Core/
│   ├── Art.cs              Tüm grafiklerin kodla üretimi
│   ├── SpriteData.cs       El çizimi piksel haritaları
│   ├── PixelFont.cs        5x7 piksel yazı tipi (kontur, gölge, gradyan)
│   ├── PixelArt.cs         Keskin çizim yardımcıları
│   ├── AudioEngine.cs      waveOut mikseri ve ses sentezi
│   ├── SaveData.cs         Kayıt/ayar dosyası
│   └── Palette.cs          Renk paleti
└── Gameplay/
    ├── FlappyGame.cs       Durum makinesi, arayüz, çizim
    ├── Bird.cs             Kuş fiziği ve animasyonu
    ├── PipeField.cs        Boru üretimi ve çarpışma
    ├── Scenery.cs          Paralaks arka plan ve zemin
    ├── Particles.cs        Parçacık efektleri
    └── UiButton.cs         Düğmeler
tools/sprite_preview.py     Sprite önizleme ve simge üretimi
```

---
Geliştirici: Ferhat Akyüz
