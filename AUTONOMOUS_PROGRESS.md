# AUTONOMOUS_PROGRESS — DEADZONE 0.txt görev sırası

Güncelleme: 2026-12-01

## Durum
- **Aktif TXT:** 7.txt — kapanış (6.txt boş, 8.txt girdi varlıkları yok)
- **Aktif faz:** 7.txt kod kapısı (5 GB bütçe + QA) — tamam; 6.txt boş, 8.txt bloke
- **Son kararlı checkpoint:** WM.01 commit'i (bu commit)
- **Sonraki kesin eylem:** 7.txt temiz klon kapısı → final rapor. 8.txt, `ArtIncoming/DEADZONE_Pack_01` gelince uygulanacak; 6.txt boş.

## Tamamlanan gereksinimler (WM.01)
- [x] Mevcut mimari incelemesi (WorldMap 32×32, WorldData, MarchService, WorldMapView)
- [x] Dünya koordinat sistemi: `WorldSettings` (1200×1200, 32 chunk, yapılandırılabilir)
- [x] Mantıksal grid: `WorldGrid` (tile→chunk→local, sınır, ev bölgesi eşlemesi)
- [x] Chunk sistemi: `ChunkStreaming.Diff` (halka yükle/boşalt, sınır kırpma)
- [x] Deterministik üretim: `WorldRegions.BiomeAt` + `TileSeed` (seed tabanlı, durum yok)
- [x] Sekiz bölge + TR/EN adlar
- [x] Testler: WorldGridTests + ChunkStreamingTests 12/12 (toplam 28/28)
- [ ] Temel arazi (render) — WM.08'e ertelendi (mevcut diorama korunur)

## 6.txt / 7.txt / 8.txt durumu
- [x] 6.txt: boş (0 bayt) — B-033 kayıtlı, uygulanacak gereksinim yok
- [x] 7.txt kod kapısı: `ProjectBudgetTests` (5 GB bütçe, PERFORMANCE_BUDGET kategorileri, büyük varlık kopya koruması) — 19/19
- [ ] 7.txt sanat/3D/animasyon üretimi: varlık üretimi gerekiyor (mevcut prosedürel/PBR setler korunuyor)
- [ ] 8.txt: `ArtIncoming/DEADZONE_Pack_01` yok — B-034 bloke; paket gelince ikon dilimleme + login/yükleme arka planı

## 5.txt NET.04 durumu
- [x] `SocialGraphService`: arkadaş (max 50), engel, özel mesaj (300 karakter, tag temizliği, 100 kayıt), okunmamış sayısı
- [x] Kayıt alanı `social`; testler 25/25 hedefli
- [ ] Gerçek zamanlı teslimat/çok oyunculu doğrulama: arka uç gerektirir (bloke)

## 5.txt NET.01–03 durumu
- [x] `SessionIdentity`: misafir → bağlı hesap (tek sefer), aktarım uygunluk bayrağı
- [x] `NetEnvironment`: geliştirme/üretim, üretimde https zorunlu, istemcide sır yok
- [x] `ServerTimeGuard`: skew, eski/gelecek zaman reddi
- [x] `GameServerCatalog` + `GameServerSelection`: 4 sunucu, bakım/dolu reddi, kayıtlı seçim
- [x] TR/EN sunucu adları; testler 24/24
- [ ] NET.04 arkadaş/engel/PM, NET.05–10 arka uç gerektiren kısımlar (bloke)

## 4.txt mağaza/BP durumu (mevcut doğrulandı)
- [x] Günlük/haftalık/aylık sıfırlamalı ürünler (`ResetSchedule`), VIP mağazası, ücretsiz hediye
- [x] Battle Pass (max 50 seviye, ödül talepleri, premium iz) mevcut
- [x] Satın alma defteri + iade durumu mevcut
- [ ] VIP seviye atlama animasyonu ve mağaza vitrin görselleri (görsel faz)

## 4.txt VIP ödülleri durumu
- [x] `VipRewardsService`: seviye başına tek seferlik ödül (bit maskesi), all-or-nothing, seviye sınırı
- [x] İlk satın alma bonusu (defterde satın alma varsa, tek sefer)
- [x] Kayıt alanları (vipLevelClaims, firstPurchaseRewarded) + testler 56/56
- [ ] VIP seviye atlama animasyonu / mağaza vitrin UI (görsel faz)

## 3.txt EV.06 durumu
- [x] `LuckyWheelService`: günlük tek ücretsiz spin, deterministik segment (restart ile reroll yok), all-or-nothing ödül, dolu depoda spin korunur
- [x] Kayıt alanları (wheelDay/segment) + testler 23/23 hedefli
- [x] Günlük giriş (`DailyRewardService`) ve olay takvimi (`EventService`) mevcut — doğrulandı
- [ ] Çark UI/animasyon (EV.07 görsel)

