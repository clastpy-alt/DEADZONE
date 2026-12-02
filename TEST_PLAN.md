# TEST_PLAN

## Karargâh V4 kalite kapısı (2026-11-29)
| Alan | Test |
|---|---|
| HQ ilerleme, uç değerler, 1–30 yol kilitsiz | `HeadquartersProgressionConfigTests`, `HeadquartersRuntimeIntegrationTests` (RuntimeConfig_KeepsTheExactEndpoints, ShippedData_HeadquartersPath1To30_IsNeverLocked) |
| Ekonomi: yetersiz kaynak/elmas, eksik gereksinim, normal + anında yükseltme, elmasla bitirme, çift dokunuş, taşma, negatif bakiye | `HeadquartersRuntimeIntegrationTests`, `ResourceWalletTests`, `BuildingUpgradeTests` |
| Ödülün tekrar alınması | `ProgressTests` (AlreadyClaimed), `QuestService` kitap ödülü |
| Tek süre kuralı (temel → bonus → gerçek zamanlayıcı) | `OneDurationRule_ScreenAndScheduleAgree_WithABonus` |
| Kayıt-yükleme sırasında inşaat, tek ödeme | `SaveAndReload_DuringHeadquartersConstruction_ContinuesExactly_AndChargesOnce` |
| HQ gücü bir kez | `HeadquartersPower_IsCountedExactlyOnce` |
| Subay sınırı 145/150, gerçek seviye atlama | `HeroTests.HeadquartersV1_TopLevels_UnlockOfficerLevel150_AndRaiseOnlyTheCap` |
| Eski HQ 31–35, tesis HQ'dan yüksek | `LegacyHeadquarters31To35_...`, `FacilityAboveTheHeadquarters_...` |
| Kahraman nadirlik dengesi | `HeroCombatBalanceTests` |
| Sayfa (PlayMode): doğrudan açılış, 8 durum + görüntü, modal tıklama engeli, Git, diğer binalar eski sayfada | `HeadquartersScreenPlayModeTests` (4) |
| Gerçek Windows build | `-hqtour <klasör>` (geçici kayıt, 8 durum, `tour.txt` PASS/FAIL) — henüz koşulmadı (DZ-021, RAM) |
| DZ-012 tasarım simülasyonu | `HeadquartersCombatOptionsSimulationTests.CompareOfficerStatOptions` (Explicit, elle; kural değil, ölçüm) |

## EditMode (Tests/EditMode) — son çalıştırma: 108/108 geçti, 0 başarısız, 0 atlanan (Unity 6000.6.10f1, 2026-11-26)
Hiçbir test silinmedi, devre dışı bırakılmadı veya gevşetilmedi.

### Faz 01 (39 test, hepsi geçiyor)
ResourceWallet, SaveService (yedek/checksum/bozuk dosya/gelecek sürüm/negatif temizleme), Yardımcılar (sayı, süre, yerelleştirme), PlayerData JSON gidiş-dönüş, Kamera yapılandırması, UI prefab referansları.

### Faz 02 (66 yeni test) + Faz 02.5 (+3: Depo/depolama, başlangıç binası sayısı)
Ortak düzen: `TestWorld` (bellekte HQ/Çiftlik/Kışla/Depo veritabanı, cüzdan, yönetici, yükseltme servisi; `FakeClock` ile zaman test tarafından ilerletilir; `Reload()` kapat-aç simülasyonu). Dosya sistemi yalnız SaveV2Tests'te (geçici klasör).

| Dosya | Kapsanan alanlar |
|---|---|
| BuildingDataTests (10) | Building Data Validation: gerçek veritabanı hatasız, 22 tür, 7 işlevsel (Depo dahil), 35 seviye, HQ gereksinimi, 30sn/2dk/5dk/15dk tablosu, doğrulayıcının bozuk veriyi yakalaması, denge eğrisi tekdüzeliği |
| BuildingUpgradeTests (24) | Building Upgrade, Insufficient Resources, HQ Level Requirement, Construction Queue Limit, Duplicate Upgrade Prevention, Construction Completion, Offline Construction Completion (reload), saat geri alma, Upgrade Cancellation (iade, çift iptal, tamamlandıktan sonra iptal), anında bitirme/elmas, hızlandırma |
| EconomyTests (17) | Resource Production, Storage Capacity (bina deposu, cüzdan kapasitesi, Depo bonusu), Offline Production (8 saat sınırı), Resource Duplication Prevention (reload, çift toplama, tamamlanmış işi iptal), başlangıç ekonomisi |
| SaveV2Tests (10) | Save Version Migration (v1→v2 kayıpsız, kayıt silinmez/karantinaya alınmaz, idempotent, mevcut bina korunur), Save and Reload (bina/kuyruk/zaman damgaları), Sanitize |
| PowerTests (5) | Power Calculation: bina gücü HQ/diğer, seviye artışı, bilinmeyen bina, IPowerSource kayıt/negatif, RecalculatePower |

