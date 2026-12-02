# NEXT_TASK — Sıradaki görev

> **V35 — PROJECT GENESIS (2026-12-02):** `GENESIS_AUDIT.md` tam denetim (P0 yok; P1 kopuk servisler/eksik sosyal-VIP-WS UI; P2 placeholder/cihaz; G-01…G-08 planı). Phase 02: `WorldShieldService/ScoutService/RelocationService` artık `Game`e bağlı, dünya haritasında operasyon satırı. Phase 03: gerçek build ekran görüntüleri (`Docs/Screenshots/genesis`), ev haritası bölge etiketi hatası düzeltildi. Phase 07: envanter HIZLANDIRMA düğmesi nav üzerine taşındı. Phase 08/09: `GENESIS_BALANCE_REVIEW.md` (%71 ücretsiz/ödeyen; onaylı karar değişmedi), `GENESIS_MULTIPLAYER_READINESS.md` (Nakama compose var, sunucu kapalı; yerel simülasyon). Build v0.20.0 **287 MB (16:04)**, `-hqtour`/`-logintour` PASS; tam kapı EM **1252/1250**, PM **122/119**; temiz klon kapısı koşuyor. Sırada: G-02 sosyal ekran, G-03 VIP sunumu, profesyonel sanat/animasyon, gerçek backend (onay). Push yok.

> **V31 (2026-12-01):** Windows Playtest **v0.19.0** derlendi (286 MB, 20:16) ve gerçek exe `-hqtour` **RESULT: PASS** (8 görüntü, `Docs/Screenshots/hq_v6`). Kaynak `ea7aa1b`. Temiz klon tam EditMode **1108/1108 + 15 atlandı** (`c2068dd`). Sırada: tam PlayMode süiti, araştırma ekranının gerçek oyunda görsel kontrolü, kategori/node sanat varlıkları. Engelliler: GFX-001/002 (Fab), DZ-015 (Android SDK), push.

> **V30 (2026-12-01):** Araştırma çekirdeği tamamlandı: 5 dal (Ekonomi/Askerî/İnşaat/Savunma/Sezon), 72 teknoloji, çoklu önkoşul + döngü doğrulaması, 100/150/225/337/506 güç eğrisi, dal gücü/yüzdesi, yapılandırılabilir sezon penceresi (sezon dışı `SeasonLocked`), 72 TR/EN metin; EM temiz klon **1108/1108 + 15 atlandı** (`c2068dd`). Sırada: Teknoloji Merkezi/araştırma ağacı UI'ının spec'e göre yeniden düzenlenmesi (5 kategori kartı, detay paneli, hızlandırıcı popup, tamamlanma animasyonu/ses kancaları), ardından tam EM + PlayMode + v0.19.0 build. Engelliler: GFX-001/002 (Fab), DZ-015 (Android SDK), push (kullanıcı komutu).

> **V28 (2026-12-01):** Yedi maddelik paket kod olarak tamamlandı (commit `a1a14d1`): UI-007 hızlandırıcı seçici (inşaat/araştırma/eğitim), SFX-001 entegrasyonu ([PLACEHOLDER] tonlu `SoundService`), VFX-001 savaş sahnesi, UI-004 ödül uçuşu, UI-005 bina çipleri, UI-006 görev izleyici, ANIM-001 Attack/Death tetikleyicileri. Hedefli EM **18/18**. **Şimdi:** tam PlayMode süiti koşuyor; ardından temiz klon tam EditMode, HUD görsel kontrolü, **v0.19.0 Windows build + `-hqtour`**. Açık kalan: SFX/VFX/UI-004/005/006/ANIM için PlayMode görsel-ses doğrulaması (panoda `[/]`), ANIM LOD2 davranışı. Engelliler: GFX-001/002 (Fab), DZ-015 (Android SDK), push (kullanıcı `! git push origin HEAD`).

