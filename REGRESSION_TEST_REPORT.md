# REGRESSION_TEST_REPORT — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Unity 6000.6.10f1 · Sürüm: Windows Playtest v0.20.0

## 1. Kapı sonuçları

| Koşu | Toplam | Geçti | Hata | Atlandı | Derleme hatası |
| --- | --- | --- | --- | --- | --- |
| Temiz klon EditMode (HEAD c81f639) | 1252 | 1235 | 0 | 17 | 0 |
| Temiz klon PlayMode (HEAD c81f639) | 122 | 114 | 0 | 8 | 0 |
| Çalışma ağacı EditMode | 1252 | 1250 | 0 | 2 | 0 |
| Çalışma ağacı PlayMode (giriş ekranı dahil) | 122 | 119 | 0 | 3 | 0 |

Komut: `pwsh -File Tools/qa_all.ps1` (çalışma ağacı) ve `-Clean` (temiz klon). Raporlar: `Reports/qa/20261201-222943`, `Reports/qa/20261201-230152` ve son koşu.

> Not: `182f557` temiz klon ve VIP sonrası tam kapı koşuları sistem belleği nedeniyle durduruldu (test hatası değil). Son tamamlanmış tam kapı EM 1252/1250, PM 122/119; son tamamlanmış temiz klon `c81f639` EM 1252/1235, PM 122/114. VIP için hedefli test 1/1 ve build 16:51 turları PASS.

## 2. Bu oturumda eklenen hedefli testler

| Test | Platform | Sonuç | Kapsam |
| --- | --- | --- | --- |
| `LoadingTipsTests` | EditMode | 6/6 | ≥30 TR/EN ipucu, dil, sarma, uzunluk |
| `LoadingIllustrationTests` | EditMode | 3/3 | 3 arka plan varyantı, gece koyuluğu, önbellek/kırpma |
| `BattleVfxPoolTests` | EditMode | 4/4 | havuz sınırları + URP parçacık materyali (magenta koruması) |
| `WorldEnvironmentPresenterTests` | EditMode | 5/5 | gece tabanı, ortam, sis, `Apply` |
| `WorldEnvironmentPlayModeTests` | PlayMode | 2/2 | gerçek Base: gündüz > gece parlaklığı, kare kanıtı; yağmur parçacıkları canlı, URP materyal, magenta = 0 |
| `LoginScreenPlayModeTests` | PlayMode | 1/1 | MainMenu dekorasyonu, sunucu seçimi kaydı, Sinematik aç/kapat, başlık/Oyna korunur, kare |
| `LaunchSplashPlayModeTests` | PlayMode | 1/1 | Bootstrap splash görünür, menü yüklenir, splash söner, kare |
| `IntroCinematicTests` | EditMode | 2/2 | 5 panel TR/EN, geçerli varyant |
| `IntroCinematicPlayModeTests` | PlayMode | 1/1 | prolog açılır, ilk panel, Atla kapatır, kare |
| `BasePropDressingPlayModeTests` | PlayMode | 1/1 | Blender propları Base'de, collider yok, URP materyal |
| `AllianceEmblemArtTests` | EditMode | 3/3 | şekil/renk pikselleri, önbellek |
| `AudioTests` (yeni efektler) | EditMode | 8/8 | zafer/yenilgi/sandık/araştırma sesleri duyulabilir ve farklı |
| `BattlePresentationPlayModeTests` | PlayMode | 1/1 | zombi hattı + magenta piksel = 0 |

## 3. Gerçek build doğrulaması

| Tur | Sonuç | Kanıt |
| --- | --- | --- |
| `-hqtour` | **RESULT: PASS** | `Docs/Screenshots/hq_v7` (8 kare) |
| `-logintour` | **RESULT: PASS** | `Docs/Screenshots/login/build/01_login.png` + `tour.txt` |

`-logintour` gerçek build'de B-036'yı (giriş katmanının VersionOverlay canvas'ına eklenmesi) yakaladı; düzeltme sonrası tur geçti.

## 4. Atlanan testler ve nedenleri

- Temiz klonda 17 EditMode + 8 PlayMode atlaması: git dışı lisanslı Fab varlıkları (Marcus Renegade, Zombie_Walker, Dekogon, Golem) ve isteğe bağlı ekran görüntüsü testleri.
- Çalışma ağacında 2 EditMode + 3 PlayMode atlaması: açık editör/Game View gerektiren isteğe bağlı testler ve lisans kapıları.
- **Yürütülmedi:** Android cihaz testi (TOOL-006), uzun süreli soak (60 dk), gerçek çok oyunculu (sunucu yok), gerçek mağaza satın alımı (onay yok).

## 5. Dürüst sonuç

Otomatik testler ve iki gerçek build turu geçti. Bu, cihaz üzerinde oynanış doğrulaması veya mağaza yayın onayı anlamına gelmez.