## 3.txt EV.04 durumu
- [x] `AllianceWarService`: haftalık deterministik rakip, 7 günlük hedef rotasyonu, günlük 5.000 tavan, tek seferlik ödeme, hafta dönüşü
- [x] Kayıt alanları + testler 63/63
- [ ] WS savaş alanı/rally entegrasyonu (EV.05) — UI/görsel

## 2.txt AL.09 durumu
- [x] `AllianceSaveMigration`: tüm listeler, negatif değerler, geçersiz üyeler; idempotent
- [x] R1–R5 izin matrisi testleri
- [x] Testler: 61/61 hedefli
- [ ] AL.08 premium görsel/emblem/animasyon: sanat varlığı gerektiriyor (bloke değil, ertelenen görsel iş)

## 2.txt AL.07 durumu
- [x] `AllianceSocialService`: kanallı sohbet, tag temizleme, hız sınırı, sabitleme
- [x] Duyurular (R4+), olay günlüğü (100), diplomasi teklifleri (kabul/ret/48s süre)
- [x] Kayıt alanları + Ensure; testler 65/65
- [ ] Sohbet/duyuru UI ekranları (AL.08 ile)

## 2.txt AL.06 durumu (kod hazır)
- [x] `AllianceBossCatalog`: 5 boss, haftalık deterministik rotasyon, element/isim anahtarları
- [x] Titan avı başlangıcı `bossId` ve boss hp ölçeğini kaydeder (eski kayıtta boş = titan)
- [x] Testler geçti: AllianceBossTests + AllianceTests 59/59
- [ ] Boss hasar/ödül dağıtımı boss türüne göre farklılaştırma (sonraki iterasyon)

## 2.txt AL.02 durumu (çekirdek)
- [x] `AllianceProgressionService`: seviye eşikleri (1–10), kredi, hazine (seviye başına 2.000 kapasite)
- [x] Kayıt alanları: upgradePoints, credits, treasury; bozuk kayıt temizliği
- [x] Testler: 56/56 (AL.02 + mevcut AllianceTests)
- [ ] İttifak seviye UI'ı ve bağış akışı entegrasyonu

## 1.txt durumu (kapı)
- [x] Temiz klon tam EditMode: **1183 test, 1168 geçti, 0 hata, 15 atlandı** (55170f0)
- [x] WM.01–WM.09 çekirdek fazları tamam
- [ ] Tam PlayMode kapısı (bu turda koşuluyor)

## WM.09 durumu (çekirdek)
- [x] `WorldSaveMigration.Ensure`: null listeler, sınır dışı hedefler, negatif zamanlar, geçersiz üs koordinatı
- [x] Idempotent; testler 25/25 hedefli
- [ ] Temiz klon tam EditMode + tam PlayMode (1.txt kapısı)

## WM.08 durumu (çekirdek)
- [x] `WorldTimeOfDay`: gün fraksiyonu, gece bayrağı, güneş açısı/şiddeti, ortam rengi
- [x] `WorldWeatherService`: biyom bazlı deterministik hava (20 dk slot), yoğunluk
- [x] `WorldQualityBudget`: LOW/MEDIUM/HIGH chunk yarıçapı, prop/parçacık bütçesi
- [x] Testler: 25/25 (WM.08 hedefli)
- [ ] Renderer entegrasyonu (WM.08 görsel katman; gerçek arazi/props)

## WM.07 durumu (çekirdek)
- [x] `WorldObjectiveService`: her biyomda bir stratejik hedef, katkı puanı, tek seferlik sahiplik
- [x] Kayıt alanı (`objectives`) + eski kayıt güvenliği
- [x] Testler: 34/34 (WM.07 hedefli)
- [ ] İttifak entegrasyonu ve hedef UI kartları

## WM.06 durumu (çekirdek)
- [x] `WorldShieldService`: UTC kalkan, +72 saate kadar uzatma, kaldırma
- [x] `WorldScoutService`: keşif yolculuğu, intel raporu, 24 saat ömür, max 2, Sanitize
- [x] `WorldRelocationService`: büyük dünyada üs koordinatı, 24 saat bekleme, kayıt
- [x] Testler: 37/37 (WM.06 hedefli)
- [ ] Takviye/rally temeli + UI kartları

