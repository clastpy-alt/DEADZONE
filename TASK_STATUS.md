# TASK_STATUS  (PENDING · IN_PROGRESS · TEST_REQUIRED · COMPLETED · BLOCKED)

- COMPLETED (kod kapısı) · 2026-12-01 7.txt: 5 GB bütçe testi + PERFORMANCE_BUDGET kategori doğrulaması + büyük varlık kopya koruması (EM 19/19). 6.txt boş (B-033); 8.txt girdi paketi yok (B-034, bloke). 5.txt temiz klon kapısı: 1204/1219 + 15 atlandı (0 hata).
- COMPLETED · 2026-12-01 5.txt NET.04: yerel sosyal grafik (arkadaş/engel/PM, sanitize, kapak). Test: EM 25/25. Gerçek çok oyunculu teslimat arka uç gerektirir (bloke).
- COMPLETED · 2026-12-01 5.txt NET.01–03 istemci temeli: kimlik bağlama, ortam config, sunucu zaman koruması, sunucu kataloğu/seçimi. Test: EM 24/24. 4.txt temiz klon kapısı: 1195/1210 + 15 atlandı (0 hata).
- COMPLETED · 2026-12-01 4.txt VIP ödülleri: seviye başına tek seferlik ödül + ilk satın alma bonusu (kayıtlı). Test: EM 56/56. 3.txt temiz klon kapısı: 1191/1206 + 15 atlandı (0 hata).
- COMPLETED · 2026-12-01 3.txt EV.06 çekirdeği: günlük şans çarkı (deterministik, tek spin, all-or-nothing). Test: EM 23/23 hedefli. Çark UI'sı EV.07 görsel iş.
- COMPLETED · 2026-12-01 3.txt EV.04 çekirdeği: haftalık WS eşleşme (deterministik), 7 günlük hedef rotasyonu, günlük puan tavanı, tek ödeme, hafta dönüşü. Test: EM 63/63. 2.txt temiz klon kapısı: 1184/1199 + 15 atlandı (0 hata).
- COMPLETED · 2026-12-01 2.txt AL.09 çekirdeği: ittifak kayıt göçü (idempotent) + R1–R5 izin matrisi. Test: EM 61/61 hedefli. AL.08 görsel cila sanat varlığına bağlı (ertelendi).
- COMPLETED · 2026-12-01 2.txt AL.07 çekirdeği: sohbet (kanal/izin/hız sınırı/tag temizliği), duyuru, günlük, diplomasi teklifleri. Test: EM 65/65. Tam PlayMode kapısı: 113/115 + 2 atlandı (0 hata).
- COMPLETED · 2026-12-01 2.txt AL.06 çekirdeği: 5 boss (Titan/Venom/Frostborn/Abomination/Patient Zero), haftalık deterministik rotasyon, av başlangıcında bossId + hp ölçeği. Test: EM 59/59.
- COMPLETED · 2026-12-01 2.txt AL.02 çekirdeği: ittifak seviyesi (1–10), kredi, hazine (kapasite + R4 çekim) — kayıtlı. Test: EM 56/56. 1.txt temiz klon kapısı: 1168/1183 + 15 atlandı (0 hata).
- COMPLETED · 2026-12-01 1.txt WM.09 çekirdeği: merkezi kayıt göçü/sanitize (idempotent). Test: EM 25/25 hedefli. Kalan: tam süit doğrulaması.
- COMPLETED · 2026-12-01 1.txt WM.08 çekirdeği: gece/gündüz değerleri, deterministik hava, kalite bütçeleri. Test: EM 25/25 hedefli.
- COMPLETED · 2026-12-01 1.txt WM.07 çekirdeği: biyom başına stratejik hedef, katkı ve tek seferlik sahiplik (kayıtlı). Test: EM 34/34 hedefli.
- COMPLETED · 2026-12-01 1.txt WM.06 çekirdeği: kalkan (72s cap), keşif raporları (24s ömür), üs taşıma (24s bekleme) — hepsi kayıtlı. Test: EM 37/37 hedefli.
- COMPLETED · 2026-12-01 1.txt WM.05 çekirdeği: büyük dünya savaşı (CombatEngine köprüsü, sürü/elit/boss), zafer ganimeti ve kayıp yansıması. Test: EM 46/46 (WM.01–WM.05).
- COMPLETED · 2026-12-01 1.txt WM.04 çekirdeği: büyük dünya görevleri (yolculuk/toplama/dönüş, kapasite, kalıcı, çevrimdışı) + yer imi düğmesi. Test: EM 46/46 (WM.01–WM.04).
- COMPLETED · 2026-12-01 1.txt WM.03 çekirdeği: deterministik dünya varlıkları (kaynak/sürü/elit/boss), uzamsal indeks + arama, kayıtlı yer imleri (max 20, Sanitize). Test: EM 40/40 (WM.01–WM.03).
- COMPLETED · 2026-12-01 1.txt WM.01: büyük dünya temeli (WorldSettings 1200×1200/32, WorldGrid, ChunkStreaming, 8 biyom, TR/EN adlar). Test: EM WorldGridTests+ChunkStreamingTests 12/12 (toplam 28/28). Tam PlayMode 113/115 + 2 atlandı, 0 hata (BUG-032 kapandı).
- COMPLETED · 2026-12-01 BUG-032 PlayMode takılması çözüldü (4a2d7c6): WaitForEndOfFrame batch'te tamamlanmıyordu; ekran görüntüsü testleri yield null'a çevrildi. Hedefli PlayMode 24/25 (1 batch-ortam atlaması). Temiz klon EditMode 1108/1108 + 15 atlandı (4a2d7c6). Tam PlayMode koşuyor.
- COMPLETED · 2026-12-01 Yükleme ekranı doğrulandı: v0.19.2 build (286 MB) içinde gerçek kare `Docs/Screenshots/loading/loading_screen_final.png` (wordmark, siluetler, %62 bar, ipucu, Destek/Ağ/Onar, sürüm etiketi). `LoadingIllustration` zombi siluetleri ufuk bandına taşındı.
- COMPLETED · 2026-12-01 Windows Playtest v0.19.0: 286 MB derlendi (20:16), gerçek exe `-hqtour Docs/Screenshots/hq_v6` → 8 görüntü + RESULT: PASS. Kaynak `ea7aa1b`. Android/cihaz ölçümü yok.
- COMPLETED · 2026-12-01 Araştırma sistemi (tam): 5 dal / 72 teknoloji, çoklu önkoşul + döngü doğrulaması, güç eğrisi (100/150/225/337/506), dal gücü/yüzdesi, sezon penceresi, **ödeme-li araştırma kuyruğu (varsayılan 1, VIP 10 ile +1) + iptal/iade + kayıt temizliği**, 5 dal kartı (yüzde ile filtre), tamamlanma popup'ı, ses kancaları, 72 TR/EN metin. Test: temiz klon tam EditMode **1108/1108 + 15 atlandı, 0 hata** (commit `c2068dd`); hedefli 61/61. Kalan: kategori kartlarının sanat/animasyon cilası (mevcut prosedürel ikonlar), cihaz ölçümü.
- COMPLETED · 2026-12-01 SPEED-001 hızlandırma v2 (Genel + İnşaat/Araştırma/Eğitim, 1dk–8s, SpeedupSummaryPanel; commit 7b62f19/15def2f/b37e9b8) ve temiz klon test düşüşü kök nedeni: `Loc.Inventory` çift `item.cat.equipment` anahtarı Loc statik kurucusunu düşürüyordu → tüm Loc/tarih/sayı testleri zincirleme başarısız (61). Düzeltme `1fce7df`; **temiz klon tam EditMode 1061/1061 + 15 atlandı, 0 hata**. Eksik 25 hızlandırıcı asset'i Unity batch ile üretildi, `_PH` kopyaları ve çift itemId temizlendi, `VALIDATE OK (50 items)`; commit `2f866ab`. TOOL-010: `/pushh` artık guard atlatmayı önermiyor; push yalnız kullanıcının `! git push origin HEAD` komutuyla. Sürüm 0.18.0 (`e7bb0c4`).
- COMPLETED · 2026-12-01 UI-002 bildirim rozeti: `HudBadges` (olay tabanlı sayaçlar, `Changed`), `HudBadgeDriver` (1 sn poll + Inventory/Hero/Construction/GameState olayları), `NavButton` üstünde kırmızı rozet; kaynaklar: ücretsiz kahraman çekimi (Kahramanlar), alınabilir görev sayısı (Görevler); 99+ sınırı. Test: EM HudBadgeTests 3/3, PM HudBadgePlayModeTests 2/2. Ayrıca `devamm.ps1` kuyruk ayrıştırıcısı tüm kimlikleri (UI-/SFX-/VFX-/ANIM-/TOOL-/SPEED-) okur; kuyruk 29 → 41.
- COMPLETED · 2026-12-01 DZ-021 Windows Playtest v0.18.0: 286 MB derlendi (Editor kapalı, boş RAM 7,5 GB), gerçek exe `-hqtour Docs/Screenshots/hq_v5` → 8 görüntü + `RESULT: PASS`. İlk deneme düğme metodu henüz eklenmemişken derlenip hata verdi; eski v0.17.0 korundu, ikinci deneme temiz. Kaynak `8582087`; Android/cihaz ölçümü yok.
- SUPERSEDED · 2026-11-29 DZ-021 (V5 tekrar denendi): boş RAM 0,71–0,74 GB, guard eşiği 6 GB; kullanıcının Editor'ü açık ve kaydedilmemiş sahne var → build, gerçek uygulama turu ve temiz klon yapılmadı. v0.17.0 korunuyor.
- DECISION · 2026-11-29 DZ-012: A/B/C simülasyonu HQ 1–30 (ECONOMY_BALANCE §0.1). Öneri A + C; çalışma zamanı değişmedi. Yeni bulgu DZ-022: Sv.125–150'de nadirlik sırası bugünkü oyunda da bozuluyor (karar bekliyor).