> **V24 (2026-12-01):** dosya bütünlüğü kapısı (`Tools/file_integrity.py` + PostToolUse kancası + `.githooks/pre-commit`), DZ-012 (A+C), DZ-022, DZ-023 **tamamlandı**; EditMode 994/996, PlayMode 106/108 (2 isteğe bağlı atlandı), commit `e9cecd0`. Gerçek hata düzeltildi: `BattleSceneBootstrap` yalnız ilk sahnede ekleniyordu, Battle sahnesinden Base'e dönülmüyordu (`sceneLoaded` ile her yüklemede). Yedek: `C:\GameDev\Backups\DEADZONE` (kod bundle + lisanslı varlık zip + SHA-256), `Tools/backup_local.ps1`. Proje kopyası `C:\GameDev\DEADZONE` (orijinal OneDrive klasörü silinmedi; kopyada EditMode doğrulanınca geçiş kullanıcıya bırakılır). **Kullanıcı eylemi:** `! git push origin HEAD` (kanca engelliyor, ~240 commit). **DZ-021 tamam (2026-12-01):** Windows Playtest v0.17.0 derlendi (285 MB, 5,9 dk), gerçek uygulamada `-hqtour` RESULT: PASS (8 görüntü, `Docs/Screenshots/hq_v4/build`); `C:\GameDev\DEADZONE` kopyasında EditMode 994/996. Cihaz/Android ölçümü yok. Sıradaki: kullanıcı push'u ve klasör geçişi onayı, DZ-001/002/003 PlayMode/commit doğrulaması, GFX-004/DZ-004 kararları.

> **V23 DZ-023 (tamamlandı, V24 notu yukarıda):** BattlePresentationSession kuyruk akışı, BattleSceneBootstrap Battle Service entegrasyonu, BattlePresentationStage yürüyen zombi hattı, SceneGenerator.BuildBattleScene, MilitaryPanel kuyruk düğmeleri + precheck engeli + döndüğünde Battle sekmesinde rapor. EditMode BattlePresentationTests 3/3 GEÇTİ. PlayMode BattlePresentationPlayModeTests + BattleFlowPlayModeTests yazıldı, Unity batch/PowerShell sınıflandırıcı zaman aşımıyla çalıştırılamadı (BUG_TRACKER B-022); git commit 8920839 bilgisi dosyada kalmış, `git add`/`git commit` kilitli. Sonraki güvenli görev (daha sonra): DZ-001 + DZ-002 + DZ-003 — kod hazır, Unity batch testleri + yerel commit TOOL-009/B-022 ile bekliyor.

> **V21 GFX-006:** Golem TITAN görsel prototipi hazır (yalnız görsel). Sıradaki: **DZ-024 (P1)** lisansı doğrulanmamış `Resources` setleri build'e girmesin (İnşaat NoAI propları + doğa + zombi seti), sonra DZ-006 Marcus LOD.