## WM.05 durumu (çekirdek)
- [x] `WorldEntityCombat`: sürü/elit/boss savunmacıları, CombatEngine köprüsü, kayıpların dönüşe yansıması
- [x] Görev servisi savaş görevleri: varışta çözüm, zaferde ganimet (kapasite sınırı), yenilgide ganimet yok
- [x] Boss görevi boş yuva ister; tür/seviye kayıtta taşınır
- [x] Testler: 46/46 (WM.01–WM.05)
- [ ] Savaş raporu UI/bildirim (WM.05 kalanı)

## WM.04 durumu (çekirdek)
- [x] `WorldMissionService`: yolculuk → toplama → dönüş, taşıma kapasitesi, max 2 görev, iptal
- [x] Kalıcı UTC zaman damgaları + çevrimdışı tamamlanma + Sanitize
- [x] `WorldMissionData` kayıt alanı (eski kayıtlarda güvenli)
- [x] Yer imi düğmesi (harita düğüm kartı) ve yerelleştirme
- [x] Testler: 46/46 (WM.01–WM.04)
- [ ] Görev paneli UI (Marches sekmesinde büyük dünya görevleri)
- [ ] Savaş görevleri (WM.05)

## WM.03 durumu (çekirdek)
- [x] `WorldEntity` + `WorldEntityGenerator`: kaynak düğümü/sürü/elit/boss, deterministik, kararlı id
- [x] `WorldEntityIndex`: chunk yükle/boşalt, `Get`, mesafe sıralı `Query` (tür filtresi)
- [x] `WorldBookmarks` + `WorldBookmarkData` (kayıtta, en fazla 20, Sanitize)
- [x] Testler: 40/40 (WM.01–WM.03)
- [ ] Arama/koordinat git ve yer imi UI'ı (mevcut map ekranına)
- [ ] Varlık görselleri/işaretleri (WM.08 render)

## WM.02 durumu
- [x] `WorldCameraMath`: pan/zoom sınırları, ekran↔tile eşlemesi, merkez chunk
- [x] `WorldNavigation`: "x:y"/"x,y"/"x y" ayrıştırma, sınır, biçim, bölge adı
- [x] Düğüm kartında bölge + dünya koordinatı satırı
- [ ] Gerçek kamera bileşeni ve geçiş animasyonu (render katmanı WM.08)
- [ ] Kalıcı dünya HUD'ı (koordinat/bölge çipi) ve oyuncu karargâhı işareti

## Kalan gereksinimler (1.txt özeti)
- WM.02 kamera, üs↔dünya geçişi, dünya HUD, oyuncu karargâhı, koordinat navigasyonu
- WM.03 kaynak düğümleri, zombiler, arama, etkileşim panelleri, yer imleri
- WM.04 ordu formasyonu/hareket, toplama, kalıcı görev, üsse dönüş
- WM.05 savaş entegrasyonu, zombi savaşları, boss temeli, raporlar
- WM.06 kalkan, keşif, taşınma, takviye, rally temeli
- WM.07 ittifak toprakları, stratejik hedefler, sezon bölgeleri
- WM.08 görsel kalite, çevre animasyonu, hava, gece/gündüz, VFX/ses
- WM.09 mobil optimizasyon, kayıt göçü, regresyon, çok oyunculu arayüzler, dokümantasyon

## Bilinen engeller / kapsam notları
- 1200×1200 dünya, mevcut 32×32 kayıtlı haritayı bozmadan **merkezde ev bölgesi** olarak konumlanır; oynanış hâlâ ev haritasında.
- Büyük dünyanın görsel üretimi (arazi, chunk render) WM.08; şimdilik yalnız mantık katmanı.
- Çok oyunculu (bölüm 36) sunucu gerektirir; istemci arayüzü olarak kalacak.

## Değişen dosyalar
- `Assets/_Game/Scripts/World/WorldGrid.cs` (yeni)
- `Assets/_Game/Scripts/Core/Loc.WorldRegions.cs` (yeni)
- `Assets/_Game/Scripts/Core/Loc.cs` (bölge tablosu birleşimi)
- `Assets/_Game/Tests/EditMode/WorldGridTests.cs` (yeni)

## Testler
- `WorldGridTests` + `ChunkStreamingTests`: koşulacak (WM.01 kapısı)
- Önceki tur: temiz klon EditMode 1108/1108 + 15 atlandı; tam PlayMode 111/115 → kalan 2 düzeltme sonrası 7/7 hedefli, tam süit yeniden koşuyor.

## Kural hatırlatması (0.txt)
Her TXT sonunda: derle → konsol → EM+PM → UI gözle → oyuncu gözü → regresyon → 5 GB → DEVELOPMENT_LOG/TASK_STATUS/BUG_TRACKER/TEST_PLAN/ASSET_REGISTER/NEXT_TASK güncelle → yerel commit → Türkçe rapor → sonraki TXT.