- COMPLETED · 2026-11-30 DZ-023 (kodu + EditMode testleri): BattlePresentationSession kuyruk akışı (QueueStageFight/QueueDefenseWave/ConsumeResult/HasResult), BattleSceneBootstrap (presentation → BattleService → SceneNames.Base, placeholder başlığı gizle), BattlePresentationStage yürüyen zombi hattı (dört sütun, kamera yerel), SceneGenerator.BuildBattleScene, MilitaryPanel kuyruk düğmeleri + precheck engeli + GoToBattle + OnSceneLoaded ile Battle sekmesinde rapor; ApplyBattleSceneResult korundu. EditMode BattlePresentationTests 3/3 GEÇTİ (LineSlots simetrik/önceden, CapFor Low<High, Session_WalkerCount ≤ High cap). PlayMode BattlePresentationPlayModeTests + BattleFlowPlayModeTests yazıldı, Unity batch/PowerShell sınıflandırıcı zaman aşımıyla çalıştırılamadı (BUG_TRACKER B-022).
- BLOCKED · 2026-11-29 Karargâh V4 Windows build: kullanıcının Editor'ü açık (3 süreç ~5,7 GB), boş RAM 0,8–0,9 GB → build ve `-hqtour` yapılmadı; v0.17.0 build korunuyor (DZ-021).
- BLOCKED · 2026-11-29 Karargâh V4 Windows build: kullanıcının Editor'ü açık (3 süreç ~5,7 GB), boş RAM 0,8–0,9 GB → build ve `-hqtour` yapılmadı; v0.17.0 build korunuyor (DZ-021).