> **V21 DZ-005:** dünya haritası yakın görünümünde gerçek yürüyen zombiler doğrulandı. Savaş görseli ayrı görev (DZ-023, 04.4.3'e bağlı). Sıradaki: GFX-006 Golem önizleme, DZ-006 Marcus LOD.

> **V21 (2026-11-30):** GFX-005 doğa katmanı Unity'de doğrulandı (kayalar + dağ arka planı; gerçekçi ağaç kapalı). Sıradaki bağımsız görevler: DZ-005 Zombie_Walker dünya haritası, GFX-006 Golem önizleme, DZ-006 Marcus LOD. GFX-004 ve DZ-004 kullanıcı kararı bekliyor; GFX-001 fab.com lisans doğrulaması bekliyor.

> **V20 (2026-11-29):** DZ-001/002/003 **[x]** (394a8d1), GFX-003 inşaat sahası **[x]** (Unity'de doğrulandı). **Kullanıcı görsel kontrolü gerekiyor:** `Docs/Screenshots/graphics_overhaul_v20/04_construction_active.png` — Dekogon propları NoAI lisanslı olduğu için AI incelemedi; gerçekçi PBR proplar ile düşük poligonlu düz renk binalar arasında stil uyumsuzluğu riski var. Bu karar GFX-004 (fabrika yerleşimi) ve GFX-008'in yönünü belirler. Bağımsız sıradaki: **GFX-005** Mountain Terrain dünya haritası test bölgesi (NoAI değil), sonra DZ-005 Zombie_Walker, GFX-006 Golem, DZ-006 Marcus LOD, DZ-021 build (RAM ≥ 6 GB ise). Push: yerel 216 commit önde, ayrı onay gerekir.

> **V19 grafik entegrasyonu (2026-11-29, commit YOK — derlenmedi):** VaultCache'te 3 gerçek Fab paketi (Construction Vol.1/Vol.2, Stone Golem; Unity biçimi) doğrulandı, seçili alt kümeler optimize edilip `Assets/_Game/Art/Fab/` (git dışı) içine kondu. Kod: `ConstructionSiteDressing` (yükseltme sürerken inşaat propları), `FabConstructionImportRules`, menü `Tools > DEADZONE > Fab > Build Construction Dressing Set`, testler 3 dosya. **Sıradaki adım (boş RAM ≥ 6 GB, Editor kapalı):** (1) `-executeMethod Deadzone.EditorTools.FabConstructionDressing.Build` veya menü, (2) EditMode `ConstructionSiteLayoutTests;FabConstructionAssetTests;AssetManifestTests` + PlayMode `ConstructionSiteDressingPlayModeTests`, (3) yükseltme ekran görüntüsü (NoAI: görsel AI'ya verilmez, piksel istatistiğiyle doğrulanır), (4) geçerse yerel commit → GFX-003 `[x]`. Ardından DZ-001/002/003 batch testleri. Görevler: GFX-003…GFX-008 (pano).

> **Gece oturumu özeti (28 Kasım):** kalite kapısı (`Tools/qa_all.ps1 -Clean`) kuruldu ve ilk koşuda HEAD derleme hatasını yakaladı (düzeltildi). Eklendi: 6 doğrulama test seti, SERVER_DECISION, DATA_INVENTORY, THIRD_PARTY_LICENSES, MONETIZATION_DESIGN, ENVIRONMENTS. **Ürün sahibi kararı bekleyenler:** sunucu D1–D10, gelir M1–M6, veri Q1–Q7, 06.6 hedefleri, 09.5 görsel yön. **İzin bekleyen:** Android Build Support/SDK kurulumu (`TOOL-006`). Oturumda 9 saatlik bir boşluk oluştu (neden belirsiz, bkz. DEVELOPMENT_LOG). Ayrıntı: [[DEVELOPMENT_LOG]].

Güncelleme 2026-11-29 · Windows Playtest **v0.15.0** (kaynak `66a7695`, 233 MB) · Save V15. Son kayıtlı EditMode 865/865, PlayMode 75 başarılı + 1 isteğe bağlı atlandı (af1f939; temiz klon kapısı 2097d96'da geçti). Bu oturumda: rota önizlemesi, azaltılmış hareket, bildirim önceliği, takım şablonları + hızlı dizilim, kahraman ve branş dengesi, ekipman sökme/kilit/set, zorluk eğrisi. Sırada: formasyon önayarı/sinerji karşılaştırması (03.1.4), ekipman üretimi (03.3.2), pozisyon geri bildirimi (04.2.2). **04.3.2** kodlandı (`IsSpawnable`, boss yedekleri, testler); Unity doğrulaması bekliyor. `06.3–06.5` sonrasında PlayMode tekrar koşulmadı.

Yeni oturumda CLAUDE.md, AGENTS.md, bu dosya ve TASK_STATUS.md'yi oku.

## Güncel görev seçimi

- **devamm (kalıcı, V26):** kaynak `00_DASHBOARD.md` → "devamm görev kuyruğu". DZ-001/002/003 ve Karargâh işleri `[x]`. Sıradaki onaylı açık işler: **UI-002** (P1 bildirim rozeti) → **SFX-001** (P2 ses altyapısı) → **VFX-001** → **UI-004/005/006** → **UI-007** → **ANIM-001**. Engelliler: DZ-021 (RAM ≥ 6 GB), GFX-001/002 (Fab lisans/indirme), DZ-015 (Android SDK izni).
- **Kullanıcı adımı:** push için `! git push origin HEAD` (guard Bash+PowerShell'i izler; bilerek atlatılmaz).
- **Karargâh V4 build:** Editor kapalı + boş RAM ≥ 6 GB olunca `powershell -ExecutionPolicy Bypass -File build_windows.ps1`, ardından `-hqtour` doğrulaması (DZ-021).

- **Karargâh V2 — TAMAMLANDI ve doğrulandı (2026-11-29, v0.17.0, push YOK):** runtime bağlantısı, subay sınırı 5→150, premium ekran (önizleme, subay karşılaştırması, gereksinim + Git, kaynak var/gereken, Hemen Tamamla, süre + Yükselt, 1–30 tablo, maksimum seviye), göç (31–35 korunur), 8 görüntü `Docs/Screenshots/hq_v1/` + build görüntüsü. EditMode 922/922, PlayMode 85/0/1 atlanan. Açık ürün kararı: subay saldırı/SP/savunmanın savaşa etkisi (SP tanımsız). Sıradaki: kullanıcı sırasına göre kahraman detay kalanları → 06.7 yerelleştirme (yeni HQ metinleri EN/TR taşma testine eklenmeli).

- **ÖNCELİK — güvenli GitHub checkpoint (2026-11-29):** yalnız yedekleme; yeni geliştirme yok. Kullanıcı commit/push izni verdi. Terminal sınıflandırıcısı engeli kalkınca git status/diff + sır/lisans incelemesi + remote görünürlük + LFS kontrolü; yalnız incelenen gerekli dosyaları stage/yerel commit/push, uzak hash eşleştirmesi. Şu an commit/push yok. Fab ham dosyaları, lisansı belirsiz terrain/ArtSource, kişisel workspace/log/cache ve incelenmemiş MCP paket değişiklikleri dışarıda tutulmalı. Sonra kahraman işi → 06.7.

- **Son ilerleme (doğrulanmadı):** ability_book asset + meta + ItemDatabase bağlantısı eklendi. Günlük savaş görevi 3, yan sefer görevi 5 kitap verir; QuestService.Inventory Game tarafından bağlandı; ItemSources Quest eklendi. Boş yetenek sekmesinde Yakında gösterimi ve iki yeni servis testi yazıldı. Bu değişiklikler henüz derlenmedi/test edilmedi. Unity stop/refresh ve terminal doğrulaması aynı izin sınıflandırıcısı zaman aşımıyla engellendi. Sınıf ekipmanı, diğer kahraman verilerinin boşaltılması, sefer ödülü sunumu/ekonomi, PlayMode testleri ve görsel kontrol hâlâ bekliyor. 06.7'ye önceki görev bitmeden geçilmez.

- **ÖNCELİK — kullanıcı sırası:** önce kahraman detay ekranını tamamla, ardından **06.7 yerelleştirme testi** (TR/EN mağaza metinleri ve webden sınırlar, taşma testleri, ana ekranların iki dilde görsel kontrolü, eksik anahtar taraması). Kahraman işi henüz tamamlanmadı: kitap tüketimi ve HQ yönlendirmesi kaynakta kısmen var; item asset/veritabanı üretimi, gerçek görev/sefer kitap ödülleri + ItemSources, sınıfa göre ekipman sunumu, Marcus dışı Yakında, testler/görsel kontrol ve yerel commit bekliyor. Terminal/Unity izin sınıflandırıcısı zaman aşımı nedeniyle doğrulama engelli; [[BUG_TRACKER]].

- **V4.0 durum (2026-11-29, 494b881):** 04.3.2 bitti (EditMode 891/891). **Premium Marcus** (Fab Renegade) ve **FREE Zombie Male AAB** lisansları kaydedildi, `Art/Fab/` (git dışı) altına 1024 px dokularla alındı, URP'ye çevrildi, ortak humanoid animatöre bağlandı; Marcus 3D önizlemede premium modelle açılıyor (PlayMode 2/2, görsel kontrol `Logs/tour/hero_preview_marcus.png`). Araç: `Tools > DEADZONE > Fab > Build Premium Models`.
- **Sıradaki:** (1) Marcus mobil LOD: ~132 K üçgen, hedef ≤40 K (Blender decimate, iskelet korunarak). (2) Zombie_Walker'ı dünya haritası yakın zoom / savaş görseline bağla (~21 K üçgen, kalabalık için LOD/impostor). (3) Windows build: Unity Editor açık + boş RAM ~1 GB (koruma 6 GB ister) → Editor kapatılınca `pwsh -File Tools/build_recovery.ps1`. (4) Ses paketi (`freegamesoundsvol1`, AI üretimi) İndirilenler'de: lisans kaydı + `SoundCatalog`. Yosun/ikon paketleri AI-yasak: yalnız dosya işleme; ikon paketi kullanıcı tarafından reddedildi.

- **Derleme (bekliyor):** kaynak sürümü 0.16.0 (`0e2c29e`), ama Windows Playtest derlemesi sistem belleği kritik düşük olduğu için **durduruldu**; son çalışan sürüm v0.15.0 yerinde ve bozulmadı (`Builds/Windows/Playtest`). İstendiğinde yeniden derlenecek (bellek rahatlayınca; temiz klonda ~13 dk).

- **Kullanıcı kararı (OmniRoute):** test combo'larını (`deadzone-smart/dev/fast/v2`) oluşturmak için panoda elle girmek, `manage` kapsamlı geçici belirteç vermek ya da DB yazmasına izin vermek gerekir; ayrıntı AI_TOOLCHAIN.md §3.
- **Kullanıcı adımı (Fab):** paketleri Fab'dan indirip `FabInbox/<id>/` içine koy; makinede indirilmiş paket yok (FAB_ASSET_LIBRARY.md §4).
- **Tamamlandı (Fab'dan bağımsız):** 3D kahraman önizleme (`HeroPreviewScreen`) ve merkezî ses yöneticisi. **Sıradaki:** Renegade ve ses paketi gelince `HeroDefinition.modelPrefab` / `SoundCatalog` doldurulacak; bina görsel aşamaları ve dünya haritası zombi LOD'u paketlere bağlı.

- **09.5** · Mevcut `QualitySample` varlıklarını, öncesi/sonrası görüntülerini ve oynanış akışını doğrula. Görsel yön proje sahibi onayı bekliyor.
- **06.6** · Yerel ölçüm kodu ve plan hazır (`c84bf4a`). Kalan: D1/D7/D30 hedeflerinin ürün sahibi onayı ve beta ölçümü.
- **10.6** · Android/iOS ölçümü ENGELLİ: Android Build Support, SDK/NDK/JDK ve cihaz yok (`BUG_TRACKER.md` `TOOL-006`). Yazılım kurulumu için kullanıcı izni gerekir.
- **08.01** · Karar belgesi hazır: [[SERVER_DECISION]] (öneri Nakama kendi barındırma, alternatif ASP.NET Core, `08.04` kabul akışı, D1–D10). Kararlar ürün sahibinde. `08.02–08.04` onaydan sonra, yetkili test ortamı ister.

Faz altı promptlar, ön koşullar ve kabul ölçütleri [[00_DASHBOARD]] içinde. Cloud checkout’unda ilgili kaynak commit’lerini doğrula, eksikse eski dalda tamamlanmış işi baştan yazma. `05.08`, `02.11`, `02.12`, `04.3.4` (`bac46fc`) ve `04.4.6` (`348c4cf`) mevcut. `09.17` yükleme altyapısı hazır (`bea10b0`). Komutan Profili'nin commit dışı değişikliklerini koru.

## 28 Kasım devralma

- 04.1-UI (73c5e31), Kışla/Tank Fabrikası/Hava Üssü → Birlikler ve Hastane → Hastane. Geçici 1080×1920 Unity testi dört rotada geçti. Önceki EditMode XML sonucu 571/571. Yeni tam test koşusu kaydedilmedi.
- Codex CLI, Blender MCP ve Unity MCP doğrulandı. Watchdog yerel yeniden deneme ve heartbeat testinden geçti. OmniRoute birincil çağrısı ve rota sırası doğrulandı. Canlı fallback testi bekliyor. Bkz. [[AI_TOOLCHAIN]].
- Grafik önceliği 09.5 kalite örneğinin onayı. Tank Fabrikası ve Hava Üssü kartlarında TF/AB yer tutucuları var. Sonraki mobil ölçüm 10.6.5. Kurulu toplam tavanı tüm indirilen içerik dahil 5 GB (4,5 GB plan, 0,5 GB rezerv).

## Önceki durum

- Altı kahraman veri tabanında. Marcus, Raven ve Viktor başlangıç kadrosunda, diğer üçü alımla veya parçayla açılır.
- Olasılıklar R %60, SR %30, SSR %9, UR %1. Ücretsiz alım 00.00 UTC'de yenilenir. Varsayılan ödül bir bilet ve kilitli kahraman başına açılma eşiğine kadar en fazla beş parçadır.
- Save V6, V5 ilerlemesini korur. 219 EditMode ve 34 PlayMode testi geçti. Bir isteğe bağlı ekran görüntüsü testi Explicit olarak bekliyor.
- Windows derlemesi 127,6 MB ve 0 hata.
- Android kurulu boyutu ve cihaz performansı ölçülmedi.

Animasyon testi düzeltildi (PlayMode 34/34). PHASE 04–07, 05.5, 06-Etkinlikler tamam; PHASE 08, 08.5 ve 11 çevrimdışı SİMÜLASYON olarak bitti (v0.10.0, gerçek sunucu YOK; tamamlandı sayılmaz). Sıradaki bağımsız işler: (1) PHASE 10 optimizasyon: Windows build üzerinde ölçüm ve statik rapor (Android/cihaz ölçümü için cihaz gerekir); (2) PHASE 09 grafik/ses: harici sanatçı varlığı/yazılım kurulumu gerekir, kullanıcı izniyle; (3) gerçek sunucu mimarisi (PHASE 08/08.5/11 için yetkili backend) — kullanıcı kararı. Yayın, push, harcama yapılmaz. Oynatmak için masaüstü `DEADZONE - PLAY`.

Obsidian: [[OBSIDIAN_TEST]] · [[TASK_STATUS]] · [[DEVELOPMENT_LOG]] · [[00_DASHBOARD]]

## Arşiv · AI TOOLCHAIN UPGRADE V4 duraklatma noktası
Duraklatma noktası (kayıtlı, kod commit'li): v0.11.0 Windows build'i güncel; PlayMode 42/42 (+1 isteğe bağlı), EditMode 506/506.
Tamamlanan: PHASE 04–07, 05.5, 06-Etkinlikler, 08/08.5/11 (SIMULATED), PHASE 09/10'un onay gerektirmeyen kısımları (ses yer tutucusu, Ultra/FPS, ObjectPool, PerformanceProbe, yerelleştirme paketleri, LiveDataValidator, ekonomi tabloları, ASSET_LIST.md, sekme kırmızı noktaları, yeni oyuncu ilk oturum PlayMode testi).
Toolchain bitince dönülecek işler: (1) yeni oyuncu akışı hataları/dengesi için PlayMode ilk-oturum testini genişlet, (2) PHASE 10 kalan: Android ölçümü (cihaz yok), yönetim paneli (sunucu gerekir) — BUG_TRACKER'a işli, (3) PHASE 09 gerçek sanat/ses (harici araç/lisans), (4) sunucu mimarisi kararı (08/08.5/11), (5) kalite turu: boş durum metinleri, hata mesajları, performans.

## ▶ TOOLCHAIN TAMAMLANDI (2026-11-27): Serena, Context7, Unity Agent Plugin, Unity MCP bağlı (bkz. AI_TOOLCHAIN.md). Oyun geliştirmeye dönüldü; yukarıdaki "Toolchain bitince dönülecek işler" listesi geçerli.

## ✅ Dünya haritası 3D yükseltmesi (2026-11-28)
Dünya sekmesi artık 3D low-poly diorama (WorldMapView). Sıradaki mantıklı adımlar: gerçek cihazda dokunma/FPS ölçümü, zombi/patron için gerçek model (eklenti projede bulunamadı), yakınlaştırmada isim etiketleri, sefer gönderirken rota önizlemesi. Bkz. DEVELOPMENT_LOG.

## ✅ UNITY PROFESSIONAL TOOLKIT V1.0 (2026-11-28)
Tamamlandı: ProBuilder, AI Navigation, Animation Rigging, Addressables, Memory Profiler, Cinemachine, Terrain Tools + Burst/Shader Graph. UNITY_TOOLKIT.md, UnityToolkitTests. Entities/DOTS ana projeye eklenmedi. Oyun geliştirmesine dönüldü — sıra: PHASE 09.5 onayı / grafik kalite örneği.

## Devralma notu (28 Kasım 23:47) — 05.07 rota önizlemesi
- Değişen dosyalar: `UI/WorldMapView.cs`, `UI/WorldMapScreen.cs`, `UI/MilitaryPanel.World.cs`, `Visuals/WorldMapMaterials.cs`, `Core/Loc.World.cs`, `Resources/WorldMapPack/routePreview.mat`, testler `RoutePreviewTests`, `WorldMapRoutePreviewPlayModeTests`.
- Son komut: `pwsh -File Tools/qa_quick.ps1 -Platform PlayMode` → 61 geçti, 1 atlandı (commit `922cdd3` zinciri).
- Sonraki adım: 05.07'nin kalanı cihazda (dokunmatik kaydırma, iki parmak, FPS). Aday küçük iyileştirmeler: rota noktalarını hedefe doğru akıtmak, seferin tahmini toplam süresini (gidiş+dönüş) göstermek, rota üzerinde tehdit uyarısı.