## Editor doğrulayıcıları (Tools > DEADZONE)
Validate Buildings, Validate Economy, Validate Save Migration, Validate References, Validate Project — Unity'de çalıştırıldı, "No problems found".

## PlayMode (Tests/PlayMode) — son çalıştırma: 9/9 geçti (Unity 6000.6.10f1, 2026-11-26)
`BasePlayModeTests`: gerçek Base sahnesi, yalıtılmış kayıt klasörü ve kontrol edilebilir saat (`Game.ResetForTests`); oyuncunun kendi kaydına dokunulmaz.
- Base sahnesi yüklenir (HUD, kamera, toast, kuyruk paneli, 7 bina)
- Yeni kayıt test ekonomisini kullanır
- Bina seç → bilgi sayfası görünür; Kapat → gizlenir, seçim temizlenir
- Yükseltme: maliyet düşer, saat ilerleyince seviye artar, kuyruk boşalır, güç artar
- Üretim toplanır (1 saat = 1200)
- Kaydet → kapat → bir saat sonra aç: seviye korunur, çevrimdışı tamamlanma bildirilir (toast metni) ve yalnız bir kez tüketilir
- Çevrimdışı üretim: min(8 saat sınırı, bina tamponu); 20 saatlik üretim asla yazılmaz
- Dil değişimi metinleri değiştirir ve kaydedilir
- Kamera geniş başlar, odak hareket eder
Test Runner kullanımı: ayrı pencere açıkken yeni kod derlenmez; pencereyi kapat, Unity ana penceresinde Ctrl+R, sonra aç.

Elle Play'de ayrıca: seçim + bilgi sayfası + Kapat (02.5'te yeniden doğrulandı), yükseltme, iptal, hızlandırma, Topla, kayıt kalıcılığı.

## Elle test listesi (hâlâ elle)
1. Bootstrap → MainMenu → Oyna → Base.  2. Sürükle/zoom/sınır.  3. Bina tıkla → bilgi sayfası, halka.  4. Boşluğa tıkla → kapanır.
5. Çiftlik: Topla → kaynak artar.  6. Geliştir → İnşaat penceresi → Hızlandır / İptal.  7. Kaydet → Play'i durdur → aç: seviye/kuyruk/kaynak korunur.
8. TR↔EN geçişi.  9. Yeni Oyun (YALNIZ test kaydında): 5000/5000/5000/2500/1000/200/100.  10. Gerçek cihazda çentik/Safe Area.

## Eksikler / sonraki
Topla/İptal toast'ının elle görsel doğrulaması (B-008); gerçek cihaz/Android FPS ve bellek ölçümü (yapılmadı); tekrar ödül/satın alma/etkinlik testleri sonraki fazlarda.


