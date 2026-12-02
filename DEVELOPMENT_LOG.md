## 2026-12-01 — 7.txt bütçe kapısı; 6.txt/8.txt durumları

**Yapılanlar:**
- `ProjectBudgetTests`: `Assets/_Game` boyutu 5 GB altında, PERFORMANCE_BUDGET kategorileri doğrulandı, büyük varlık kopya koruması.
- 6.txt boş (B-033), 8.txt girdi paketi yok (B-034, bloke) — sahte tamamlanma yok.
- 5.txt temiz klon kapısı: 1219 test, 1204 geçti, 0 hata.

**Durum:** Kodla doğrulanabilen tüm fazlar kapandı; sanat üretimi ve 8.txt varlıkları bekliyor.
**Sıradaki:** 7.txt temiz klon kapısı → final rapor.

---
## 2026-12-01 — 5.txt NET.04 sosyal grafik

**Yapılanlar:**
- `SocialGraphService`: arkadaş listesi (max 50), engel, özel mesaj (300 karakter, tag temizliği, 100 kayıt), okunmamış sayısı.
- Kayıt alanı `social`; testler EM 25/25 hedefli.

**Durum:** 5.txt istemci çekirdeği tamam; gerçek çok oyunculu teslimat arka uç gerektirir (bloke, sahte doğrulama yok).
**Sıradaki:** 5.txt kapısı → 6.txt.

---
## 2026-12-01 — 5.txt NET.01–03 istemci temeli

**Yapılanlar:**
- `SessionIdentity`: misafir/bağlı hesap, tek seferlik bağlama, aktarım uygunluğu.
- `NetEnvironment` + config: üretimde https zorunluluğu, istemcide sır yok.
- `ServerTimeGuard`: 300 sn skew, eski/gelecek zaman reddi.
- `GameServerCatalog` + seçim servisi: bakım/dolu reddi, kayıtlı seçim, TR/EN adlar.
- Testler: EM 24/24. 4.txt kapısı: 1210 test, 1195 geçti, 0 hata.

**Durum:** NET.01–03 tamam; NET.04 sosyal grafik sırada. Arka uç gerektiren NET.05–10 bloke olarak kayıtlı.
**Sıradaki:** NET.04 arkadaş/engel/özel mesaj → 5.txt kapısı → 6.txt.

---
## 2026-12-01 — 4.txt VIP ödülleri

**Yapılanlar:**
- `VipRewardsService`: seviye başına tek seferlik ödül, all-or-nothing, VIP seviye sınırı, bit maskesi.
- İlk satın alma bonusu (satın alma defteri + tek sefer).
- Testler: EM 56/56. 3.txt temiz klon kapısı: 1206 test, 1191 geçti, 0 hata.

**Durum:** 4.txt VIP ödül çekirdeği tamam; paket/BP boşluk analizi sırada.
**Sıradaki:** günlük/haftalık paketler ve BP izleri analizi → 4.txt kapısı → 5.txt.

---
## 2026-12-01 — 3.txt EV.06 şans çarkı

**Yapılanlar:**
- `LuckyWheelService`: günlük tek spin, deterministik segment, all-or-nothing ödül, dolu depo koruması.
- Kayıt alanları (wheelDay/wheelSegment); testler EM 23/23 hedefli.

**Durum:** EV.06 çekirdeği tamam; 3.txt kapısı ve 4.txt sırada.
**Sıradaki:** 3.txt temiz klon EM kapısı → 4.txt ilk fazı.

---
## 2026-12-01 — 3.txt EV.04 haftalık ittifak savaşı

**Yapılanlar:**
- `AllianceWarService`: haftalık deterministik rakip, 7 günlük hedef rotasyonu, günlük 5.000 puan tavanı, tek seferlik haftalık ödeme, hafta dönüşü.
- Kayıt alanları (warWeek/scores/settled) + testler EM 63/63.
- 2.txt temiz klon kapısı: 1199 test, 1184 geçti, 0 hata, 15 atlandı.

**Durum:** EV.04 çekirdeği tamam; EV.05 savaş alanı ve EV.06 özel etkinlikler sırada.
**Sıradaki:** EV.06 boşluk analizi (tekerlek/giriş/boss), 3.txt kapısı, sonra 4.txt.

---
## 2026-12-01 — 2.txt AL.09 kayıt göçü + izin matrisi

**Yapılanlar:**
- `AllianceSaveMigration.Ensure`: tüm ittifak listeleri, negatif değerler ve geçersiz üyeler; idempotent.
- R1–R5 izin matrisi testleri.
- Testler: EM 61/61 hedefli.

**Durum:** 2.txt çekirdek fazları tamam; AL.08 görsel cila sanat varlığı gerektiriyor.
**Sıradaki:** 2.txt temiz klon EM kapısı → 3.txt.

---
## 2026-12-01 — 2.txt AL.07 sosyal temel

**Yapılanlar:**
- `AllianceSocialService`: kanallı sohbet (R4 subay kanalı), tag/control temizliği, 5 sn hız sınırı, 100 mesaj.
- Duyurular (R4+), 100 kayıtlık olay günlüğü, diplomasi teklifleri (48 saat, kabul/ret, tek taraflı ilişki yok).
- Testler: EM 65/65. Tam PlayMode: 113/115 + 2 atlandı, 0 hata.

**Durum:** AL.07 çekirdeği tamam; UI AL.08'de.
**Sıradaki:** AL.09 kayıt göçü + izin matrisi, sonra 3.txt.

---
## 2026-12-01 — 2.txt AL.06 boss rotasyonu

**Yapılanlar:**
- `AllianceBossCatalog`: 5 boss, haftalık deterministik rotasyon, isim/element anahtarları.
- Titan avı başlangıcı bossId ve hp ölçeğini kaydeder; eski kayıtta boş = titan.
- Testler: EM 59/59 (AllianceBoss + Alliance + Utility).

**Durum:** AL.06 çekirdeği tamam; tam PlayMode kapısı sırada (düzenleme yok).
**Sıradaki:** AL.07 sosyal sistemler.

---
## 2026-12-01 — 2.txt AL.02 ittifak ilerlemesi + 1.txt kapısı

**Yapılanlar:**
- `AllianceProgressionService`: seviye eşikleri 1–10, kredi, hazine (seviye başına 2.000 kapasite), R4+ çekim.
- Kayıt alanları ve bozuk kayıt sanitize; testler EM 56/56.
- 1.txt temiz klon tam EditMode: 1183 test, 1168 geçti, 0 hata, 15 atlandı (55170f0).

**Durum:** 1.txt çekirdek fazları tamam (kapı yeşil); 2.txt AL.02 çekirdeği tamam.
**Sıradaki:** tam PlayMode kapısı → AL.06 boss çeşitliliği.

---
## 2026-12-01 — 1.txt WM.09 kayıt göçü

**Yapılanlar:**
- `WorldSaveMigration.Ensure`: eski kayıtlarda null listeler, sınır dışı hedefler, negatif zamanlar ve geçersiz üs koordinatı güvenli hale getirilir; idempotent.
- Testler: EM 25/25 hedefli.

**Durum:** 1.txt tüm fazların çekirdeği tamam; tam süit kapısı koşulacak.
**Sıradaki:** temiz klon EM + tam PM; yeşilse 2.txt.

---
## 2026-12-01 — 1.txt WM.08 ortam katmanı

**Yapılanlar:**
- `WorldTimeOfDay`: gün fraksiyonu, gece, güneş açısı/şiddeti, ortam rengi.
- `WorldWeatherService`: biyom bazlı deterministik hava ve yoğunluk.
- `WorldQualityBudget`: LOW/MEDIUM/HIGH bütçeleri (chunk yarıçapı, prop, parçacık).
- Testler: EM 25/25 hedefli.

**Durum:** WM.08 çekirdeği tamam; render entegrasyonu sonraki görsel iş.
**Sıradaki:** WM.09 kayıt göçü + tam doğrulama.

---
## 2026-12-01 — 1.txt WM.07 stratejik hedefler

**Yapılanlar:**
- `WorldObjectiveService`: 8 biyom için birer hedef, 5.000 puanla sahiplik, tek seferlik.
- `WorldObjectiveData` kayıtta; eski kayıtlarda güvenli oluşturma.
- Testler: EM 34/34 hedefli.

**Durum:** WM.07 çekirdeği tamam; ittifak UI sırada.
**Sıradaki:** WM.08 görsel katman iskeleti (kalite/hava/gece-gündüz mantığı), WM.09 optimizasyon.

---
## 2026-12-01 — 1.txt WM.06 kalkan/keşif/taşınma

**Yapılanlar:**
- `WorldShieldService`: UTC kalkan, en fazla 72 saat, uzatma/kaldırma.
- `WorldScoutService`: keşif yolculuğu (10 sn/kare), rapor 24 saat, max 2, Sanitize.
- `WorldRelocationService`: üs koordinatı kayıtta, 24 saat bekleme, sınır kontrolü.
- Testler: EM 37/37 hedefli.

**Durum:** WM.06 çekirdeği tamam; UI ve takviye/rally sırada.
**Sıradaki:** WM.07 ittifak bölgeleri/stratejik hedefler.

---
## 2026-12-01 — 1.txt WM.05 dünya savaşı

**Yapılanlar:**
- `WorldEntityCombat`: sürü/elit/boss savunmaları, CombatEngine ile çözüm, kayıpların dönüş ordusuna yansıması, ganimet ölçeği.
- Görev servisi: savaş görevleri (varışta savaş, zafer/yenilgi, ganimet teslimi), boss için boş yuva kuralı, kayıtta tür/seviye.
- Testler: EM 46/46 (WM.01–WM.05).

**Durum:** WM.05 çekirdeği tamam; rapor UI'sı sırada.
**Sıradaki:** savaş raporu kartı/bildirimi, WM.06 kalkan/keşif.

---
## 2026-12-01 — 1.txt WM.04 dünya görevleri

**Yapılanlar:**
- `WorldMissionService`: kaynak düğümüne yolculuk, kapasite sınırlı toplama, dönüş ve teslim; max 2 görev, iptal.
- Kalıcı UTC durum + çevrimdışı tamamlanma + bozuk kayıt Sanitize.
- Harita düğüm kartına yer imi ekle/kaldır düğmesi.
- Testler: EM 46/46 (WM.01–WM.04).

**Durum:** WM.04 çekirdeği tamam; görev UI ve savaş görevleri sırada.
**Sıradaki:** WM.05 savaş çözümü (CombatEngine köprüsü) + raporlar.

---
## 2026-12-01 — 1.txt WM.03 dünya varlıkları

**Yapılanlar:**
- `WorldEntityGenerator`: seed tabanlı kaynak düğümleri, zombi sürüleri, elit mutantlar, 8×8 chunk bloğunda dünya boss'u; kararlı id'ler.
- `WorldEntityIndex`: chunk bazlı yükleme/boşaltma, `Get`, mesafe sıralı tür filtreli `Query`.
- `WorldBookmarks`: kayıtlı yer imleri (max 20), eski kayıt Sanitize.
- Testler: EM 40/40 (WM.01–WM.03).

**Durum:** WM.03 çekirdeği tamam; UI kalanı sırada.
**Sıradaki:** arama/koordinat git + yer imi kartı; WM.04 ordu hareketi.

---
## 2026-12-01 — 1.txt WM.01 açık dünya temeli

**Yapılanlar:**
- `WorldSettings`: 1200×1200, 32'lik chunk, yapılandırılabilir seed; ev haritası merkezde (584..616).
- `WorldGrid`: tile→chunk→local, sınır, ev↔dünya eşlemesi.
- `ChunkStreaming.Diff`: kamera halkası yükle/boşalt, sınır kırpma.
- `WorldRegions`: 8 biyom, deterministik `BiomeAt`/`TileSeed`, TR/EN adlar.
- `AUTONOMOUS_PROGRESS.md`: faz planı ve kaldığı yer.
- Testler: WM.01 12/12; tam PlayMode 113/115 + 2 atlandı (0 hata).

**Durum:** WM.01 tamam; WM.02 sırada.
**Sıradaki:** kamera matematiği + koordinat navigasyonu + dünya HUD parçası.

---
## 2026-12-01 — BUG-032 PlayMode takılması çözüldü

**Yapılanlar:**
- Kök neden: `WaitForEndOfFrame` batch PlayMode'da hiç tamamlanmıyor; `Phase025ScreenshotTests` + `ResearchScreenPlayModeTests` süiti kilitliyordu.
- 7 gruplu bisect ile doğrulandı; ekran görüntüsü beklemeleri `yield return null` oldu.
- Ek hatalar: çift `loading.long` anahtarı, `LongWaitSeconds` sıfırlaması, QuestTracker sekme dokunma boyutu (80 px), başlangıç altını (1000), HQ Go/Confirm geçiş zamanlamaları.
- Hedefli PlayMode 24/25 (1 batch-ortam Ignore). Temiz klon EditMode 1108/1108 + 15 atlandı (4a2d7c6).

**Durum:** PlayMode tam süit koşusunda; engel yok.
**Sıradaki:** Kullanıcının yeni görevi.

---
# DEVELOPMENT_LOG — DEADZONE: LAST EMPIRE

### 2026-12-01 — Altın para birimi (kayıt v16), Drone filosu + savaş; Gold Mine Planned
- **Ekonomi / kayıt:** SaveMigration V15→V16: eski Elmas bakiyesi Altın’a birleştirildi; mağaza ve anında bitirme harcamaları Altın üzerinden. Drone filosu adımı 10 (DroneService, DroneBase kuralları, aktivasyon/yükseltme).
- **Drone savaş:** `DroneCombatRules.BuildCombatGroups`, `CombatGroup.FromDrone` (arka sıra, `TroopBranch.Aircraft`, `ignoresFrontline`); `SquadService.BuildDroneGroups` → `Game` delegesi; `DroneService` güç kategorisi `PowerCategory.Drone`. Kaynaklar: `TrainingData` (9), `BattleChip` (10); kazanılmış aşamalarda Training Data düşüşü (adım 7).
- **DroneBase (tip 23):** Max seviye 30, Military; HQ 5; slot 0–4 → Lv 1/5/10/20/30’da 1/2/3/4/5 drone; `DroneDefinition` / `DroneCatalog` (`Resources/Drones/Drone_Combat`).
- **Gold Mine → Planned:** `Building_GoldMine.asset` availability Planned; başlangıç binalarından ve pasif üretimden çıkarıldı; `Loc` açıklaması güncellendi; `ProgressionSimulationTests` PvE/etkinlik altın girişiyle uyumlu.
- **UI:** UI-001/UI-003 `AnimatedCounter` kaynak HUD + `BattleResultScreen` (başlık, kayıp, ödül sayımı).
- **Testler:** EditMode tam koşu **1059** (1057 geçti, 2 atlandı); `DroneCombatTests`, `GoldMine_IsPlanned_NotInStartingBase`, `BuildingDataTests` / simülasyon düzeltmeleri. Commit: `06f5ff5` (Altın v16 + drone filosu), `ef3b222` (drone savaş + Gold Mine planned); önceki oturumdan drone adım 1/7/9 commit’leri aynı dalda.
- **Araçlar / dokümantasyon (yan):** OmniRoute kombinasyonları, kalıcı satır-ön eki bütünlük kapısı, `/pushh` ve uzman ajanlar; DZ-021 Windows v0.17.0 HQ turu dokümantasyonu; DZ-012/DZ-022 denge kaydı ve savaş düzeltmeleri (`HudQueueChip` sızıntısı).

### 2026-11-30 — DZ-023 Zombie_Walker savaş görseli (kod + EditMode testleri tamamlandı; PlayMode/test çalıştırma ve git commit Bash kilidiyle bekliyor, BUG_TRACKER B-022)
- BattlePresentationSession (QueueStageFight/QueueDefenseWave/ConsumeResult/HasResult), BattleSceneBootstrap (presentation → BattleService → SceneNames.Base), BattlePresentationStage yürüyen zombi hattı (dört sütunlu LineSlots, kamera yerel), SceneGenerator.BuildBattleScene, MilitaryPanel kuyruk düğmeleri + precheck engeli + GoToBattle + OnSceneLoaded (Battle sekmesine dönüşte rapor göster). EditMode BattlePresentationTests 3/3 geçti (DZ-023 LineSlots + GFX-008 CapFor + session walker).
- PlayMode BattlePresentationPlayModeTests + BattleFlowPlayModeTests yazıldı (tek rapor, tek enerji, tek sefer, Battle sekmesinde rapor; intent olmadan Battle sahnesi hiçbir şey değiştirmez). Unity batch/PowerShell çalıştırılamadı; `git add`/`git commit` de kilitli (güvenlik sınıflandırıcı timeout). Dosyalar yazıya tamamlandı, commit bekliyor.

