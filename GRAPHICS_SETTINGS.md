# GRAPHICS_SETTINGS — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Kod: `GraphicsSettingsService`, `GraphicsApplier`, `GraphicsProfileSet`, `SettingsPanel`, `MilitaryPanel.Progress`

## 1. Profiller

`Resources/GraphicsProfiles.asset` üç profil tutar (`GraphicsQuality.Low/Medium/High`; ayrıca Ultra sabiti). Her profil:

| Alan | LOW | MEDIUM | HIGH |
| --- | --- | --- | --- |
| Hedef FPS | 30 | 45 | 60 |
| LOD bias | 0.7 | 1.0 | 1.4 |
| Gölge | Kapalı/yumuşak değil | Açık | Yumuşak |
| Sis | Kapalı | Açık | Açık |
| Post-processing | Kapalı | Kapalı | Açık (hacim profili varsa) |

Render scale, MSAA, gölge çözünürlüğü ve SSAO URP asset seviyesinde tanımlıdır (`PipelineAsset` bağlantısı). Değerler **hedef**tir; cihazda ölçülmedi (`PERFORMANCE_BUDGET.md`).

## 2. Oyuncuya açık ayarlar

- Grafik kalitesi: Ayarlar paneli ve Komutan Profili > Ayarlar (LOW / MEDIUM / HIGH), cihazda `PlayerPrefs` ile saklanır.
- FPS hedefi: Auto / 30 / 60 (`GraphicsSettingsService.SetFrameRate`).
- Dil: Türkçe / English (+ kurulu dil paketleri).
- Ses: müzik aç/kapat, efekt aç/kapat (`AudioDirector`).
- Hareket azaltma: `AccessibilitySettings.ReduceMotion` — animasyonlu sayaç, ödül uçuşu ve ortam animasyonlarını durdurur; oynanış sonucunu değiştirmez.
- Kaydetme: manuel kaydet + otomatik kayıt.

## 3. Güvenlik kuralları

- Grafik ayarı **oynanış sonucunu değiştirmez**; yalnız görsel katman ve FPS hedefi değişir. Testler: `GraphicsSettingsTests`, `GraphicsProfileTests`.
- Profil değişimi sahneyi yeniden yüklemez; `GraphicsApplier` mevcut kamera/ışık/volume üzerinde uygular.
- Düşük profilde dahi okunabilirlik korunur: UI ölçeklenmez, yalnız 3D kalitesi düşer.
- Yeni ayar eklenirse `SettingsPanel` + `MilitaryPanel.Progress` ikisine de bağlanır; iki ekran aynı servisi kullanır.

## 4. Gece/gündüz ve hava (WM.08 render katmanı)

- `WorldEnvironmentPresenter` Base ve WorldMap sahnelerinde otomatik çalışır: güneş açısı/şiddeti, ortam ışığı ve sis `WorldTimeOfDay` değerlerine göre yumuşakça güncellenir (saniyede 1 kez).
- Gece ışığı en fazla %40 kısılır (gözle okunabilir kalır); gece ortam rengi maviye kayar, sis biraz yoğunlaşır.
- Hava durumu `WorldWeatherService` ile 20 dakikalık slotlarda belirlenir: yağmur/fırtına/kar parçacıkları, sis yoğunluğu. LOW profilde hava parçacıkları kapalı; hareket azaltma açıkken de parçacık çizilmez.
- Görsel kanıt: `Docs/Screenshots/world_environment/01_day.png`, `02_night.png` (gerçek Base sahnesi, aynı kamera).
- Bu katman yalnız görseldir; üretim, savaş, sayaç veya kayıt değerlerine dokunmaz. Test: `WorldEnvironmentPresenterTests` 5/5 + `WorldEnvironmentPlayModeTests` 1/1.

## 5. Bilinen eksikler

- Cihazda FPS/frame-time ölçümü yok; Windows playtest 60 FPS (RX 580, 540×960, 164 MB) yalnız PC ölçümüdür.
- Çözünürlük ölçeği ve gölge kalitesi için ayrı kullanıcı kaydırıcısı yok; üç ön ayar üzerinden yönetilir (7.txt §37'nin "configurable frame rate + preset" kısmı karşılandı, ayrı slider'lar ertelendi).
- Ekran sarsıntısı ayarı yok çünkü oyunda kamera sarsıntısı kullanılmıyor; ileride eklenirse `AccessibilitySettings` altına taşınmalı.