## PHASE 02.5 güncellemesi (ölçüldü, 2026-11-26)
- EditMode: 140/140 geçti (kademe, kamera yapılandırması, grafik profilleri, ikon/Referans doğrulayıcıları dahil).
- PlayMode: 14/14 geçti — `Phase025PlayModeTests`: grafik kalitesi kaydı (3 seviye), Ayarlar paneli dişliden açılır/kapanır, HUD dişlisi, bina önizleme render + ortalama regresyonu, kamera zoom aralığı.
- `Phase025ScreenshotTests` ([Explicit], Run All'a girmez): Game görünümü Portrait 1080x1920 iken 8 ekran görüntüsünü `Docs/Screenshots/Phase025/` altına yazar.
- Hâlâ elle/cihazda: Android FPS/RAM, Safe Area, kademe 2–7 görsel kontrolü, ışık/probe bake.


## Batch mod notu (2026-12-01)
- `WaitForEndOfFrame` batch PlayMode'da tamamlanmaz; ekran görüntüsü testleri `yield return null` kullanır.
- `ScreenCapture.CaptureScreenshotAsTexture` Game View ister; `Phase025ScreenshotTests` batch'te `Assert.Ignore` ile atlanır, gerçek doğrulama exe turuyla yapılır.

## 7.txt yükleme — yeni testler (2026-12-01)
- `LoadingTipsTests` (EditMode, 6): Resources/LoadingTips.json en az 30 ipucu; her girişte TR+EN dolu ve farklı; `TextAt` dile göre döner; tüm indeksler sarar; rastgele indeks aralıkta; metin uzunluğu yükleme etiketi genişliğine uygun.
- `BattleVfxPoolTests.Presets_UseAUrpCompatibleParticleMaterial` (EditMode): kodla üretilen her parçacık ön ayarı URP parçacık shader'ı taşır (magenta shader hatası koruması).
- `BattlePresentationPlayModeTests.BattleLine_WalkersAnimate_AndCaptureFrame` (PlayMode): karede magenta (r>0.8, b>0.8, g<0.25) piksel sayısı 0.
- `WorldEnvironmentPresenterTests` (EditMode, 5): gece/gündüz güneş ölçeği tabanı 0.60, gece ortamı siyah değil, sis ölçeği, `Apply` gündüz/gece ışık şiddeti.
- `WorldEnvironmentPlayModeTests` (PlayMode, 1): gerçek Base sahnesi yüklenir, presenter bağlanır, gündüz karesi gece karesinden daha parlak ve gece karesi siyah değil; `Docs/Screenshots/world_environment/01_day.png`, `02_night.png` yazılır.
- `LoadingIllustrationTests` (EditMode, 3): üç boya varyantı (gündüz batımı/gece/fırtına) aynı boyutta ve birbirinden farklı; gece varyantı daha koyu; doku bir kez boyanıp önbelleğe alınır, aralık dışı indeks kırpılır.
- `LoginScreenPlayModeTests` (PlayMode, 1): gerçek MainMenu'de giriş katmanı kurulur; sunucu seçimi kayda yazılır; ekran görüntüsü `Docs/Screenshots/login/01_login.png`.
- `WorldEnvironmentPlayModeTests.RainWeather_EmitsParticles_AndStaysUrpClean` (PlayMode): zorlanan yağmur durumunda parçacık sistemi görünür ve canlı, materyal URP, karede magenta piksel yok; açık havada sistem kapanır.
- `LaunchSplashPlayModeTests` (PlayMode, 1): Bootstrap splash'i görünür, menü yüklenir, splash söner; `Docs/Screenshots/splash/01_splash.png` yazılır.
- `AudioTests.AdditionalEffects_AreAudibleAndDistinct` (EditMode): zafer/yenilgi/sandık/araştırma efektleri duyulabilir uzunlukta, 0-1 aralığında ve birbirinden farklı.
- `AudioTests.WeatherLoops_AreAudibleAndSeamless` (EditMode): yağmur/rüzgâr döngüleri duyulabilir, clipping yok, döngü dikişi küçük.
- `WorldEnvironmentPlayModeTests` (PlayMode, 2): yağmur parçacıkları + yağmur sesi aktif; açık havada ikisi de durur.
- `BasePropDressingPlayModeTests` (PlayMode, 1): gerçek Base sahnesinde en az 8 Blender prop yerleşir, collider yok, tüm materyaller URP; kare `Docs/Screenshots/base_props/01_base_props.png`.
- `PerformanceProbeTests.QualityArgument_ParsesThePresetNames` (EditMode): `-perfquality low/medium/high` eşlemesi; geçersiz değer reddedilir.
- `LoadingIllustrationTests.VariantFor_MapsNightAndStorm` (EditMode): gece/fırtına/gündüz eşlemesi.
- `IntroCinematicTests` (EditMode, 2): 5 panelin TR/EN metinleri ve geçerli sanat varyantları.
- `IntroCinematicPlayModeTests` (PlayMode, 1): prolog açılır, ilk panel görünür, Atla kapatır; kare yazılır.
- `LoginScreenPlayModeTests`: "Sinematik" düğmesi prologu açar/kapatır.
- `WorldMiniMapTests` (EditMode, 3): keşfedilmemiş koyu, üs altın, seçim beyaz, düğüm renkleri farklı, 32×32 doku.
- `WorldMapRoutePreviewPlayModeTests.HudChip_ShowsCurrentCoordinatesAndRegion` (PlayMode): koordinat/bölge çipi ve minimap gerçek haritada görünür.
- `AllianceEmblemArtTests` (EditMode, 3): şekil içi dolu/dışı saydam, şekil ve renk farkı, sprite önbelleği.
- `AllianceTests.Emblem_LeaderCanSet_OthersCannot_AndOutOfRangeIsRejected` (EditMode): R5/R1 yetkisi, aralık reddi, kayıt.
- `WorldMapRoutePreviewPlayModeTests.HudChip...`: kalkan/keşif/taşınma servislerinin `Game`e bağlı olduğu ve operasyon durum satırının göründüğü doğrulanır.
- `VipLevelUpPlayModeTests` (PlayMode, 1): VIP 1'e ulaşınca banner açılır, seviye doğru, kapatılabilir; kare yazılır.