### 2026-11-30 — DZ-006 Marcus mobil LOD
- Gerçek ölçüm: premium Marcus 128.551 görünür üçgen / 69.655 köşe (8 skinned parça; önceki "≈132K" tahminiydi). Premium model ve önizleme kalitesi korunur.
- `MarcusMobileLodTools`: her parçaya kopya üzerinde Unity Mesh LOD, seviye seçimi açgözlü (en büyük parça önce, LOD0'da baş korunur), seçilen seviye sıkıştırılmış mesh olarak çıkarılır (orijinal bind pose, kemik ağırlıkları, kemik sırası) → `Marcus_Renegade_Mobile` (LODGroup). Satıcı FBX Read/Write geçici açılıp geri kapatılır.
- Sonuç: LOD0 36.821, LOD1 16.881, LOD2 6.079 üçgen. Humanoid avatar + ortak kontrolcü aynı; yürüyüş iskeleti sürüyor (test). `HeroDefinition.mobileModelPrefab` + `PreviewModelFor`: mobil cihaz ve LOW profil mobil kopyayı, masaüstü MEDIUM/HIGH premium'u kullanır.
- Testler: EM MarcusMobileLod 5/5, PM MarcusMobileLod 1/1; tam EM 986/987, tam PM 103/105 (0 hata). Görüntüler `10_marcus_premium.png` / `10_marcus_mobile_lod0.png` (görsel fark çok az, göğüs plakası hafif yumuşak).

### 2026-11-30 — DZ-024 lisans korumalı build
- `LicensedBuildGuard`: build sırasında library.json kaydı Ready olmayan lisanslı setlerin `Resources` klasörü `Resources_NotInBuild` olur (GUID korunur), sonra geri alınır; bilinmeyen klasör = reddedilir. Build penceresinden koruma atlanırsa build başarısız olur; yarım kalan build sonrası editör açılışında geri yükleme. Windows ve Android build yöntemlerine bağlandı.
- Bu makinede: İnşaat (NoAI) ve Mountain Terrain hariç, Zombie (EULA doğrulandı) dahil. Testler: EM LicensedBuildGuard 6/6 + AssetManifest 10/10.

### 2026-11-30 — GFX-006 Stone Golem TITAN HUNT görsel prototipi
- Satıcı prefab/malzemesi dokunulmadan: lav varyantının kopyası `M_Titan_Infected` (koyu gri zırh, kontrollü kırmızı-turuncu enfeksiyon parıltısı), ayrı prefab `Titan_StoneGolem_Infected` (git dışı, **Resources dışında** → build'e girmez). Orijinal mesh 21.892 üçgen ve 60 kemik korundu.
- Animasyon klibi YOK (satıcı): `TitanIdleMotion` yalnız prosedürel nefes/sallanma (omurga, boyun, baş, omuz, kol; ≤4°, azaltılmış harekette dinlenme pozu). Ayrı önizleme sahnesi çalışma zamanında: `TitanPreviewStage`.
- Boss değeri/ödül/mekanik yok. Testler: EM TitanPrototype 4/4 (+ArtPipeline), PM TitanPreview 1/1. Görüntü `09_stone_golem_titan.png`.

### 2026-11-30 — DZ-005 Zombie_Walker dünya haritası yakın görünüm
- Oyuncu bir zombi sürüsünü seçip yakınlaşınca (zoom ≤ 7) o sürünün primitif zombileri yerine havuzdan gerçek, yürüyen `Zombie_Walker` gelir; uzaklaşınca/seçim kalkınca geri döner. `WorldMapZombieCrowd` (havuz, çarpıştırıcı/gölge yok, harita ölçeğine normalize, azaltılmış harekette durur), `WorldMapZombieSet` (git dışı), `WorldMapMarkers.CrowdSize` + tek sürü atlama, `WorldMapView.UpdateCrowd`. Sürü verisi, güç, savaş değeri, dokunma hedefi değişmez.
- Sınır: LOW 3, MEDIUM 5, HIGH 7 (en büyük sürü 7). Model 21.278 üçgen → HIGH en kötü 148.946 (≤ 200k).
- Testler: EM WorldMapZombieCrowd 5/5; PM WorldMapZombieCrowd 4/4 + dünya haritası/doğa/rota 11/11. Görüntü `08_zombie_walker_closeup.png` (5 yürüyen zombi, Asset Store, NoAI değil).
- Kapsam dışı: savaş görseli (04.4.3 savaş sunumu henüz yok) → ayrı görev DZ-023. 10/25/50 zombi masaüstü kare süresi ölçülmedi.

### 2026-11-30 — GFX-005 dünya haritası doğa katmanı (Mountain Terrain)
- Yalnız görsel katman: `WorldMapNature` (yerleşim, deterministik, düğüm/üs çevresine dokunmaz), `WorldMapNatureLayer` (malzeme başına tek birleşik mesh), `WorldMapNatureSet` (git dışı lisanslı set), `WorldMapView` bağlantısı; `WorldMapMarkers` doğa hücrelerinde primitif ağaç/kayayı atlar. Çarpıştırıcı yok; WorldMap, MarchService, düğüm koordinatları ve dokunma hedefleri aynı (test).
- Kayalar 4 varyant (~480 üçgen) ✓. Dağ arka planı: Blender kopyası 9.613→2.883 üçgen, kuzey/doğu kenarında örtüşen 7 karo, batık taban. **Gerçekçi ağaç kapalı** (`useTrees=false`): harita ölçeğinde çıplak dal gibi okunuyor, stilize koni ormanlar kalıyor (kopya 7.594→1.954 üçgen, yaprak kartları korunarak, saklı).
- Yakalanan hatalar: yaprak kartlarını bozan çökertme sadeleştirmesi; yatık ağaç; `.meta` içinde kalan `bakeAxisConversion` yüzünden ters dağ → içe aktarma kuralı sabitlendi + yön testleri (gövde/taç, dağ kenarı).
- Profil: LOW yoğunluk %50 ve dağ yok, MEDIUM %75, HIGH %100. En kötü durum (HIGH) 128.341 üçgen ≤ 150.000; başlangıç yarıçapında 8 prop, 24.081 üçgen, 52 renderer (bütçe < 80).
- Testler: EM WorldMapNature 11/11 + world map 11/11; PM WorldMapNature 3/3 + WorldMapView/Route 8/8. Görüntüler `06_world_map_before/after.png`, `07_world_map_far_after.png` (Asset Store, NoAI değil).

### 2026-11-29 — V20 Unity doğrulaması: V19 kodu derlendi, GFX-003 + DZ-001/002/003 kapandı
- RAM 6,1–6,7 GB → Unity batch açıldı. Import + derleme temiz; `ConstructionDressing.asset` kuruldu (4 çevre + 10 malzeme prop).
- **Bulunan gerçek hatalar:** (1) `LocalizationScreenKeyTests` `using Deadzone.Data` eksik → tüm test derlemesi kırıktı. (2) 3 `.meta` elle yazılmıştı ve ayrıştırılamıyordu → `EquipmentCraftingTests`, `HeroQuestAbilityBookTests`, `EquipmentCraftingPlayModeTests` Unity tarafından sessizce atlanıyordu (hiç koşmamışlardı). (3) `HeroQuestAbilityBookTests` `using Deadzone.Buildings` eksik. (4) Fab doku klasörlerinde LICENSE yok + Golem `.meta` 4096 → ArtValidator yakaladı; LICENSE notları ve Golem 2048 kuralı eklendi. (5) Ekran görüntüsü testi batch'te `WaitForEndOfFrame` yüzünden takılıyordu → kamera RenderTexture yakalaması; ortografik kamera için `orthographicSize` çerçeveleme.
- **Testler (Unity 6000.6.10f1 batch):** tam PlayMode 94/96 (0 hata, 2 isteğe bağlı atlandı); tam EditMode 954/956 → tek hata (ArtPipeline) düzeltildi, Art+Fab 14/14; DZ hedefli EM 13/13; Construction dressing PM 5/5 (göster / tamamla / iptal / kayıt-yükle tek grup / tekrar olayda tek grup / varlık yokken hata yok).
- **Görsel kanıt (NoAI uyumlu, piksel ölçümü):** çelik fabrikası yükseltmesinde 11 prop, ekranın %1,53'ü değişiyor (bina çevresinde), tamamlanınca 0 prop ve fark %0,04. Görüntüler `Docs/Screenshots/graphics_overhaul_v20/` (04 NoAI → git dışı, yerel inceleme).
- Commit: 394a8d1 (DZ testleri) + GFX-003 commit'i. Push yok.

### 2026-11-29 — V19 gerçek Fab varlık entegrasyonu (kod hazır, Unity doğrulaması bekliyor)
- VaultCache: Construction Vol.1 (471 MB, 70 FBX, 109 TGA), Vol.2 (395 MB, 45 FBX, 88 TGA), Stone Golem (115 MB, 1 FBX, 9 PNG 4K) — hepsi Unity `.unitypackage`; Dekogon paketleri NoAI.
- Araçlar: `Tools/fab_unitypackage_extract.py` (GUID korumalı seçici çıkarma, idempotent), `Tools/blender_fab_measure_textures.py` (Blender arka planda gerçek üçgen sayımı + PNG küçültme, alfa korunur — doğrulandı), `Tools/fab_assemble_unity_ready.py`.
- Ölçüm: Vol.1 15 prop 46.233 üçgen, doku 750,8→56,5 MB; Vol.2 12 prop 73.163 üçgen, 565,3→45,6 MB; Golem 21.892 üçgen, 60 kemik, animasyon yok, 113,8→37,3 MB.
- Kod: `ConstructionSiteLayout`, `ConstructionDressingSet`, `ConstructionSiteDressing` (+`BuildingSelectable.Start` bağlantısı), `FabConstructionImportRules`, `FabConstructionDressing`; testler `ConstructionSiteLayoutTests` (7), `FabConstructionAssetTests` (7), `ConstructionSiteDressingPlayModeTests` (3); `AssetManifestTests` yeni gerçek duruma göre güncellendi (5 paket NeedsVerification).
- Mountain Terrain: satıcı URP malzemeleri uygulandı. `.gitignore` satıcı klasörleri. `devamm.ps1` GFX kimlikleri.
- **Test: koşulmadı** (boş RAM < 6 GB). Commit yok.

### 2026-11-29 — DZ-003 (V8) ekipman üretimi kod + UI (doğrulanmadı)
- `EquipmentService.TryCraft` / `FindRecipeForSlot`; örnek reçete `craft_gloves_field` (120 çelik, 20 altın) → `gloves_field`.
- Kahraman ekipman ekranı: **Üret** (`HeroesPanel.Equipment`), maliyet önizlemesi, yeşil/kırmızı kaynak metni, toast TR/EN.
- Testler: `EquipmentCraftingTests` (6, ikinci craft harcama yok), `EquipmentCraftingPlayModeTests`.
- Tripo3D Unity Bridge incelendi, repoya kurulmadı; `Tools/fix_repo_line_prefix.ps1` (yanlış satır ön eki onarımı).
- Unity EditMode/PlayMode koşusu ve commit bekliyor (TOOL-009).

### 2026-11-29 — DZ-002 (V6) yerelleştirme kapsamı genişletildi
- `LocalizationLayoutPlayModeTests`: Karargâh yükseltme + 30 seviye tablosu, Marcus/Raven kahraman detay sekmeleri TR/EN taraması; rehber atlandı, panel kapatma düzeltildi.
- Yeni `LocalizationScreenKeyTests`: hq.* ve herodetail.* anahtarlarının TR/EN'de dolu ve ham anahtar olmaması.
- Unity testi/commit yapılmadı (terminal sınıflandırıcı zaman aşımı TOOL-009).

### 2026-11-29 — DZ-001 (V6) kahraman detay QA kodu
- Runtime değişmedi; yeni testler: HeroQuestAbilityBookTests, ItemSource ability_book→Quest, HeroPreviewPlayMode (kitap + Raven TR/EN `Docs/Screenshots/hero_detail/`).
- Doğrulama/commit yapılmadı: terminal sınıflandırıcı zaman aşımı (TOOL-009). DZ-022/DZ-012 runtime savaş değişmedi.

### 2026-11-29 — Karargâh V5: DZ-021 engel, DZ-012 simülasyonu
- DZ-021: iki ölçümde boş RAM 0,71–0,74 GB (guard 6 GB), kullanıcının Editor'ü açık ve sahnede kaydedilmemiş değişiklik (*). Editor kapatılmadı; build, `-hqtour` ve temiz klon yapılmadı. v0.17.0 build'i yerinde.
- DZ-012: `HeadquartersCombatOptionsSimulationTests` (Explicit) A/B2/B5/C × HQ 1,5,10,15,20,25,30 × 6 kahraman. Sonuçlar ve öneri ECONOMY_BALANCE §0.1. Çalışma zamanı değişmedi, SP kullanılmadı.
- Bulgu (DZ-022): HQ'ya bağlı seviyelerde bugünkü oyunda bile HQ 25–30'da Nadir Marcus SR ortalamasını geçiyor; mevcut denge testi Sv.100'de durduğu için yakalamıyordu.
- Test: açık Editor (Unity MCP) EditMode 930 geçti / 0 başarısız / 1 atlanan (yeni Explicit simülasyon). Kod davranışı değişmediği için PlayMode yeniden koşulmadı (son: 86/0/1).

### 2026-11-29 — Karargâh V4 son cila ve kalite kapısı
- Hatalar: (1) HQ'ya dokununca önce eski alt sayfa açılıyordu → doğrudan premium sayfa; sayfa kapanınca seçim temizlenir; diğer binalar eski sayfada (test). (2) Süre farkı: eski sayfa temel süreyi, yeni sayfa bonuslu süreyi gösteriyordu → tek kural `BuildingUpgradeService.ScaleSeconds`, zamanlayıcı da aynısını kullanır (test). (3) Tablo arkasından yazı görünüyordu ve modal arkasına tıklanabiliyordu → opak katman + tıklama yakalayıcı (PlayMode isabet testi). (4) Önizleme 384² doku 540×480 alana gerilerek çiziliyordu → kare alan, 512 doku, stüdyo ışıkları, kırpılmayı önleyen pay.
- Yeni, yeniden kullanılabilir: `BuildingUpgradePanel`, `BuildingStatComparison`, `BuildingRequirementsPanel`, `ResourceCostPanel`, `ConstructionTimer`, `BuildingActionButton`, `InstantCompletionButton`, `BuildingLevelInformationTable`, `IBuildingUpgradeStats` (+ `HeadquartersUpgradeStats`). Diğer binaların istatistiklerine dokunulmadı. `HeadquartersScreen` artık giriş noktası.
- Görsel kontrol 2 hata buldu: tamamlanma bildiriminin zemini yazının önüne çiziliyordu; önizleme karesi duvardan kopuk duruyordu → düzeltildi. Testler 2 gerçek hata buldu: U+2212 eksi işareti fontta yok (UiGlyphTests), `Guid.ToString("N")` kültür taramasına takıldı.
- Subay saldırı/SP/savunma savaşa eklenmedi (DZ-012 kararı); test bunun HQ'nın yalnız sınırı yükselttiğini sabitler. HQ gücü bir kez sayılıyor (test).
- Test (kullanıcının açık Editor'ü, Unity MCP; Play Mode test için durduruldu): EditMode 930/930, PlayMode 86/0/1 atlanan. Windows build YAPILMADI: boş RAM 0,8–0,9 GB (DZ-021); `-hqtour` doğrulama kancası hazır.

### 2026-11-29 — devamm otonom geliştirme sistemi
- Eklenen: `.claude/skills/devamm/SKILL.md` (döngü, kaynak, hata kurtarma, hafıza, güvenli dur), `.claude/hooks/devamm_prompt.py` (yalnız "devamm [arg]" mesajında bağlam ekler; izin vermez), `Tools/devamm.ps1`, `devamm.cmd`, `AUTONOMOUS_SESSION_REPORT.md`, dashboard "devamm görev kuyruğu" (14 satır: 6 uygulanabilir, 6 karar, 1 engel, 1 tamam), `.gitignore` `/.devamm/`.
- Güvenlik bulgusu: `guard.py` push/force/reset koruması yalnız Bash aracına bağlıydı; PowerShell aracıyla push engellenmiyordu. Matcher `Bash|PowerShell` yapıldı, bu oturumda zararsız bir PowerShell komutuyla reddettiği görüldü.
- Doğrulama: dry-run PASS (7/7 güvenlik denetimi), kilit (ikinci sahip çıkış 4), sınır (çıkış 5), durum yazımı geri alınınca dashboard bayt-bayt aynı, `devamm.cmd dry-run` çalışıyor. OmniRoute/model yönlendirmesine dokunulmadı. Unity kodu değişmedi, Unity testi gerekmedi.

### 2026-11-29 — Karargâh V2 tamamlandı (v0.17.0)
- Regresyon: `HeroCombatBalanceTests.CombatContribution_FollowsRarity` kök nedeni MaxLevel değil, Marcus'a eklenen orduya yayılan iki pasifti (son seviye katkı 268→600, Epik ort. 279). Geçici taramayla (tek Unity koşusu, sonra silindi) ölçüldü; iki yetenek aktif/süreli yapıldı (orta 184, son 270). Test aynen korunuyor.
- Runtime: `HeroManager.LevelCap` HQ V1 tablosundan; `BuildingUpgradeService.TryInstantUpgrade/GetInstantUpgradeCost/DiamondsFor` (kaynak+elmas tek ödeme); `HeadquartersProgression.ResolveLevelData` 1–30 için tablo tek kaynak, 31–35 güç ≥ HQ 30.
- UI: `HeadquartersScreen` (koddan, sıralama 540; kendi onay katmanı), bina sayfasında HQ için Geliştir/Bilgi bu ekranı açar; `BuildingPreview.Origin` ayarlanabilir; `-perftab Headquarters` salt-okur kanca.
- Test: yeni `HeadquartersRuntimeIntegrationTests` (15), `HeadquartersScreenPlayModeTests` (3). EditMode 922/922, PlayMode 85/0/1 atlanan. Görseller `Docs/Screenshots/hq_v1/01..09`. Görsel kontrol 2 gerçek hata buldu (HUD sızması, başlık kırpılması), düzeltildi.
- Build: v0.17.0, 259 MB, gerçek build Karargâh ekranıyla açıldı (oyuncu kaydı, HQ 4; yalnız ekran açıldı, yükseltme yapılmadı), 0 istisna, masaüstünde 60 FPS. Build çalışma ağacından alındı (commit dışı Komutan Profili ve build-güvenliği değişiklikleri dahil). Push yok.
- Temiz klon kapısı bir gerçek sorun buldu: `96a5a8a` izlenmeyen `HeadquartersProgressionConfig.cs`'e ve commit edilmemiş kahraman-detay koduna (`AbilityBookId`, `SelectBuilding`) dayanıyordu, HEAD derlenmiyordu. `43ceaa7` + `6ab60e4` ile giderildi. Temiz klon @6ab60e4: EditMode 922/922, PlayMode 84 geçti / 0 başarısız / 1 atlanan.

### 2026-11-29 — HQ V1 runtime (Phase 02–05 kısmi)
- Ekonomi: ResourceWallet atomik TrySpendAll; QuestService kitap ödülü envanter yoksa reddediyor, claimed ödeme sonrası. HeroRules.MaxLevel=150 ve dosya bozulması giderildi.
- Karargâh: HeadquartersProgression köprüsü; yükseltme tavanı 30, maliyet/süre/güç overlay, HQ anında bitirme elması V1 formülü; PlayerPower ve BuildingInfoPanel bağlandı.
- EditMode yerel: 906/907 geçti (Logs/em_local.xml). Tek kalan: HeroCombatBalanceTests.CombatContribution_FollowsRarity (kahraman denge, HQ dışı).
- PlayMode/build/HQ 8 görüntü/premium tablo henüz koşulmadı; push yok.

### 2026-11-29 — Karargâh V1 ilk denetim / tamamlanmadı
- Kullanıcı yeni öncelik verdi: yalnız HQ/bina gelişimi; push yok. Mevcut dosyalar ve tamamlanmamış kahraman değişiklikleri korundu.
- HQ/bina tavanı 35, subay 100; migration clamp, genel +1 tesis gereksinimi ve wallet ara olayları incelendi. SP'nin tanımlı anlamı bulunamadı; savaşa keyfî bonus eklenmedi. Ayrıntı [[Docs/HeadquartersAudit]].
- 30 satırlık düzenlenebilir HeadquartersProgressionConfig taslağı ve uç değer/maliyet/elmas testleri yazıldı, runtime'a bağlanmadı. Mevcut kayıt/ekonomi/Marcus/Zombie değiştirilmedi.
- Başlangıç git diff --check geçti; son kontrol ve Unity işlemleri izin sınıflandırıcısı zaman aşımında engelli. Yeni kod derlenmedi/test edilmedi; tablo/simülasyon/8 görsel/commit tamamlanmadı. Başarı iddiası yok.


### 2026-11-29 — Güvenli GitHub checkpoint denemesi (ENGELLİ)
- Yeni geliştirme yapılmadı. Kullanıcı bu görev için commit/push izni verdi.
- `.git/HEAD/config/refs` incelendi: main, origin https://github.com/clastpy-alt/DEADZONE.git, yerel ref cc0773b81a27d7ee6c725444999b1d7ff8833730. Kaynak bundleVersion 0.16.0; son çalışan Windows 0.15.0 / 233 MB.
- `.gitignore` build/cache/log/secrets ve Art/Fab ham varlıklarını dışlıyor. Premium Marcus/Zombie prefab ve meta dosyaları diskte bulundu; bağımlılık bütünlüğü doğrulanmadı. `.gitattributes` LFS filtreleri içermiyor; LFS kurulum/kota doğrulaması yok.
- Terminal/GitHub/LFS denetimleri izin sınıflandırıcısı zaman aşımında engellendi: görünürlük, tam diff/sır taraması, stage/commit/push ve uzak hash eşleşmesi yapılamadı. Yeni yüklenen dosya 0; yeni test koşusu yok. Önceki 891/891 EditMode ve 2/2 hedefli hero PlayMode sonuçları tarihsel kayıttır, güncel kirli ağacı doğrulamaz.
- İstenen sekiz durum belgesi gerçek kısıtlarla güncellendi. Lisansı belirsiz terrain/ArtSource ve incelenmemiş MCP/workspace değişiklikleri commit için onaylanmadı. 5 GB kurulu mobil tavanı korundu; yeni boyut ölçümü yok.


### 2026-11-29 — Kahraman detay ekranı / kısmi çalışma
- Son devam: eski altın yetenek maliyeti API'si kaldırıldı, config asset kitap maliyetine geçirildi. Görev kartlarında kitap ödülü gösteriliyor. Kayıtlı ekipman yuvaları korunarak sınıfa özel silah etiketleri eklendi. Marcus dışı detay yetenek sekmesi Yakında gösteriyor (eski yetenek verileri henüz silinmedi). Dört yetenek/sınıf silahı/HQ Git PlayMode testi yazıldı. `git diff --check` geçti (satır sonu uyarıları hariç); Unity test ve dal oluşturma çağrıları sınıflandırıcı zaman aşımında engellendi. Derleme/test/görsel kontrol ve commit yok; görev hâlâ açık.
- Devam adımı: kitap asset/meta/veritabanı bağlantısı, görev kaynakları (günlük savaş 3 / yan sefer 5), Game bağlaması, boş yetenek sekmesinde Yakında, atomik bildirim ve geçersiz maliyet testleri eklendi. Henüz test edilmedi. Unity stop/refresh ve terminal yeniden aynı izin sınıflandırıcısı zaman aşımıyla engellendi; commit yok. Kullanıcı sırası korunuyor: kahraman tamamlanmadan 06.7 başlamaz.
- Öncelik kullanıcı tarafından belirlendi: kahraman detayı, ardından 06.7 yerelleştirme.
- Yetenek kitabı kimliği/kategorisi, veri üretici tohumu, mağaza ürünü ve TR/EN metinleri eklendi. Yetenek tüketimi envanterde sessiz işlem + ilerleme sonrası bildirimle değiştirildi; altın harcanmıyor. Kitap asset'i henüz üretilmedi.
- HQ Git yönlendirmesi ve kamera seçim API'si kaynakta uygulandı. Marcus'a iki ek yetenek verisi eklendi (toplam dört); görev bütünü tamamlanmadı.
- Yanlışlıkla kaynak dosyaya taşınan satır numarası önekleri HeroProgressionService'ten temizlendi.
- Terminal/Unity MCP izin sınıflandırıcısı zaman aşımı engeli: derleme, test, görsel kontrol, asset üretimi ve commit yapılmadı. Başarılı sonuç iddiası yok. Kalan işler [[NEXT_TASK]], engel [[BUG_TRACKER]].


Son güncelleme: 2026-11-26 · Aktif faz: PHASE 01.5 · Genel durum: **KOD YAZILDI, UNITY'DE HENÜZ DERLENMEDİ/TEST EDİLMEDİ**

> Bir sonraki oturum: önce CLAUDE.md → NEXT_TASK.md → bu dosyanın "Oturum 1" ve "Oturum 2" bölümlerini oku. Projeyi baştan analiz etmek gerekmez; dosya envanteri ve mimari kararlar aşağıda.

---

## Oturum 1 — 2026-11-26 (PHASE 01 temel paketi)

### Ortam (doğrulandı: Packages/manifest.json + ProjectSettings/ProjectVersion.txt okundu)
- Unity **6000.6.10f1**, URP **17.6.0**, Input System **1.20.1**, uGUI **2.6.0** (TextMeshPro bu pakette), şablon: Universal 3D (SampleScene, Mobile_RPAsset/PC_RPAsset var).
- **com.unity.test-framework manifest'te YOK** → kurulmadan testler derlenmez (test asmdef `UNITY_INCLUDE_TESTS` kısıtıyla korunuyor, projeyi bozmaz).
- Unity proje kökü (iç içe): `C:\Users\Clast\OneDrive\Desktop\DEADZONE-LAST-EMPIRE\DEADZONE-LAST-EMPIRE`. Tüm dosyalar buraya yazıldı. Git burada başlatılmalı.
- Yeni proje eski DEADZONE'dan bağımsız (eski: Downloads\DEADZONE-LAST-EMPIRE-Tek-Klasor) — eski dosyalara dokunulmadı.
- Kod/dosyalar bilgisayara `device_commit_files` ile yazıldı; Unity Editor'e, C# derleyicisine ve bilgisayarda komut satırına erişim YOKTU.

### Tamamlanan (YAZILDI — doğrulanmadı)
Hiçbiri "COMPLETED" değildir; hepsi TEST_REQUIRED.
- Mimari: 3 asmdef (Runtime, Editor, Tests.EditMode), klasör yapısı `Assets/_Game/...`
- Core: Game (servis tutucu), GameRuntime (30 sn otomatik kayıt, pause/quit kaydı), GameEvents, GameState, SceneLoader/SceneNames, GameBootstrap, AudioService (klip yok), Loc (TR/EN, 40 anahtar)
- Save: PlayerData, SaveService (versiyonlu JSON, SHA256, yedek, Migrate kancası, bozuk kayıt karantinası, tmp→main taşıma)
- Economy: ResourceWallet (negatif/geçersiz miktar engeli, kapasite, Changed olayı)
- Kamera: IsometricCameraController (fare sürükle, dokunma sürükle, pinch, tekerlek zoom, yumuşatma, XZ sınır, tıklayarak bina seçimi; yeni Input System)
- UI runtime: HudController, ResourceCounterView, NavButton + FeatureRouter (yalnız "Base" açık, diğerleri kilitli), BuildingInfoPanel, ToastView, SafeAreaFitter, LocalizedText, MainMenuController, UIColors, NumberFormatter
- Editor araçları (Tools > DEADZONE): Setup Phase 01, Validate Project, Generate UI, Generate Building Prefabs, Create Base Scene, Build Development APK
- Üretilecek içerik (Setup sonrası oluşur): 5 sahne, 6 placeholder bina prefabı, 4 UI prefabı, URP materyalleri, GameConfig.asset, placeholder üs ortamı (duvar, yol, kule, ağaç, araç, konteyner, ev, enkaz)
- EditMode testleri yazıldı (çalıştırılmadı): ResourceWalletTests (7), SaveServiceTests (6), UtilityTests (≈10 durum)
- Dokümanlar + Git dosyaları: CLAUDE.md, MASTER_PROMPT.md (V3.0 tam metin), GAME_DESIGN, ARCHITECTURE, ROADMAP, TASK_STATUS, BUG_TRACKER, ECONOMY_BALANCE, UI_DESIGN_SYSTEM, ASSET_REGISTER, TEST_PLAN, KURULUM, NEXT_TASK, .gitignore, .gitattributes

### Oluşturulan dosyalar (proje köküne göre)
- Kök: `.gitignore`, `.gitattributes`, `CLAUDE.md`, `MASTER_PROMPT.md`, `GAME_DESIGN.md`, `ARCHITECTURE.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `TASK_STATUS.md`, `NEXT_TASK.md`, `BUG_TRACKER.md`, `ECONOMY_BALANCE.md`, `UI_DESIGN_SYSTEM.md`, `ASSET_REGISTER.md`, `TEST_PLAN.md`, `KURULUM.md`
- `Assets/_Game/Scripts/Deadzone.Runtime.asmdef`
- `Scripts/Core/`: AudioService, Game, GameBootstrap, GameEvents, GameRuntime, GameState, IsometricCameraController, Loc, SceneLoader, SceneNames
- `Scripts/Data/`: GameConfig, Language, ResourceType · `Scripts/Save/`: PlayerData, SaveService · `Scripts/Economy/`: ResourceWallet · `Scripts/Buildings/`: BuildingSelectable
- `Scripts/UI/`: BuildingInfoPanel, HudController, HudFeature (içinde FeatureRouter), LocalizedText, MainMenuController, NavButton, NumberFormatter, ResourceCounterView, SafeAreaFitter, ToastView, UIColors
- `Scripts/Editor/`: Deadzone.Editor.asmdef, BuildTools, BuildingPrefabGenerator, DeadzoneMenu, EditorPaths, MaterialLibrary, ModelBuilder, PlaceholderModels, ProjectSetup, ProjectValidator, SceneGenerator, UIFactory, UIPrefabGenerator
- `Tests/EditMode/`: Deadzone.Tests.EditMode.asmdef, ResourceWalletTests, SaveServiceTests, UtilityTests
- Toplam 61 dosya. Mevcut proje dosyaları DEĞİŞTİRİLMEDİ. (Setup Phase 01 çalışınca ProjectSettings'te yön=Portrait ve ürün adı değişir, EditorBuildSettings'e sahneler eklenir.)

### Test sonuçları
- Unity derlemesi: **ÇALIŞTIRILMADI**
- EditMode testleri: **ÇALIŞTIRILMADI**
- Play Mode: **ÇALIŞTIRILMADI**
- Yapılan tek kontrol (Unity dışı): tüm .cs dosyalarında {} () [] dengesi tamam; asmdef dosyaları geçerli JSON.

### Mevcut hatalar / riskler (hiçbiri doğrulanmadı — Console çıktısı yok)
1. Derleme hatası olasılığı: Unity 6.6 + uGUI 2.6 API farkları (özellikle `TMP_Settings.instance`, `InputSystemUIInputModule.AssignDefaultActions()`, `FindFirstObjectByType`, `Outline`/TMP türleri). İlk iş Console'a bakmak.
2. Test Framework paketi yok → testler derlenmez/çalışmaz (beklenen).
3. Türkçe karakterler (İ ş ğ ı) TMP varsayılan fontunda eksik görünebilir → font atlası/fallback gerekebilir.
4. Proje OneDrive içinde: OneDrive `Library/` ve `Temp/` klasörlerini senkronlayıp kilit/yavaşlık sorunu çıkarabilir. Öneri: projeyi OneDrive dışına taşı veya Library'yi senkrondan hariç tut.
5. Sahne/prefab üretimi hiç çalışmadı; HUD yerleşimi (1080x1920) görsel olarak doğrulanmadı, taşma/çakışma olabilir.
6. Kamera hissi (sürükleme hızı, sınırlar, tıklama-sürükleme eşiği) ayarsız; mobil dokunma gerçek cihazda test edilmedi.
7. Save: dosya yolu `Application.persistentDataPath/saves`; Windows'ta `File.Move` hedef varsa hata verir diye main önce siliniyor (çok kısa pencerede kayıt kaybı riski var, yedek bunu karşılıyor).

### Yarım kalan / yapılmayan görevler (PHASE 01)
- UI prefabları: Popup, ProgressBar, NotificationBadge, ItemCard, HeroCard, EventCard, ShopCard, TabNavigation, ConfirmationDialog, LoadingScreen (yalnız PrimaryButton, SecondaryButton, IconButton, ResourceCounter yapıldı)
- Editor araçları: Import Game Assets, Generate Test Data, Run Validation
- Kayıt: oyuncu adı/avatar düzenleme yok; kaynak değişimi için henüz oynanış yok (kaynak sabit)
- İkonlar ve avatar metin placeholder; ses/VFX yok
- Gerçek cihaz performans ölçümü, PlayMode testleri yok
- Git deposu başlatılmadı (`git init` kullanıcıda)

### Önemli tasarım kararları (tekrar sorgulamadan devam et)
- Statik oyun verisi = ScriptableObject (GameConfig, `Resources/GameConfig`), oyuncu verisi = PlayerData (JSON). Kaynaklar yalnız `ResourceWallet` ile değişir; `Game.Wallet.Changed` → `GameEvents.ResourceChanged`.
- `Game.EnsureInitialized()` her sahnede güvenle çağrılır (Base'de doğrudan Play çalışır). Domain reload kapalıysa statikler `ResetStatics` ile sıfırlanır.
- Hangi HUD butonunun çalıştığı tek yerde: `FeatureRouter.IsAvailable` (HudFeature.cs). Yeni sistem gelince buraya ekle; buton otomatik açılır.
- Sahneler Editor araçlarıyla üretilir; mevcut sahne/prefab üzerine yazılmaz (yalnız "Create Base Scene" onayla yazar). Sahneyi elle düzenlersen araçları yeniden çalıştırmak güvenlidir.
- Placeholder geometri adlarında `_PH` / `[PLACEHOLDER]` var; gerçek modeller PHASE 09.
- Resources klasörü yalnız GameConfig için kullanılır. Checksum hile koruması değil (PHASE 08'de sunucu otoriter).
- Kod İngilizce, dokümanlar/rapor Türkçe. Eski `Input.*` yok, yalnız Input System.

### Bu oturumdaki süreç notu
Çalışma alanı bir kez sıfırlandı ve ilk yazılan kod kayboldu; aynı kod yeniden yazıldı (kamera tekerlek zoom'u normalize edildi). Kaynak gerçeği artık kullanıcının proje klasörüdür.

---

## Oturum 2 — 2026-11-26 (PHASE 01.5: tamamlama ve entegrasyon)

Yine Unity/derleyici erişimi YOK. Aşağıdakilerin hiçbiri derlenmedi/çalıştırılmadı; yapılan tek otomatik kontrol: tüm .cs dosyalarında {} () [] denge kontrolü.

### Yeni dosyalar (kod)
- `Data/Rarity.cs` · `UI/`: RarityStyle, ButtonPressAnimator, UIPanel, ProgressBarView, NotificationBadgeView, TabNavigationView, PopupPanelView, ConfirmationDialogView, RewardPopupView, TooltipView, TooltipTrigger, LoadingScreenView, ItemCardView, HeroCardView, EventCardView, ShopCardView, UIOverlay, UIGalleryController
- `Editor/UIPrefabGenerator.Components.cs` (15 yeni prefab), `Editor/ReferenceValidator.cs`
- Testler: PlayerDataSerializationTests, CameraConfigurationTests, UiReferenceValidationTests

### Değiştirilen dosyalar
Loc (+~35 anahtar), NumberFormatter (+Duration), HudFeature (+BattlePass), HudController (avatar→profil), MainMenuController (onay penceresi, null koruması), ResourceCounterView (tooltip), IsometricCameraController, SceneLoader, SceneNames (+UIGallery), UIFactory (basma animasyonu, Bevel, Window), UIPrefabGenerator (partial), SceneGenerator (HUD düzeni, UIOverlay, UIGallery), PlaceholderModels (beton zemin), DeadzoneMenu (yeniden yazıldı), ProjectValidator (19 prefab + referans kontrolü), test asmdef (+Deadzone.Editor), UtilityTests (+Duration, kaynak adı anahtarları), KURULUM/TASK_STATUS/NEXT_TASK/ARCHITECTURE/UI_DESIGN_SYSTEM/TEST_PLAN.

### Düzeltilen hatalar / riskler (kod incelemesiyle, Unity'de doğrulanmadı)
1. Kamera UI engeli: `IsPointerOverGameObject(-1)` yerine `EventSystem.RaycastAll` (InputSystemUIInputModule ile pointer id sorunu riski). Tekerlek zoom'unda da UI üstü kontrolü eklendi.
2. `SceneLoader`: Build Settings'te olmayan sahne yüklenmeye çalışılınca artık hata mesajı verip duruyor (Setup yönlendirmesiyle), sahne geçişi bozulmuyor.
3. `MainMenuController`: buton referansı eksikse NullReference yerine açıklayıcı hata ve devre dışı kalma.
4. "Yeni Oyun": çift dokunma yerine ConfirmationDialog (overlay yoksa log uyarısı verir; bkz. bilinen eksikler).
5. HUD: sol/sağ buton setleri istenen listeye getirildi (sol: İnşaat, Araştırma, Görevler; sağ: Etkinlik, Takvim, VIP, Günlük Ödül, Battle Pass, Özel Teklif). Birlik Eğitimi sol butonlardan çıktı (alt barda Birlikler var).
6. Test Framework yokken test asmdef'in derlemeyi bozmaması `defineConstraints` ile güvenceye alındı (Oturum 1'den; Test Framework sürümü sabitlenmedi, Unity 6.6 çekirdek paketi).

### Tamamlanan UI bileşenleri
PrimaryButton, SecondaryButton, IconButton, PopupPanel, ConfirmationDialog, ProgressBar, ResourceCounter (tooltip'li), HeroCard, ItemCard, EventCard, ShopCard, NotificationBadge, TabNavigation, Tooltip, LoadingScreen, RewardPopup, ScrollablePanel, SafeAreaController + UIOverlay (birleşik). Tümü prefab olarak üretilir (Setup Phase 01); görsel doğrulama yapılmadı.

### Test durumu
- Derleme: ÇALIŞTIRILMADI · EditMode: ÇALIŞTIRILMADI · Play Mode: ÇALIŞTIRILMADI.
- Yeni testler (yazıldı): PlayerData gidiş-dönüş (4), Kamera yapılandırması (4), UI referans doğrulama (2), Duration (6+), kaynak adı yerelleştirme (1).

### Bilinen eksikler
- Yeni Oyun onayı yalnız UIOverlay ile çalışır; sahnede overlay yoksa buton bir uyarı loglar ve işlem yapmaz (eski çift dokunma yedeği kaldırıldı; MainMenu/Base/UIGallery sahnelerinde overlay Setup ile gelir).
- Derleme hataları olabilir (Unity 6.6 / uGUI 2.6 API farkları); ikonlar/avatarlar metin placeholder; Türkçe karakter glyph'leri doğrulanmadı.
- Hero/Item/Event/Shop kartları yalnız UIGallery'de örnek verili; oyun içinde henüz kullanılmıyor (PHASE 03+).
- PlayMode testi yok; gerçek cihaz performansı ölçülmedi; `git init` kullanıcıda.
- Prefab/sahne düzeni görsel olarak doğrulanmadı (taşma/çakışma olabilir).


---

## Oturum 3 — 2026-11-26 (PHASE 01.6: Unity entegrasyonu ve hata ayıklama)

Bu oturumda Unity 6000.6.10f1 Editor'ü kullanıcının bilgisayarında bizzat çalıştırıldı.

### Yapılanlar / sonuçlar
1. GitHub: clastpy-alt/DEADZONE main, 2b8c291 push edildi (GitHub Desktop, kullanıcı telefon onayıyla).
2. Derleme: tek hata CS0122 (`EditorPaths` erişilemez, UiReferenceValidationTests.cs) -> test dosyasında yerel sabit yol kullanıldı. Sonrasında 0 hata.
3. Test Framework: Test Runner mevcut; 39 test listeleniyor.
4. TextMeshPro: Window > TextMeshPro > Import TMP Essential Resources ile içe aktarıldı, Setup Phase 01 yeniden çalıştırıldı.
5. Setup Phase 01: Bootstrap, MainMenu, Base, WorldMap, Battle, UIGallery sahneleri oluştu. Validate Project: 0 hata, 1 uyarı (içeriği okunmadı).
6. Validate References: 'No problems found'.
7. EditMode: 39/39 geçti. Test silinmedi, devre dışı bırakılmadı.
8. Play: Bootstrap -> MainMenu ('Oyna', 'Yeni Oyun', 'Dil: Türkçe') -> Base. Üst bar, 6 kaynak sayacı, kilitli yan/alt butonlar, Türkçe karakterler (İnşaat, Araştırma, İttifak, Mağaza...) düzgün. Bina seçimi (Hastane, Seviye 1/35) ve 'Geliştir' bilgi toast'ı çalıştı; kamera sürükleme + zoom çalıştı; avatar -> 'Komutan Profili' penceresi açılıp kapandı; Kaydet düğmesi hata vermedi.
9. Kayıt kalıcılığı: ilk Play 'Save load outcome: CreatedNew' logladı; durdurup yeniden başlatınca bu log çıkmadı (Game.cs yalnız Loaded dışı sonuçlarda loglar) -> kayıt yüklendi.
10. Play sırasında Console'da hata yok; yalnız TMP Ellipsis uyarıları.

### Doğrulanmayan
Yeni Oyun onay penceresi, dil değiştirme (EN), tooltip, UIGallery, kilitli butona dokunma geri bildirimi, 1080x1920 portre yerleşim, gerçek cihaz/dokunma, kaynak değişimi sonrası kayıt (kaynak oynanışı yok), Validate Project uyarısının içeriği.

### Bilinen sorunlar
- TMP 'Ellipsis' uyarıları (bkz. TASK_STATUS.md); kozmetik.
- İlk TMP içe aktarımında tek seferlik 'Essential Resources are missing' hatası; tekrarlamadı.
- LiberationSans.ttf.meta importer sürüm uyarısı (kozmetik).
- Proje OneDrive içinde; Library/Temp senkron sorunu riski.

### PHASE 02 hazırlığı
Derleme hatası yok, ilk oynanabilir prototip (menü -> üs -> bina seçimi -> kayıt) doğrulandı. Yukarıdaki 'doğrulanmayan' maddeler PHASE 02 öncesi kısa manuel kontrol olarak önerilir; engelleyici değil.


---

## Oturum 4 — 2026-11-26 (PHASE 02: Askerî Üs ve Ekonomi, v0.2.0)

### Yapılanlar
1. **Veri modeli** (Scripts/Buildings): BuildingDefinition (SO), BuildingDatabase (SO, `Validate()`), BuildingLevelData, BuildingProductionData, BuildingRequirement, BuildingBalanceCurve (maliyet/süre/güç/üretim/depolama formülleri), BuildingInstanceData, ConstructionJobData. 22 tür; azami seviye 35.
2. **Servisler**: `BuildingManager` (örnekler, üretim, Topla, kapasite bonusu, güç yeniden hesabı, geri gitmeyen `Now()`), `BuildingUpgradeService` (CheckUpgrade/TryStartUpgrade/Cancel/ApplySpeedup/TryInstantFinish/CompleteFinished), `PlayerPower`, `IGameClock`/`SystemGameClock`. `Game` ve `GameRuntime` bunları başlatır, tick eder ve çevrimdışı tamamlanmayı yükleme sonrası çalıştırır.
3. **Kayıt V2**: `SaveService.CurrentVersion = 2`; `SaveMigration.Migrate` (v1→v2: başlangıç binaları L1, zaman damgaları; kaynaklar değişmez) ve `Sanitize`. Kayıt/yedek silinmez, v1 karantinaya alınmaz.
4. **UI**: yeniden yazılan `BuildingInfoPanel` (mevcut/sonraki seviye farkları, maliyet kırmızı/yeşil, gereksinimler, neden, Topla/Bilgi/Geliştir), yeni `ConstructionQueuePanel` (ilerleme, Hızlandır, İptal; onaylı), HUD güç göstergesi ve tamamlanma toast'ı, 6 yeni Loc anahtarı, kamera startZoom 14→22, toast konumu.
5. **Ortam**: `MilitaryBaseGenerator` — bina detayları (`Details_PH`) ve "Military Base Props [PLACEHOLDER]" grubu; yalnız Unity primitifleri.
6. **Editor**: `BuildingDatabaseGenerator`, `Phase02Setup`, `Phase02Validators`, `UIPrefabGenerator.Buildings`, `BuildingUiTools.PatchBaseScene`, DeadzoneMenu girdileri (Setup Phase 02, Generate Building Database/Level Data/UI/Military Base, Validate Buildings/Economy/Save Migration). Hepsi idempotent; mevcut sahne/prefab/asset korunur.
7. **Testler**: 66 yeni EditMode testi (TestWorld ortak düzeni + FakeClock). Test Runner: **105/105 geçti**.
8. **Dokümanlar**: ECONOMY_BALANCE, TEST_PLAN, ASSET_REGISTER, BUG_TRACKER, TASK_STATUS, NEXT_TASK, ARCHITECTURE, KURULUM güncellendi.

### Unity'de doğrulananlar
Derleme 0 hata; Validate Buildings/Economy/Save Migration/References temiz; EditMode 105/105; Play (1080x1920): seçim, bilgi sayfası, yükseltme akışı (güç 335→433→466), HQ gereksinimi, Bilgi penceresi, İnşaat penceresi, İptal (%80 iade), Hızlandır (1 Elmas), Topla, kayıt kalıcılığı. Console'da 0 hata.

### Karşılaşılan sorunlar ve çözümler
- CS0618/CS0619 (BuildingWorldLabel/HudFeature eski API) → düzeltildi.
- Bilgi sayfası yerleşim çakışması ve toast gizlenmesi → yeni ofsetler + `layoutVersion` ile eski sahneyi otomatik yenileme.
- Cihaza yazılan dosyanın eski kopya olması (BuildingInfoPanel boyut farkı) → düzenlemeden sonra birkaç sn bekle, boyutu `device_list_dir` ile doğrula.
- Menü otomasyonunda modal "No problems found" pencereleri tıklamayı engelledi → OK ile kapatıldı.

### Bilinen eksikler
Bkz. BUG_TRACKER.md (B-005…B-012) ve ECONOMY_BALANCE.md §7–8: çevrimdışı tamamlanma toast'ı, otomatik PlayMode testi, Safe Area cihaz testi, L18 üstü maliyet/kapasite dengesi, yerel saat ileri alma sınırı.

### Sonraki
PHASE 03'e yalnızca kullanıcı komutuyla geçilir (NEXT_TASK.md).


## Oturum 5 — PHASE 02.5, Grup 1: Hata düzeltmeleri (02.50)
### Yapılanlar
- Çevrimdışı biten inşaat bildirimi (`Game.OfflineCompletions`, HUD toast), Topla/İptal toast süresi 2.6 sn.
- Depo işlevsel (veri + GameConfig başlangıç binası + sahne yerleşimi); `StorageTooSmall` yükseltme nedeni ve UI mesajı; Validate Economy depolama ilerlemesi.
- Test altyapısı: `Game.ResetForTests`, `Game.SaveDirectoryOverride`; 9 PlayMode testi.
- PlayMode testinin bulduğu gerçek hatalar: (1) `BuildingSelectionController` hiçbir sahnede yoktu → statik izleme `GameEvents.RaiseBuildingSelected` içinde; (2) yeni kayıt gerçek sistem saatini kullanıyordu → `SaveService.Clock`, `PlayerData.CreateNew(config, nowUtc)`.
- Test düzeltmesi (gevşetme değil): çevrimdışı üretim testi artık min(8 saat sınırı, bina tamponu) bekler — tampon (4000) 8 saatlik üretimden (9600) önce devreye giriyor; bu davranış tasarıma uygun.
- Sabit "6 bina" beklentileri dinamik/7 yapıldı (daha sıkı).
### Doğrulama (ölçüldü)
Derleme 0 hata/0 uyarı; Setup Phase 02 → Depo sahneye yerleşti, Validate Buildings/Economy/Save Migration OK; EditMode 108/108; PlayMode 9/9; Play'de seçim + Kapat doğrulandı.
### Açık
B-008 (toast'ın elle görsel doğrulaması), Safe Area cihaz testi. Blender bu makinede tespit edilemedi (02.53). Gerçek cihaz FPS ölçümü yapılmadı.


## Oturum 5 — PHASE 02.5, Grup 3: Modeller, kademeler, materyaller (02.54 / 02.55 / 02.57)
### Yapılanlar
- Blender yok → `MilitaryModelGenerator` (+ `MilitaryModelBuildings.cs`) her bina prefab'ına `Mil_Visual` (Core + Tier1..Tier7) üretir; parçalar `MeshMerger` ile malzeme başına tek mesh'e birleştirilir (draw call/renderer azalır); eski primitifler SİLİNMEZ, devre dışı bırakılır; Foundation, SelectionRing, collider, `BuildingSelectable` değişmez.
- Silüetler: HQ (kule + çanak + beacon), Kışla (uzun/alçak kademeli çatı), Hastane (merkez + kanatlar, kırmızı haç, helipad, ambulans), Araştırma Lab. (kubbe + reaktör), Çiftlik (ahır + 2 silo + yel değirmeni + tarla), Çelik Fabrikası (testere dişi çatı + 2 baca + fırın ışıltısı), Depo (beşik çatılı hangar + rampa + konteynerler).
- `BuildingVisualTiers`: 7 eklemeli kademe (L1–5→1 … L31–35→7), seviye değişince/inşaat bitince güncellenir. Ortak kademe eklentileri: bariyer+ışık, kum torbası, çevre duvarı+kapı, güneş paneli+jeneratör, depo+haberleşme, zırh+taret, altın çerçeve+plaket.
- 25 `Mil_*` materyal (`MilitaryMaterials`); menü: Generate Military Materials / Generate Military Models / Rebuild Military Models (Generated Parts Only) — idempotent.
### Doğrulama (ölçüldü)
Derleme 0 hata; EditMode 124/124 (108 + 16 yeni kademe testi); PlayMode 9/9; Scene'de 7 binanın tamamı görsel olarak incelendi (kademe 1 görünür); collider ve BuildingSelectable bilgileri aynı.
### Açık / dürüst notlar
- Kademe 2–7'nin Play'de görsel doğrulaması ve oyun içi (Game view, 1080x1920) ekran görüntüleri sonraki adımda.
- Dikey kare/üçgen sayısı ve FPS ölçülmedi; LOD henüz yok (02.63 Generate LOD Models).
- Modeller primitif birleşimidir; gerçek sanatçı modeli değildir (PHASE 09).


## Oturum 6 — PHASE 02.5, Grup 4–6: HUD, bina UI, kamera, grafik ayarları, LOD, QA (02.56 / 02.58–02.65)
### Yapılanlar
- Premium HUD (`PremiumHudGenerator`, SerializedObject ile kalıcı yama): 34 prosedürel SDF ikon (`Resources/Icons`), kaynak sayaçları ikonlu, avatar+çerçeve+seviye rozeti, VIP, sağ üstte dişli (eski Kaydet düğmesi → Ayarlar), alt gezinme ve yan menü ikonları, kilit ikonu, inşaat zamanlayıcı hapı + sayaç balonu (`HudStatusView`).
- Ayarlar paneli (`SettingsPanel`): DÜŞÜK/ORTA/YÜKSEK (PlayerPrefs `deadzone.graphics.quality`), dil, "Şimdi Kaydet"; FPS hedefleri "cihazda ölçülmedi" notuyla.
- Grafik: URP_Low/Medium/High, `GraphicsSettingsService`, `GraphicsProfileSet`, ışık donanımı (Setup Lighting Profiles). Işık/probe bake YAPILMADI.
- Bina UI v3: büyük canlı önizleme (`BuildingPreview`, RenderTexture 384², 15 FPS, yalnız seçiliyken), mevcut/sonraki karşılaştırma, küçük seviye rozeti (`BuildingWorldLabel`: kademe rengi, inşaatta ince ilerleme + süre), inşaat sırasında Hızlandır onayı.
- Kamera: başlangıç zoom 26, maks 40, atalet, seçimde odaklanma (`focusOnSelect`).
- LOD: `Generate LOD Models` (LOD1 kutu vekili %2 ekran yüksekliğinde; pratikte nadiren devreye girer). `Generate Performance Report` statik analiz üretir (cihaz ölçümü değil).
### Bulunan/çözülen hatalar
- Önizleme boş kare: kamera, modelin pivotunun kardeşi değil AYNI nesnedeydi → model kamerayla birlikte kayıyordu. Kamera ayrı alt nesneye alındı (PlayMode regresyon testi var). Ayrıca sahne örneği statik batch'li olduğundan klonlama prefab varlığından yapılır.
- HUD sayaç ikonları play sonrası düz renge dönüyordu (prefab-instance değişikliği kaydedilmiyordu) → `SerializedObject` ile yazım.
### Doğrulama (ölçüldü)
Derleme 0 hata; EditMode 140/140; PlayMode 14/14 (+1 isteğe bağlı ekran görüntüsü testi); Validate Graphics OK; Play'de ayarlar paneli (3 kalite, dil, kaydet), önizleme ve inşaat rozeti görüldü; 8 dikey ekran görüntüsü 1080x1920 → `Docs/Screenshots/Phase025/` (01_base_overview … 08_high_mode).
### Açık / dürüst notlar
- Gerçek cihaz FPS/RAM/ısınma ÖLÇÜLMEDİ; hedefler (30/45/60) yalnız hedef. Statik rapor: 191.676 üçgen (LOD0, tüm katmanlar; Yüksek bütçesi ≤400 bin), 593 aktif MeshRenderer, 51 materyal; Low profili için üçgen bütçesi (≤150 bin) kamera kırpması olmadan aşılmış görünür — cihaz ölçümü şart.
- "Önce/sonra" karşılaştırması: Faz 02 görüntüsü kayıtlı olmadığından üretilmedi.
- Bina bilgi panelinde karşılaştırma ile maliyet arasında boş bir şerit var (kozmetik).

## PHASE 03.4 — Kahraman alımı ve yıldız sistemi (v0.3.4)

- Konfigürasyon tabanlı ücretsiz bilet, günlük ödül, altı kahraman ve parçayla açma mevcut envantere bağlandı.
- Yıldız geliştirme savaş gücüne yansır. Aktif ve pasif yetenek gelişimi kayıt altına alınır.
- Save V6 eski ilerlemeyi korur. 219 EditMode ve 34 PlayMode testi geçti.
- Windows oyuncu derlemesi başarılı. BuildReport 127.592.728 bayt, 0 hata. Android kurulu boyutu ölçülmedi.

## 2026-11-27 — PHASE 03.4 doğrulama oturumu

- Codex'ten kalan yarım 03.4 işi bulunmadı; alım, yıldız ve yetenek sistemleri `2b43e92` içinde tamam.
- EditMode 219/219 geçti.
- PlayMode 35 testten 33 geçti, 1 atlandı, 1 BAŞARISIZ: `CommanderPackPlayModeTests.AllCommandersAnimateThroughEveryState` (marcus/Idle "pose did not animate"). Commit'lenmemiş izlenen değişiklikler geçici kaldırılınca da aynı hata sürdü; neden henüz bulunmadı. Test gevşetilmedi.
- Yeni özellik eklenmedi. PHASE 04.1 başlatılmadı.

- Düzeltme: `AllCommandersAnimateThroughEveryState` kök neden = kameraya görünmeyen Animator `CullUpdateTransforms` ile pozu güncellemiyordu; test örneğinde `AlwaysAnimate` ayarlandı. PlayMode 34/34 geçti.

## PHASE 04.1 — Birlikler ve eğitim (v0.4.1)
- `Scripts/Troops`: TroopCatalog (160 tanım, formülle üretilir), TroopService (eğitim, iptal, hızlandırma, terfi, güç). Save V7. Loc.Troops.cs TR/EN.
- EditMode 236/236. Android/cihaz ölçümü yok. UI paneli sonraki adım.

## PHASE 04.2–04.4 — Takım, zombi, savaş (v0.4.4)
- `Scripts/Combat`: SquadService, ZombieCatalog/ZombieBrain, CombatEngine, HospitalService, BattleService (bölümler + üs savunma). Save V8, Loc.Combat. EditMode 267/267. UI ve sahne bağlantısı bekliyor; cihaz ölçümü yok.

- PHASE 04 UI: `MilitaryPanel` (4 sekme) + FeatureRouter açıldı; PlayMode 36/36, EditMode 267/267. Görsel ekran doğrulaması yapılmadı.

## PHASE 05 — Dünya, radar, araştırma (v0.5.0)
- `Scripts/World`: WorldMap, MarchService, RadarService, ResearchService; MilitaryPanel 4 yeni sekme. Save V9. EditMode 290/290, PlayMode 37/37. Görsel/cihaz doğrulaması yok.

## PHASE 06 — Görevler, etkinlikler, takvim, profil (v0.6.0)
- `Scripts/Progress`: GameStats, ProgressTracker, QuestService, DailyRewardService, EventService (Events.json), ProfileService; MilitaryPanel 5 yeni sekme; Save V10.
- Windows playtest build aracı (WindowsBuildTools, build_windows.ps1, VersionOverlay). EditMode 325/325, PlayMode 38/38.

## PHASE 07 — VIP, mağaza, savaş bileti (v0.7.0)
- `Scripts/Shop`: VipService, ShopCatalog (22 ürün), PurchaseService + MockPurchaseProvider, BattlePassService; Save V11. Gerçek IAP yok (kullanıcı onayı gerekir). EditMode 361/361, PlayMode 39/39.
- Tasarım kararları: STRATEGIC_EXPANSION.md (Stratejik Genişleme V2).

## PHASE 05.5 — Gelişmiş İlerleme (v0.7.5)
- `HeadquartersRules` (dinamik HQ gereksinimleri, mevcut kayıt/asset değişmez), T1–T10 açma tablosu, 30 teknolojili araştırma kataloğu (10 kategori, eski 12 kimlik korundu) ve `ResearchEffects`; etkiler Game.Bind'de ekonomi/savaş/etkinlik sistemlerine bağlandı.
- Kilitlenme yok: simülasyon testi tüm işlevsel binaların azami seviyeye ulaşabildiğini doğrular. EditMode 379/379, PlayMode 39/39.

- Windows playtest v0.7.5 üretildi (217 MB, Builds/Windows/Playtest/DEADZONE.exe). Not: kullanıcının Unity oturumu ProjectSettings'i eski sürüme (0.7.0) çevirmişti; geri alındı. Kullanıcı oturumunun Packages/manifest.json (unity-mcp paketi) ve Settings değişikliklerine dokunulmadı, commit'lenmedi. 1eb06bd içindeki MilitaryPanel satır sonu hatası 490901e ile düzeltildi.

## PHASE 06-Etkinlikler (v0.8.0)
- `ArmsRaceService` (+ArmsRace.json), `RedAlertService` (+Events.json red_alert; BattleService.FightCustom savunma kipi), radar tabloları `RadarTables.json`. Arayüz: Etkinlikler sekmesinde Arms Race ve Red Alert. EditMode 393/393, PlayMode 39/39.

## PHASE 08 — İttifak (SIMULATED, v0.9.0)
- `Scripts/Alliance`: AllianceService (R1–R5, aid, teknoloji/bağış, mağaza, rally, garnizon, takviye, Titan Hunt, rekabet) + MilitaryPanel İttifak sekmesi. Diğer üyeler saate bağlı deterministik simülasyon; ekranda ve kodda `IsSimulated` etiketi. Save V12. EditMode 429/429, PlayMode 40/40.
- Sunucu otoritesi olmadan tamamlanmış sayılmaz.

## PHASE 08.5 — Bölge Kontrolü (SIMULATED, v0.9.5)
- `TerritoryService`: 12 bölge, işgal, ileri üs, garnizon, rakip baskını, puan/haftalık ödül; İttifak sekmesinde Bölge bölümü. Save V13. EditMode 451/451, PlayMode 40/40. Sunucu yok.

## PHASE 11 — Sezonluk Fetih (SIMULATED, v0.10.0)
- `Scripts/Season/SeasonalService`: Black Cargo konvoyları, haftalık cephe, karantina avı, sezon mağazası/kilometre taşı, simüle sunucu sıralaması; Sezon sekmesi. Save V14. EditMode 475/475, PlayMode 41/41. Sunucu yok; sezon geçişi kalıcı ilerlemeyi korur (test).

- Windows playtest v0.10.0 derlendi (Builds/Windows/_Staging); oyun açık olduğu için Playtest klasörüne alınamadı (önceki v0.9.5 yerinde). Oyun kapanınca `build_windows.ps1` bekleyen sürümü kurar.

## PHASE 09/10 — ses, performans, yerelleştirme, ekonomi (v0.11.0)
- AudioDirector/ProceduralAudio (yer tutucu), Ultra + FPS seçeneği, ObjectPool, PerformanceProbe (+PC ölçümü), LanguagePack, LiveDataValidator, EconomyReport/ECONOMY_TABLES.md, ASSET_LIST.md, sekme kırmızı noktaları. EditMode 506/506, PlayMode 41/41.

## AI toolchain + hedef ipucu (v0.12.0)
- Serena/Context7/Unity plugin/Unity MCP kuruldu ve doğrulandı; `.claude/` yapılandırıldı; yeni oyuncu hedef ipucu; panel açıkken PC ölçümü (hepsi ~60 FPS).

## v0.12.1 — Planlı binalar işlevsel (2026-11-27)
- Odun Kesimhanesi, Petrol Rafinerisi, Altın Madeni, Radar, Tank Fabrikası, Hava Üssü, Savunma Kulesi ve Duvarı artık Functional: prefab (_PH), başlangıç üssü ve Base sahnesi (Phase026Setup, idempotent; Tools > DEADZONE > Activate Functional Buildings).
- Odun/yakıt/altın üreticileri açılış HQ ≤ 2; radar/tank/hava artık kullanılabilir. Testler: EditMode 526/526, PlayMode 42/42 (+1 isteğe bağlı). Windows build v0.12.1.

## Grafik uretim hatti (2026-11-27)
Blender 5.3 + Blender MCP dogrulandi (guvenli soket testi). ART_PRODUCTION_PIPELINE.md; Tools/Blender (inspect/LOD/clean/export), ArtValidator + ArtImportPostprocessor, Humanoid_Shared controller, Marcus_Proto (Humanoid, serseri Icosphere temizlendi), CharacterPreview sahnesi, mobil VFX, PBR materyal araci. Kalite: prototip teknik olarak calisiyor, gorsel kalite dusuk -> toplu uretim baslatilmadi. Meshy entegre edilmedi, kredi harcanmadi.

## PHASE 09.5 kalite örneği (2026-11-27, v0.12.2)
HQ_Q, Marcus_Q, Tile_Q (Blender, pişirilmiş tek atlas), QualitySample sahnesi + kontrolcü, önce/sonra ekran görüntüleri, ArtValidator genişletildi (Icosphere uyarısı), testler: EditMode 530/530, PlayMode 44/44 (+1 isteğe bağlı). PC ölçümü ~60 FPS; mobil ölçülmedi. Oyun prefab/sahneleri değişmedi; onay bekleniyor.

## ⏱ Uzun oturum (10 saat, yerel) — başlangıç 2026-11-27 20:55 (+03:00) · en geç bitiş 2026-11-28 06:55 · son 30 dk (06:25) test/Windows build/rapor
Öncelik: 05.08+02.11 yakıt seferi + Konvoy Garajı → 04.3.4 üs tehdidi → 02.12 Hurda Atölyesi → 04.4.6 savaş raporu → 09.17 / 01.8 / arayüz. Başkasının yarım işi (Komutan Profili: HudController, Loc.Progress, CommanderProfilePanel*, CommanderProfilePlayModeTests) korunuyor, commit edilmiyor.

## UNITY PROFESSIONAL TOOLKIT V1.0 (2026-11-28)
Resmî Unity paketleri manifest'e eklendi (ProBuilder, AI Navigation, Rigging, Addressables, Memory Profiler, Cinemachine, Terrain Tools). UnityToolkitTests ile paket başına küçük işlev testi; EditMode 589/589, PlayMode 52/52 (+1 isteğe bağlı). Entities/DOTS eklenmedi. UNITY_TOOLKIT.md güncellendi. Sahne/prefab ve Addressables profili dokunulmadı.

## Dünya haritası 3D yükseltmesi (2026-11-28)
- Dünya sekmesindeki 32x32 düz tile ızgarası yerine canlı 3D low-poly diorama: `WorldMapView` (RenderTexture + ortografik izometrik kamera, kaydırma/sıkıştırma/tekerlek/+− yakınlaştırma, dokunarak seçim), `WorldMapTerrain` (yükseklik alanı, 384² prosedürel doku: biyom, gölgeleme, yol, tehdit lekesi, 4x4 sektör ızgarası, savaş sisi), `WorldMapMarkers/Shapes/Materials` (primitiflerden `_PH` işaretçiler, malzeme başına birleştirilmiş mesh).
- Eklenenler: zombi sürüleri (sallanan kalabalık + kırmızı kirlenme), mutant patron (mor parıltı), kaynak mücevherleri, radar dönüşü, laboratuvar/işaret feneri parıltısı, sefer rotası ve hareketli nokta, seçim halkası, hafif sis. Eski düz ızgara, 3D kurulamazsa yedek olarak korundu. Oyun mantığı (WorldMap, MarchService, kayıt) değişmedi.
- Sınırlar: dokular/modeller yerleşik primitiflerden üretilir, harici varlık yok; "zombi eklentisi" projede bulunamadı, yer tutucu zombi geometrisi `WorldMapMarkers.AddZombie` içinde ve gerçek modelle değiştirilebilir. Android/cihaz ölçümü YOK (masaüstü editör: temel boyama 212 ms, sis yenileme 33 ms, başlangıçta 32 renderer).
- Testler: EditMode 595/595 (`WorldMapVisualTests` +6), PlayMode 56/56 (+1 isteğe bağlı) (`WorldMapViewPlayModeTests` +4, panel ekran görüntüleri `Docs/Screenshots/worldmap3d/`).

## Dünya haritası: tam ekran arayüz, animasyonlu modeller, harita paketi (2026-11-28)
- Neden gri harita: oyun derlemesinde çalışma zamanında üretilen URP/Lit malzemeler `_SURFACE_TYPE_TRANSPARENT` ve `_EMISSION` varyantlarını kaybediyordu; saydam sis opak çiziliyor ve haritayı kaplıyordu (editörde sorun yok). Çözüm: `Resources/WorldMapPack/*.mat` (39 malzeme, `Tools/DEADZONE/Setup World Map Pack`, eksikse editör açılışında da otomatik) + güvenilmezse sisi atlama (`WorldMapMaterials.Mist`).
- Dünya sekmesi artık tam ekran (`WorldMapScreen`): her konumun üstünde seviye rozeti ve isim etiketi (yakınlaşınca), üst çubuk (Seferler / kapat), yakınlaştırma +/−, Üs düğmesi (üs → dış görünüm), katlanabilir alt panel (tür sekmeleri, en yakın 4 kart, en az seviye kaydırıcısı, "Ara" = sıradaki eşleşmeye yakın plan), seçili konum kartı ve "Ordu Gönder". Oyun mantığı değişmedi.
- Animasyonlu modeller: sallanan ağaçlar, sallanan petrol pompası + alev, çömelmiş zombiler (parlayan gözler), arazi dağılımı (ağaç/kaya). Hepsi koddan üretilmiş `_PH` geometri; gerçek sanatçı modeli DEĞİL.
- Testler: EditMode 599/599, PlayMode 56/56 (Test Runner sayıları görünümler arasında 56-58 oynadı; ilk EditMode koşusunda 1 test kırmızıydı, derleme yarışından sonra tekrar koşuda hepsi yeşil; kırmızı testin adı yakalanamadı). Cihaz/Android ölçümü YOK.
- Kullanıcının yüklediği varlık: Jermesa Studio "Mountain Terrain, Rocks and Tree" (ücretsiz, Asset Store) `Assets/Mountain Terrain rocks and tree/` altına alındı; gerçekçi PBR/Standard malzemeli, düşük-poli haritaya uymadığı ve ağır dokular (4K) taşıdığı için henüz haritada KULLANILMADI.

## Teknoloji ekranı (altıgen ağ), Komuta Merkezi sadeleştirme, araştırma çipi (2026-11-28)

- **Teknoloji ekranı** (`TechTreeScreen`, `HexArt`): Araştırma sekmesi artık tam ekran bal peteği; 10 kategori altıgeni (yüzde, kilit, çalışan araştırmada altın hale + "1" rozeti), kategoriye dokununca teknoloji kartları (seviye noktaları, bonus, maliyet, süre, engel nedeni, "Araştır"), altta çalışan araştırma (süre, ilerleme, elmasla bitir, iptal), laboratuvar seviyesi ve araştırma gücü, sağ üstte "Güçlendirme Bilgileri" (aktif bonus dökümü). Kurallar `ResearchService`'te kalır; ekran sadece gösterir ve düğmeleri iletir.
- **Komuta Merkezi**: 19 düğmelik ızgara yerine iki kademeli gezinme (Ordu / Dünya / Gelişim / Hesap + seçili grubun sekmeleri); seçili sekme okunur renkte; bekleyen ödül noktası grup düzeyinde de görünür.
- **Üs ekranı**: sol HUD sütununun altında çalışan araştırma çipi (`HudQueueChip`, süre + ilerleme, dokununca Teknoloji); sahne dosyasına dokunulmadı.
- Görseller kodla üretilmiş yer tutucudur (`_PH`); nihai sanat için ressam varlığı gerekir. Cihazda ölçüm yapılmadı.
- Test: EditMode 599/599 (ilk koşuda 1 başarısız, sonraki iki koşuda 0; sebep belirlenemedi), PlayMode 56 geçti / 1 atlandı. Yeni ekranlar için otomatik test yazılmadı; elle Play'de doğrulandı.
- **Teknoloji ağacı görünümü**: kategoriye girince liste yerine ağaç (kademe satırları, bağlantı çizgileri, altıgen düğümler, "Maksimum" / n/5 etiketi, kilit, çalışan araştırmada hale); düğüme dokununca alt panel (etki, maliyet, süre, engel, Araştır). Başka kategoriden ön koşul kısa çizgiyle gösterilir.
- **Güç kazanımı efekti** (`PowerGainEffect`): savaş gücü artınca (araştırma bitti, birlik eğitildi, bina yükseldi) halka darbesi, kıvılcımlar ve sayan "+N" bandı; en üst katmanda, girişi engellemez. Araştırma için başlık ayrı ("Araştırma Tamamlandı · Güç"). Play'de 150 güçle doğrulandı.

## PHASE 06.3 — Canlı etkinlik planı (2026-11-28)

- **Veri**: `Resources/LiveOps.json` (lansman günü, 30 gün, 4 bölge, haftalık bakım penceresi). Doğrulayıcı `LiveDataValidator.ValidateLiveOps` (menü: Validate Live Data) ve test.
- **Kod**: `LiveOpsPlan` (etkinlik koşuları, bakım aralıkları, telafi süresi, lansman ayı planı, kural kontrolü, bölge saatleri), `LocaleFormat` (cihaz kültüründen bağımsız tarih, saat, sayı, para: TR `15:00` / EN `3:00 PM`, `1.234.567` / `1,234,567`, `₺49,99` / `$4.99`).
- **Arayüz**: Takvim artık cihazın saat diliminde gösterir ("UTC+3" etiketi), sonraki bakımı ve bakımla çakışan etkinlikleri belirtir. Etkinlik listesindeki tarihler de aynı biçimleyiciyi kullanır.
- **Belge**: `LIVE_OPS_PLAN.md` (hedef, 30 günlük takvim, puan/ödül/tekrar, bölge saatleri, bakım senaryoları, kontrol listesi).
- **Test**: `LiveOpsPlanTests` 11 test. EditMode toplam 611/611 geçti. Plan her gün ≥ 2 etkinlik, bakımda başlangıç yok, 15 Kırmızı Alarm, 5 bakım günü; plan koşuları `EventService.GetCalendar` ile aynı.
- **Sınır**: çevrimdışı simülasyon. Telafi kuralı hesaplanır ve test edilir ama `EventService` bitişi henüz uzatmaz (sunucu kararı bekliyor). `launchUtc` yer tutucu (2026-12-07). Bölge dağılımı betada ölçülecek.
- **Bulunan hatalar**: (1) `LocaleFormat` ilk yazımda "€" kullandı; arayüz yazı tipinde yok, `UiGlyphTests` yakaladı; EUR artık "1.234,50 EUR" yazılıyor. (2) Önceki oturumdan: harita paketindeki `terrain.mat` kaydedilmiş dosyada `_EMISSION` anahtarı yoktu (varsayılan "emisyon siyah" bayrağı, URP içe aktarmada anahtarı siliyor). `WorldMapPackTests.PackMist_IsTransparent_AndTerrainIsEmissive` bu yüzden bazı koşularda kırmızıydı; "sebep belirlenemedi" notu bu idi. `WorldMapMaterials.TerrainBase` bayrağı `RealtimeEmissive` yapıyor, paket yeniden üretildi (Tools > DEADZONE > Rebuild World Map Pack), anahtar kayıtlı.

## PHASE 06.4 — Posta ve bildirimler (2026-11-28)

- **Posta** (`MailService`, Hesap > Posta sekmesi): süreli mesaj, ödülün bir kez alınması, alınmamış ödüllü postanın silinememesi, 50'lik kutu sınırı, gönderen anahtarıyla tekrar gönderim kuralı, otomatik postalar (hoş geldin, etkinlik ödülü hatırlatması, bakım duyurusu). Kayıt: `ProgressSaveData.mail`; eski kayıt boş alanla açılır.
- **Bildirim** (`NotificationPlanner`, `NotificationSources`, `NotificationService`): anahtar + izin, 8 kategori, sessiz saatler (gece yarısını aşar, cihaz saat dilimi, sona erteleme), tekrar gönderim, günlük 5 sınırı, iptal edilen işin bildiriminin geri çekilmesi. Ayarlar ekranı Posta sekmesinin altında. Belge: `MAIL_AND_NOTIFICATIONS.md`.
- **Test**: `MailAndNotificationTests` 29 test; EditMode toplam 640/640 geçti. PlayMode bu oturumda tekrar koşulmadı.
- **Bulunan hata**: `MailService.Sync` ilk çağrıda çalışmıyordu (`long.MinValue` çıkarma taşması); `Sync_IsThrottled` testi yakaladı, düzeltildi. Ayrıca arayüz yazı tipinde "●" yok (`UiGlyphTests` kuralı), okunmamış işareti "!" ile gösteriliyor.
- **Sınır**: gerçek telefon bildirimi YOK; yalnızca kural/planlama ve `NullNotificationScheduler`. Mobile Notifications paketi, izin istemi ve cihaz denemesi yapılmadı. Sunucudan posta yok. Ekran yalnızca masaüstü editörde değerlendirildi.

## PHASE 06.5 — Oyuncu rehberi (2026-11-28)

- **Servis** (`GuideService`, `GuideCatalog`): 7 adımlık atlanabilir eğitim (sayaçla kendiliğinden ilerler, kaldığı yerden sürer, Yardım'dan yeniden izlenir; tecrübeli kayıt sormadan tamamlandı sayılır), 7 bağlamsal ipucu (eğitimde yok, bir kez, 180 sn arayla, günde 3, koşul bitince geri çekilir, kapatılabilir), geri dönen oyuncu özeti (3+ gün, günde bir). Kayıt: `ProgressSaveData.guide`; eski kayıt varsayılanla açılır.
- **Arayüz**: Hesap > **Yardım** sekmesi (`MilitaryPanel.Help`), kendi katmanında `GuideOverlay` (koç kartı / ince şerit / ipucu kartı / "Tekrar hoş geldin" ekranı). Metinler `Loc.LiveOps` içinde TR/EN (+79 anahtar). Belge: `PLAYER_GUIDE.md`.
- **Test**: `GuideServiceTests` 24 test; EditMode toplam 664/664 geçti. PlayMode bu oturumda tekrar koşulmadı.
- **Bulunan hatalar**: (1) Testlerde sınıf örneği paylaşıldığı için bir testin açtığı ipucu koşulları sonrakine sızdı (3 test kırmızı); SetUp'ta sıfırlandı, test gevşetilmedi. (2) Play'de: ipucu ana menüde görünüyordu, Yardım düğmesi paneli kapatınca tıklama alttaki binaya geçiyordu, koç kartı bina penceresinin Geliştir düğmesini örtüyordu; üçü de düzeltildi (sahne sınırı + test, özet panelin üstünde, bina seçiliyken saklanma).
- **Sınır**: yalnızca masaüstü editörde gözle doğrulandı; dokunulacak yeri vurgulayan ok/spotlight yok; ölçüm kancası (`Report`) boş, toplama 06.6'da; eğitim metinleri taslak, EN metinler anadili konuşan biri tarafından okunmadı.

## PHASE 06.6 — Ölçüm (2026-11-28)

- **Servis** (`AnalyticsService`, `AnalyticsCatalog`, `JsonlFileSink`, `RetentionMath`): 29 olaylık sabit liste (listede olmayan ad kaydedilmez). Eğitim adımları ve bitişi, ilk bina/eğitim/savaş/araştırma/sefer gibi "ilk kez" anları (ilk bina yükseltme, ilk birlik eğitimi, ilk savaş zaferi, ilk araştırma, ilk sefer; kurulumdan kaç dakika sonra), D1/D7/D30 dönüşü (kurulum gününden tam N UTC günü sonra), etkinlik hunisi (görüldü, başladı, kilometre taşına ulaştı, ödül alındı; bırakma noktası: hiç başlamadı / taş yok / ödül alınmadan pencere kapandı). Kuyruk 200 ile sınırlı, 50'lik paket, 20 olay ya da 60 sn'de gönderim. Kayıt: `ProgressSaveData.analytics`; eski kayıt boş alanla açılır.
- **Gizlilik**: onay cihazda tutulur (`AnalyticsDevice`), varsayılan "sorulmadı" ve bu durumda hiçbir şey kaydedilmez. Reddetme/geri çekme gönderilmemiş kuyruğu siler. Onaydan önce yapılmış işler sonradan raporlanmaz. İlk açılışta onay kartı (`GuideOverlay`), Hesap > Yardım > "Anonim ölçüm" satırında açma/kapama ve sayaçlar. Ad, konum, cihaz kimliği yok.
- **Çıktı**: şimdilik yalnızca yerel dosya (`analytics/events.jsonl`, 512 KB'ta döner). Sunucu yok.
- **Plan**: `ANALYTICS_PLAN.md` (olay tabloları, huniler, D1/D7/D30 tanımı klasik/kayan, sektör ölçütleri, beta öncesi hedefler, kohort büyüklükleri, beta kontrol listesi). Hedefler (en az D1 %30, D7 %10, D30 %4) bir ÖNERİDİR; ürün sahibi onayı bekliyor.
- **Test**: `AnalyticsServiceTests` 30 test; EditMode toplam 694/694, PlayMode 56/56 geçti (1 test elle çalıştırılan ekran görüntüsü aracı, koşulmuyor). Plan belgesinin her katalog olayını içerdiğini ayrıca bir test denetliyor.
- **Bulunan hata**: `JsonlFileSink_ReportsFailureInsteadOfThrowing` ilk yazımda geçersiz karakterli yol kuruyordu; `Path.Combine` sink'e varmadan atıyordu (test hatası, üretim kodu doğruydu). Dosyanın altında klasör açılamayan gerçek bir yazma hatası üretecek biçimde yeniden yazıldı, beklenen sonuç (false döner, atmaz) değişmedi.
- **Play doğrulaması**: onay kartı ilk açılışta çıkıyor, Kabul sonrası olaylar dosyaya gidiyor (Yardım'da "Kaydedilen" 9, sonraki oturumda 11), Kapat "Kapalı" gösteriyor, yeniden Aç çalışıyor (aynı noktaya art arda tık bir kez işlemedi, fare oynatılınca çalıştı; otomasyon etkisi sanılıyor).
- **Sınır**: dosyanın içeriği gerçek `persistentDataPath` altında okunmadı (yazmanın başarılı olduğunu sayaç gösteriyor, dosya biçimini birim testleri denetliyor); sunucu ve kişisel veri yönetimi yok; onay kartı metni taslak, hukuki metin değil; EN metinler anadili konuşan biri tarafından okunmadı; hedef rakamlar ürün onayı bekliyor.

## 08.01 Sunucu kararı (2026-11-28)
- **Seçim**: `00_DASHBOARD.md` öncelik tablosunda 09.5 ürün sahibi onayı, 06.6 zaten `c84bf4a` ile kodlanmış, 10.6.3 Android ortamı eksik olduğu için uygulanabilir sıradaki iş 08.01 oldu.
- **Teslim**: `SERVER_DECISION.md` (karar belgesi, kod yok). Önerilen: Nakama kendi barındırma (hazır ittifak/sıralama/sohbet, veri bizde, kilitlenme düşük); alternatif: ASP.NET Core + PostgreSQL ile paylaşılan C# kural kütüphanesi. Savaş motoru (`CombatEngine`, 359 satır) TypeScript'e taşınırsa kural sapması riski altın test vektörleriyle azaltılır. Teknik iddialar Nakama ve Unity Gaming Services resmî belgeleriyle (Context7) kontrol edildi.
- **Bulgu**: 32×32 dünya ortak çok oyunculu için yetmez, `05.04` ile birlikte planlanmalı (belgede D4).
- **Sınır**: maliyetler varsayım, teklif/fiyat doğrulanmadı; hiçbir hizmet kurulmadı, hesap açılmadı, harcama yok; kararlar ürün sahibinde.
- **Belge onarımı**: önceki oturumlarımda `AI_TOOLCHAIN.md`, `ASSET_REGISTER.md` ve `TASK_STATUS.md` yazılırken her satırın başına okuma aracının satır numarası (`12	`) yanlışlıkla işlenmişti (`b829949` içinde). Üç dosyadan önekler temizlendi, içerik değişmedi.
- **Test**: kod değişmedi, test koşulmadı (son kayıtlı EditMode 664/664, PlayMode 56/56).

## 05.05 Sefer kontrolü (2026-11-28)
- **Doğrulama**: `MarchService` için 8 yeni test (`MarchControlTests`), hepsi ilk koşuda mantığı onayladı; oyun kodunda hata bulunmadı. Test yazarken iki varsayımım yanlıştı (gather seferinin `returnUtc` değeri işe başlayınca yeniden hesaplanır); testler düzeltildi, gevşetilmedi.
- **Hata (kendi kodum)**: 3D haritada geri çağrılan bir seferin noktası dönüş yolunda yanlış konumdan başlıyordu (`MarchService.Recall` yalnız `returnUtc` ve fazı değiştirir). `WorldMapView.MarchProgress` kaydedilmiş veriden dönüş noktasını çıkarıp doğru konumdan yürütür; 4 durum testle sabitlendi.
- **Test**: EditMode 702/702 (Unity MCP ile açık Editor'de; Editor açıkken toplu mod çalışmaz). PlayMode bu oturumda tekrar koşulmadı.
- **Sınır**: rota değişikliği oyunda yok; ağ kopması sunucu gelince (08.04); cihaz testi 05.07.

## Gece oturumu (2026-11-28, kullanıcı uyurken) — kalite kapısı, doğrulama testleri, belgeler
- **01.6/01.7**: `Tools/qa_all.ps1` (temiz klon, PASS/FAIL/BLOCKED, `Reports/qa/` arşivi), `Tools/qa_quick.ps1` (kalıcı klonda hızlı test, açık Editor'e dokunmaz), `ENVIRONMENTS.md`, `env/*.example.env`, `.gitignore` sır kapsamı, `RepoHygieneTests`. **Temiz klon ilk koşuda gerçek bir hatayı yakaladı**: `cb963ad` Game.cs'te `FuelRunService.IsMutating` kullanıyordu ama FuelRunService.cs değişikliği commit dışı kalmıştı, HEAD derlenmiyordu. Commit edildi; ikinci koşu PASS (EditMode 702/702, PlayMode 55 + 1 atlanan).
- **Doğrulama testleri** (hepsi geçti, oyun kodunda hata bulunmadı): `MarchControlTests` (05.05, 8), `LargeBattleTests` (04.4.4/04.3.3, 11), `RecruitmentFairnessTests` (03.4.3, 5), `MonetizationRulesTests` (07.3, 8), `PrivacyGuardTests` (3), `ThirdPartyNoticesTests` (2). Önceki oturumdan commit edilmemiş `ProgressionSimulationTests` ve `BranchBalanceTests` kayda alındı.
- **Belgeler**: `SERVER_DECISION.md` (08.01), `DATA_INVENTORY.md` (10.4.1), `THIRD_PARTY_LICENSES.md` + `Tools/generate_license_table.py` (10.4.4), `MONETIZATION_DESIGN.md` (07.3). OFL bildirimi `Resources/ThirdPartyNotices.txt` ile derlemeye giriyor.
- **06.7**: `LocalizationLayoutPlayModeTests`: TR/EN, 1080×1920, 19 sekme + paneller, 5298 görünür metin, 0 taşma; denetçi bilerek taşan metni yakalıyor.
- **Bulgular**: (1) elmas paketlerinde hacim bonusu yok, büyük paket çok az daha kötü değer (veri değişmedi, öneri `MONETIZATION_DESIGN.md` M5). (2) Android derleme ortamı yok (`TOOL-006`). (3) PlayMode, Unity MCP ile açık Editor'de başlamadı (derleme hatası + odak); bu yüzden `qa_quick.ps1` yazıldı.
- **Olay**: commit zaman damgalarında 14:23 → 23:24 arası 9 saatlik bir boşluk var, planlanan 10 saatlik çalışmanın büyük kısmı yapılamadı. Neden belirlenemedi: masaüstü bilgisayar, AC uyku ayarı "hiçbir zaman" (`powercfg`), olay günlüğünde güç olayı bulunamadı; araç çağrısı beklemesi veya askıya alma olabilir. Kalan süre için en değerli işler yapıldı.
- **Sınır**: masaüstü Windows testleri; Android/iOS ölçümü yok. Push yok.

- **PC ölçümü (3D harita)**: `-perfprobe 15 -perfscene Base -perftab Map`: 60,0 FPS (vsync), p99 16,67 ms, 188 MB, RX 580 (mobil değil). `PERFORMANCE_BUDGET.md`'ye işlendi.

## 05.07 Sefer rotası önizlemesi (2026-11-28)
- **Durum kontrolü**: kaynak `0bbc43e`, doğru proje. `WorldMapView` yalnız seçim halkası ve aktif sefer çizgisi çiziyordu; hedef seçilince ordu gönderilmeden rota gösterilmiyordu (tam ekran harita `WorldMapScreen` zaten vardı, yeniden yazılmadı).
- **Yapılan**: `WorldMapView.UpdateRoutePreview/RoutePoints` (noktalı rota, tek birleştirilmiş mesh, `routePreview` parıltı malzemesi + harita paketine `routePreview.mat`), `WorldMapScreen` konum kartında "Rota önizlemesi" satırı (mesafe + tek yön süre, salt okunur), TR/EN `world.route.preview/noarmy`, `MilitaryPanel.CurrentSquadArmy()` (ordu gönderme ile ortak, durumu değiştirmez). Önizleme ordu göndermez, kaynak/birlik harcamaz; seçim temizlenince, hedefe sefer gidince kalkar; aktif sefer çizgileri sürer.
- **Test**: `RoutePreviewTests` (EditMode 3), `WorldMapRoutePreviewPlayModeTests` (PlayMode 4), mevcut harita ve yerleşim testleri; temiz klonda EditMode 740/740, PlayMode 61 + 1 atlanan. Ekran görüntüsü `Docs/Screenshots/worldmap3d/route_preview.png`.
- **Bulunan sorunlar**: (1) `WorldMapPackTests` yeni malzemeyi pakette bulamadı; `Tools > DEADZONE > Setup World Map Pack` ile eklendi. (2) Bir PlayMode koşusunda Unity AI Assistant izleme günlüğü ("Bus validation failed") teste sızıp kırdı; yeniden koşuda geçti (ortam kaynaklı). (3) Yerleşim testi bir koşuda İngilizce Savaş sekmesinde 2 kesilme gördü, yeniden koşuda 0; bekleme 3 → 5 kare yapıldı.
- **Sınır**: yalnız Windows masaüstü; dokunmatik kaydırma, iki parmak yakınlaştırma ve mobil FPS cihazda doğrulanmadı.

- **Rota önizlemesi, ikinci adım**: `MarchService.EstimateMarch` (salt okunur): gidiş, çalışma, gidiş-dönüş toplamı ve taşınacak yük; `Arrive` ile aynı `GatherSeconds` formülünü kullanır, bu yüzden duyurulan süre ve yük gerçek seferle aynıdır (`MarchControlTests` +3: toplama, savaş, yük sınırı; durum değişmiyor). Konum kartı satırı "Rota N kare · gidiş X · toplam Y · +yük". Test altyapısı: `qa_quick.ps1` çalışma klonunu güncellemeden önce sıfırlar (önceki test çıktıları `git pull`'u engelliyor ve testler eski commit'te koşuyordu); yerleşim testi ölçmeden önce yerleşimi zorlar, rastgele "kesilme" bulguları böylece bitti. Temiz klon: EditMode 743/743, ilgili PlayMode 10/10.

## 02.5.6 Azaltılmış hareket (2026-11-29)
- `Core/AccessibilitySettings` (PlayerPrefs, cihaza özel, `Changed` olayı, `AmbientTime`), Profil ekranında seçenek (TR/EN), `WorldMapView` ortam animasyonları `AmbientTime` ile durur, `PowerGainEffect` kıvılcım ve halkayı atlar. Kamera, yürüyen ordular ve ilerleme hareketleri etkilenmez.
- Test: EditMode 3 + PlayMode 2 (kalabalık durur/oynar, profil düğmesi ayarı değiştirir); temiz klon EditMode 746/746, ilgili PlayMode 4/4, yerleşim denetimi 0 taşma.
- Açık: yazı boyutu, kontrast, renk dışı durum göstergeleri, titreşim; cihaz testi.

## 02.5.7 Bildirim önceliği (2026-11-29)
- Sorun: tek yuvalı toast, aynı anda gelen daha az önemli bir mesajla anında değişiyordu (oyuncunun reddedilen işleminin nedeni "bina tamamlandı" ile siliniyordu). Çözüm: `ToastQueue` (saf durum makinesi) + `ToastView.Show/Warn/Background`. Uyarı kesintiye uğratır, aynı seviye değiştirir, düşük seviye bekler; kesilen arka plan mesajı kuyruğun başına döner; kuyruk 3 ile sınırlı, tekrarlar birleşir.
- 32 engel/kilit mesajı `Warn`, inşaat tamamlandı `Background` oldu. `HudController.cs`'teki başkasının commit dışı değişikliklerine dokunulmadı: yalnız 3 satırım HEAD sürümüne uygulanıp dizine alındı.
- Test: EditMode 7, PlayMode 1; temiz klon EditMode 753/753, PlayMode 64 + 1 atlanan.

## 04.2.2 Takım şablonları (2026-11-29)
- `SquadTemplateData` (kayıtta isteğe bağlı liste, sürüm artışı gerekmedi), `SquadService.SaveTemplate/LoadTemplate/GetTemplate` (3 yuva). Yükleme her zaman geçerli takım üretir: sahip olunmayan kahraman atlanır, birlik sayıları stok ve kapasiteye kısılır, rapor (`TemplateLoad`) neyin ayarlandığını söyler. Takım sekmesinde "Takım Şablonları" bölümü (`MilitaryPanel.SquadTemplates.cs`), TR/EN metinler.
- Test: EditMode 8 (tam geri yükleme, anlık görüntü, eksik kahraman/birlik, kapasite, boş/geçersiz yuva, harcama yok, kayıt gidiş-dönüş + eski kayıt, savaş grupları aynı) + PlayMode 1 (düğmelerle kaydet, değiştir, yükle); temiz klon EditMode 761/761, ilgili PlayMode 3/3, yerleşim 0 taşma.

## 03.1.4 Kahraman dengesi (2026-11-29)
- `HeroBalanceTests` (güç merdiveni, nadirlik içi dağılım, büyüme, rol çeşitliliği) ve `HeroCombatBalanceTests` (savaş katkısı: aynı sabit ordu + 9 zombi türü, 5 sabit tohumun ortalaması, kahramanlı ve kahramansız savaş farkı; `SquadService.HeroGroup` gerçek savaşla ortak). Başlangıç/orta/son = Sv.1 1★, Sv.50 3★, Sv.100 5★.
- Bulgular: (1) Nyx/Mühendis/Mira aynı yer tutucu istatistikteydi, Mitik Mira güçte Nadir Marcus'tan düşüktü → 3 kahramanın istatistiği ayrıştı. (2) Savaşta Raven ilk savaşta etkisizdi (-7; pasifi 2★ gerektiriyordu, aktifi ise kahraman erken ölünce hiç çalışmıyor), Epik Nyx Efsanevi Viktor/Mühendis'ten, Mitik Mira son seviyede Nadir Marcus'tan zayıf/yakındı.
- Ayar (yalnız veri; kimlik, kayıt, portre/animatör korundu): Raven kartal gözü 1★'dan itibaren %12→%20, nokta atışı %250→%600; Nyx müdahale %15→%10, direnç %8→%6; Viktor yağmur %180→%300, zırh %12→%24; Mühendis %18→%32 / %10→%28; Mira %20→%40 / %12→%20. Sonuç (ortalama katkı, Nadir/Epik/Efsanevi/Mitik): orta 173/250/251/496, son 268/279/390/567 (orta seviyede Efsanevi ile Epik arası dar: 251 > 250).
- Sınır: ordu bileşimi ve ufuk sabit; bu bir veri/simülasyon kontrolüdür, oynanış hissi veya cihaz ölçümü değildir. Formasyon önayarları (Dengeli/Saldırı/Kale) ve sinerji için ayrı karşılaştırma yapılmadı.
- Test: temiz klon EditMode 772/772, PlayMode 65 başarılı + 1 atlanan (88abe78). UnityMCP bu oturumda alan yeniden yüklemesinde bağlantıyı kaybetti; testler `qa_quick` ile koştu.

## 03.3.2 / 03.3.3 Ekipman sökme ve kullanım güvenliği, 04.1.2 branş maliyeti (2026-11-29)
- `EquipmentService`: `SetLocked`, `DismantleRefund` (önizleme = ödeme), `CanDismantle/Dismantle` (takılı → `InUse`, kilitli → `Locked`, iade depoya sığmıyorsa `StorageFull`; çift çağrı ikinci kez ödemez), `DismantleMany`/`Spare`. İade kuralı `EquipmentConfig`te: rarity çarpanlı sabit hurda (Çelik 30, Altın 5) + harcanan geliştirmelerin %50'si. `EquipmentInstanceData.locked` isteğe bağlı alan; sürüm artışı gerekmedi.
- Arayüz: ekipman görünümünde `Kilitle | Sök | Boştakileri Sök` satırı. Önüne bir yerleşim hatası çıktı (satır pencerenin Kapat düğmesine biniyordu); test bunu yakaladı. Hazır prefab'a dokunmadan çalışma anında neden satırı ve eylem satırı yukarı alındı, satır 1080×1920'de pencere içinde. Ekran görüntüsü: dz-qa Reports (repoda tutulmadı).
- `BranchCostTests`: branş başına güç/kaynak ve güç/saniye sınırları, kademeler arası tutarlılık, hava birimlerinin hız karşılığı.
- Test: EditMode 796/796 (+24), PlayMode 66 + 1 atlanan (+1). UnityMCP kapalı (Editor açık değil); testler `qa_quick` ile koştu.

## 04.2.2 Hızlı dizilim, 03.3.2 set bonusu, 04.3.2 zorluk eğrisi, sürüm 0.14.0 (2026-11-29)
- `SquadService.AutoAssemble`: önce farklı sınıftan en güçlü kahramanlar (sinerji), sonra güç sırasıyla birlikler kapasiteye kadar; ilk turda bir branş en çok %45, ikinci tur kalanı doldurur. İki kez basmak aynı takımı verir ve "değişiklik yok" der. Kahraman kartında yetenek satırı: yıldız bekleyen yetenek "(*N gerekir)". Önceki hero dengesi çalışmasında yetenekler yıldıza bağlı olduğu için bu bilgi görünür olmalıydı.
- Ekipman setleri: `EquipmentDefinition.setId`, `EquipmentConfig.sets` (Devriye: 2p +10 sav +100 sağ, 4p +15 sld +15 sav +4 lid; Keşif: 2p +20 sld +4 lid, 4p +40 sld +250 sağ +10 lid). `SumStats` set adımlarını ekler, `Preview` aynı yoldan geçtiği için önizleme ile gerçek sonuç eşit. `EquipmentDatabase.Validate` bilinmeyen set ve ulaşılamayan üst adım için uyarır.
- Hata düzeltmesi: ekipman güvenlik düğmeleri panel kapanıp açılınca dinleyicisini kaybediyordu (`OnDisable` kaldırıyor, `EnsureSafetyButtons` yalnız ilk seferde bağlıyordu). Her açılışta bir kez bağlanıyor, PlayMode testi ekledi.
- `StageDifficultyTests`: ilk sürümde benzetimden gelen adım oranları tam sayı birlik sayımından dolayı sahte "uçurum" gösterdi (1→2 birlik = 2×). Kural düz tehdit ölçüsüne taşındı, benzetim yalnız eğilim ve patron aralığı için kullanılıyor. Kural gevşetilmedi: yeni düşman türü girişi (Runner 2, Zırhlı 4, Alfa 10) dışında 1,6× sınırı korunuyor.
- Sürüm 0.14.0: temiz klonda (`dz-qa`, kaynak 85dd40a) Windows Playtest derlendi, 233 MB, 790 sn; `Builds/Windows/Playtest` yerine kondu (önceki sürüm sürdürüldü, çalışan oyun yoktu), başsız 20 sn açılış hatasız. Başka bir aracın aynı klonda test koşusu derlemeyi bir kez engelledi; bekleyip tekrar denendi. Test: EditMode 822/822, PlayMode 68 + 1 atlanan.

## 03.1.4/04.2.2 Formasyon önayarları, konum ipuçları; 05.5.4 yükseltme yolları (2026-11-29)
- Bulgu: `FormationPresetBalanceTests` ölçümünde Saldırı (+%10 sld/−%10 sav) her savaşta Dengeli'den iyi, Kale (−%10 sld/+%10 sav) hiçbirinde iyi değildi; fark ~%1 idi çünkü savunma çarpanı (100/(100+sav)) küçük birlik savunmalarında etkisiz. Sağlık çarpanı ekleyip taramayla 12 aday değerlendirildi; seçilen L: Saldırı 1,20/0,90/0,85, Kale 0,90/1,15/1,08 (saldırı/savunma/sağlık). Sağlık çarpanı `ScaleHealth` ile kahraman ve birlik gruplarına işlenir. `CombatTests`teki Saldırı ×1,10 sabiti kuralı veriden okuyacak şekilde güncellendi (kural: Saldırı saldırıyı artırır).
- `FormationAdvisor`: saf kural sınıfı + `SquadService.Advice()`; `HeroRow` kahraman satırı kuralı tek yerde.
- `UpgradePathTests`: bina verisinde döngü/kilitlenme yok, depo kendini yükseltebilir, depo tavanı en pahalı yükseltmenin üstünde.
- Test: EditMode 847/847, PlayMode 68 + 1 atlanan (798fc18). Birlikte çalışan başka araç aynı QA klonunu kullandığı için derleme/test çakışmaları oldu; ayrı klon `dz-qa-claude` kuruldu (qa_quick `-Work`).
- Sürüm 0.15.0: ayrı klonda (`dz-qa-claude`, kaynak 66a7695) Windows Playtest derlendi (233 MB, 768 sn), `Builds/Windows/Playtest` yerine kondu, 20 sn başsız açılış hatasız. Renk dışı maliyet göstergesi (kahraman/ekipman ekranı) eklendi.
- 06.7 sayı biçimi: `LocaleFormat.Decimal/Percent` eklendi. Cihaz kültürüne bağlı biçimlendirme 7 yerde bulundu (yetenek değerleri, beceri etkisi, sürpriz: kahraman çekilişi olasılık yüzdeleri "P2", yakıt aracı hızı, sinerji, teknoloji yüzdesi, mağaza fiyatı) ve oyun diline bağlandı. Kaynak taraması testi regresyonu önler. Test: EditMode 855/855, PlayMode 69 + 1 atlanan (b98836e).
- 03.2.3: `ItemSources` ve envanter detayında "Kaynak" satırı. Önemli bulgu: XP kitapları, 10 kaynak paketi, hızlandırıcılar ve özel sandık yalnızca başlangıç hediyesiyle geliyor, sonrası için hiçbir sistem vermiyor (ölü uç). Gizlememek için oyuncuya "Şimdilik yalnız başlangıç hediyesi" yazıyor ve test kayıtlı boşluk listesiyle koruyor. Çözüm bir ürün kararı (hangi sistem verecek).
- Hata kaynağı not: bash heredoc içinde Python metnine yazılan `
` gerçek satır sonuna dönüşüyor ve C# dizesini kırıyor; betikleri Write aracıyla dosyaya yazmak ya da düzenlemeyi Edit ile yapmak gerekiyor (bu oturumda 4 kez yaşandı, hepsi derleme sırasında yakalandı).
- 02.5.5: yeni `AspectRatioLayoutPlayModeTests` 4 en-boy oranında 0 sorun buldu ama en küçük dokunma hedefini 64 birim olarak raporladı; 3 grup düğme büyütüldü (kartların yükseklikleri uyumlandı), taban 80 birim. Temiz klon kapısı (`qa_all -Clean`) 2097d96'da geçti. Test: PlayMode 73 + 1 atlanan, EditMode 857 (b354e92 / f0b729c).
- Yeni PlayMode araçları: `UiClickSmokePlayModeTests` (24 ekranda 397 etkin düğmeye basıldı, hata/istisna yok; bir arayüz değişikliğinden sonra gizli null başvurularını yakalar), `ScreenTourPlayModeTests` (son değişen ekranların PNG'si `Logs/tour` altına yazılır, yalnız görsel inceleme), `AssetBudgetTests` (kaynak varlık boyutu koruması). Derleme uyarıları sıfırlandı. Test: EditMode 865/865, PlayMode 75 + 1 atlanan (af1f939).

## Fab göçü başlangıcı, OmniRoute denetimi, ses yöneticisi (2026-11-29)
- **Fab:** makinede indirilmiş Fab/Epic paketi yok (`listings_v1.db` 0 kayıt, `.uasset`/`.unitypackage` yok, `FREE Zombie Male AAB` yok); hesap işlemleri yasak olduğundan paketler kullanıcı tarafından indirilmeli. Dört liste sayfası herkese açık olarak okundu: Marcus (Renegade, Unity+Unreal, ücretsiz), ses paketi (65 WAV, **yapay zekâ üretimi**), ikonlar ve yosun (**AI kullanımına izin: hayır**, yalnız dosya işleme). Lisans metni sayfalarda boş; hiçbiri Hazır sayılmadı. `AssetManifestRules` + `library.json` (24 kayıt) + `.gitignore` kuralları + FAB_ASSET_LIBRARY.md.
- **OmniRoute:** 854 M token'ın %99,3'ü cache okuması; neden ortalama 382 K token'lık bağlam; model/araç/kod testleri geçti; Grok 4.6 Cursor'da 404; test combo'ları yetki olmadığı için oluşturulamadı (DB yazma izni reddedildi, aşılmadı). Ayrıntı AI_TOOLCHAIN.md.
- **Ses yöneticisi:** `AudioService` yeniden yazıldı (kategoriler, katalog, kurallar). Hata düzeltmesi: oyun sıfırlaması tüm `GameEvents` abonelerini sildiği için servis her başlatmada yeniden bağlanıyor. Test: EditMode 885/885, PlayMode 78 + 1 atlanan (8e1fe34).
- **Premium kahraman ekranı (3D önizleme):** `HeroPreviewScreen` (kendi Marcus modeliyle). Görsel doğrulama gerçek bir hata buldu: komutan FBX'leri varsayılan Blender Icosphere'i taşıyor, karakter topun üstünde duruyordu (B-016); önizleme parçayı gizliyor, ışıklar kısıldı, zemin koyulaştırıldı. Test: EditMode 885/885, PlayMode 80 + 1 atlanan (4580aaa). Ekran görüntüleri: `Logs/tour/hero_preview_*.png` (repoda tutulmaz).
- Sürüm 0.16.0 derlemesi (temiz klon `dz-qa-claude`) sistem bellek baskısı nedeniyle sistem tarafından durduruldu; Unity süreci kalmadı, `Builds/Windows/Playtest` (v0.15.0) dokunulmadan duruyor. Kendiliğinden yeniden başlatılmadı.

## 04.3.2 — Etkin olmayan düşman türleri (2026-11-29, oturum)
- `ZombieCatalog.IsSpawnable`, `StageCatalog.BuildZombies` filtreleme; boss stage/dalga yedekleri Alpha/Titan kapalıyken Zırhlı (veya Mutant Brute dalga boss).
- `StageDifficultyTests.Threat` yalnız `active` düşman sayar; `ZombieSpawnPolicyTests` eklendi.
- `build_windows.ps1` ve `Tools/qa_all.ps1` `heavy_operation_guard.ps1` ile sarıldı (guard birim testleri henüz koşulmadı, TOOL-009).
- Doğrulama: açık Editor'de Unity MCP ile EditMode 889/889 (dalga 10 testi yeni politikaya göre güncellendi: aktif olmayan tür listelenmez, boss dalgası bir öncekinden büyük, tür başına tek giriş).

## V4.0 Premium Marcus + FREE Zombie Male AAB (2026-11-29)
- Kullanıcı paketleri indirmişti (İndirilenler + Asset Store önbelleği). Lisans: Renegade → Fab Standard License (ilan alanı boş, fab.com/eula alıntılandı), zombi → Standard Unity Asset Store EULA. `library.json`/`ASSET_REGISTER.md` güncel; `AssetManifestTests` artık yalnız bu iki paketin Ready olmasına izin veriyor.
- Unity dışı hazırlık: `Tools/inspect_unitypackage.py`, `Tools/extract_unitypackage.py` (GUID korunur), `Tools/Blender/downscale_textures.py` (Renegade 36 TGA 4096 px = 1,95 GB → 48 MB PNG 1024 px; zombi 2048 → 1024). HDRP/test sahneleri alınmadı. Ham dosyalar git dışı `Assets/_Game/Art/Fab/`.
- `FabMaterialConverter` (Standard → URP/Lit, 2 test), `FabPremiumModels` (LICENSE.txt, doku tavanı 1024/ASTC, `Marcus_Renegade` = varyant 04 yüz, 3 ağır parça gizli; `Zombie_Walker`; Humanoid_Shared animatörü). `HeroDefinition.premiumModelPrefab` + `PreviewModel`: temiz klonda eski Marcus modeli kullanılır.
- Bulgular: `ArtPipelineTests` vendor dokularda LICENSE eksikliğini ve 4096 içe aktarma tavanını yakaladı (araç düzeltti, test gevşetilmedi). Marcus ~132 K üçgen: mobil için ağır, LOD bekliyor. Animasyon klipleri prototip (Marcus_Proto) ama humanoid retarget iki modelde de çalışıyor.
- Test: EditMode 891/891, HeroPreview PlayMode 2/2, ScreenTour 1/1 (açık Editor, Unity MCP). Windows build yapılamadı: Editor açık ve boş RAM ~1 GB.

## Kahraman listesi → kart ızgarası (2026-11-29)
- İstek: kahraman bölümü, kullanıcının gösterdiği oyun ekranındaki gibi kart ızgarası; içerik oyunumuzun kahramanları. Yerleşim birebir kuruldu (4 sütun, sınıf sekmeleri, sıralama, alt çubuk); o oyunun görselleri, ikonları ve metinleri KOPYALANMADI. Portreler/ikonlar kendi `_PH` yer tutucularımız.
- Yeni: `HeroCardTile` (rütbe çerçeveli kart, portre, ad, seviye/parça satırı, 5 yıldız, sınıf etiketi, rütbe kodu, seviye atlama oku, bildirim noktası; sahipsiz kahraman soluk), `HeroGridArt` (kodla üretilen Star/Circle/ArrowUp/ChevronDown sprite'ları; font glifi gerekmez), `HeroGridCellFitter` (4 sütun, oran 1:1,4), `HeroesPanel.Grid.cs` (sekmeler: Tümü + 6 sınıf, sıralama Kalite/Seviye/Güç döngüsü, Kadro ve Kahraman Alımı düğmeleri).
- Davranış: sahip olunan kart → ayrıntı ekranı; sahipsiz kart → Kilitli sayfası; Kadro → Squad sekmesi. Eski satır listesi yedek olarak kodda duruyor (`EnsureGrid()` başarısızsa).
- Yerelleştirme: `heroes.grid.*` TR/EN anahtarları (`Loc.Heroes.cs`). `Phase033PlayModeTests` artık `HeroCardTile` tıklıyor.
- Test: EditMode 891/891, PlayMode 74 geçti / 0 kırık / 1 atlanan (`Phase025ScreenshotTests`, açık Editor'da çalıştırılmaz). Play'de TR+EN elle doğrulandı.
- Sınırlar: yalnız masaüstü Editor'da doğrulandı (gerçek cihaz yok); "Kahraman Alımı" düğmesi derleme düzeyinde, tıklanarak denenmedi; kartın seviye rozeti ve "birlik ikonu" anlamları uyarlandı; yeni ızgara için ayrı PlayMode testi henüz yok.


## Kahraman detay ekranı: 3D model sahnesi + 3 sekme (2026-11-29)

- Sahip olunan kahramana basınca tam ekran `HeroPreviewScreen` açılır: premium model oyuncuya bakar (yaw 180), savaş alanı fonu (gökyüzü, harabeler, duman, ateş parıltısı), altta İstatistikler / Yetenekler / Parçalar sekmeleri.
- İstatistikler: güç, yıldız, seviye + seviye sınırı, XP çubuğu, saldırı/can/savunma/kuvvet büyüklüğü, karargah gereksinim kartı.
- Karargah sınırı: her karargah seviyesi kahraman seviyesini 5 yükseltir (`HeroRules.LevelCapFor`, `HeroActionResult.HeadquartersTooLow`).
- Parçalar: ekipman yuvaları; dokununca ekipman ekranına gider.
- Testler: EditMode 892/892; PlayMode 82 test, 81 geçti, 0 hata, 1 atlandı.
- Bilinen eksikler: yetenek kitabı para birimi yok (altınla yükseltme), Marcus'a özel 4 yetenek yok, sınıfa özel ekipman yuvaları yok, "Git" düğmesi karargaha yönlendirmiyor (kapatır + bildirim).

## 7.txt FINAL kapısı (2026-12-01, gece oturumu)
- **Yükleme ipuçları veri odaklı sisteme geçti (7.txt §34):** `Resources/LoadingTips.json` (35 TR/EN ipucu, minimum 30) + `Scripts/UI/LoadingTips.cs` servisi; `LoadingOverlay` artık veri dosyasını kullanıyor. `LoadingTipsTests` 6/6 (minimum sayı, dil, sarma, uzunluk kontrolü).
- **Magenta VFX hatası düzeltildi (gerçek hata, kanıt: 13_battle_zombie_line.png):** Kod yoluyla oluşturulan `ParticleSystem` URP'de varsayılan built-in particle materyalini bırakıyordu; magenta kare olarak görünüyordu. `BattleVfxPresets` artık `Resources/Effects/Fx_Additive_PH.mat` (URP Particles/Unlit) atıyor; `MobileEffectsTools` materyal yolunu `Resources/Effects/` altına taşıdı. `BattleVfxPoolTests` +1 magenta shader testi (4/4); `BattlePresentationPlayModeTests` magenta piksel = 0 koşulu eklendi.
- **Statik varlık denetim aracı:** `Tools/asset_audit.py` — 25.072 GUID, 0 çift, 0 kırık oyun scripti, 0 boş materyal yuvası, 400,2 MB Assets, 0 × 10 MB üzeri dosya.
- **7.txt gerektirdiği dokümanlar oluşturuldu:** GRAPHICS_AUDIT.md, ASSET_PIPELINE.md, CHARACTER_ANIMATION.md, GRAPHICS_SETTINGS.md, BUILD_SIZE_REPORT.md, PLAYER_EXPERIENCE_REPORT.md, RELEASE_READINESS.md.
- **Kapılar:** Temiz klon (`qa_all.ps1 -Clean`) EM **1223 / 1206 / 0 hata / 17 atlandı** · PM **115 / 107 / 0 hata / 8 atlandı**; çalışma ağacı EM **1229 / 1227 / 0** · PM **115 / 112 / 0**. Commit: `d53c0d8`.
- **8.txt:** `ArtIncoming/DEADZONE_Pack_01` paketi projede yok → B-034 bloke; paket gelince uygulama.

## 7.txt §23–24, §30–32: gece/gündüz, hava, premium giriş (2026-12-01, gece oturumu 2)
- **`WorldEnvironmentPresenter`** eklendi: Base/WorldMap sahnelerinde otomatik bağlanır; `WorldTimeOfDay` değerleriyle güneş rengi/şiddeti, ortam ışığı ve sis güncellenir (saniyede 1). Gece ışığı %60 tabanında kalır; `WorldWeatherService` 20 dk slotlarıyla yağmur/kar/sis parçacıkları ve sis yoğunluğu uygulanır. LOW profilde hava parçacıkları kapalı; hareket azaltmada parçacık çizilmez. Oynanışa dokunmaz.
- Testler: `WorldEnvironmentPresenterTests` **5/5**; `WorldEnvironmentPlayModeTests` **1/1** (gerçek Base sahnesi, gündüz/gece kareleri; luma 0.287 vs 0.169). Kanıt: `Docs/Screenshots/world_environment/01_day.png`, `02_night.png`.
- **`LoginScreenDecorator`** eklendi (7.txt §32): MainMenu sahnesine çalışma anında premium katman — illüstrasyon arka planı + yavaş zoom, geliştirme rozeti, sürüm, Hesaba Giriş (arka uç yok bilgisi), Misafir Olarak Başla, Sunucu Seçimi (4 sunucu; bakım/dolu reddi; `selectedServerId` kaydı), Ayarlar (kalite/hareket/müzik/efekt/dil), Destek. Mevcut Oyna/Yeni Oyun/Dil düğmeleri korunur.
- Yerelleştirme: `Loc.Login.cs` 16 TR/EN anahtar; `Loc` tablosuna birleştirildi.
- Test: `LoginScreenPlayModeTests` **1/1** (katman kurulur, sunucu seçimi kayda yazılır, ekran görüntüsü). Kanıt: `Docs/Screenshots/login/01_login.png`.
- Full kapı sonucu ve Windows build bu bloğun altına eklenecek.
- **LoadingIllustration varyantları:** yükleme ekranı artık üç prosedürel arka planı (alacakaranlık/gece/fırtına) her yüklemede döndürür; `LoadingIllustrationTests` 3/3. Giriş ekranı marka tutarlılığı için alacakaranlık varyantını kullanır.
- **`LoginTour` (-logintour):** gerçek geliştirme build'inde giriş ekranını açar, PNG + tour.txt yazar, çıkar; oyuncu kaydına dokunmaz.
- Sürüm **0.20.0**'a yükseltildi; Windows build ve tur sonuçları bu bloğun altına eklenecek.
- **v0.20.0 Windows build:** 286 MB; `-hqtour` **RESULT: PASS** (`Docs/Screenshots/hq_v7`, 8 kare) ve `-logintour` **RESULT: PASS** (`Docs/Screenshots/login/build`, 1 kare + tour.txt). Login turu gerçek build'de canvas seçim hatasını (B-036) yakaladı; düzeltme sonrası başlık ve Oyna/Yeni Oyun/Dil görünür durumda.
- **FINAL.04/05 Savaş sahnesi çevre detayı:** 6 harabe binası, 4 aydınlık pencere, 5 moloz parçası, 2 barikat ve kızıl işaret feneri (`BuildScenery`). Procedural, art dosyası yok. `BattlePresentationTests.Stage_BuildsRuinedStreetSceneryBehindTheLine` **4/4** (bloklar hattın arkasında). Kare: `13_battle_zombie_line.png` güncellendi. Blok + Dispose'da EditMode-safe `Kill()` yardımcısı eklendi (B-037: `Destroy` edit modda hata veriyordu).
- **Hava doğrulama:** `WorldEnvironmentPlayModeTests.RainWeather_EmitsParticles_AndStaysUrpClean` eklendi (parçacık canlılığı + URP materyal + magenta = 0). Savaş çevresi dahil v0.20.0 yeniden derlendi (286 MB, 23:30); `-hqtour` ve `-logintour` tekrar PASS.
- **Build kesintisi (23:40):** Genişletilmiş `-logintour` (02_servers.png) için yapılan yeniden derleme, sistem belleği kritik seviyeye düştüğü için harness tarafından durduruldu. Derleme betiği `_Staging` kullandığından **çalışan v0.20.0 (23:30) korunuyor**; kısmi/bozuk build yok. Kod derlemesi ve hedefli testler (LoadingTips 6/6) geçti; tur genişletmesi bir sonraki onaylı build'de yer alacak. Talimat gereği build kendiliğinden yeniden başlatılmadı.
- **Sunucu seçim sayfası yerleşimi:** not metni başlığın altına, satırlar 330'dan başlayacak şekilde taşındı; seçili sunucu ve Kapat düğmesi çakışmıyor. Gerçek build `-logintour` **PASS**, `02_servers.png` doğrulandı.
- **Temiz klon kapısı (HEAD b4951b3):** EditMode **1238 / 1221 geçti / 0 hata / 17 atlandı**, PlayMode **118 / 110 geçti / 0 hata / 8 atlandı**. Atlananlar git dışı lisanslı Fab varlıkları ve isteğe bağlı ekran görüntüsü testleri.
- **Zombi kalabalığı çeşitliliği (7.txt §14):** `WorldMapZombieCrowd.VariantScale` ile yakın planda üç deterministik boyut (0.94/0.99/1.04); klon görünümü kırıldı. Test: `WorldMapZombieCrowdTests` **6/6**.
- **Açılış splash ekranı (7.txt §30):** Bootstrap yüklenirken logo animasyonu (DEADZONE / SON İMPARATORLUK, amber çizgi, geliştirme rozeti); dokunuşla atlanır, yükleme geciktirilmez, hareket azaltmada pulsuz, menü gelince söner. PlayMode testi 1/1; kanıt `Docs/Screenshots/splash/01_splash.png`.
- **Ses paketi genişletmesi (7.txt §36):** `ProceduralAudio.Victory/Defeat/Chest/Research` sentezlendi; `Sfx` kataloğuna eklendi ve savaş sonucu, araştırma tamamlanma, ödül sandığı ekranlarına bağlandı. Şiddet/clipping sınırları ve distinctlik testi: `AudioTests` **7/7**. Hâlâ yer tutucu (lisanslı ses yok).
- **Temiz klon kapısı (HEAD ae811cc):** EditMode **1240 / 1223 geçti / 0 hata / 17 atlandı**, PlayMode **119 / 111 geçti / 0 hata / 8 atlandı**. Splash, ses, zombi varyantları ve tüm önceki görsel katmanlar dahil.
- **Hava sesleri (7.txt §24/§36):** `ProceduralAudio.RainLoop/WindLoop` kesintisiz döngü (LoopSafe uç eşitlemesi iyileştirildi); `WorldEnvironmentPresenter` yağmur/fırtınada yağmur, karda rüzgâr döngüsünü çalar, açık havada/azaltılmış harekette susar. `AudioTests` **8/8**, `WorldEnvironmentPlayModeTests` **2/2**.
- **v0.20.0 yeniden derlendi (06:44, 286 MB):** hava sesleri dahil; `-hqtour` ve `-logintour` **RESULT: PASS**.
- **Blender üs donatı seti (7.txt §20):** `build_base_props.py` ile 8 özgün prop (sandık, varil, kum torbası, jeneratör, anten, mühimmat, yakıt pompası, tezgâh) tek 1024 atlasla üretildi; `BasePropDressing` Base sahnesine 10 adet yerleştirir (collider yok). `BasePropDressingPlayModeTests` 1/1; kanıt `Docs/Screenshots/base_props/01_base_props.png`. Toplam ek ~0,7 MB.
- **Temiz klon kapısı (HEAD 08d413c):** EditMode **1241 / 1224 geçti / 0 hata / 17 atlandı**, PlayMode **120 / 112 geçti / 0 hata / 8 atlandı**. Blender propları temiz klonda da yükleniyor.
- **Savaş + üs ortak prop sanatı:** `BasePropsArt` yardımcısı; savaş sahnesinde kum torbası/variller (`Scenery_Prop_*`). BattlePresentation testleri 4/4 + PlayMode kare testi 1/1. v0.20.0 yeniden derlendi; `-hqtour`/`-logintour` PASS.
- **PC performans ölçümü (v0.20.0):** 59,99 FPS, p99 16,67 ms, en kötü 17,04 ms, 225 MB (RX 580, 540×960, High, Base+Map). PERFORMANCE_REPORT.md'ye işlendi; mobil değildir.
- **Temiz klon kapısı kesintisi (07:2x):** HEAD `ff3a785` temiz klon koşusu sistem belleği kritik seviyeye düştüğü için harness tarafından durduruldu; test hatası değil. Talimat gereği yeniden başlatılmadı. Son tamamlanmış temiz klon `08d413c` (EM 1241/1224, PM 120/112); çalışma ağacı `ff3a785` full kapısı EM 1241/1239, PM 120/117. Çalışan v0.20.0 (07:14, 287 MB) korunuyor.
- **`-perfquality` ölçüm anahtarı:** PerformanceProbe artık low/medium/high presetini ölçümden önce uygular (`TryQuality`, save=false); `PerformanceProbeTests` **5/5**. Bu değişiklik için build denemesi heavy_operation_guard tarafından **engellendi** (boş RAM 5.931 MB < 6.144 MB); kısmi build yok, çalışan v0.20.0 (07:14, 287 MB) korunuyor. Bellek açılınca build + üç preset ölçümü koşulacak.
- **Zaman/hava duyarlı yükleme-giriş sanatı:** `LoadingIllustration.VariantFor` (fırtına→2, gece→1, gündüz→0); LoadingOverlay ve LoginScreenDecorator bu varyantı kullanır. `LoadingIllustrationTests` 4/4 + `PerformanceProbeTests` 5/5 (toplam 9/9). Build, bellek guard'ı nedeniyle bekliyor.
- **Build tekrar bellek guard'ına takıldı (08:0x):** monitor eşiği açıldıktan sonra boş RAM 5.965 MB'a düştü (< 6.144 MB); build zorlanmadı, kısmi build yok. Zaman/hava duyarlı sanat ve `-perfquality` kodu test edildi (9/9) ancak build/ölçüm daha güvenli bellek penceresi bekliyor. Çalışan v0.20.0 (07:14, 287 MB) korunuyor.
- **Build bellek guard'ı (08:5x):** iki deneme daha 6.118/5.965 MB ile engellendi (< 6.144 MB); zorlanmadı, kısmi build yok. Harici uygulamalar (msedgewebview2 ~1,26 GB, OmniRoute ~1,18 GB) belleği tutuyor; kullanıcı uygulamaları kapatılmadı. Zaman/hava sanatı + `-perfquality` kodu testli (9/9), build/ölçüm güvenli pencere bekliyor.
- **Savaş kompozisyonu + B-039:** `BasePropsArt.Clone` dünya yerine yerel konum kullanır (savaş prop görünürlüğü); kamera FOV 40 / z -9.5, ön planda varil + kum torbası. PlayMode kare testi 1/1, magenta yok. Build bellek guard'ı nedeniyle hâlâ ertelendi.
- **Sinematik prolog (7.txt §31, kısmi):** `IntroCinematic` — 5 boyalı panel (şehir düştü → ordu → enfeksiyon → son imparatorluk → DEADZONE), ~11 s, dokunuş/Atla ile hemen kapanır, reduced-motion'da zoom yok; giriş ekranında "Sinematik" düğmesi. `IntroCinematicTests` 2/2, PM 1/1; kanıt `Docs/Screenshots/intro/01_intro.png`. Gerçek 3D sinematik değildir.
- **v0.20.0 build başarılı (13:57, 287 MB):** `-hqtour` ve `-logintour` **RESULT: PASS**. Üç preset ölçümü: LOW 30,0 / MEDIUM 45,0 / HIGH 60,0 FPS (p99 33,36/22,23/16,70 ms, ~225 MB). Böylece son değişiklikler (sinematik, zaman/hava sanatı, perfquality, savaş kompozisyonu) gerçek build'de doğrulandı.
- **Tam kapı (14:0x):** EditMode **1245 / 1243 geçti / 0 hata / 2 atlandı**, PlayMode **121 / 118 geçti / 0 hata / 3 atlandı**. Sinematik, zaman/hava sanatı, perfquality ve savaş kompozisyonu dahil.
- **Temiz klon kapısı (HEAD 2ad32f9):** EditMode **1245 / 1228 geçti / 0 hata / 17 atlandı**, PlayMode **121 / 113 geçti / 0 hata / 8 atlandı**. Build, turlar, preset ölçümleri ve tam kapı ile birlikte tüm doğrulamalar tamam.
- **1.txt §24/§28 dünya haritası HUD + minimap:** `WorldMapScreen` üst çubuğuna kalıcı koordinat/bölge çipi (`world.hud.position`) ve 190 px'lik 32×32 mini harita eklendi; mini harita keşfedilmiş hücreleri, düğüm renklerini, üssü (altın) ve seçimi (beyaz) gösterir (`WorldMiniMap`). Testler: `WorldMiniMapTests` 3/3, `WorldMapRoutePreviewPlayModeTests` 5/5 (HUD + minimap doğrulaması). Build 15:07, `-hqtour`/`-logintour` PASS.
- **2.txt §3 İttifak Amblemi:** 6 şekil × 6 renk kodla üretilen sprite (`AllianceEmblemArt`); `AllianceSaveData.emblemShape/Color`, `AllianceService.SetEmblem` (R4+ yetki, aralık kontrolü). Üye sekmesinde amblem önizlemesi + seçiciler. `AllianceEmblemArtTests` 3/3 + `AllianceTests` 37/37 (toplam 40/40). Build 15:18, `-hqtour`/`-logintour` PASS.
- **Temiz klon kapısı (son HEAD):** EditMode **1252 / 1235 geçti / 0 hata / 17 atlandı**, PlayMode **122 / 114 geçti / 0 hata / 8 atlandı**. HUD/minimap ve ittifak amblemi dahil.
- **PROJECT GENESIS Phase 01:** `GENESIS_AUDIT.md` oluşturuldu (kanıtlar, P0–P3 bulgular, G-01…G-08 planı). **Phase 02 / G-01:** `WorldShieldService`, `WorldScoutService`, `WorldRelocationService` artık `Game`e bağlı; dünya haritasında kalkan/keşif/üs durum satırı (`world.ops.*`). PlayMode harita testleri 5/5. Build 15:46, `-hqtour`/`-logintour` PASS.
- **GENESIS Phase 03:** Gerçek build'de üs ve dünya haritası ekran görüntüleri alındı (`genesis/01_base.png`, `02_world_map.png`). HUD bölge etiketi hatası bulundu (16:16 → yanlış "Çöl Çoraklığı") ve düzeltildi; artık "Hayatta Kalanların Bölgesi". Build 15:57, turlar PASS.
- **GENESIS Phase 07:** Envanter "HIZLANDIRMA" hızlı eylem düğmesi alt nav etiketlerinden yukarı taşındı; gerçek ScreenTour karesiyle kontrol edildi.
- **GENESIS temiz klon kesintisi (16:1x):** HEAD `182f557` temiz klon koşusu sistem belleği kritik seviyeye düştüğü için harness tarafından durduruldu (test hatası değil); talimat gereği yeniden başlatılmadı. Son tamamlanmış temiz klon `c81f639` için EM 1252/1235, PM 122/114; çalışma ağacı `182f557` tam kapısı EM 1252/1250, PM 122/119 ve build 16:04 turları PASS.
- **GENESIS G-03 (kısmi):** `VipService.LevelChanged` olayı + `VipLevelUpPresenter` (altın banner, avantaj listesi, atlanabilir, reduced-motion). Build 16:51, turlar PASS; `vip/01_vip_levelup.png`.
- **VIP tam kapı kesintisi (16:5x):** VIP seviye atlama sonrası tam kapı koşusu sistem belleği nedeniyle durduruldu (test hatası değil); talimat gereği yeniden başlatılmadı. Hedefli `VipLevelUpPlayModeTests` **1/1**, build 16:51 ve iki tur PASS. Önceki tam kapı EM 1252/1250, PM 122/119.
- **GENESIS senkronizasyon hazırlığı (2026-12-02):** 105 commit origin/main önünde; geçici test artefaktları ve kullanıcıya özel `.obsidian/workspace.json` git dışına alındı; güncel ekran görüntüleri ve GENESIS belgeleri commit edildi. Gönderim kullanıcı komutu bekliyor (guard).