- COMPLETED · 2026-11-29 devamm otonom sistemi: `/devamm` becerisi (oturumda tanındı), düz `devamm` için UserPromptSubmit kancası, `Tools/devamm.ps1` (seçim, kilit, 16 sa/40 görev sınırı, kaynak), `devamm.cmd`, dashboard görev kuyruğu, `AUTONOMOUS_SESSION_REPORT.md`. Push koruması artık PowerShell aracını da kapsıyor (önceden yalnız Bash). Dry-run 7/7 güvenlik denetimi OK, seçilen görev DZ-001.

- COMPLETED · 2026-11-29 Karargâh V2 (v0.17.0): HQ 1–30 V1 runtime, subay sınırı 5→150, Hemen Tamamla (atomik kaynak+elmas), premium HQ ekranı + 1–30 tablo + maksimum seviye, eski HQ 31–35 göçü (seviye ve güç korunur), kahraman nadirlik dengesi onarıldı. EditMode 922/922, PlayMode 85 geçti/0 başarısız/1 bilinçli atlanan, 8 HQ görüntüsü + gerçek build görüntüsü, Windows Playtest 259 MB (0 istisna). TEST_REQUIRED: Android/cihaz ölçümü; subay saldırı/SP/savunmanın savaş etkisi ürün kararı.

- BLOCKED · 2026-11-29 GitHub checkpoint: kullanıcı commit/push izni verdi. main/origin yerel dosyalardan doğrulandı; uzak görünürlük/hash, değişiklik ve sır taraması, LFS komutları çalıştırılamadı (izin sınıflandırıcısı zaman aşımı). Stage/commit/push yapılmadı; yeni yüklenen dosya 0. Ham lisanslı varlıklar Git kapsamına alınmadı. Kaynak 0.16.0, çalışan Windows 0.15.0. Yeni test sonucu yok.

- TEST_REQUIRED / BLOCKED · DZ-001 kahraman detay: HeroQuestAbilityBookTests, ItemSource, HeroProgressionTests, HeroPreviewPlayMode yazıldı — koşulmadı.
- IN_PROGRESS / BLOCKED · DZ-002 06.7: LocalizationLayoutPlayModeTests HQ + Marcus/Raven; LocalizationScreenKeyTests eklendi — koşulmadı (TOOL-009). Tamamlandı sayılmaz; yerel commit yok.
Aktif faz: PHASE 09/10 kullanıcı onayı gerektirmeyen kısımlar bitti (v0.11.0); kalan işler harici araç/cihaz/sunucu/izin ister
Son güncelleme: 2026-11-29 (Fab göçü altyapısı, ses yöneticisi, 3D kahraman önizleme, OmniRoute denetimi; Playtest v0.15.0; EditMode 885/885, PlayMode 80 + 1 atlanan, 4580aaa)

Ortam: Unity 6000.6.10f1, URP 17.6.0, Input System 1.20.1, uGUI 2.6.0. EditMode 737/737, PlayMode 57/57 (+1 isteğe bağlı atlandı) — 2026-11-28 23:29 temiz klon, commit 4df15be.

## PHASE 02 görevleri
- COMPLETED      02.00 Cila: bilgi sayfası yerleşimi, toast konumu, kamera yakınlığı, TMP taşma
- COMPLETED      02.01 Veri tabanlı bina sistemi (BuildingDefinition/Database/Instance, azami seviye 35); Validate Buildings temiz; BuildingDataTests 10 test
- COMPLETED      02.02 22 bina türü veri olarak; HQ, Kışla, Hastane, Araştırma Lab., Gıda Çiftliği, Çelik Fabrikası ve (02.5) Depo işlevsel (diğerleri Planned, UI'da kilitli)
- COMPLETED      02.03 Askerî üs ortamı: yer tutucu props (pist, varil, çit, jeneratör, radar, çalı) + bina detayları; ASSET_REGISTER.md notu. TEST_REQUIRED: gerçek cihaz performansı
- COMPLETED      02.04 Bina bilgi sayfası (mevcut/sonraki seviye, maliyet, süre, gereksinim, neden, Topla/Bilgi/Geliştir)
- COMPLETED      02.05 Ekonomi: üretim, Topla, kapasite (bina deposu + Depo bonusu), çevrimdışı 8 saat sınırı, negatif bakiye yok
- COMPLETED      02.06 Gerçek zamanlı yükseltme (UTC, tek yuva, iptal %80, anında bitirme elmasla, çevrimdışı tamamlanma, çift işlem engeli). Yerel saat sınırları ECONOMY_BALANCE.md §7'de; `IGameClock` sunucu zamanına hazır
- COMPLETED      02.07 İnşaat kuyruğu UI'ı (ilerleme, kalan süre, Hızlandır, İptal; onaylı)
- COMPLETED      02.08 ECONOMY_BALANCE.md; test ekonomisi yalnız yeni kayıtlarda (5000/5000/5000/2500/1000/200/100); süre tablosu 30sn/2dk/5dk/15dk; HQ diğer binaları sınırlar
- COMPLETED      02.09 Save V2 + v1→v2 kayıpsız göç (testli); kayıt/yedek asla silinmez
- COMPLETED      02.10 PlayerPower (bina + IPowerSource kancaları); HUD güç göstergesi
- COMPLETED      02.11 Editor otomasyonu (Tools > DEADZONE: Setup Phase 02, Generate Building Database/Level Data/Military Base/Building UI, Validate Buildings/Economy/Save Migration); yeniden çalıştırma kopya üretmez
- COMPLETED      02.12 Testler: 105/105 EditMode. PlayMode testi 02.5'te eklendi
- COMPLETED      02.13 Dokümanlar güncellendi; commit/push (commit a195753 "PHASE 02: askeri us ve ekonomi sistemi (v0.2.0)", GitHub clastpy-alt/DEADZONE main)

## PHASE 02.5 görevleri
- COMPLETED      02.50 Hata düzeltmeleri: çevrimdışı inşaat toast'ı (B-005), Depo işlevsel + `StorageTooSmall` (B-009), Collect/Cancel toast süresi, TMP uyarısı yok, 9 PlayMode testi, `Game.ResetForTests`, seçim durumu hatası (B-013), tek zaman kaynağı (B-014). Cihaz saati manipülasyonu ECONOMY_BALANCE.md §7'de belgeli; sunucu zamanı multiplayer fazına bırakıldı.
- COMPLETED      02.51 PERFORMANCE_BUDGET.md + kalıcı kurallar (CLAUDE.md/MASTER_PROMPT.md). Hedefler HEDEFTİR; gerçek cihaz/Android ölçümü yapılmadı
- COMPLETED      02.52 ART_DIRECTION.md
- COMPLETED      02.53 Blender kontrolü (TESPİT EDİLEMEDİ; kurulum kullanıcı iznine bağlı) + BLENDER_PIPELINE.md
- COMPLETED      02.54 7 bina için ayrıntılı askeri model (Unity içinde primitif birleşimi, malzeme başına birleştirilmiş mesh); HQ + Kışla + Hastane + Lab + Çiftlik + Çelik Fabrikası + Depo; kimlik/seviye/collider/seçim korunur (Unity'de görsel doğrulandı)
- COMPLETED      02.55 7 kademeli görsel sistem (`BuildingVisualTiers`, L1–5…L31–35, eklemeli). Kademe 1 Unity'de görüldü; kademe 2–7 yalnızca EditMode testle doğrulandı, Play'de görsel olarak HENÜZ görülmedi
- COMPLETED      02.57 25 `Mil_*` URP/Lit materyal kütüphanesi (GPU instancing)
- COMPLETED      02.56 Ortam (Upgrade Base Environment, jeneratör işaretli parçalar)
- COMPLETED      02.58 Işık donanımı + LOW/MEDIUM/HIGH profilleri (bake yapılmadı)
- COMPLETED      02.59 Kamera (zoom 26/40, atalet, seçimde odak)
- COMPLETED      02.60 Premium HUD + ikon seti + inşaat sayaç hapı
- COMPLETED      02.61 Bina UI v3: canlı önizleme, karşılaştırma, küçük rozet, Hızlandır
- COMPLETED      02.62 Grafik ayarları paneli (kayıtlı, FPS hedefleri "ölçülmedi" notlu)
- COMPLETED      02.63 Menü araçları (Setup 02.5, Premium HUD, LOD, Validate Graphics, Performance Report — statik)
- COMPLETED      02.64 QA: EditMode 140/140, PlayMode 14/14, 8 ekran görüntüsü 1080x1920
- COMPLETED      02.65 Dokümanlar güncellendi
- TEST_REQUIRED  Gerçek cihaz/Android build FPS ve bellek ölçümleri — ölçülmedi; hiçbir performans hedefi karşılandı olarak raporlanmaz

## PHASE 03.1 görevleri
- COMPLETED      03.10 Kahraman altyapısı: SO tabanlı HeroDefinition/HeroDatabase; ID, isim, portre (geçici), R/SR/SSR/UR (mevcut Rarity), seviye 1–100, yıldız 1–5, saldırı/savunma/sağlık/liderlik, XP, güç, aktif/pasif yetenek verisi. Marcus (R), Raven (SR), Viktor (SSR)
- COMPLETED      03.11 UI: Kahramanlar butonu açık (FeatureRouter); liste, detay, istatistik (+artış), XP çubuğu, maliyet satırları, Eğit / Seviye Yükselt (Unity Play'de elle görüldü ve denendi)
- COMPLETED      03.12 Entegrasyon: Save V3 (v2→v3 geriye uyumlu, SanitizeHeroes), kahraman gücü PlayerPower'a (IPowerSource), seviye maliyeti TrySpendAll (hepsi ya da hiç), `busy` korumalı, çift seviye atlama/kaynak çoğaltma yok
- COMPLETED      03.13 Testler: HeroTests (22) + SaveV2 sürüm güncellemesi (gevşetme değil); Phase031PlayModeTests (5)
- TEST_REQUIRED  Eğit = geçici XP kaynağı; yıldız yükseltme ve yetenek kullanımı sonraki fazlarda; EN dilde ekran elle görülmedi

## PHASE 03.2 görevleri
- COMPLETED      03.20 Envanter altyapısı: ItemDefinition/ItemDatabase (SO), InventoryItemData, InventoryService; 8 kategori, ID/isim/açıklama/ikon/nadirlik/miktar/maks. yığın; Validate Items
- COMPLETED      03.21 İşlevsel eşyalar: kaynak paketleri → ResourceWallet, XP kitapları → kahraman XP, inşaat hızlandırma → inşaat kuyruğu; "Eğit" artık XP kitabı kullanır; geliştirilmemiş sistem eşyaları kullanılamaz (`_PH`)
- COMPLETED      03.22 Envanter UI: kategori filtresi, kart ızgarası, miktar, detay, hedef seçici, Kullan, çoklu kullanım, nadirlik renkleri; Unity Play'de elle denendi (paketler, XP kitabı, seviye atlama)
- COMPLETED      03.23 Kayıt/güvenlik: Save V4 (v3→v4 geriye uyumlu, SanitizeInventory), negatif/çift kullanım/çoğaltma/kayıp korumaları, başlangıç eşyaları bir kez
- COMPLETED      03.24 Testler: InventoryTests (24) + HeroTests/SaveV2 güncellemesi (gevşetme yok) + Phase032PlayModeTests (6)
- TEST_REQUIRED  Tost mesajları, yer tutucu eşya detayı ve EN dil elle görülmedi; araştırma/eğitim hızlandırma, ekipman, parça, özel eşya sonraki fazlarda

## PHASE 03.3 görevleri
- COMPLETED      03.30 Ekipman altyapısı: EquipmentDefinition/Database (SO), merkezi EquipmentConfig (seviye 1–50, büyüme, maliyet), EquipmentInstanceData, EquipmentService; 6 yuva, 12 parça (R/SR/SSR/UR); Validate Equipment
- COMPLETED      03.31 İşlemler: tak/çıkar/değiştir, kaynakla geliştirme (hepsi ya da hiç), istatistik ve güç HeroManager+PlayerPower'a yansır; bir örnek tek kahramanda
- COMPLETED      03.32 UI: hero detayında 6 yuva, ekipman görünümü (liste, karşılaştırma, Tak/Çıkar/Geliştir); Unity Play'de elle görüldü ve denendi (Viktor, silah)
- COMPLETED      03.33 Kayıt V5 (v4→v5 geriye uyumlu, SanitizeEquipment, servis onarımı), başlangıç parçaları bir kez
- COMPLETED      03.34 XP kitabı düzeltmesi: israfsız seçim ve MaxUsable; azami seviyede kitap harcanmaz (testli)
- COMPLETED      03.35 Testler: EquipmentTests (21), InventoryTests (XP kitabı, +2), SaveV2 sürüm güncellemesi (gevşetme yok), Phase033PlayModeTests (4)
- TEST_REQUIRED  EN dilde ekipman ekranı elle görülmedi; ikonlar geçici; ekipman kaynağı (ganimet/mağaza) ve savaş etkisi sonraki fazlarda


## PHASE 03.4 görevleri

- COMPLETED  03.4.1 Tekli, 10’lu ve günlük ücretsiz alım, ağırlıklı nadirlik havuzu, alım bileti ve tekrar ödülü.
- COMPLETED  03.4.2 Altı kahraman, mevcut kimlikler, portre/prefab bağlantıları ve parçayla açma.
- COMPLETED  03.4.3 Merkezi parça maliyetleri ve yıldız bonusu, 1–5 yıldız, istatistik ve güç önizlemesi.
- COMPLETED  03.4.4 Aktif/pasif yetenekler için 1–10 seviye, altın maliyeti, yıldız ve kahraman seviyesi gereksinimleri.
- COMPLETED  03.4.5 Mevcut kahraman panelinde TR/EN alım, sonuç, kilitli kadro, parça ilerlemesi, yıldız ve yetenek ekranları.
- COMPLETED  03.4.7 PlayMode animasyon testi düzeltildi: başsız çalışmada kamera yok, Animator CullUpdateTransforms poz dondurdu; testte AlwaysAnimate. EditMode 219/219, PlayMode 34/34 (+1 isteğe bağlı).
- COMPLETED  03.4.6 Save V6, V5 göçü, çift işlem ve kaynak kaybı testleri. 219 EditMode, 34 PlayMode başarılı.
- COMPLETED  Windows derlemesi 127,6 MB ve 0 hata.
- TEST_REQUIRED  Android kurulu boyutu ve cihaz performansı ölçülmedi.

## Unity'de elle doğrulananlar (Play, Portrait 1080x1920 Game görünümü)
Bina seçimi + bilgi sayfası, yükseltme (maliyet düşer/ilerleme/tamamlanma, güç artar), HQ gereksinimi uyarısı, Bilgi penceresi, İnşaat penceresi, İptal (onay+iade), Hızlandır (onay, 1 Elmas, seviye arttı), Topla (cüzdan arttı), kayıt kalıcılığı.

## Doğrulanmayanlar / açık (bkz. BUG_TRACKER.md)
- TEST_REQUIRED  Topla/İptal toast'ları ekran görüntüsünde elle doğrulanmadı (B-008)
- TEST_REQUIRED  Safe Area gerçek çentikli cihazda; dokunma hissi/performans
- TEST_REQUIRED  EN dil, Yeni Oyun onayı (kullanıcının kaydı silinmesin diye denenmedi), UIGallery

## Önemli tasarım kararları (tekrar sorgulamadan devam et)
- Statik oyun verisi = ScriptableObject (GameConfig, BuildingDefinition/Database, HeroDatabase, ItemDatabase, EquipmentDatabase/EquipmentConfig), oyuncu verisi = PlayerData (JSON, v5). Kaynaklar yalnız `ResourceWallet` ile değişir.
- Zaman tek kaynaktan: `IGameClock` (UTC saniye); `BuildingManager.Now()` geri gitmez.
- Servisler `Game` statik tutucusunda: Config, Saves, Player, Wallet, BuildingDb, Buildings, Upgrades, HeroDb, Heroes, ItemDb, Inventory, EquipDb, Equipment, Clock. Tek GameManager yok.
- Hangi HUD butonunun çalıştığı tek yerde: `FeatureRouter.IsAvailable` (HudFeature.cs).
- Sahneler/prefablar/SO'lar Editor araçlarıyla üretilir; var olan üzerine yazılmaz. Eski sahneler `Setup Phase 02` ile yamalanır (info paneli layoutVersion).
- Placeholder geometri/ikon adlarında `_PH` / `[PLACEHOLDER]`.
- Kod İngilizce, dokümanlar Türkçe. Yalnız yeni Input System.

## PHASE 04 görevleri
- COMPLETED  04.1 Birlik verisi (16 tür x T1-T10, yalnız T1-T3 aktif), eğitim kuyruğu (bina başına tek parti, iptal %80, elmasla bitirme, çevrimdışı teslim), terfi, birlik gücü (PowerCategory.Troop). Save V7 + V6 göçü. EditMode 236/236.
- COMPLETED  04.1-UI Birlik eğitim paneli girişi: Kışla/Tank Fabrikası/Hava Üssü bilgi sayfasından Birlikler sekmesi, Hastane sayfasından Hastane sekmesi (EditMode 571/571; görsel doğrulama yapılmadı)
- COMPLETED  04.2 Takım: 3 kahraman, ön/arka hat, kapasite (liderlik), formasyon ön ayarları, sinerji
- COMPLETED  04.3 9 zombi türü (3 aktif), ZombieBrain durum makinesi
- COMPLETED  04.4 Deterministik savaş motoru (karşıtlıklar, kritik, buff/debuff, kahraman yetenekleri), 30 bölüm, ödül, kayıp, hastane (yaralı/tedavi), üs savunma dalgaları, savaş raporları. Save V8. EditMode 267/267
- COMPLETED  04 UI: MilitaryPanel (kodla kurulur; Birlikler/Eğitim düğmeleri açık): eğitim+terfi, takım, savaş/savunma/raporlar, hastane. PlayMode 36/36 (+1 isteğe bağlı), EditMode 267/267


## PHASE 05 görevleri
- COMPLETED  05.1 Yerel 32x32 dünya haritası (100 yer, sis, arama, koordinat), sefer sistemi (varış/toplama/dönüş, ödül yalnız dönüşte, geri çağırma, çevrimdışı), zombi sürüsü/patron/harabe savaşları
- COMPLETED  05.2 Radar (seviye, enerji, görev yenileme, 7 görev türü, ödül tabloları)
- COMPLETED  05.3 Araştırma (6 kategori, 12 teknoloji, ön koşul, laboratuvar seviyesi, savaş/sefer etkileri, güç)
- COMPLETED  05.4 Arayüz: MilitaryPanel Dünya/Seferler/Radar/Araştırma sekmeleri; Save V9. EditMode 290/290, PlayMode 37/37 (+1 isteğe bağlı)
- TEST_REQUIRED  Gerçek cihaz performansı ve görsel doğrulama yapılmadı

## PHASE 06 görevleri
- COMPLETED  06.1 Gerçek oyun sayaçları (GameStats/ProgressTracker), 25 görev (ana hikâye, bölüm, günlük, haftalık, yan, başarım, eğitim), tek seferlik ödül, dönem sıfırlama
- COMPLETED  06.2 Günlük ödüller: 7 günlük giriş, günlük sandık, haftalık, yeni oyuncu, geri dönüş
- COMPLETED  06.3 Veri tabanlı etkinlikler (Resources/Events.json, 11 etkinlik), takvim, durumlar, geri sayım, kilometre taşı ödülleri; sıralama ödülleri sunucu gerektirir (yapılmadı)
- COMPLETED  06.4 Komutan profili (güç kategorileri, istatistikler, unvan, çerçeve); Save V10; arayüz sekmeleri. EditMode 325/325, PlayMode 38/38 (+1 isteğe bağlı)
- COMPLETED  Windows playtest: Builds/Windows/Playtest/DEADZONE.exe, WindowsBuildTools, build_windows.ps1, masaüstü kısayolu, sürüm etiketi

## PHASE 07 görevleri
- COMPLETED  07.1 VIP 0–20 (puan: giriş/görev/etkinlik/paket; avantaj: günlük sandık, inşaat -%10, toplama +%15, +1 sefer, çerçeveler), mağaza kataloğu (22 ürün, sınır/sıfırlama), sahte ödeme sağlayıcı (başarı/iptal/hata/beklemede/mükerrer/geri yükleme/iade), üyelik, Savaş Bileti (30 gün, 50 seviye). Save V11. EditMode 361/361
- COMPLETED  07.2 Arayüz sekmeleri (VIP/Mağaza/Bilet, sahte mağaza kontrolleri); PlayMode 39/39 (+1 isteğe bağlı), EditMode 361/361; v0.7.0
- NOT_STARTED 07 Gerçek IAP: kullanıcı onayı gerekir (yapılmayacak)

## Stratejik genişleme V2 (STRATEGIC_EXPANSION.md)
- COMPLETED  05.5 Gelişmiş İlerleme: HQ kuralları (1–3 yok, 4–9 Çelik Fab.+dönüşümlü 2. bina, 10–35 Lab+dönüşümlü 2. bina, seviye hedef−1), kilitlenme simülasyon testi (tüm işlevsel binalar azami seviyeye ulaşır), T1–T10 açma tablosu (T10: HQ30+, Kışla 34, Elit Doktrin), 30 araştırma/10 kategori; etkiler ekonomi (üretim, depo, toplama, ödül), inşaat/eğitim/tedavi hızı, savaş (saldırı/savunma/can, branşa özel, kritik, biyolojik savunma) ve etkinlik puanına bağlı. EditMode 379/379, PlayMode 39/39 (+1 isteğe bağlı). v0.7.5
- COMPLETED  06-E Günlük Arms Race (6 dilimli, Resources/ArmsRace.json), Red Alert zombi dalga savunması (Events.json'da red_alert + RedAlertService, üs savunması savaşı), radar düşman/ödül tabloları veriye taşındı (RadarTables.json). EditMode 393/393, PlayMode 39/39 (+1 isteğe bağlı). v0.8.0
- SIMULATED  08 İttifak (çevrimdışı test simülasyonu, GERÇEK SUNUCU YOK; tamamlandı sayılmaz): R1–R5 yetkiler, yardım (simüle üyeler), teknoloji ve bağış, mağaza, Rally, garnizon/takviye, Titan Hunt, haftalık rekabet, raporlar. Save V12. EditMode 429/429, PlayMode 40/40 (+1 isteğe bağlı). v0.9.0. Gerçek sürüm için yetkili sunucu gerekir.
- SIMULATED  08.5 Bölge Kontrolü (çevrimdışı simülasyon, sunucu yok; tamamlandı sayılmaz): 12 bölge (4x3), işgal (komşuluk, kalkan, savaş), ileri operasyon üsleri (ortak inşaat + simüle üyeler), garnizon, simüle rakip baskınları (ev bölgesi korumalı), bölge puanları ve haftalık sıra ödülü. Save V13. EditMode 451/451, PlayMode 40/40 (+1 isteğe bağlı). v0.9.5
- SIMULATED  11 Sezonluk Fetih (çevrimdışı simülasyon, sunucu yok; tamamlandı sayılmaz): 28 günlük sezon, Operation Black Cargo (3 risk seviyesi), haftalık cephe (simüle müttefikler), karantina bölgeleri ve mutant avı, sezon kristali/mağazası/kilometre taşları, simüle sunucu sıralaması; sezon geçişi yalnız sezon verisini sıfırlar, kalıcı ilerleme (bina, kahraman, araştırma, birlik, kozmetik) korunur ve testle doğrulanır. Save V14. EditMode 475/475, PlayMode 41/41 (+1 isteğe bağlı). v0.10.0

## PHASE 09/10 görevleri (kullanıcı onayı gerektirmeyen kısımlar)
- COMPLETED  09 ASSET_LIST.md: 35 varlık, İngilizce Meshy/Tripo/Blender promptları, bütçe/collider/rig/LOD alanları. Gerçek model ÜRETİLMEDİ (harici araç erişimi yok)
- COMPLETED  09 Yer tutucu ses: ProceduralAudio + AudioDirector (sahne müziği, buton tıkı, ödül/hata sesi, müzik/efekt ayarı). Lisanslı müzik/ses PENDING
- COMPLETED  10 Ultra kalite + 30/60 FPS seçeneği; ObjectPool + harita karo havuzu; panel yenileme azaltıldı
- COMPLETED  10 PerformanceProbe + `measure_windows.ps1`: Windows PC ölçümü 60 FPS (RX 580, 540x960, 164 MB). MOBİL ÖLÇÜM YOK
- COMPLETED  10 Yerelleştirme paketleri (Resources/Localization/*.json, yeni dil kod gerektirmez); LiveDataValidator; ECONOMY_TABLES.md + denge testi (ücretsiz oyuncu ödeyenin %71'ini kazanır)
- COMPLETED  UI: sekme kırmızı noktaları (alınabilir ödül)
- PENDING   09 gerçek 3D/animasyon/VFX/ses (harici araç ve lisans gerekir) · 10 Android cihaz ölçümü · yönetim paneli (sunucu gerekir) · yayın (onay gerekir)

## UNITY_TOOLKIT V1.0 (2026-11-28)
- COMPLETED  Resmî paketler: ProBuilder 6.1.4, AI Navigation 2.0.17, Animation Rigging 6.6.0, Addressables 5.0.0, Memory Profiler 1.2.1, Cinemachine 6.6.0, Terrain Tools 5.3.4; Burst/Collections/Mathematics/Shader Graph zaten vardı. `UNITY_TOOLKIT.md`, `UnityToolkitTests` (EditMode 589/589, PlayMode 52/52 +1 isteğe bağlı). Entities/DOTS eklenmedi.
- PENDING    Addressables grup/build profile, Memory Profiler mobil snapshot, paket boyut etkisi Windows/Android ölçümü, sahne/prefab entegrasyonu (PHASE 09–10)

## AI toolchain (öncelikli görev, tamamlandı)
- COMPLETED  Serena 2.1.0, Context7, Unity Agent Plugin 0.1.10-beta, Unity MCP 10.3.0 doğrulandı (bkz. AI_TOOLCHAIN.md); `.claude/` skills/agents/hooks; EXTERNAL_REFERENCES.md. Hostinger MCP hataları eski, ilgisiz.
- COMPLETED  Yeni oyuncu hedef ipucu (NextGoal), panel başlığında; PerformanceProbe `-perftab`; v0.12.0. EditMode 507/507, PlayMode 42/42 (+1 isteğe bağlı)

Obsidian: [[OBSIDIAN_TEST]] · [[AI_TOOLCHAIN]] · [[EXTERNAL_REFERENCES]] · [[NEXT_TASK]] · [[DEVELOPMENT_LOG]] · [[00_DASHBOARD]]

150

## Dünya haritası 3D yükseltmesi (2026-11-28)
- COMPLETED  Dünya sekmesi canlı 3D low-poly harita: arazi yüksekliği, sektör ızgarası, savaş sisi (kısmen keşif), yol, kaynak/orman/petrol/şehir/hastane/kamp/lab/stratejik/zombi/patron işaretçileri, seviye noktaları, sefer rotaları, hafif animasyonlar, seçim halkası, yakınlaştırma/kaydırma/dokunma. Yedek: eski düz ızgara. EditMode 595/595, PlayMode 56/56 (+1 isteğe bağlı).
- TEST_REQUIRED  Gerçek cihazda dokunma/sıkıştırma ve FPS ölçülmedi; "zombi eklentisi" projede yok (yer tutucu zombiler)

## 08.01 Sunucu kararı (2026-11-28)
- COMPLETED  `SERVER_DECISION.md`: seçenek karşılaştırması (Nakama / UGS / ASP.NET Core / PlayFab-Firebase), öneri ve alternatif, maliyet VARSAYIMLARI, veri sahipliği, ortamlar, yedek/geri yükleme, dünya modeli riski (32×32 ortak dünya için küçük), `08.04` iki hesap kabul akışı, D1–D10 karar tablosu. Servis kurulmadı, harcama yapılmadı.
- PENDING    D1–D10 ürün sahibi kararı; `08.02–08.04` kararlara bağlı
- BLOCKED    10.6.3–10.6.6: Android derleme ortamı ve cihaz yok (`TOOL-006`)

## 05.05 Sefer kontrolü (2026-11-28)
- COMPLETED  `MarchControlTests` (8 test): iki eşzamanlı sefer bağımsız ve bir kez sonuçlanır, dışarı/çalışma/dönüş fazlarında yeniden yükleme ödülü çoğaltmaz, geri çağırma yalnız yoldaki orduda ve aynı saniyede bile çalışır, geri çağrılan ordu yeniden yüklemede bir kez döner, boşalan kaynak ve temizlenen yer yeniden doğana kadar hedeflenemez, sefer sınırı düşünce yoldakiler iptal olmaz. EditMode 702/702.
- COMPLETED  3D haritada geri çağrılan seferin noktası dönüş yolunda doğru yerde (`WorldMapView.MarchProgress`, testli).
- PENDING    Rota değişikliği oyunda yok (yalnız geri çağırma); ağ kopması `08.04`; cihazda kaydırma/yakınlaştırma `05.07`

## Gece oturumu doğrulamaları (2026-11-28)
- COMPLETED  01.6 araçları (`qa_all.ps1`, `qa_quick.ps1`, `RepoHygieneTests`), temiz klon PASS (EditMode 702/702, PlayMode 55 + 1 atlanan). Uzak CI onay bekliyor.
- COMPLETED  Doğrulama testleri: MarchControl 8, LargeBattle 11, RecruitmentFairness 5, MonetizationRules 8, PrivacyGuard 3, ThirdPartyNotices 2; LocalizationLayout 2 (PlayMode).
- COMPLETED  Belgeler: SERVER_DECISION, DATA_INVENTORY, THIRD_PARTY_LICENSES, MONETIZATION_DESIGN, ENVIRONMENTS
- PENDING    Ürün sahibi kararları: sunucu D1–D10, gelir M1–M6, veri Q1–Q7, 06.6 hedefleri, 09.5 görsel onay
- BLOCKED    10.6.3–10.6.6 Android ortamı/cihaz (`TOOL-006`)

## 7.txt FINAL gece oturumu 2 (2026-12-01)
- COMPLETED  §23–24 Gece/gündüz + hava render katmanı: `WorldEnvironmentPresenter`, Base/WorldMap otomatik bağlama, okunabilir gece tabanı, LOW/hareket azaltma sınırları. EditMode 5/5, PlayMode 1/1; kanıt kareleri.
- COMPLETED  §30–32 Premium giriş katmanı: `LoginScreenDecorator`, hesap/misafir/sunucu/ayarlar/dil/sürüm/destek, mevcut Oyna/Yeni Oyun/Dil korunur; 16 yeni Loc anahtarı. PlayMode 1/1; kanıt `Docs/Screenshots/login/01_login.png`.
- COMPLETED  Magenta savaş parçacığı hatası (B-035): URP materyali + magenta piksel testi.
- PENDING    Windows Playtest v0.20.0 build ve `-hqtour` (bu blok tamamlanınca güncellenecek).
- PENDING    7.txt §5–22 sanat üretimi (altı komutan, zombi ailesi, boss animasyonu) — kalite/bütçe kararı; 8.txt B-034 bloke.
- COMPLETED  Windows Playtest v0.20.0 (286 MB): `-hqtour` PASS (hq_v7), `-logintour` PASS (login/build); B-035/B-036 düzeltmeleri dahil.

## GENESIS senkronizasyon checkpoint (2026-12-02)
- COMPLETED  GENESIS Phase 01 denetim, HUD/minimap, kalkan/keşif/taşınma bağlantısı, bölge etiketi ve envanter UI düzeltmesi, VIP seviye sunumu.
- COMPLETED  Build v0.20.0 287 MB; son tam kapı EM 1252/1250, PM 122/119; turlar PASS.
- PENDING    Depoya gönderim: guard nedeniyle kullanıcı komutu gerekli.
- BLOCKED    VIP sonrası tam/temiz klon kapıları bellek nedeniyle durduruldu; 8.txt B-034; Android TOOL-006; gerçek backend.
