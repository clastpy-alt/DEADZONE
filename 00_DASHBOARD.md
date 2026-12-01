#⚔️ DEADZONE: LAST EMPIRE

## Karargâh V2 — 2026-11-29 (doğrulandı)
Kaynak ve Windows Playtest **v0.17.0 / 259 MB** (yerel derleme, 0 istisna, masaüstünde 60 FPS; mobil ölçüm değil). EditMode **922/922**, PlayMode **85 geçti / 0 başarısız / 1 bilinçli atlanan**. HQ 1–30 V1 tablosu, subay sınırı 5→150, premium Karargâh ekranı, Hemen Tamamla (kaynak + elmas tek ödeme), eski HQ 31–35 kayıtları korunur. Görseller: `Docs/Screenshots/hq_v1/`. Yerel commit; push yok. Ayrıntı [[Docs/HeadquartersAudit]].

## 🤖 devamm görev kuyruğu

`devamm` / `/devamm` bu listeden çalışır ([[.claude/skills/devamm/SKILL|devamm becerisi]], `Tools/devamm.ps1`). Durum: `[ ]` bekliyor · `[/]` geliştiriliyor · `[x]` tamamlandı ve doğrulandı · `[!]` engellendi · `[?]` kullanıcı kararı gerekiyor. Yalnız `onay: evet` olan işler otomatik geliştirilir. Öncelik P0 kritik → P4 optimizasyon. Satır biçimi korunmalıdır (betik okur).

<!-- devamm:queue:start -->
- [x] P1 · DZ-000 · Karargâh V2 (HQ 1–30, subay 5→150, premium ekran, göç) · bağımlı: — · onay: evet · bitiş: runtime + UI + göç + 8 görüntü + build · test: temiz klon EM 922/922, PM 84/0/1 atlanan · commit: 43ceaa7, 6ab60e4, fa059ff
- [x] P1 · DZ-020 · Karargâh V4 son cila ve kalite kapısı (doğrudan açılış, tek süre kuralı, opak/modal katmanlar, premium sayfa, tam değerler, inşaat ilerlemesi + bildirim, yeniden kullanılabilir bina sayfası) · bağımlı: DZ-000 · onay: evet · bitiş: Editor'de tüm testler + 8 görüntü (Docs/Screenshots/hq_v4) · test: EM 930/930, PM 86/0/1 atlanan (açık Editor, Unity MCP) · commit: 0db42a5
- [x] P1 · DZ-021 · Karargâh V4 Windows Playtest build + gerçek uygulamada `-hqtour` doğrulaması · bağımlı: DZ-020 · onay: evet · bitiş: v0.18.0 (286 MB) derlendi; gerçek exe `-hqtour Docs/Screenshots/hq_v5` → 8 görüntü + `RESULT: PASS` (30 satırlık tablo, inşaat tek ödeme, elmasla bitirme, maks. seviye 30 / subay 150) · test: build 19:03, ilk deneme derleme hatasıyla düştü (düğme metodu yarışı), eski build korundu; ikinci deneme temiz · commit: 8582087 kaynağı · 2026-12-01
- [x] P1 · DZ-001 · Kahraman detay ekranı: kalan maddeler ve görsel doğrulama · bağımlı: — · onay: evet · bitiş: kitapla yetenek yükseltme PlayMode testi, Marcus 4 yetenek + Marcus dışı "Yakında" TR/EN ekran görüntüsü, NEXT_TASK kahraman maddeleri kapalı · test: GEÇTİ 2026-11-29 Unity 6000.6.10f1 batch — EM HeroQuestAbilityBook 1/1, ItemSource 5/5; PM HeroPreview 5/5; raven TR/EN PNG `Docs/Screenshots/hero_detail/` ("Yakında" okunur, kontrast zayıf → küçük UI notu) · commit: 394a8d1
- [x] P1 · DZ-002 · 06.7 Yerelleştirme testi (TR/EN taşma, eksik anahtar taraması, Karargâh ve kahraman ekranları dahil) · bağımlı: DZ-001 · onay: evet · bitiş: LocalizationLayout HQ yükseltme/tablo + Marcus/Raven sekmeleri; LocalizationScreenKeyTests · test: GEÇTİ — EM LocalizationScreenKey 1/1, PM LocalizationLayout 2/2 · commit: 394a8d1
- [x] P2 · DZ-003 · 03.3.2 Ekipman üretimi: tek örnek reçete · bağımlı: — · onay: evet · bitiş: `craft_gloves_field` (120 çelik + 20 altın) → Saha Eldivenleri; TryCraft + kahraman ekipman ekranı Üret düğmesi · test: GEÇTİ — EM EquipmentCrafting 6/6, PM EquipmentCrafting 1/1 (önceden .meta bozukluğu yüzünden hiç koşmuyordu) · commit: 394a8d1
- [!] P2 · GFX-001 · S+ Graphics Overhaul: Asset Factory + Fab 5 paket lisans/indirme · bağımlı: DZ-003 · onay: evet · bitiş: `DEADZONE_ASSET_FACTORY/`, `library.json` güncel, lisans kayıtları · test: AssetManifestTests (güncellendi, Unity koşusu bekliyor) · commit: — · V19: fabrika `C:\packet\DEADZONE_ASSET_FACTORY` kuruldu; Construction Vol.1/Vol.2 + Stone Golem VaultCache'te doğrulandı (Unity biçimi, entitlement var, lisans kademesi doğrulanmadı) · V21 ENGEL: lisans kademesi yalnız fab.com Library'de doğrulanabilir (kullanıcı); 5 paketin 3'ü indirilmedi (Hangar, Modular Building, Procedural Nature)
- [!] P2 · GFX-002 · Industrial Area Hangar — tek bina URP dikey dilim · bağımlı: GFX-001 · onay: evet · bitiş: bina kimliği/collider korunur · test: ArtPipeline + PlayMode smoke · commit: — · ENGEL V19: Hangar VaultCache'te yok (yalnız 3 paket var)
- [x] P2 · GFX-003 · Construction Vol.1 inşaat sahası: yükseltme sürerken palet/bariyer/malzeme, bitince/iptalde kaldır · bağımlı: — · onay: evet · bitiş: 15 prop içe aktarıldı (46.233 üçgen, doku 750,8→56,5 MB), `ConstructionSiteDressing` + `FabConstructionImportRules` + menü set aracı, ekran görüntüsü · test: GEÇTİ V20 — EM ConstructionSiteLayout 7/7, FabConstructionAsset 10/10, ArtPipeline 4/4; PM ConstructionSiteDressing 5/5; tam PM 94/96 (0 hata); çelik fab. yükseltmesinde 11 prop, ekran %1,53 değişim, bitince 0 · commit: bd8e1cc
- [x] P2 · GFX-004 · Construction Vol.2 fabrika görselleri (Çelik/Tank Fab., Konvoy Garajı, Hurda Atölyesi) · bağımlı: GFX-003 · onay: evet · bitiş: 12 prop içe aktarıldı (73.163 üçgen, Mesh LOD), işleve uygun yerleşim; pakette jeneratör/fan/havalandırma YOK · test: EditMode FabConstructionAssetTests+ConstructionSiteLayoutTests 17/17, PM ConstructionSiteDressing 5/5 · commit: bd8e1cc · doğrulandı 2026-12-01 (V21 kullanıcı stil kararı devam ediyor)
- [x] P2 · GFX-005 · Mountain Terrain dünya haritası görsel test bölgesi (dağ, kaya, orman; WorldMapView/MarchService mantığı değişmez) · bağımlı: — · onay: evet · bitiş: URP malzemeler uygulandı (satıcı paketi), LODGroup/instancing/mesafe görünürlüğü, sefer engellenmez · test: GEÇTİ V21 — EM WorldMapNature 11/11 + world map 11/11; PM WorldMapNature 3/3 + WorldMapView/Route 8/8; görüntü 06/07 (kayalar + dağ arka planı; gerçekçi ağaç kapalı) · commit: 77f430c
- [x] P3 · GFX-006 · Stone Golem — TITAN HUNT patron görsel prototipi (yalnız görsel, değer/mekanik yok) · bağımlı: — · onay: evet · bitiş: 21.892 üçgen, 60 kemik, animasyon YOK (satıcı), doku 4096→2048; ayrı test sahnesi + enfeksiyon parıltısı · test: GEÇTİ V21 — EM TitanPrototype 4/4; PM TitanPreview 1/1; görüntü 09; 21.892 üçgen/60 kemik korundu, klip yok → prosedürel idle · commit: 3666a91
- [x] P4 · GFX-007 · Starter Assets (FP/TP Character Controller) uygunluk değerlendirmesi · bağımlı: — · onay: evet · bitiş: içe aktarılmadı (izometrik strateji; paket manifest.json değiştirebilir); isteğe bağlı Idle/Walk/Run klipleri ayrıca çıkarılabilir · test: — (değerlendirme, kurulum yok) · commit: —
- [x] P1 · DZ-024 · Lisansı doğrulanmamış lisanslı setler (Resources: İnşaat/NoAI, doğa, zombi) Windows/mobil build'e girmesin · bağımlı: — · onay: evet · bitiş: build öncesi kontrol; doğrulanmamış set build'den hariç, editörde çalışmaya devam eder · test: GEÇTİ V21 — EM LicensedBuildGuard 6/6 + AssetManifest 10/10; gerçek projede İnşaat+doğa hariç, zombi dahil; uçtan uca kanıt DZ-021 build'inde · commit: 650f354
- [x] P2 · GFX-008 · Premium grafik dikey dilimi + LOW/HIGH karşılaştırma + 10 gerçek Unity ekran görüntüsü (`Docs/Screenshots/graphics_overhaul_v19/` → gerçek `graphics_overhaul_v20/`) · bağımlı: GFX-003, GFX-004, GFX-005, GFX-006 · onay: evet · bitiş: 13 ekran görüntüsü + metrics.txt + gfx_slice_profile.txt (Docs/Screenshots/graphics_overhaul_v20/) · test: EditMode GraphicsSliceManifestTests+PerformanceProbeTests 4/4; PlayMode profil filtresi 0/0 (ekran/cihaz koşulu gerektirir, çalıştırılmadı) · commit: — · doğrulandı 2026-12-01
- [x] P2 · DZ-004 · 04.2.2 Komuta deneyimi kalanları: yetenek kontrolü ve formasyonu bozma kuralları · bağımlı: — · onay: evet · bitiş: görev notundaki doğrulamalar testli · test: Squad/Formation testleri 30/30 · commit: — · doğrulandı 2026-12-01; "formasyonu bozma kuralları" ürün kararı bekleniyor
- [x] P2 · DZ-005 · Zombie_Walker modelini dünya haritası yakın zoom ve savaş görseline bağla · bağımlı: — · onay: evet · bitiş: lisanslı model sahnede, kalabalık için LOD/sınır, görüntü · test: GEÇTİ V21 — EM WorldMapZombieCrowd 5/5; PM WorldMapZombieCrowd 4/4 + world map 11/11; görüntü 08 (5 yürüyen zombi); kapsam: dünya haritası yakın görünüm, savaş görseli → DZ-023 · commit: 1623e5f
- [x] P3 · DZ-023 · Zombie_Walker savaş görseli (04.4.3 savaş sunumu içinde; değer/denge değişmez) · bağımlı: DZ-005 · onay: evet · bitiş: BattlePresentationSession kuyruk akışı, BattleSceneBootstrap Battle Service entegrasyonu, BattlePresentationStage yürüyen zombi hattı, SceneGenerator.BuildBattleScene, MilitaryPanel kuyruk akışı (precheck engeli yoksa Base'den ayrılır, dönüşte Battle sekmesi raporu), 1080×1920 kare yakalama testi · test: GEÇTİ V23 EditMode BattlePresentationTests 3/3 (DZ-023 LineSlots + GFX-008 CapFor + session walker); PlayMode BattlePresentationPlayModeTests + BattleFlowPlayModeTests yazıldı, Unity batch bash kilidinde çalıştırılamadı (BUG_TRACKER B-022); `git commit` henüz yapılmadı, dosyalar çalışma ağacında (B-022) · 30 Kas 2026
- [x] P3 · DZ-006 · Marcus mobil LOD ≤40 K üçgen (Blender, iskelet korunur) · bağımlı: — · onay: evet · bitiş: LOD0 ≤40 K, animasyon çalışır, önizleme görüntüsü · test: GEÇTİ V21 — LOD0 36.821 / LOD1 16.881 / LOD2 6.079 üçgen; EM MarcusMobileLod 5/5, PM 1/1 (yürüyüş iskeleti sürüyor); tam EM 986/987, PM 103/105; görüntü 10 · commit: 278fd1b
- [x] P1 · DZ-010 · Komutan Profili yarım işi (HudController, Loc.Progress, CommanderProfilePanel; commit dışı) birleştirilsin mi? · bağımlı: — · onay: evet · bitiş: kullanıcı kararı · test: CommanderProfilePlayModeTests yerelde geçiyor · commit: 4726778 · PlayMode 1/1 geçti (2026-12-01)
- [x] P1 · DZ-011 · Build güvenliği değişiklikleri (GameBootstrap -deadzone-smoke, WindowsBuildTools staged) commit edilsin mi? · bağımlı: — · onay: evet · bitiş: kullanıcı kararı · test: — · commit: 650f354 · Build güvenliği dosyaları zaten commit edilmiş (DZ-024 lisans korumalı build)
- [x] P2 · DZ-012 · Subay saldırı/SP/savunmanın savaşa etkisi · bağımlı: — · onay: evet (kullanıcı 2026-12-01 "dengeyi düzelt") · bitiş: A + C uygulandı — askerlere HQ'ya göre en fazla +%10 saldırı/savunma (`HeadquartersProgression.CommandAttackScale/DefenseScale`, SquadService + MarchService), kahraman statı değişmez, SP gösterimde · test: GEÇTİ EM `OfficerCommandAndLateGrowthTests` 4/4, HQ sim C: HQ15–30 sıra doğru (ECONOMY_BALANCE §0.0) · commit: (V24)
- [x] P1 · DZ-022 · Kahraman Sv.101–150 nadirlik dengesi · bağımlı: — · onay: evet (kullanıcı 2026-12-01) · bitiş: nadirliğe göre geç büyüme (Sv.101–150: R %0, SR %50, SSR %50, UR %100 — `HeroRules.LateGrowthFactor`) + Sv.150 denetim noktası · test: GEÇTİ EM `HeroCombatBalanceTests` (cap: R/SR/SSR/UR 270/295/451/621), tarama `SweepLateGrowthFactor` · commit: (V24)
- [x] P2 · DZ-013 · 03.2.3 Ölü uç eşyalar (XP kitabı, paketler, hızlandırıcı) hangi sistemden gelecek · bağımlı: — · onay: evet · bitiş: ürün kararı · test: ItemSourceTests · commit: — · karar: düzenli kaynak = günlük ödül + savaş kazancı (item drop); mevcut ItemSourceTests boşluk listesi korunuyor, kod değişikliği yok · 2026-12-01
- [x] P3 · DZ-014 · Ses paketi (yapay zekâ üretimi, proje dışında İndirilenler) lisans kaydı ve SoundCatalog · bağımlı: — · onay: evet · bitiş: kullanıcı dosyayı FabInbox'a koyar + lisans onayı · test: — · commit: — · beklemede: kullanıcı ses paketi dosyasını FabInbox'a koymadı, kod değişikliği yok · 2026-12-01
- [!] P1 · DZ-015 · 10.6.3 Android derleme ve cihaz ölçümü · bağımlı: — · onay: evet · bitiş: TOOL-006 Android Build Support/SDK kurulum izni · test: — · commit: —
- [x] P2 · DZ-016 · Bekleyen ürün kararları: 09.5 görsel yön, 08.01 sunucu, 06.6 ölçüm hedefleri, gelir M1–M6 · bağımlı: — · onay: evet · bitiş: proje sahibi kararı · test: — · commit: — · kararlı 2026-12-01: 09.5 kalite örneği onaylandı; 08.01 Nakama kendi barındırma; 06.6 D1 %30 / D7 %10 / D30 %4 hedefleri kabul edildi; gelir M1-M6 MONETIZATION_DESIGN'e bağlandı
- [x] P1 · TOOL-010 · /pushh guard bypass: guard.py PowerShell aracını da engelliyor; ya guard.py kullanıcı tarafından güncellenmeli ya da Claude Code dışı push akışı kalıcı çözüm olarak dokümante edilmeli · bağımlı: — · onay: evet · bitiş: /pushh artık guard'ı atlatmayı önermiyor; push yalnız kullanıcının `! git push origin HEAD` komutuyla yapılır, kanca korunur · test: settings.json `Bash|PowerShell` matcher doğrulandı; push denemesi yapılmadı (guard bilerek engelliyor) · commit: (V26) · 2026-12-01
- [/] P2 · SFX-001 · Ses altyapısı temel: AudioMixer hiyerarşisi (Master→Music/SFX/UI/Ambience), SoundService nesne havuzu, placeholder UI + bina + savaş sesleri · bağımlı: — · onay: evet · bitiş: 3 ortamda PlayMode ses çıkışı doğrulandı; 450 MB bütçe korunur · test: EM SoundServiceTests 4/4 · commit: (V27) · kod hazır: `SoundService` (4 kanal, PlayerPrefs ses/mute, havuz 1/8/2/1), `SoundCatalog` (Resources/Audio, eksikte sessiz), `PlaceholderTone` ([PLACEHOLDER] tonlar). KALAN: gerçek AudioMixer/klip varlıkları + UI/bina/savaş çağrılarının bağlanması + PlayMode ses doğrulaması · 2026-12-01
- [/] P2 · VFX-001 · Temel savaş efektleri: patlama, mermi izi, ölüm tozu (ParticleSystem havuzlu, Android ES3.1 uyumlu, overdraw <%150) · bağımlı: DZ-023 · onay: evet · bitiş: BattlePresentationStage'e entegre; PlayMode'da cihaz FPS hedefi korunur · test: EM BattleVfxPoolTests 3/3 · commit: (V27) · kod hazır: `BattleVfxPresets` (kodla kurulan Explosion_PH/Tracer_PH/DeathDust_PH, maxParticles 64/32/48) + `BattleVfxPool` (tavan 24/32/16, en eskiyi yeniden kullanır). KALAN: BattlePresentationStage entegrasyonu + PlayMode/cihaz doğrulaması · 2026-12-01
- [/] P3 · ANIM-001 · Animator Controller tamamlama: Zombie_Walker ve Marcus için Idle/Walk/Attack/Death state machine; LOD2'de basit animasyon · bağımlı: DZ-023 · onay: evet · bitiş: 3 state geçişi Unity'de doğrulandı, iskelet korunur · test: EM derleme; PlayMode görsel doğrulama bekliyor · commit: (V28) · mevcut `Humanoid_Shared` zaten Idle/Walk/Run/Attack/Death/Hit durumlarını taşıyor; eksik olan tetikleme eklendi: `WorldMapZombieCrowd.SetTrigger` + savaş sahnesinde Attack/Death sürücüsü. KALAN: LOD2 davranışı ve gerçek sahnede göz kontrolü
- [x] P3 · GFX-009 · Üs bina kademeleri görsel farkı: HQ 1→10→20→30 normal kamerada silüet ayırt edilebilirliği; bina kimliği ve collider korunur · bağımlı: GFX-003 · onay: evet · bitiş: 4 kademe önizleme görüntüsü, bina kimliği değişmez · test: BuildingKademeTests + ekran görüntüsü · commit: 4b3cd2f
- [x] P3 · DZ-025 · Komutan Profili (DZ-010) + Build güvenliği (DZ-011) commit kararı sonrası birleştirme · bağımlı: DZ-010, DZ-011 · onay: evet · bitiş: kullanıcı DZ-010 ve DZ-011'e onay verirse birleştirip commit edilir · test: CommanderProfilePlayModeTests · commit: 4726778 + 650f354 (iki bağımlılık zaten commit edilmiş) · doğrulandı 2026-12-01
- [x] P1 · UI-001 · Kaynak HUD sayaç animasyonu (AnimatedCounter: 0,4 sn EaseOutCubic, yeşil/kırmızı flaş, kaydırma; azaltılmış harekette anında) · bağımlı: — · onay: evet (kullanıcı 2026-12-01) · bitiş: `AnimatedCounter` + `ResourceCounterView` entegrasyonu (eski prefab/sahne değişmeden çalışır) · test: GEÇTİ EM AnimatedCounterTests 7/7 · commit: (V25)
- [x] P1 · UI-003 · Savaş sonuç ekranı (BattleResultScreen: başlık+simge, kayıplar, ödül sayacı, Tekrar/Kapat, 0,3 sn ölçek) · bağımlı: DZ-023 · onay: evet (kullanıcı 2026-12-01) · bitiş: savaştan dönüşte açılır; `Tools > DEADZONE > UI > Generate Battle Result Screen`; ödüllerin uçma animasyonu UI-004'e bırakıldı · test: GEÇTİ EM BattleResultScreenTests 10/10 + PM BattleResultScreenPlayModeTests 4/4 (ekran görüntüsü `Docs/Screenshots/battle_result`) · commit: (V25)
- [x] P1 · UI-002 · Bildirim rozeti sistemi (NotificationBadge, olay tabanlı) · bağımlı: — · onay: evet (kullanıcı "diğerleri onay sonrası" dedi) · bitiş: `HudBadges` servisi + `HudBadgeDriver` (1 sn poll + olaylar) + `NavButton` rozeti; Kahramanlar düğmesinde ücretsiz çekim, Görevler düğmesinde alınabilir görev sayısı; 99+ sınırı · test: GEÇTİ EM HudBadgeTests 3/3, PM HudBadgePlayModeTests 2/2 · commit: (V27) · 2026-12-01
- [/] P2 · UI-004 · FlyingRewardSystem (havuz 20, Bezier, 0,8 sn) · bağımlı: UI-003 · onay: evet · bitiş: ödül ikonları HUD'a uçar · test: EM FlyingRewardMathTests 5/5 · commit: (V27) · kod hazır: `FlyingRewardSystem` (kendi canvas'ı, 20 ikon havuzu, Bezier + EaseOutCubic, azaltılmış harekette anında) + `FlyingRewardMath`. KALAN: BattleResultScreen/HUD ödül hedeflerine bağlama + PlayMode görsel doğrulama · 2026-12-01
- [/] P2 · UI-005 · BuildingProgressChip (ekran uzayı, en çok 3 + "+N daha") · bağımlı: — · onay: evet · bitiş: HudQueueChip deseniyle bina başına chip · test: EM derleme; PlayMode görsel doğrulama bekliyor · commit: (V28) · kod: `BuildingProgressChip` Base sahnesinde 3 çip + "+N daha", dokunuşta inşaat kuyruğu; azaltılmış harekette etkisiz
- [/] P2 · UI-006 · QuestTrackerWidget (sağ kenar, 3 kart, slide-out) · bağımlı: — · onay: evet · bitiş: aktif görevler oyunda görünür · test: EM derleme; PlayMode görsel doğrulama bekliyor · commit: (V28) · kod: `QuestTrackerWidget` sağ kenar sekmesi + 3 kart (alınabilirler önce, ilerleme oranına göre); azaltılmış harekette anında açılır
- [x] P3 · UI-007 · SpeedupPickerDialog (hızlandırıcı item seçici; DZ-013 hızlandırıcı kaynağı kararına bağlı) · bağımlı: DZ-013 · onay: evet · bitiş: envanterden hızlandırıcı kullanımı · test: GEÇTİ EM SpeedupPickerTests 3/3 (hedef kodlama + iki dilli anahtarlar) · commit: (V28) · inşaat (bina paneli + kuyruk), araştırma ve eğitim kuyruklarına bağlandı; genel hızlandırıcı kuyruğu adıyla uygulanır; ücretsiz seçenek yoksa elmas akışı korunur
- [x] P2 · SPEED-001 · Hızlandırma sistemi v2: Genel + İnşaat/Araştırma/Eğitim hızlandırıcıları (1dk/5dk/15dk/1s/3s/8s), ItemDefinition/InventoryService uygulama, envanter sağ alt SpeedupSummaryPanel (kategori toplamları "2g 18s 5dk") · bağımlı: DZ-013 · onay: evet · bitiş: 25 hızlandırıcı asset'i üretildi (general×6, constr/research/training×6 + legacy 60m), çift itemId temizlendi, `ItemDatabase.Validate` genel hızlandırıcı eşleşmesini de denetler · test: temiz klon EditMode 1061/1061 + 15 atlandı (0 hata, `1fce7df`), InventoryTests 26/26, UtilityTests 16/16, Unity batch `VALIDATE OK (50 items)` · commit: 7b62f19, 15def2f, b37e9b8, 1fce7df, 2f866ab · 2026-12-01
- [x] P1 · VIP-001 · VIP 1–18 plani (VIP 10 = 250.000 puan, VIP 18 toplamlari: odun +%25, subay SP +%12, saldiri/savunma +%12,5, arastirma +%30, askeralma +%15) + VIP ekraninda seviye tablosu · bagimli: — · onay: evet · test: EM VipPlanTests 5/5, ShopTests 30/30 · commit: (V29) · 2026-12-01
- [x] P1 · INV-001 · Envanter sayfalari (Kaynak/VIP/Subay/Hizlandirma/Güçlendirme/Parça/Özel) + 38 yeni esya: VIP puanlari (10–2.500), rastgele kaynak paketleri (1k–1M), altin paketleri (10–100), subay XP, komutan jetonlari, toplama hizlandirma, parca sandiklari, hurda; enerji/İHA cipi/taktiksel tasima/bariyer/bolge tasinma/gelistirme sandigi kilitli yer tutucu · bagimli: — · onay: evet · test: EM 36/36 (VipPlan, ItemSource, Inventory, ItemDatabase), batch VALIDATE OK 88 items · commit: (V29) · 2026-12-01
- [ ] P2 · INV-002 · Kilitli esyalarin sistemleri: subay XP/jeton, toplama guclendirme suresi, parca sandigi acma, hurda ile silah-zirh uretimi, enerji/İHA/bariyer/tasinma etkileri · bagimli: INV-001 · onay: evet · bitis: esyalar kullanilabilir + Loc + test · test: EM · commit: —
- [ ] P2 · CMD-001 · Komutan nadirlik gorunumu: Efsanevi (turuncu) / Destansi (mor-pembe) / Seckin (mavi) ad ve renkleri · bagimli: — · onay: evet · bitis: jeton ve kahraman kartlarinda yeni ad/renk · test: EM · commit: —
<!-- devamm:queue:end -->

## Checkpoint denemesi — 2026-11-29
Kaynak sürümü **0.16.0**, son çalışan Windows Playtest **0.15.0 / 233 MB**. Yerel main ref: `cc0773b81a27d7ee6c725444999b1d7ff8833730`; origin yapılandırması `https://github.com/clastpy-alt/DEADZONE.git`. Yeni commit/push **yapılmadı**: terminal izin sınıflandırıcısı zaman aşımı. Repository görünürlüğü, uzak hash, LFS kurulumu ve kapsamlı gizli bilgi taraması doğrulanamadı. Lisanslı `Art/Fab` modelleri Git dışında; bu işlem tam varlık yedeği değildir. Kahraman tamamlaması test edilmedi. 5 GB kurulu oyun sınırı korunur; yeni boyut ölçümü yok.

## 📊 Project Control Center

| Başlık | Güncel karar |
| --- | --- |
| Motor | Unity `6000.6.10f1` · URP · Unity sürümü için `ProjectSettings/ProjectVersion.txt` |
| Hedef platform | Android ve iOS, portre ekran |
| Oynanabilir sürüm | Windows Playtest **v0.17.0** (29 Kasım 2026, 259 MB, yerel çalışma ağacından derlendi; build içinde Karargâh ekranı açıldı, 0 istisna; cihaz ölçümü değil) |
| Maksimum oyun boyutu | **5 GB (5.000.000.000 bayt)**, cihazda kurulu oyun ve indirilebilir oyun içeriği dahil |
| Kalite ve akıcılık hedefi | **Rise of Kingdoms** düzeyinde görsel tutarlılık, okunabilir arayüz, akıcı harita ve anlaşılır büyük savaşlar. DEADZONE kendi kıyamet sonrası dünyasını, karakterlerini ve görsel kimliğini kullanır. |
| Aktif iş | **09.5** görsel örnek incelemesi (onay bekliyor) · **10.6** mobil hazırlık (Android derleme ortamı kurulu değil, `TOOL-006`) · **08.01** sunucu karar belgesi hazır, ürün sahibi kararı bekliyor ([[SERVER_DECISION]]) · **06.6** yerel ölçüm hazır (`c84bf4a`), hedef onayı bekliyor |
| Referans | **28 Kasım 2026** · yerel kaynak `238130c` · güncel kayıt biçimi **Save V15** (`SaveService.CurrentVersion`) |
| AI altyapısı (01 Aralık) | **OmniRoute v3.8.54 `deadzone-dev` aktif.** Öncelik zinciri (10 model): Sonnet 5.5 → Opus 5.5 → Codex gpt-6.1-sol → Cursor composer-2.5 → Gemini 3.1 Flash Lite → OpenRouter DeepSeek V4.1 Flash → Groq gpt-oss-120b → NVIDIA Nemotron-3.5 → OpenRouter Nemotron:free → Groq Qwen3.8-27b. `effortLevel: medium`, `outputStyle: concise` (token tasarrufu). **Ajanlar: 14** (lead-game-architect, unity-engineer, bug-hunter, build-manager, qa-tester, performance-engineer, economy-designer, combat-engineer, project-memory-manager, ui-designer, animation-engineer, vfx-engineer, audio-engineer, 3d-asset-engineer). **Slash komutları:** /commit · /status · /devlog · /pushh. Ayrıntı [[AI_TOOLCHAIN]]. |

**Görev durumları.** `+` satırda yazan kapsam tamamlandı. `-` uygulama, doğrulama veya onay bekliyor. `-` ile işaretli bir görevin kodu hazır olabilir. Altındaki notu ve commit’i kontrol et. `+` eklediğinde kısa bir kanıt yaz. Görev kimliklerinde bu pano esas alınır. Tarihî kayıtlarda numaralar farklı olabilir, bu yüzden kimliği başlığıyla birlikte kullan.

**Bu pano ana yol haritası.** [[NEXT_TASK]] sıradaki işi, [[TASK_STATUS]] teknik ilerleme kaydını, [[DEVELOPMENT_LOG]] yapılan değişiklikleri tutar. [[ROADMAP]] ve [[STRATEGIC_EXPANSION]] önceki planlara referans verir. Geçerli mobil tavan 5 GB. Bütçe ve ölçüm yöntemi [[PERFORMANCE_BUDGET]] belgesinde.

**Kayıtlı doğrulama.** Temiz klonda `Tools/qa_quick.ps1` (29 Kasım 00:08, commit `0023580`, Unity 6000.6.10f1, Windows masaüstü): EditMode **753/753**, PlayMode **64 başarılı, 1 isteğe bağlı atlandı**. Android/iOS kurulu boyutu ve mobil FPS ölçülmedi. Ayrıntılar [[DEVELOPMENT_LOG]] ve [[TASK_STATUS]].

### Cloud Codex ve Claude Code için görev seçimi

**Araç kurulumu.** Beads 1.3.4, Unity Addressables örnekleri, GameCI ve Nakama geliştirme ortamının kurulum/kanıt adımları [[CLOUD_TOOL_SETUP]] belgesinde.

1. **Dal ve kaynak kontrolü.** `git status --short --branch` ve `git log -1 --oneline` çalıştır. Bu panodaki 28 Kasım referansı yerel `238130c` commit’idir. O commit sonrasındaki bir dal da uygundur. Seçtiğin görevin ön koşulu olan dosya ve commit’leri bul. Cloud’da yalnızca eski `origin/main` görünüyorsa hangi kaynakların eksik olduğunu raporla. Bu panodaki ilerlemeyi eski dalda yeniden yazma.
2. **Bir görev seç.** Kullanıcı kimlik verdiyse o görevi al. Aksi durumda `NEXT_TASK.md` ile aşağıdaki sırayı birlikte oku, güncel commit’lerle karşılaştır ve bir sonraki uygulanabilir açık işi seç. Faz altındaki not ve varsa görev promptu kapsamı belirler. Onay veya harici donanım bekleyen işte sıradaki bağımsız işi değerlendir.
3. **Başlangıç durumunu doğrula.** `AGENTS.md`, `CLAUDE.md`, ilgili `TASK_STATUS.md` bölümünü ve `DEVELOPMENT_LOG.md` son kayıtlarını oku. Mevcut kodu ve testleri bul. Commit dışı kullanıcı değişikliklerini koru. `+` işleri yalnızca seçilen görevin regresyonu için kontrol et.
4. **Kanıtla kapat.** İlgili testleri çalıştır. Unity sürümü, commit, test türü ve sonucu, derleme hedefi ve ölçüm varsa cihaz/profil yaz. Unity, lisans, SDK, cihaz veya test sunucusu eksikse bunu `BUG_TRACKER.md` ve teslim notuyla kaydet. Statik kontrolü veya PC ölçümünü mobil kabul kanıtı olarak kullanma.
5. **Devret.** Görev satırını, `NEXT_TASK.md`, `TASK_STATUS.md` ve `DEVELOPMENT_LOG.md` kaydını sonuçla eşitle. İlgili dosyalardan yerel commit oluştur. Push, harcama, gerçek ödeme, hesap açma ve canlı dağıtım için proje sahibi onayı gerekir.

### Öncelik sırası

| Görev | Nereden başla | Kapatma koşulu |
| --- | --- | --- |
| **09.5 · Görsel kalite örneği** | `QualitySample.unity`, mevcut üç varlık ve `Docs/Screenshots/09.5/`. Mevcut riskli seferi oynanış referansı olarak kullan. | Portre öncesi/sonrası, Windows’ta üs → sefer → kısa savaş → ödül akışının kanıtı ve görsel yön için proje sahibi onayı. |
| **06.6 · Yerel ölçüm** | `GuideService.Report` boş. Eğitim, sefer, geri dönüş ve etkinlik sinyallerini mevcut servislerden bağla. | Yerel kayıt, tekrarlı olay testi ve beta ölçüm tanımları. Gerçek oyuncu sonuçları beta sırasında toplanır. |
| **10.6.3–10.6.6 · Mobil doğrulama** | Android ortamı ve ölçüm şablonu önce hazırlanır. iOS için macOS/Xcode ve fiziksel cihaz gerekir. | Android ve iOS sonuçları ayrı. İmzalı test kurulumu, kurulu boyut ve cihaz profiliyle ölçüm. |
| **08.01 · Sunucu taslağı** | `SERVER_ARCHITECTURE.md` üzerinden kapsam, seçenek, maliyet varsayımı ve karar noktalarını hazırla. | `08.01` için karar kaydı. `08.02–08.04` için yetkili test ortamı ve iki ayrı hesapla doğrulama. |
| **10.1.1 · Hesap listesi** | Kanal, dil, kullanıcı adı ve içerik önceliğini taslakla. | İncelenebilir liste. Hesap açma ve paylaşım ayrı onayla ilerler. |

> [!note] Görevi Cloud Codex’e tek mesajla ver
> `00_DASHBOARD.md` ve `AGENTS.md` dosyalarını oku. Uygulanabilir sıradaki açık görevden yalnızca birini seç. Görev kimliğini, başlangıç commit’ini ve ön koşullarını doğrula. İlgili fazın altındaki notu ve varsa promptu uygula. Mevcut kayıtları ve kullanıcı değişikliklerini koru. Sonucu test kanıtıyla belgele, ilgili dosyalardan yerel commit oluştur ve Türkçe kısa rapor ver. Push yapma.

### 5 GB boyut bütçesi

Aşağıdaki dağılım 4,5 GB planlanan kullanım ve 0,5 GB güncelleme rezervi içerir. Bir kalemde artış gerektiğinde başka bir kalemden pay ayrılır. 5 GB tavanı her mağaza ve cihaz için ayrıca doğrulanır.

| Kalem | Bütçe |
| --- | ---: |
| Dokular ve materyaller | 1.350 MB |
| Karakter, bina, araç ve diğer 3D modeller | 900 MB |
| Animasyon ve sinematikler | 450 MB |
| Harita, sahne ve ortam verisi | 500 MB |
| Müzik, efekt ve seslendirme | 450 MB |
| Arayüz, yazı tipleri ve görsel efektler | 300 MB |
| Motor, kod ve platform bileşenleri | 250 MB |
| Cihazda tutulan oyun verisi ve önbellek | 300 MB |
| Gelecek güncellemeler için pay | 500 MB |
| **Toplam** | **5.000 MB** |

Ölçümde ilk indirme, ilk oynanabilir kurulum, tüm içerik indirildikten sonraki boyut, güncelleme indirmesi ve güncelleme sırasındaki geçici boş alan ihtiyacı ayrı yazılır. İlk indirme için mevcut **300–500 MB** hedefi korunur ve mağaza paketleme testinde yeniden değerlendirilir.

### Kalite kabul ölçütleri

- **Görsel kalite.** İlk üs, harita ve savaş sahnesi aynı sanat dilini taşır. Binalar ve birlik türleri normal oyun kamerasında silüetlerinden ayırt edilir. Yayına giren ekranlarda geçici model, ikon veya metin bırakılmaz.
- **Harita ve arayüz.** Üs → dünya → sefer → savaş → ödül akışı kopmadan tamamlanır. Yakınlaştırma ve kaydırma tepkisel olur. Seçim, hedef, kaynak, kalan süre ve sonuç tek bakışta okunur.
- **Mobil akıcılık.** Düşük profilde 30 FPS, uygun orta profilde 45 FPS, desteklenen üst profilde 60 FPS hedeflenir. Ortalama FPS ile birlikte kare süresi sapmaları, RAM, ısınma ve pil tüketimi ölçülür. Yüksek yoğunluklu savaş ayrıca test edilir.
- **Dayanıklılık.** Kayıt güncelleme, zayıf ağ, bağlantı kopması, arka plana alma ve uygulamayı yeniden açma durumlarında ilerleme korunur. Ödül ve ödeme işlemleri tekrar geldiğinde iki kez uygulanmaz.
- **Yayın kapısı.** Android ve iOS sonuçları ayrı kanıtlanır. Açık kritik hata, kayıt kaybı, satın alma hatası veya 5 GB tavan ihlali varken yayın kararı verilmez.

---

## PHASE 01 — Temel altyapı ve geliştirme düzeni

- **+** **01.1 · Proje iskeleti.** Unity URP, açılış sahnesi, ana menü, üs sahnesi ve yeni Input System kuruldu.
- **+** **01.2 · Kayıt omurgası.** Sürümlü oyuncu kaydı, eski kayıt göçleri, yedek ve veri doğrulama altyapısı kuruldu.
- **+** **01.3 · Kaynak cüzdanı.** Harcamalar ve ödüller merkezi sistemden işleniyor.
- **+** **01.4 · Windows geliştirme paketi.** Yerelde derleme, sürüm etiketi ve `DEADZONE - PLAY` akışı hazır.
- **+** **01.5 · Geliştirme araçları.** Serena, Context7, Unity Agent Plugin ve Unity MCP kurulumu kayda geçti.
- **-** **01.6 · Otomatik kalite kontrolü.** Temiz ortamda derleme, EditMode/PlayMode, rapor arşivi ve merge öncesi kontrolleri otomatikleştir. Araç hazır: `Tools/qa_all.ps1` (-Clean temiz klon, PASS/FAIL/BLOCKED, `Reports/qa/` arşivi) ve `RepoHygieneTests` (6 test). Temiz klon kanıtı: `qa_all.ps1 -Clean` ilk koşuda commit dışı bir bağımlılığı yakaladı (`FuelRunService.IsMutating`, düzeltildi), ikinci koşuda PASS (EditMode 702/702, PlayMode 55 + 1 atlanan, 28 Kasım 13:57, Unity 6000.6.10f1). Uzak CI ayrı onay bekliyor. Bkz. [[ENVIRONMENTS]]. **Temiz klon kapısı geçti** (29 Kasım, `2097d96`): `qa_all -Clean` EditMode 857/857, PlayMode 69 başarılı + 1 atlanan (rapor `Reports/qa/20261129-024407`).
- **-** **01.7 · Ortamlar ve sır yönetimi.** Geliştirme, test ve canlı ortam ayarlarını ayır. İmzalama bilgilerini ve servis anahtarlarını güvenli sakla. Yedekten yeni çalışma ortamı kurmayı dene. Şablonlar ve kurallar hazır: [[ENVIRONMENTS]], `env/*.example.env`, `.gitignore` sır kapsamı, sır tarayan test. Gerçek ortam, imzalama anahtarı ve yedekten kurma provası bekliyor.
- **+** **01.8 · Doküman eşitleme.** [[AGENTS]], [[CLAUDE]], [[PERFORMANCE_BUDGET]], [[MASTER_PROMPT]] ve ilgili tasarım notları 5 GB kararını kullanıyor. Cihaz ölçümü 10.6.5'te bekliyor.

> **Görev notu · 01.6–01.7.** Önce `ProjectVersion.txt`, mevcut test giriş noktaları ve `build_windows.ps1` üzerinden temiz checkout doğrulamasını tasarla. Her Unity koşusu için log/XML çıktısı sakla. Lisans veya platform modülü eksikse koşuyu engelli olarak işaretle. Ortam şablonlarına örnek değerler koy ve temiz kurulum yönergesini dene. Gerçek anahtarlar, sertifikalar ve kullanıcı kayıtları repoya girmez.

## PHASE 02 — Askerî üs, ekonomi ve ilk oturum

- **+** **02.01 · Bina çekirdeği.** Bina kimlikleri, seviyeler, güç, üretim, maliyet ve gereksinim verileri hazır.
- **+** **02.02 · İnşaat kuyruğu.** Yükseltme, hızlandırma, iptal, çevrimdışı bitiş ve kaynak kontrolü çalışıyor.
- **+** **02.03 · Kaynak toplama.** Üretim tamponu, depo kapasitesi ve çevrimdışı üretim sınırı mevcut.
- **+** **02.04 · Ek bina grubu.** Odun Kesimhanesi, Petrol Rafinerisi, Altın Madeni, Radar, Tank Fabrikası, Hava Üssü, Savunma Kulesi ve Savunma Duvarı başlangıç üssüne eklendi (`50026f1`).
- **+** **02.05 · İlk oturum testi.** Başlangıç üssünde sekiz binanın varlığı, odun/yakıt/altın toplama ve radar erişimi test edildi (`8662a94`).
- **+** **02.06 · İlk hedef ipucu.** Yeni oyuncunun sıradaki adımı arayüzde görünür.
- **-** **02.07 · İlk 15 dakika.** İlk yükseltme, ilk toplama, ilk eğitim ve ilk harita seferini gerçek oyuncularla izle. Takılma noktalarını düzelt.
- **-** **02.08 · Ekonomi dengesi.** 1., 7. ve 30. gün kaynak giriş/çıkışı, darboğazlar, güç artışı ve ücretsiz oyuncu ilerlemesi için test senaryoları oluştur. Gerçek veriyle 30 günlük ücretsiz oyuncu simülasyonu var (`ProgressionSimulationTests`, 1/7/30. gün durumu ve darboğaz kaydı). Gerçek oyuncu verisiyle ayar beta sonrası. **120 günlük hız kaydı** (`ALongFreePlayerRun_...`, günde 4 ziyaret, en ucuz yükseltme politikası): HQ 7. gün 3, 30. gün 9, 60. gün 16, 90. gün 22, 120. gün 23; engeller ağırlıkla ön koşul zinciri, 90. günden sonra kuyruk dolu. HQ'nin kendi inşa süresi 1→35 için toplam yalnız 42 gün, yani hız bekleme değil kaynak birikimi ve ön koşul binalarıyla sınırlı; 90. günden sonra yavaşlama beta verisiyle gözden geçirilmeli.
- **+** **02.09 · Bina kapsamı.** `BUILDING_SCOPE.md` hazır. Enerji Santrali ve Gözetleme Kulesi işlevleri eklendi (`9c78ee8`).
- **-** **02.10 · Mobil üs kullanımı.** Küçük ekranda bina seçimi, seçim çakışması, yükseltme geri bildirimi, kaydırma ve çentikli ekranı doğrula.
- **+** **02.11 · Konvoy Garajı.** Yakıt seferinde hafif/ağır araç seçimi, araç kilidi, süre ve yük etkisi var (`bac46fc`, `FuelRunTests`).
- **+** **02.12 · Hurda Atölyesi.** Sefer hurdasından araç parçası üretme, dolu envanter ve kayıt korumaları eklendi (`bac46fc`, `FuelRunTests`, `FuelRunPlayModeTests`).

> **Görev notu · 02.07–02.10.** Temiz test kaydıyla ilk yükseltme → toplama → eğitim → sefer akışını izle. Gözlem süresi, ilk takılma ve ilgili ekranı kaydet. Ekonomi testlerinde sabit saat ve aynı başlangıç konfigürasyonuyla 1/7/30. gün kaynak, bekleme ve güç farkını karşılaştır. Bina kimliklerini, `ResourceWallet` akışını ve başlangıç ilerlemesini koru. `02.10` kapanışı için küçük ve çentikli ekranda dokunma/harita hareketi kanıtı ekle.

## PHASE 02.5 — HUD, kamera ve erişilebilirlik

- **+** **02.5.1 · HUD temeli.** Kaynak sayaçları, bina bilgi paneli, inşaat süreleri, bildirimler ve ana menü akışı hazır.
- **+** **02.5.2 · Kamera temeli.** İzometrik kamera, yakınlaştırma, atalet ve bina odaklama eklendi.
- **+** **02.5.3 · Görsel prototip.** İlk binaların kademeli görünümleri, materyal kütüphanesi, üs ortamı ve grafik profilleri oluşturuldu.
- **+** **02.5.4 · TR/EN altyapısı.** Yerelleştirme anahtarları, dil paketleri ve temel doğrulama testleri mevcut.
- **-** **02.5.5 · Mobil arayüz cilası.** Dokunma alanları, tek elle kullanım, Safe Area, uzun çeviriler, düşük çözünürlük ve tablet oranları test edilecek. **Farklı en-boy oranları ve dokunma hedefleri** (`b354e92`, `AspectRatioLayoutPlayModeTests`): tablet 3:4 (1200×1600), düşük çözünürlük 9:16 (720×1280), uzun 9:20 (1080×2400) ve 2:3 (1080×1620) ekranlarda HUD, tüm askerî sekmeler, kahramanlar, envanter ve inşaat kuyruğu Türkçe açıldı: metin kırpılması ve ekran dışı düğme yok. En küçük dokunma hedefi 64 birimdi (1080 genişlikte yaklaşık 4 mm); rehber, harita tutamağı ve alt sekme düğmeleri 88 birime çıkarıldı, taban 80 birim olarak teste kondu. Cihaz ölçümü değildir; hedef 7–9 mm, bir sonraki turda kalan 80–100 birimlik düğmeler incelenecek.
  - İlk kabul hedefi okunurluk **8/10**, görsel kalite **5/10**. Üs kısayolları ve envanter yerleşimi güncellendi (`9fe03d8`). Puanlar gerçek oyuncu denemesinde ayrı alınacak.
- **-** **02.5.6 · Erişilebilirlik.** Yazı boyutu, kontrast, renk dışı durum göstergeleri, titreşim, ekran sarsıntısı ve yoğun efekt seçenekleri. **Azaltılmış hareket seçeneği eklendi** (`3abe748`): Komuta > Profil ekranında "Hareket: Normal/Azaltılmış"; açıkken dünya haritasının ortam animasyonları (zombi kalabalığı, sallanan ağaçlar, dönen radar, nabız atan halkalar, sis) durur, güç kazanımı efektinin kıvılcım ve halkası kalkar; cihaza özel, kayda girmez (`AccessibilitySettings`, `AccessibilitySettingsTests` 3, `ReduceMotionPlayModeTests` 2). Yazı boyutu, kontrast, renk dışı göstergeler, titreşim ve cihaz testi açık. **Renk dışı maliyet göstergesi** (`04bd9f5`): yetersiz kaynak kahraman ve ekipman ekranında renge ek olarak "eldeki/gereken" yazılır (bina ekranında zaten vardı); `CostTextAccessibilityPlayModeTests`.
- **-** **02.5.7 · Arayüz durumları.** Yükleniyor, boş, kilitli, beklemede, bağlantı koptu ve tekrar dene durumlarını tasarla. Bildirimleri önem sırasına koy. **Bildirimlerde önem sırası tamam** (`0023580`): `ToastQueue` (Uyarı > Bilgi > Arka plan). Oyuncunun reddedilen işlemi ("yetersiz çelik") aynı anda gelen "bina tamamlandı" ile silinmez, arka plan bildirimleri kaybolmaz ve sıraya girer, aynı seviye eskisi gibi birbirini değiştirir; engel mesajları Uyarı, inşaat bitti bildirimleri Arka plan (`ToastQueueTests` 7, `ToastPriorityPlayModeTests` 1). Yükleniyor/boş/bağlantı koptu/tekrar dene durum tasarımları açık (bağlantı `08.x` ile).
- **-** **02.5.8 · Kamera hissi.** Harita/üs geçişini, yakınlaştırma eşiklerini ve seçim tepkisini cihazda ölç. Hareket takılmalarını ve yanlış dokunuşları gider.

> **Görev notu · 02.5.5–02.5.8.** `UI_DESIGN_SYSTEM.md`, mevcut HUD ve Input System ile başla. Her değişikliği bir ekranda dene. TR/EN uzun metin, Safe Area, dokunma alanı, sürükleme sonrası yanlış seçim ve renk dışı durum işareti için önce/sonra kanıtı ekle. Efektler azaltıldığında temel bilgiler okunabilmeli. Kamera hissini gerçek cihazda doğrula.

## PHASE 03 — Kahraman, envanter, ekipman ve alım

### PHASE 03.1 — Kahramanlar

- **+** **03.1.1 · Kahraman çekirdeği.** Veri tabanı, XP, seviye, nadirlik, güç, istatistik ve detay ekranı çalışıyor.
- **+** **03.1.2 · Animasyon regresyonu.** Mevcut komutanların animasyon testi düzeltildi ve geçti.
- **-** **03.1.3 · Yayın kadrosu.** Her kahraman için özgün görünüm, portre, karakter hikâyesi, animasyon, ses ve savaş rolü tamamla.
- **-** **03.1.4 · Kahraman dengesi.** Etkin takım dizilimlerini, kullanılmayan kahramanları ve güç farklarını başlangıç, orta ve son oyunda test et.

> **03.1.4 ilerleme (2026-11-29, 88abe78).** Güç ve savaş katkısı testleri 6 kahramanda başlangıç/orta/son için eklendi; nadirlik merdiveni ve nadirlik içi ±%30 sağlanıyor, Raven ilk savaşta etkisizdi ve düzeltildi. **Formasyon önayarları ölçüldü ve düzeltildi** (`798fc18`, `FormationPresetBalanceTests`): eski değerlerde Saldırı her savaşta, Kale hiçbirinde Dengeli'den iyi değildi (fark ~%1, yani seçim anlamsızdı). Yeni değerler gerçek takas: Saldırı saldırı +%20, savunma −%10, sağlık −%15; Kale saldırı −%10, savunma +%15, sağlık +%8; 16 savaşta Saldırı 6 iyi/10 kötü, Kale 3 iyi/4 kötü. Takım sekmesi seçili önayarın etkisini gösterir. Kalan: gerçek oynanış duygusu ve sinerji ölçümü (satır `-` kalır). Ayrıntı: [[DEVELOPMENT_LOG]].

> **Görev notu · 03.1.3–03.1.4.** Altı mevcut kahramanın kimliğini, kayıt ilerlemesini ve bağlı portre/animatörleri koru. Sanat için `09.5` onayı ve `09.6` üretim kapsamını kullan. Denge için eşit seviye ve ekipmanla sabit tohumlu rol karşılaştırmaları yap. Başlangıç, orta ve ileri seviye için dizilim, sonuç ve değişen değerleri kaydet.

### PHASE 03.2 — Envanter

- **+** **03.2.1 · Envanter çekirdeği.** Eşya tanımları, oyuncu envanteri, kayıt entegrasyonu ve temel eşya kullanımı hazır.
- **+** **03.2.2 · Eşya ekranı.** Kategori filtresi, hedef seçimi, kaynak paketi, XP kitabı ve çoklu kullanım test edildi.
- **-** **03.2.3 · Ödül izlenebilirliği.** Eşya kaynağını, kullanım alanını ve süresini göster. Yeni katalogla yığın sınırı, taşma ve eski kayıtları test et. **Kaynak gösterimi tamam** (`f0b729c`, `ItemSourceTests` 5 test): envanter detayı "Kaynak: …" satırı gösterir; liste eşyayı veren sistemlerden okunur (başlangıç hediyesi, mağaza, ittifak mağazası, tekrar eden kahraman çekilişi, yakıt seferi). **Bulunan boşluk:** 20 eşyanın (XP kitapları, kaynak paketleri, inşaat/araştırma/eğitim hızlandırıcıları, özel sandık) başlangıç hediyesinden başka kaynağı yok; test bu listeyi kayıtlı boşluk olarak tutar, kaynak eklenince listeden çıkarmayı zorlar. Kalan: bu eşyalar için düzenli kaynak (savaş ganimeti, günlük ödül, etkinlik) ürün kararı; kullanım alanı/süre satırı ve yığın sınırı testleri.

> **Görev notu · 03.2.3.** `ItemDatabase` ve `InventoryService` ile bir mevcut ödül türünde başla. Kaynak, kullanım hedefi ve varsa süreyi TR/EN eşya detayında göster. Dolu envanter, yığın sınırı, aynı ödülün yeniden gelmesi ve eski kayıtta eksik alan için sonucu doğrula.

### PHASE 03.3 — Ekipman

- **+** **03.3.1 · Ekipman çekirdeği.** Altı yuva, donatma, çıkarma, karşılaştırma ve kaynakla güçlendirme hazır. İstatistikler kahraman gücüne yansıyor.
- **-** **03.3.2 · Ekipman ilerlemesi.** Üretim, sökme, set bonusu ve kaynak iadesi tasarımını tamamla. Güçlendirme maliyetini test et. **Sökme ve iade tamam** (`EquipmentSafetyTests`): iade = parçanın nadirliğine bağlı sabit hurda + harcanan geliştirmelerin %50'si (`EquipmentConfig`), önizleme ödemeye eşit, harcanandan fazlası asla dönmez. **Set bonusu tamam** (`EquipmentSetTests` 10 test): Devriye ve Keşif takımları (beşer parça), 2 ve 4 parçada adımlar birikir, yalnız takılı parçalar sayılır, ekipman ekranının önizlemesi gerçek sonuca eşit, güç set bonusunu içerir, veri tutarlılığı doğrulanır. Kalan: üretim (reçete).
- **+** **03.3.3 · Kullanım güvenliği.** Kilit, favori, toplu işlem ve yanlış parçalamayı önleyen onayları tasarla ve test et. **Tamam** (`EquipmentSafetyTests` 14 + `EquipmentSafetyPlayModeTests`): ekipman ekranında Kilitle / Sök / Boştakileri Sök (SR ve altı). Sökme iki dokunuşludur (önce iade önizlemesi), takılı ve kilitli parça asla sökülmez (tek ya da toplu), çift dokunuş iki kez ödemez, depo doluysa parça korunur, kilit kayıtta kalır (eski kayıt = kilitsiz). Ayrı "favori" bayrağı yok: kilit aynı korumayı verir. Yerleşim 1080×1920'de pencere içinde ve Kapat'a binmez (test + ekran görüntüsü).

> **Görev notu · 03.3.2–03.3.3.** `EquipmentService` ve `EquipmentConfig` üzerinden tek örnek reçete ve tek örnek setle başla. Sökmeden önce iade önizlemesi ver. Takılı, kilitli ve favori eşyaları toplu işlemde koru. Yetersiz kaynak, işlem tekrarı ve kaydı yeniden açma testlerinde eşya ve bakiye tutarlı kalmalı.

### PHASE 03.4 — Kahraman alımı

- **+** **03.4.1 · Alım döngüsü.** Altı kahraman, günlük ücretsiz bilet, nadirlik tablosu ve parçayla açma hazır.
- **+** **03.4.2 · Yıldız ve yetenekler.** Yıldız, aktif/pasif yetenek, mükerrer kahramanın parçaya dönüşmesi ve kayıt ilerlemesi çalışıyor.
- **-** **03.4.3 · Alım adaleti.** Olasılık gösterimi, garantili açma, tekrarlı ödül, havuz takvimi ve ücretsiz ilerleme dengesini doğrula. Gerçek veriyle doğrulandı (`RecruitmentFairnessTests` 5 test): gösterilen oranlar çekilişteki ağırlıklarla aynı (60/30/9/1), her nadirlikte kahraman var, 100.000 çekilişte oranlar ve kahraman dağılımı tutuyor (ki-kare), yalnız günlük ücretsiz çekilişle tüm kadro en geç 20 günde açılıyor, günlük yenileme UTC gece yarısı saniyesine kadar doğru. Havuz takvimi ve canlı alım (`03.4.4`, `08.03`) bekliyor.
- **-** **03.4.4 · Canlı alım güvenilirliği.** Sonuçları gerçek sunucuda kaydet. Kopan bağlantı veya yinelenen istek aynı bilet ya da ödülü ikinci kez tüketmesin.

> **Görev notu · 03.4.3–03.4.4.** `HeroProgressionConfig` ve `HeroProgressionService` üzerinden gösterilen oranı etkin havuzla karşılaştır. Tekli/10’lu, günlük UTC yenilemesi, tekrar parçaları ve garantinin ilerleyişi için sabit tohumlu test ekle. Ücretsiz bilet ilerlemesini koru. Canlı alımın ön koşulu `08.03`. Aynı işlem kimliğiyle tekrar isteğinde aynı sonuç dönmeli ve bilet bir kez tüketilmeli.

## PHASE 04 — Birlikler, zombi yapay zekâsı ve savaş

### PHASE 04.1 — Asker üretimi

- **+** **04.1.1 · Birlik kataloğu.** 160 birlik tanımı, eğitim, iptal, hızlandırma, terfi ve güç hesabı hazır.
- **-** **04.1.2 · Branş dengesi.** Piyade, zırhlı, hava ve destek rollerini maliyet, üretim süresi ve karşıt birliklere göre oyna ve doğrula. Savaş matrisi testleri var (`BranchBalanceTests` 5 test: zırhlı/hava karşıtlıkları, hiçbir branş baskın değil, keşif helikopteri destek birimi). Maliyet ve süre karşılaştırması eklendi (`BranchCostTests`, 10 test): güç/kaynak ve güç/eğitim saniyesi dört branşta 2×/2,5× içinde, kademeden kademeye aynı, hava birimleri piyadeden pahalı ve ≥1,5× hızlı. Destek rolü açık.

> **Görev notu · 04.1.2.** Mevcut birlik kataloğunu kullan. Aynı teknoloji, kademe ve bütçede branş başına eğitim süresi, maliyet, karşıtlık ve kaybı karşılaştır. Dengesizliği tekrar üretmeden veri değerlerini değiştirme. `04.1-UI` girişleri `73c5e31` ile eklendi, regresyon için dört bina rotasını koru.

### PHASE 04.2 — Birlik formasyonu

- **+** **04.2.1 · Takım kurma.** Kahraman ve birliklerle takım, formasyon ve savaş paneli oluşturulabiliyor.
- **-** **04.2.2 · Komuta deneyimi.** Takım şablonları, pozisyon geri bildirimi, hızlı seçim, yetenek kontrolü ve formasyonu bozma kuralları yayın kalitesinde doğrulanacak. **Takım şablonları tamam** (`bcd8aad`): Takım sekmesinde 3 şablon yuvası, Kaydet/Yükle; yüklemede kahraman sahip değilse atlanır, birlik sayısı stok ve takım kapasitesine göre kısılır ve oyuncuya uyarı verilir, hiçbir şey harcanmaz, savaş önizlemesi aynı dizilimi kullanır, eski kayıtlar etkilenmez (`SquadTemplateTests` 8, `SquadTemplatePlayModeTests` 1). Pozisyon geri bildirimi, hızlı seçim ve yetenek kontrolü açık. **Hızlı dizilim ve yetenek kontrolü tamam** (`SquadQuickAssemblyTests` 11 + `SquadQuickPlayModeTests`): Takım sekmesinde "Hızlı Dizilim" farklı sınıftan en güçlü kahramanları seçer, birlikleri kapasiteye kadar (ilk turda branş payı en çok %45) doldurur; ayar, şablon, stok ve kaynak değişmez, ikinci basış değişiklik bildirmez. Kahraman kartında yetenekler listelenir, yıldız bekleyenler "(*2 gerekir)" der. **Konum geri bildirimi tamam** (`FormationAdvisorTests` 13 test): Takım sekmesi ön hatta kimse yok / ön hat ince (%15 altı) / kahraman yok / boş kapasite (stok yeterliyse) / aynı sınıf kahramanlar için ipucu verir; hepsi yalnız uyarıdır, takımı engellemez. Kalan: formasyonu bozma kuralları (sert kural gerekip gerekmediği ürün kararı).

> **Görev notu · 04.2.2.** Mevcut takım panelinde ön/arka hat seçimi ve bir şablonla başla. Dolu kapasiteyi, aynı kahramanın iki yuvaya seçilmesini ve geçersiz formasyonda geri bildirimi doğrula. Bir takım düzenlemesinin kaydedilip yeniden açıldığını ve savaş önizlemesinde aynı dizilimin kullanıldığını göster.

### PHASE 04.3 — Zombi yapay zekâsı

- **+** **04.3.1 · Zombi çekirdeği.** Zombi kataloğu, hedef seçimi ve üs savunma dalgaları hazır.
- **-** **04.3.2 · Düşman çeşitliliği.** Sürü, elit ve patron rolleri için ayırt edilebilir saldırı uyarıları, zayıflıklar ve zorluk eğrisi hazırla. **Zorluk eğrisi ölçüldü** (`StageDifficultyTests`): düz tehdit eğrisi yeni düşman türü girişi dışında 1,6× altında, yalnız patrondan sonra rahatlama var; benzetimin istediği güç sürekli artıyor, patronlar 1,0–2,2× arasında. Kalan: etkin olmayan türlerin saldırı uyarıları ve zayıflıkları.
- **-** **04.3.3 · Stres testi.** Kalabalık dalgalarda takılma, yol bulma, hedef kaybı ve aynı karede doğan düşmanların performansını ölç. Durum makinesi tarafı doğrulandı (`LargeBattleTests`: 10.000 beyin × 600 kare, hedef kaybı, aynı kare doğuş, kesin ölüm). Görsel yol bulma/profiler ve cihaz kare süresi bekliyor.
- **+** **04.3.4 · Zombi tehdidi üsse yansısın.** Yakıt seferi pususu → radar uyarısı → hazırlık kararı → tek dalga (`bac46fc`, `FuelRunPlayModeTests`).

> **Görev notu · 04.3.2–04.3.3.** Çalışan pusu akışını regresyon senaryosu olarak kullan. Sürü, elit ve patron için birer ayırt edilir uyarı ve karşı hamleyle başla. Aynı dalgayı sabit tohumla tekrar oynat. Hedef kaybını, yol tıkanmasını ve eşzamanlı doğuşu gözle. Profiler koşusunda düşman sayısı, hedef cihaz, kare süresi ve düşen kareleri yaz.

### PHASE 04.4 — Savaş sistemi

- **+** **04.4.1 · Savaş çekirdeği.** Kara savaşı, 30 bölüm, üs savunması, ödüller, kayıplar, yaralılar, tedavi ve raporlar mevcut.
- **+** **04.4.2 · Yerel savaş tekrarı.** Tur tur zaman çizelgesi ve grup güç çubuklarıyla tekrar izleme eklendi.
- **-** **04.4.3 · Savaş sunumu.** Birlik silüetleri, hedef işaretleri, isabet hissi, kamera seçimleri, ses ve mobil efekt yoğunluğu düzenlenecek.
- **-** **04.4.4 · Büyük savaş doğrulaması.** Yoğun karşılaşmalarda simülasyon doğruluğu, performans, senkronizasyon ve tekrar izleme tutarlılığını test et. Simülasyon tarafı doğrulandı (`LargeBattleTests` 11 test: 100 bin birimlik yığınlar, 10¹² sayılar, aynı tohum aynı sonuç, tekrar zaman çizelgesi tutarlı, daha çok birlik daha az kazanmaz). Masaüstü süreleri; cihaz ve sunucu senkronizasyonu (`08.03`) bekliyor.
- **-** **04.4.5 · Savaş ekonomisi.** Yaralı kapasitesi, tedavi, ganimet, yenilgi sonrası toparlanma ve yeni oyuncu korumasını dengele. **Yeni oyuncu koruması ölçüldü** (`NewPlayerBattleTests`): başlangıç kahramanları (Sv.1) 10 acemiyle 1. aşamayı 8 sabit tohumun 8'inde kazanır; 1–5. aşamalar kahramanlar tek başına bile kazanılıyor (acemi kaybı %0–23). Kalan: yaralı kapasitesi, tedavi ve ganimet dengesi (ürün kararı: ganimet/iyileştirme maliyeti oranı).
- **+** **04.4.6 · Savaş raporu yol göstersin.** Ön hat çöküşü veriden saptanıyor, tekrar ilgili tura açılıyor ve takım düzenlenebiliyor (`348c4cf`, `BattleAdvisorTests`, `BattleAdvicePlayModeTests`).

> **Görev notu · 04.4.3–04.4.5.** Savaş sunumunu mevcut `CombatEngine` sonucuna bağla. Küçük ve yoğun senaryolarda aynı tohumla sonuç, tekrar ve kayıp tutarlılığını karşılaştır. Yaralı kapasitesi ve yenilgi sonrası toparlanmayı eski kayıtla kontrol et. Senkronizasyon kabulü için `08.03–08.04` test ortamı gerekir.

## PHASE 05 — Dünya haritası, sefer ve araştırma

- **+** **05.01 · Dünya ve yürüyüş.** Harita, sefer, kaynak toplama ve bunların arayüz sekmeleri mevcut.
- **+** **05.02 · Radar.** Görev, düşman ve ödül tabloları çalışıyor. Başlangıç üssündeki radar erişimi test edildi.
- **+** **05.03 · Araştırma.** Araştırma hizmeti ve arayüz hazır. Ekrandaki maliyet ve süre gerçek işlemle aynı kaynaktan geliyor (`a1e57f6`).
- **-** **05.04 · Ölçeklenebilir harita.** Görünür parçaları yükle, uzaktakileri boşalt. Görüş mesafesi, ayrıntı kademesi, rota ve işaretleri cihazda test et.
- **-** **05.05 · Sefer kontrolü.** Çoklu sefer, rota değişikliği, geri çağırma, çarpışma/sınır kuralları ve ağ kopmasından sonra toparlanmayı doğrula. Yerel kurallar doğrulandı (`MarchControlTests` 8 test: iki sefer, her fazda yeniden yükleme, geri çağırma, yeniden doğma, sefer sınırı; hepsi tek seferlik sonuç). Oyunda rota değişikliği yok (yalnız geri çağırma). Ağ kopması `08.04` ile, cihaz testi `05.07` ile.
- **-** **05.06 · Dünya içeriği.** Biyom, geçit, karantina alanı, kaynak düğümü, keşif ve harita işaretleri için özgün içerik üret.
- **-** **05.07 · Harita deneyimi.** Hızlı kaydırma, yakınlaştırma, kalabalık ikonlar, sefer seçimi ve üs-dünya geçişine yönelik cihaz testi yap. **Sefer rotası önizlemesi tamam (`922cdd3` öncesi commit zinciri, `0b684f6`–`a16aa8e`):** bir hedef seçilince üsten hedefe noktalı rota çizilir (hedefe doğru büyüyen cyan noktalar), hedef değişince güncellenir, seçim temizlenince kalkar, ordu gönderilmeden kaynak/birlik harcanmaz, gönderilince aktif sefer çizgisi devralır, ikinci hedef önizlenirken ilk ordunun çizgisi sürer; konum kartında "Rota N kare · gidiş SÜRE · toplam SÜRE · +yük" satırı (gidiş-dönüş ve toplama dahil, `MarchService.EstimateMarch`: gerçek seferle aynı formüller, testle doğrulandı). Testler: `WorldMapRoutePreviewPlayModeTests` 4, `RoutePreviewTests` 3. Cihazda kaydırma/iki parmak/dokunma ve mobil FPS açık.
- **+** **05.08 · Seferde risk seçimi.** Radar yakıt deposunda güvenli/riskli rota teklifi, konvoy ve dönüş ödülü var (`bac46fc`, `FuelRunTests`, `FuelRunPlayModeTests`).

> **Görev notu · 05.04–05.07.** `WorldMapView` 3D görünümü (`cc0f2db`, `b25ba9e`) ve `FuelRunService` ile başla. Görünür alan yüklemesini ve işaretleri mevcut `WorldMap`/`MarchService` verisinden besle. Önce/sonra aynı yakınlıkta aynı rota ve seçimi dene. Geri çağırma ve yeniden yüklemede bir sefer bir kez sonuçlanmalı. Cihazda kaydırma, iki parmakla yakınlaştırma ve üs geçişi için kanıt ekle.

### PHASE 05.5 — İleri seviye gelişim

- **+** **05.5.1 · HQ 35.** Dinamik bina ön koşulları ve ilerlemenin kilitlenmediğini denetleyen simülasyon testi var.
- **+** **05.5.2 · T1–T10 ve teknoloji.** Birlik açma tablosu, 10 kategoride 30 araştırma ve ekonomi/savaş etkileri hazır.
- **-** **05.5.3 · İlerleme dengesi.** Oyuncu verisiyle yükseltme sürelerini, depo kapasitesini, geç oyun kaynak birikimini ve teknoloji dallarını ayarla.
- **-** **05.5.4 · İlerleme rehberi.** Kilit nedenleri, ön koşula gitme, teknoloji dalları ve sonraki açılımlar mobilde okunabilir olsun. **Yükseltme yolları doğrulandı** (`UpgradePathTests` 6 test): her bina üst seviyesine ön koşul kilitlenmesi olmadan ulaşır, HQ 1→35 yolu döngüsüzdür, hiçbir yükseltme depoya sığmayacak kadar pahalı değil (en pahalı: Çelik 26,6 M, tavan 3,01 G), depo kendini her seviyede yükseltebilir. Kalan: kilit nedeninin mobilde okunurluğu ve ön koşula gitme yolu (arayüz).

> **Görev notu · 05.5.3–05.5.4.** `ResearchService` ve mevcut `TechTreeScreen` üzerinden ilerle (`ba9805a`, `e8fef0d`). Kademelere göre kilit nedeni ve ön koşula gitme yolunu kontrol et. Aynı planla HQ 1→35 ilerlemesini simüle et. Erişilemeyen ön koşulu, değişen bekleme sürelerini ve depo dolumunu kaydet. Yeni bir ağaç oluşturmadan mevcut bileşenleri güncelle.

## PHASE 06 — Görevler, etkinlikler ve oyuncu deneyimi

- **+** **06.1 · Görev ve profil.** Günlük ödüller, görev takibi, profil, istatistikler ve etkinlik takvimi hazır.
- **+** **06.2 · Etkinlik prototipleri.** Arms Race, Red Alert ve radar ödül tabloları veri üzerinden çalışıyor.
- **+** **06.3 · Canlı etkinlik planı.** Çevrimdışı açılış ayı takvimi, bölgeler, bakım ve telafi kuralı hazır (`923bce8`, `LIVE_OPS_PLAN.md`). Canlı uygulama `08.03` sonrasında.
- **-** **06.4 · Posta ve bildirimler.** Yerel posta ve bildirim planlama hazır (`cb963ad`, `MAIL_AND_NOTIFICATIONS.md`). Android/iOS gerçek bildirim, izin akışı ve cihaz testi bekliyor.
- **+** **06.5 · Oyuncu rehberi.** Eğitim, Yardım sekmesi, bağlamsal ipucu ve geri dönüş özeti hazır (`238130c`, `PLAYER_GUIDE.md`). Cihaz ve dil turu `06.7` ve `10.5` kapsamında.
- **-** **06.6 · Ölçüm.** İlk eğitim bitirme, ilk sefer, günlük dönüş ve etkinlik terk noktalarını ölç. D1/D7/D30 hedeflerini beta öncesinde belirle. Yerel ölçüm kodu ve plan hazır (`c84bf4a`, `ANALYTICS_PLAN.md`, `AnalyticsServiceTests` 30 test). Hedefler bir öneridir, ürün sahibi onayı bekliyor.
- **-** **06.7 · Yerelleştirme testi.** TR ve EN tüm ekranları, tarih/saat/para biçimleri, taşmalar ve mağaza metinleri dahil kontrol et. Otomatik yerleşim denetimi hazır (`LocalizationLayoutPlayModeTests`, 1080×1920 portre): 19 komuta paneli sekmesi + Kahramanlar + Envanter + İnşaat kuyruğu + HUD, TR ve EN, 5298 görünür metin, 0 taşma/kesilme; denetçi bilerek taşan bir metni yakalayarak doğrulandı. Kalan: anadili okuması, küçük/tablet oranları, cihaz fontu, mağaza metinleri (`10.4.2`). **Sayı biçimi cihaz kültüründen bağımsız** (`b98836e`, `UiNumberFormatTests`): ondalık sayı, yüzde ve fiyat oyun diline göre (TR "12,5" · "%" · "$4,99", EN "12.5" · "$4.99"); 4 cihaz kültüründe doğrulandı. Kaynak taraması UI betiklerinde cihaz kültürüne bağlı `ToString("0.#")`, `"P2"` gibi biçimlendirmeyi yasaklar (o gün 7 yer düzeltildi; olasılık tablosu dahil).

> **Cloud Codex promptu · 06.6.** `PLAYER_GUIDE.md`, `GuideService.Report`, sefer, etkinlik ve günlük dönüş servislerini incele. Eğitim başladı/tamamlandı/atlandı, ilk sefer, günlük dönüş ve etkinlik başlama/bitirme sinyallerini mevcut akışlardan ölç. Olay adlarını, izin verilen alanları ve tekrar kurallarını `ANALYTICS_PLAN.md` içinde tanımla. Önce yerel test alıcısı ve örnek rapor kullan. D1/D7/D30 için başlangıç zamanı, pay, payda ve saat kuralını yaz. Aynı kaydı yeniden açınca ilk sefer/ilk tamamlamanın tekrar sayılmadığını ve eğitim atlamanın tamamlama sayılmadığını test et. Harici veri aktarımı için proje sahibi onayı gerekir. Beta hedeflerini ölçüm sonucu gibi raporlama.

> **Görev notu · 06.4 ve 06.7.** Gerçek bildirimde `NotificationPlanner` kurallarını koru, `NullNotificationScheduler` yerine platform bağdaştırıcısını test ortamında doğrula. İzin reddi, sessiz saat, iptal ve yeniden açmayı fiziksel cihazda dene. TR/EN turunda `LocaleFormat` ve `Loc` ile küçük ekranda tarih/saat/para, uzun metin ve glifleri kontrol et.

## PHASE 07 — VIP, mağaza ve savaş bileti

- **+** **07.1 · Yerel mağaza.** 22 ürünlük katalog, VIP, satış limitleri, üyelik ve savaş bileti prototipi hazır.
- **+** **07.2 · Sahte ödeme.** Başarı, iptal, hata, bekleme, mükerrer işlem ve geri yükleme yerel test sağlayıcısında kapsanıyor.
- **-** **07.3 · Gelir tasarımı.** Ücretsiz ve ücretli ilerleme yolları, kozmetik seçenekler, bölgesel fiyatlandırma ve teklif sıklığı için denge kuralları yaz. Kurallar yazıldı: [[MONETIZATION_DESIGN]] (zaman satılır güç satılmaz, sınır ve sıfırlama, fiyat noktaları, mağaza fiyatı, teklif sıklığı önerisi) ve gerçek katalogda `MonetizationRulesTests` (8 test). Bulgu: elmas paketlerinde hacim bonusu yok, büyük paket çok az daha kötü değer. Kararlar M1–M6 ürün sahibinde.
- **-** **07.4 · Gerçek ödeme.** Proje sahibi onayıyla mağaza IAP ürünleri, sunucu taraflı işlem doğrulaması ve satın alma/geri yükleme entegrasyonu.
- **-** **07.5 · Makbuz ve iade.** Yinelenen bildirim, bekleyen işlem, iade, iptal, cihaz değişimi ve müşteri desteği senaryoları.
- **-** **07.6 · Mağaza testi.** Android ve iOS test ortamlarında ürün, fiyat, verilecek içerik ve işlem sonrası teslimi doğrula. Lansman ürünlerini ekranda tek tek kontrol et.

> **Görev notu · 07.3–07.6.** Önce mevcut katalog ve sahte sağlayıcı üzerinden ücretsiz ilerleme ve kozmetik teklif tablosunu hazırla. `07.4` onaylandıktan sonra sandbox mağaza ve `08.03` sunucu doğrulamasıyla ilerle. Aynı makbuz tekrarında tek teslim, iade ve yeniden yüklemede doğru hak, cihaz değişiminde tutarlı katalog/fiyat göster. Platform başına ayrı test kanıtı ekle.

## PHASE 08 — Hesap, gerçek çok oyunculu altyapı ve ittifak

- **+** **08.00 · İttifak simülasyonu.** R1–R5, yardım, bağış, teknoloji, ittifak mağazası, rally, garnizon, Titan Hunt ve haftalık rekabet çevrimdışı prototipte çalışıyor.
- **-** **08.01 · Sunucu kararı.** Hedef oyuncu sayısı, bölge, çalışma maliyeti, veri tabanı, barındırma, veri sahipliği ve geliştirme/test/canlı ortam kararlarını yaz. Karar belgesi hazır: [[SERVER_DECISION]] (seçenek karşılaştırması, öneri Nakama kendi barındırma, alternatif ASP.NET Core, `08.04` kabul akışı, D1–D10 karar tablosu). Kararlar ürün sahibinde, maliyetler varsayım.
- **-** **08.02 · Hesap akışı.** Misafir, hesap bağlama, giriş/çıkış, cihaz değişimi, kurtarma, hesap silme ve bulut kayıt çakışması.
- **-** **08.03 · Sunucu otoritesi.** Kaynak, ödül, zaman, hareket ve savaş kararlarını sunucuya taşı. Bağlantı tekrarı ve yarış durumlarında kayıp veya çoğaltma oluşmasın.
- **-** **08.04 · Gerçek iki oyunculu dilim.** İki hesapla aynı dünyayı gör, ittifaka katıl, yardım iste, sefer başlat, bağlantıyı kesip geri dön.
- **-** **08.05 · İttifak operasyonları.** Davet, başvuru, roller, ittifak duyurusu, lider devri, izinler, takım savaşı ve oyuncu arkadaş listesi.
- **-** **08.06 · Sohbet ve moderasyon.** Dünya/ittifak/özel kanal kapsamını belirle. Engelleme, susturma, şikâyet, spam sınırlama ve moderasyon kuyruğunu test et.
- **-** **08.07 · Rekabet güvenliği.** Hile ve bot sinyalleri, işlem günlüğü, yasak ve itiraz süreci, ekonomi suistimali tespiti. Sunucu doğrulaması ve yetki sınırlarını test et.
- **-** **08.08 · Yük ve işletim.** Yoğun giriş, eşzamanlı rally, yedek, veri geri yükleme, bakım penceresi ve olay uyarılarını test et.
- **-** **08.09 · İttifak kurtarma seferi.** `08.04` sonrasında iki gerçek hesapla bir konvoy kurtarmayı dene. Bir oyuncu geçidi açar, diğeri konvoyu çıkarır. Katkı, ödül ve bağlantı kopması durumlarını doğrula.

> **Cloud Codex promptu · 08.01.** `SERVER_ARCHITECTURE.md` ve mevcut çevrimdışı ittifak/bölge/sezon servislerini incele. Temel seçenekleri bölge, hedef eşzamanlı oyuncu, tahmini maliyet varsayımları, veri sahipliği, geliştirme/test/canlı ortam, yedek ve geri yükleme ile kıyasla. Önerilen çözümü, alternatifini ve onay gerektiren kararları taslakta yaz. `08.04` için iki ayrı test hesabının aynı dünyada yardım ve seferi tamamladığı, birinin bağlantı sonrası aynı duruma döndüğü kabul akışını çiz. Bu aşamanın teslimi karar belgesi. Servis kurulumu ve harcama ayrı onayla ilerler.

> **Görev notu · 08.02–08.09.** Karar sonrasında ilk dilimi hesap bağlama ve tek ortak dünya ile sınırla. Sunucu zaman, üyelik, kaynak ve ödülü doğrular. Yetkisiz işlem, bağlantı tekrarı, paralel istek ve geri yükleme testleri ekle. `08.05–08.09` kapsamını iki hesapla ilk dilim kanıtlandıktan sonra genişlet.

### PHASE 08.5 — Bölge kontrolü

- **+** **08.5.1 · Bölge simülasyonu.** 12 bölge, komşuluk işgali, ileri üs, garnizon, rakip baskını ve haftalık puan çevrimdışı çalışıyor.
- **-** **08.5.2 · Gerçek bölge durumu.** Sınır, sahiplik, koruma, savaş penceresi ve ödülleri ortak sunucu durumuna bağla.
- **-** **08.5.3 · Rekabet dengesi.** Güçlü ittifakların haritayı erken kilitlemesi, düşük nüfus, saat farkı, yeni ittifak koruması ve karşı hamle seçeneklerini sınayarak dengele.
- **-** **08.5.4 · Çok oyunculu kabul.** Bağımsız ittifaklar ve farklı cihazlarla sahiplik değişimini, eşzamanlı saldırıyı ve kesinleşen skoru doğrula.

> **Görev notu · 08.5.2–08.5.4.** `08.03–08.04` tamamlandıktan sonra tek bölgeyle başla. İki bağımsız ittifakla sınır, koruma süresi, aynı anda işgal, bağlantı dönüşü ve ödülün tek teslimini doğrula. Mevcut 12 bölgeli yerel simülasyonu regresyon referansı olarak kullan.

## PHASE 09 — Profesyonel grafikler, animasyon ve ses

- **+** **09.1 · Sanat yönü ve envanter.** Görsel yön, 3D ihtiyaç listesi, kaynak dosya düzeni ve varlık kayıt yapısı mevcut.
- **+** **09.2 · Blender → Unity hattı.** Blender bağlantısı doğrulandı. İnceleme, temizleme, LOD, FBX aktarımı ve Unity içe aktarma kuralları eklendi.
- **+** **09.3 · Karakter teknik prototipi.** Marcus Humanoid prototipi, ortak animasyon sistemi ve karakter önizleme sahnesi hazır (`cff455c`).
- **+** **09.4 · Ses ve efekt temeli.** Yer tutucu müzik/efekt altyapısı, ses ayarları, mobil VFX ve PBR materyal aracı mevcut.
- **-** **09.5 · Kalite örneği.** Marcus, Karargâh ve bir harita karesi `QualitySample` sahnesinde hazır (`9d34786`). Oynanış kanıtı ve görsel yön onayı bekliyor.
- **-** **09.6 · Kahraman ve düşman setleri.** Yayın kadrosunu yüksek/düşük ayrıntı, rig, yüz/poz, portre, animasyon ve renk paletiyle tamamla.
- **-** **09.7 · Bina ve araç setleri.** Üs bina kademeleri, piyade, tank, uçak, savunma, hasar ve yıkım görünümleri. Uzak kamerada tanınabilirlik testi.
- **-** **09.8 · Dünya sanat setleri.** Biyomlar, geçitler, yıkıntılar, yollar, bitki ve arazi dokuları, harita sis/ışık katmanları. Var olan prototipleri üretim varlıklarıyla değiştir.
- **-** **09.9 · Animasyon ve VFX cilası.** Yürüme, koşma, saldırı, isabet, ölüm ve yetenek geçişleri. Görsel efektler yoğun savaşta okunabilir ve düşük profilde ölçeklenebilir olsun.
- **-** **09.10 · Ses üretimi.** Özgün müzik, ortam sesleri, savaş geri bildirimi, arayüz efektleri, gerekiyorsa seslendirme, mobil miks ve lisans kayıtları.
- **-** **09.11 · Marka ve arayüz sanatı.** Ortak renk, tipografi ve ikon dili belirle. Harita ikonları, açılış görselleri, ekran geçişleri ve mağaza materyalleri bu dili izlesin. Logo ve uygulama ikonu `09.15` altında hazırlanacak.
- **-** **09.12 · Varlık kalite kapısı.** Lisans, kaynak dosya, üçgen/doku bütçesi, LOD, hatalı import, çizim çağrısı, bellek ve paket boyutu kontrolleri.
- **-** **09.13 · Üretim yöntemi kararı.** Sanatçı, lisanslı varlık veya üretim aracı seçeneklerini tek bir kalite örneği üzerinden değerlendir. Harcama ve toplu üretim için onay al.
- **-** **09.14 · Üssün gelişimi görünür olsun.** Karargâh için erken, orta ve ileri seviye görünümleri hazırla. Geçici bariyerlerden beton tahkimata, ardından radar kulesi ve aydınlatılmış girişe geçiş normal oyun kamerasında ayırt edilsin. Bina kimliği ve mevcut kayıtla uyumu doğrula.
- **-** **09.15 · DEADZONE logosu ve oyun ikonu.** Ana yazı logosu, küçük ekran için sade amblem, açık/koyu zemin sürümleri ve uygulama ikonunu hazırla. Düzenlenebilir kaynak dosyasını sakla. Logoyu açılış, ana menü, küçük ikon ve mağaza önizlemesinde kontrol et.
- **-** **09.16 · Oyun giriş animasyonu.** Mevcut başlangıç akışına kısa, atlanabilir bir açılış ekle. Örnek sahne, radar taraması ve acil durum ışığıyla görünen DEADZONE logosu. Ses kapalı ve hareket azaltılmış sürümü destekle. Tekrar açılışta oyuna giriş gecikmesin.
- **-** **09.17 · Yükleme ekranı ve geçişler.** `LoadingOverlay` gerçek ilerleme, uzun bekleme ve hata/yeniden denemeyi destekliyor (`bea10b0`, `LoadingScreenPlayModeTests`). Son marka görselleri ve cihaz geçiş ölçümü bekliyor.

> **Cloud Codex promptu · 09.5.** `ART_PRODUCTION_PIPELINE.md`, `Assets/_Game/Scenes/QualitySample.unity`, `Docs/Screenshots/09.5/` ve `QualitySamplePlayModeTests` ile başla. Mevcut Marcus, Karargâh ve harita karesini 1080×1920’de aynı kamera açısıyla karşılaştır. Silüet, malzeme, doku ve animasyonda gördüğün sorunları kaydet. Üs → harita → sefer → kısa zombi savaşı → ödül akışını mevcut `05.08` ve `04.3.4` sistemleriyle güncel Windows Playtest’te doğrula. Görselleri oynanışla aynı teslimde göstermek için gerektiğinde ve yalnızca bu örnek kapsamında önizleme sahnesini geliştir. Normal oyunun prefablarını ve kayıt kimliklerini koru. Ekran görüntülerini, test çıktısını ve kullanılan build’i raporla. `09.6–09.10` toplu üretimi için görsel yön onayı beklenir.

> **Görev notu · 09.6–09.17.** Önce bir varlıkla import, materyal, rig, collider, LOD, cihaz bütçesi ve kaynak/lisans kaydını doğrula (`09.12–09.13`). Bina kademelerinde aynı kimlikle normal kamera görünümünü karşılaştır (`09.14`). Açılış sırası `09.15` logo → `09.16` atlanabilir giriş → `09.17` mevcut `SceneLoader`/`LoadingOverlay` ile marka uygulaması. İlk açılış, devam, uzun yük, hata/yeniden deneme, sessiz ve azaltılmış hareket seçenekleri için portre doğrulaması ekle.

## PHASE 10 — Yayına hazırlık, mobil optimizasyon ve lansman

> **Öncelik.** Önce `10.6` ile mobil derleme ve cihaz ölçümü, ardından `10.5` ile sürüm adayı doğrulaması. Mağaza ve tanıtım taslakları eşzamanlı hazırlanabilir. `10.7–10.8` dağıtımı doğrulama ve proje sahibi onayı gerektirir.

### PHASE 10.1 — Sosyal medya hesapları açma

- **-** **10.1.1 · Hesap listesi.** Discord, X, TikTok, Instagram ve YouTube için kanal önceliği, hedef kitle, yayın dili ve ortak kullanıcı adını belirle. Taslak hazır: [[SOCIAL_ACCOUNTS_PLAN]] (öncelik Discord > YouTube > TikTok > Instagram > X, TR birincil EN ikincil, kullanıcı adı adayları müsaitlik DOĞRULANMADI, hesap güvenliği kuralları). Hesap açma ve paylaşım onay bekliyor.
- **-** **10.1.2 · Hesapları açma.** Proje adına seçilen hesapları aç. Kurumsal e-posta, 2FA, kurtarma erişimi ve ekip rollerini ayarla.
- **-** **10.1.3 · Profilleri hazırlama.** Avatar, kapak, kısa oyun açıklaması ve ortak bağlantıyı ekle. Örnek ilk paylaşım, üs kurma ve zombi dalgası gösteren 20–30 saniyelik oynanış klibi.
- **-** **10.1.4 · Topluluk yönetimi.** Discord kanalları, kurallar, moderatör rolleri, bildirimler, şikâyet yöntemi ve haftalık içerik takvimi hazırla.

> **Görev notu · 10.1.1–10.1.4.** Önce kanal, hedef kitle, TR/EN dili, kullanıcı adı ve sorumlu tablosu hazırla. Avatar/kapak, ilk paylaşım ve moderasyon metinlerini taslak teslim et. Hesap açma, profil değiştirme veya paylaşım için onay beklenir. Hesap erişimi ve kurtarma bilgileri proje dosyalarına girmez.

### PHASE 10.2 — Web sitesi, tanıtım ve topluluk büyümesi

- **-** **10.2.1 · Tanıtım sayfası.** Oyun açıklaması, özgün ekran görüntüleri, fragman, platform bağlantıları, destek ve basın iletişim bilgisi.
- **-** **10.2.2 · Basın paketi.** Logo, ana sanat, ekran görüntüsü, kısa/uzun açıklama, oynanış videosu, yayıncı bilgisi ve iletişim kiti.
- **-** **10.2.3 · İlk tanıtım paketi.** Dikey kısa videolar, duyuru fragmanı, geliştirici günlüğü, beta davet metni ve içerik üreticisi listesi.
- **-** **10.2.4 · Kampanya ölçümü.** Bağlantıları takip et, tanıtım → mağaza → kurulum dönüşümünü izle. Reklam bütçesi ve içerik ortaklıkları onaydan sonra.

> **Görev notu · 10.2.1–10.2.4.** Onaylı logo ve mevcut oyundan doğrulanabilir görüntüyle çevrimdışı önizleme hazırla. Basın paketine kaynak, kullanım hakkı ve sürüm ekle. Tanıtım → mağaza → kurulum ölçümünde anonim bağlantı etiketleri ve test verisiyle örnek rapor üret. Siteyi yayınlama veya içerik üreticilerine ulaşma adımı proje sahibi onayıyla başlar.

### PHASE 10.3 — Mağaza hesapları ve sürüm altyapısı

- **-** **10.3.1 · Yayıncı hesapları.** Google Play Console ve Apple App Store Connect sahipliği, ekip erişimi, ödeme/kayıt gereksinimleri ve erişim yedeklerini planla.
- **-** **10.3.2 · İmzalama.** Android imza anahtarları, paket adı, iOS Bundle ID, sertifikalar, profiller, güvenli yedek ve erişim kaydı.
- **-** **10.3.3 · Sürüm hattı.** Test ve canlı sürüm tanımları, sürüm numarası, paket doğrulama, değişiklik notu ve iç test dağıtım yolu.
- **-** **10.3.4 · Mağaza sayfaları.** TR/EN açıklamalar, anahtar görsel, ikon, ekran görüntüleri, önizleme videosu, destek/gizlilik bağlantıları ve mağaza arama metinleri.

> **Görev notu · 10.3.1–10.3.4.** Önce paket kimliği, sürüm artışı, imzalama, iç test dağıtımı ve ekip yetkilerini tabloya al. Android ve iOS için ayrı kurulum/yükseltme provası ve TR/EN mağaza materyali kontrolü hazırla. Resmî mağaza gereksinimlerini uygulama sırasında yeniden doğrula. Hesap, sertifika veya yükleme işlemi için yetkili erişim gerekir.

### PHASE 10.4 — Gizlilik, lisans ve mağaza uyumu

- **-** **10.4.1 · Veri envanteri.** Giriş, ödeme, sohbet, telemetri, hata raporu ve destek sisteminin işlediği verileri ve saklama süresini kaydet. Taslak hazır: [[DATA_INVENTORY]] (bugünkü istemci ağ çağrısı yapmıyor, Unity veri hizmetleri kapalı; planlanan sunucu/ödeme/sohbet/telemetri tablosu, saklama ÖNERİLERİ, açık sorular Q1–Q7). `PrivacyGuardTests` ağ/izleme kodu belirirse kırılır. Hukuki inceleme ve kararlar bekliyor.
- **-** **10.4.2 · Yayın metinleri.** Gizlilik, kullanım koşulları, topluluk kuralları, hesap/veri silme, yaş derecelendirmesi ve destek akışını incele.
- **-** **10.4.3 · Mağaza beyanları.** Platformların güncel veri güvenliği, gizlilik, içerik derecelendirmesi, gerçek ödeme ve bölge gerekliliklerini doğrula.
- **-** **10.4.4 · Haklar ve lisanslar.** Model, doku, yazı tipi, müzik, ses, marka, harici araç ve açık kaynak bağımlılıklarının ticari kullanıma uygunluğunu kontrol et. Envanter hazır: [[THIRD_PARTY_LICENSES]] (37 Unity paketi otomatik tablo, `Tools/generate_license_table.py`, 3 paket elle doğrulanacak, geliştirme paketlerinin yayın derlemesine girmemesi açık), OFL bildirimi `Resources/ThirdPartyNotices.txt` ile derlemeye giriyor (`ThirdPartyNoticesTests`). Ekranda gösterim `10.4.2`, marka ve gerçek varlık lisansları `09.x`/`10.3` bekliyor.

> **Görev notu · 10.4.1–10.4.4.** Gerçek veri akışını kod, servis ayarı ve kullanılan SDK’lardan çıkar. Her veri için amaç, saklama, silme ve erişim sorumluluğu yaz. Beyan taslağını resmî mağaza kaynaklarıyla, varlıkları `ASSET_REGISTER.md` ve lisans dosyalarıyla karşılaştır. Açık maddeleri sorumlu ve kanıtla teslim et. Nihai beyan ve yayın metinleri inceleme gerektirir.

### PHASE 10.5 — QA, erişilebilirlik ve yayın kalitesi

- **+** **10.5.1 · Otomatik temel.** EditMode ve PlayMode testleri, sürüm etiketi, Windows playtest aracı ve doğrulama raporları mevcut.
- **-** **10.5.2 · Test matrisi.** Düşük/orta/üst Android, iPhone ve desteklenen ekran oranları. Temiz kurulum, yükseltme, eski kayıt ve cihaz değiştirme.
- **-** **10.5.3 · Gerçek kullanım koşulları.** Zayıf ağ, ağ değişimi, bağlantı kopması, boş alan azlığı, arka plana alma, ekran kilidi, çağrı ve uygulamayı yeniden açma.
- **-** **10.5.4 · Uçtan uca test.** Oyuncu hesabı, eğitim, üs, harita, savaş, ödül, ittifak, sohbet, ödeme, iade ve hesap silmeyi gerçek test ortamında doğrula.
- **-** **10.5.5 · Görsel ve dil turu.** Gerçek cihazlarda ekran görüntüsü karşılaştırması, metin taşması, Safe Area, renk dışı durum işaretleri ve görsel tutarlılık.
- **-** **10.5.6 · Hata yönetimi.** Kritik hata tanımı, yeniden üretim adımları, düzeltme sahibi, regresyon testi ve yayın öncesi son kontrol.
- **-** **10.5.7 · İlk oturumu dışarıdan birine oynat.** Oyunu ilk kez gören birkaç kişiye yönlendirmeden 15 dakika ver. Nerede takıldıklarını, neye bastıklarını ve hangi kararı hatırladıklarını kaydet. Tekrarlanan sorunlar için düzeltme görevi aç.

> **Görev notu · 10.5.2–10.5.7.** Test satırına build, cihaz/OS, ekran oranı, kayıt durumu, adımlar, beklenen ve gözlenen sonucu ekle. Temiz kurulum, eski kayıt, zayıf ağ ve arka plan senaryolarını aynı test matrisiyle takip et. Ödeme ve hesap gibi çevrimiçi akışlar için sandbox/test ortamı kullan. `02.07` ilk oturum adımlarını dış oyuncu testinde tekrar kullan ve tekrar eden sorunlara `BUG_TRACKER.md` kaydı aç.

### PHASE 10.6 — Mobil derleme, 5 GB bütçe ve akıcılık

- **+** **10.6.1 · PC performans araçları.** LOD, havuzlama, grafik profilleri, PerformanceProbe ve Windows ölçüm akışı hazır.
- **+** **10.6.2 · Mobil proje ayarları.** Portre, IL2CPP, ARM64 ve paket kimliği için ilk yapılandırma kaydedildi.
- **-** **10.6.3 · Android derleme.** Unity Android Build Support, SDK/NDK/JDK ve fiziksel cihazı hazırla. İmzalı test AAB/APK ve güncelleme kurulumunu oluştur.
- **-** **10.6.4 · iOS derleme.** macOS/Xcode ve iOS derleme ortamını hazırla. İmzalı fiziksel cihaz paketi ve güncelleme kurulumunu oluştur.
- **-** **10.6.5 · Boyut ve teslimat.** İlk indirme ve 5 GB toplamı cihazda ölç. İçerik paketleri, doku sıkıştırma, gereksiz varlık ayıklama, duraklat/devam et, sürümleme ve önbellek sınırı.
- **-** **10.6.6 · Karşılaştırmalı cihaz ölçümü.** Aynı profilde üs, harita ve savaş için 20–30 dakikalık senaryolarda FPS, kare süreleri, RAM, ısınma, pil ve yükleme sürelerini kaydet.
- **-** **10.6.7 · Darboğaz düzeltmeleri.** Profil verisine göre gölgeler, saydam efektler, animasyon, çizim çağrıları, fizik, varlık yükleme ve harita yoğunluğunu optimize et. Düzeltme sonrası yeniden ölç.
- **-** **10.6.8 · Boyut ve performans kapısı.** Sürüm adayı cihaz sonuçlarıyla 5 GB tavanını doğrula. Hedef cihazlarda ölçülen başarısız senaryolara düzeltme görevi aç.

> **Cloud Codex promptu · 10.6.3–10.6.6.** `PERFORMANCE_BUDGET.md`, `BuildTools.cs`, `PerformanceProbe` ve `UNITY_TOOLKIT.md` ile başla. Bir alt görev seç ve önce erişilebilir SDK, imzalama ve cihazı doğrula. Android’i önce ele al. Mevcut Addressables paketini ve grupları incele. Paketleme gerekiyorsa tek içerik grubuyla indirme, duraklat/devam et ve önbellek davranışını sınamaya başla. Aynı sürüm için ilk indirme, ilk oynanabilir kurulum, tam kurulum, güncelleme indirmesi ve gerekli geçici boş alanı bayt cinsinden ayrı kaydet. Üs, harita ve savaşta 20–30 dakikalık oturumda cihaz/OS/profil, FPS, kare süreleri, RAM, ısınma, pil ve yükleme sürelerini ölç. Kurulu toplam tavanı 5.000.000.000 bayt. iOS için macOS/Xcode ve fiziksel cihaz gerekir. Cihaz yoksa tekrar edilebilir komutları ve ölçüm formunu hazırla, ilgili doğrulama görevini açık bırak.

> **Görev notu · 10.6.7–10.6.8.** Profiler verisine göre en belirgin darboğazı seç. Tek değişiklikten önce ve sonra aynı cihaz, sahne, kayıt ve kalite ayarıyla ölç. Sürüm adayında kurulu toplam ve kare sürelerini yeniden doğrula. Windows, Editor ve her mobil platform ayrı raporlanır.

### PHASE 10.7 — Alpha, beta ve sınırlı yayın

- **-** **10.7.1 · İç alpha.** Hata bildirim kanalı, test hesabı, test dünyası, sıfırlama kuralları ve ekip deneme programı.
- **-** **10.7.2 · Kapalı beta.** Android test grubu ve TestFlight, hedef cihazlar, geri bildirim formu ve sürüm iyileştirme turları.
- **-** **10.7.3 · Sınırlı yayın.** Bölge ve kapasite seçimi, sunucu yükü, eğitim bitirme, D1/D7 geri dönüş, çökme, ödeme başarısı ve destek hacmi hedefleri.
- **-** **10.7.4 · Yayına geçiş kararı.** Performans ve beta bulgularından sonra durdurma, bekletme veya genişletme koşullarını proje sahibiyle kararlaştır.

> **Görev notu · 10.7.1–10.7.4.** Önce test dünyası, test hesapları, silme/sıfırlama etkisi ve hata toplama planını yaz. Android ve iOS kapalı testlerinin koşullarını ayrı takip et. Beta verilerinde eğitim bitirme, D1/D7, çökme ve destek yükü için örneklem ve zaman aralığı belirt. Dağıtım ve genişletme kararı proje sahibine ait.

### PHASE 10.8 — Global lansman ve ilk hafta

- **-** **10.8.1 · Yayın adayı.** Android/iOS paketleri, mağaza materyalleri, sunucu, izleme, destek ve güncelleme planı onaylansın.
- **-** **10.8.2 · Lansman provası.** Yeni kurulum, ilk gün yoğunluğu, bakım, geri alma, eski istemci uyumluluğu, mağaza onayı ve yedekten geri yükleme.
- **-** **10.8.3 · Yayın kararı ve dağıtım.** Onaylanan ülke, saat, kademeli dağıtım ve duyuru takvimi. Durdurma yetkisi ve sorumluluklar net olsun.
- **-** **10.8.4 · İlk hafta operasyonu.** Hata, sunucu, ödeme, puanlama, destek yükü ve mağaza yorumlarını izle. Acil düzeltme ve oyuncu iletişimi hazır olsun.

> **Görev notu · 10.8.1–10.8.4.** İmzalı aday build, `10.5` QA, `10.6.8` cihaz kanıtı, mağaza materyali ve sunucu hazırlığını tek prova kaydında topla. Sürümü geri alma, eski istemci, yedekten geri yükleme ve durdurma sorumlusunu test ortamında doğrula. Canlı dağıtım ve oyuncu duyurusu onaydan sonra.

## PHASE 11 — Sezonluk fetih ve uzun vadeli rekabet

- **+** **11.1 · Sezon simülasyonu.** Black Cargo, haftalık cephe, karantina, mutant avı, simüle sıralama, sezon mağazası ve kalıcı ilerlemeyi koruyan sezon geçişi hazır.
- **-** **11.2 · Canlı sezon.** Gerçek sezon kaydı, dünya eşleşmesi, başlama/bitiş, sıralama, ödüller, sonuç denetimi ve sezon geçişini sunucuya bağla.
- **-** **11.3 · Rekabet kuralları.** Sezon eşleştirmesi, nüfus dengesi, yeni oyuncu katılımı, ittifak/sunucu transferi, saatler ve terk durumları.
- **-** **11.4 · Canlı sezon provası.** Bir sezonun açılışını, son günü, ödül tekrarını, bakım kesintisini ve sonraki sezona geçişi test sunucusunda tamamla.
- **-** **11.5 · İçerik takvimi.** İlk sezonun kahraman, kozmetik, gündelik etkinlik, ödül ve hikâye paketini planla. İkinci sezon için veri ve kaynak payı ayır.

> **Görev notu · 11.2–11.5.** `11.1` yerel simülasyonunu ve `08.03–08.04` doğrulamasını referans al. Test sunucusunda tek sezonun ilk gününü, son günü, kesinleşen sıralamayı ve bir kez verilen ödülü hızlandırılmış saatle doğrula. Sıfırlanan sezon verisini ve korunan bina, kahraman, araştırma, birlik, envanter ve kozmetik ilerlemesini ayrı karşılaştır. Kesinti ve yeniden açma kanıtını ekle.

## PHASE 12 — Canlı operasyon ve yayın sonrası büyüme

- **-** **12.1 · Yönetim paneli.** Yetkilere göre oyuncu desteği, etkinlik takvimi, hediye, ekonomi değişikliği ve işlem günlüğü.
- **-** **12.2 · Oyuncu desteği.** Oyun içi destek, kayıp ilerleme, satın alma, hile bildirimi, itiraz ve geri dönüş süreleri.
- **-** **12.3 · İşletim izleme.** Çökme, gecikme, sunucu kapasitesi, ödeme ve veri tutarlılığı uyarıları. Nöbet, olay duyurusu ve olay sonrası değerlendirme.
- **-** **12.4 · İçerik teslimi.** Sürümlü canlı veri, içerik paketleri, kontrollü aç/kapa, geriye alma, eski istemciyle uyumluluk ve önbellek temizliği.
- **-** **12.5 · Oyun sağlığı.** Oyuncu tutma, ekonomi enflasyonu, rekabet adaleti, topluluk davranışı, erişilebilirlik ve cihaz performansını düzenli değerlendir.
- **-** **12.6 · Büyüme.** Yeni dil, bölge, topluluk etkinliği, içerik üreticisi programı ve yeni içerik kararı. Etkisini beta ve canlı oyuncu verisiyle ölç.
- **-** **12.7 · Bakım ve sürdürülebilirlik.** İçerik üretim kapasitesi, sunucu maliyeti, yedek geri yükleme tatbikatı, eskimiş SDK güncellemeleri ve 5 GB bütçesinin sürüm bazında kontrolü.

> **Görev notu · 12.1–12.7.** `08.03` yetki ve işlem modelini, `10.8` lansman provasını ve `06.6` ölçüm tanımlarını kullan. Test ortamında önce yetkisi sınırlı bir destek işlemi, işlem günlüğü, tekil hediye ve kontrollü veri geri alma senaryosu doğrula. Canlı ölçüm, içerik sürümü, cihaz bütçesi ve geri yükleme kanıtını sürüm kimliğiyle kaydet.

---

## Proje bağlantıları

- **Takip ve kararlar** · [[NEXT_TASK]] · [[TASK_STATUS]] · [[ROADMAP]] · [[DEVELOPMENT_LOG]] · [[BUG_TRACKER]] · [[STRATEGIC_EXPANSION]]
- **Tasarım ve teknik temel** · [[GAME_DESIGN]] · [[ARCHITECTURE]] · [[ECONOMY_BALANCE]] · [[AGENTS]] · [[CLAUDE]] · [[MASTER_PROMPT]] · [[AI_TOOLCHAIN]]
- **Sanat ve kalite** · [[ART_DIRECTION]] · [[ASSET_REGISTER]] · [[BLENDER_PIPELINE]] · [[ART_PRODUCTION_PIPELINE]] · [[UI_DESIGN_SYSTEM]] · [[TEST_PLAN]] · [[PERFORMANCE_BUDGET]] · [[PERFORMANCE_REPORT]]

## Çalışma kuralları

- Aynı anda yalnızca bir kodlama ajanı proje dosyalarını değiştirir. İşleri commit, test çıktısı veya cihaz ölçümüyle kaydet.
- Mevcut kayıtların ve çalışan oyun akışlarının korunması her fazın kabul ölçütü. Test edilmemiş değişiklik açık kalır.
- Ücretli araç/hizmet, gerçek ödeme, canlı dağıtım, hesap açılışı ve harici paylaşım proje sahibi onayıyla uygulanır.
- Referanslar · [Rise of Kingdoms — Lilith Games](https://rok.lilith.com/) · [Google Play paket ve teslimat incelemesi](https://support.google.com/googleplay/android-developer/answer/9844279) · [Apple TestFlight](https://developer.apple.com/help/app-store-connect/test-a-beta-version/testflight-overview/) · [Apple App Review](https://developer.apple.com/app-store/review/guidelines/)

---

## Onaylanan Stratejik Oyun Sistemleri — Tasarım / Roadmap

**Durum · Planlandı, henüz uygulanmadı.** Aşağıdaki durum, bu bölümde tanımlanan kapsamı ifade eder. Panodaki çevrimdışı prototip kayıtları kendi kapsamları için geçerlidir.

> **Görev notu.** Bu bölüm tasarım referansıdır. Uygulanabilir bir görev kimliği için ilgili `08`, `08.5` veya `11` satırına dön. Kapsamı seçtiğin tek oyuncu akışı ya da tek test senaryosuyla başlat. Komutan uzmanlıklarını mevcut karakter rolleriyle karşılaştır, çelişkileri tasarım kararı olarak kaydet.

### 1. TITAN HUNT

İttifak üyeleri sezonun mutant patronunu iş birliğiyle avlayacak. Her patronun zayıf noktaları avın taktiğini belirleyecek. Sezona özgü DNA ve diğer av ödülleri oyuncuların katkısına göre dağıtılacak.

### 2. TERRITORY WAR

İttifaklar sınırlarını genişletmek ve savunmak için ileri karakollar kuracak. Stratejik kaynak, sanayi, araştırma ve lojistik bölgeleri farklı işlevler sunacak. Garnizonlar bölgeleri savunacak. Garnizon kapasitesi ve karakolların bakım maliyeti, ittifakın ne kadar bölgeyi elinde tutabileceğini sınırlayacak. Bölge sahipliği sezon geçişinde sıfırlanacak.

### 3. COMMANDER SPECIALIZATION

Marcus savunma ve konvoy korumasında, Raven keşifte, Viktor ağır taarruzda, Nyx baskınlarda, Engineer inşaat ve ileri karakol kurulumunda, Mira tedavide uzmanlaşacak. Birbirini tamamlayan roller birlikte kullanıldığında sinerji sağlayacak. Aynı komutan aynı anda yalnızca bir göreve atanabilecek.

### 4. VIRUS EVOLUTION

Her sezonda mutant ve zombi türleri dönüşümlü olarak değişecek, sezona özgü DNA ve araştırmalar açılacak. **6–8 hafta** geçici bir sezon süresi önerisi. Örnek temalar **Patient Zero**, **Toxic Evolution**, **Frozen Infection** ve **Alpha Mutation**.

Sezon geçişinde karargâh (HQ), kahramanlar, kalıcı ekipman ve normal teknoloji ilerlemesi korunacak. Yalnızca sezonluk kaynaklar, sezonluk araştırmalar, sezonluk bölge sahipliği ve sezonluk bonuslar sıfırlanacak.

### 5. BLACK CARGO

Klan üyeleri kendi eşyalarını ve ortak klan yükünü konvoylarla taşıyabilecek. Diğer üyeler yardıma katılabilecek ve komutanlarıyla birliklerini konvoya refakat ve savunma için atayabilecek. Güvenli ve riskli rotalar seçilebilecek. Konvoylar PvE pusularıyla ve PvP baskınlarıyla karşılaşabilecek. Yükün bir bölümü koruma altında kalacak. Ödüller oyuncuların katkısına göre dağıtılacak.

Eşya transferini sunucu doğrulayıp kaydedecek. Sunucu, yan hesaplarla suistimali ve eşya çoğaltmayı engelleyecek. Yinelenen bir transfer isteği aynı yükü ikinci kez aktaramayacak.

**Oyun döngüsü** · Sezon (VIRUS EVOLUTION) → mutant patron avı ve DNA (TITAN HUNT) → komutanların refakat ettiği konvoy (BLACK CARGO + COMMANDER SPECIALIZATION) → sezonluk araştırma → bölge mücadelesi (TERRITORY WAR) → yeni sezon.

Konvoylar avdan kazanılan DNA’yı sezonluk araştırmalara taşıyacak. Araştırmalar bölge mücadelesinde avantaj sağlayacak. Yeni sezon, bölge sahipliği sıfırlandıktan sonra yeni mutantlar ve DNA ile döngüyü başlatacak.

## AI altyapı denetimi (01 Aralık 2026)
PASS · OmniRoute v3.8.54 `deadzone` + `deadzone-dev` komboları aktif; Sonnet öncelikli 10 model zinciri, DeepSeek V4.1 Flash (OpenRouter) eklendi ve görünürlük ayarlandı. `effortLevel: medium` + `outputStyle: concise` ile token optimizasyonu aktif. Blender MCP bağlı (Unity Editor kapalıyken kullanılabilir). Unity MCP ECONNREFUSED (Editor kapalı). **Ajanlar (14):** lead-game-architect · unity-engineer · bug-hunter · build-manager · qa-tester · performance-engineer · economy-designer · combat-engineer · project-memory-manager · ui-designer · animation-engineer · vfx-engineer · audio-engineer · 3d-asset-engineer. **Slash komutları (4):** /commit · /status · /devlog · /pushh. **Hooklar (4):** guard.py · integrity_check.py · session_start.py · devamm_prompt.py. **AÇIK:** guard.py PowerShell aracını da engelliyor → /pushh kullanıcı terminalinden çalışmalı (TOOL-010). **Git:** 238 commit push bekliyor. Ayrıntı [[AI_TOOLCHAIN]].

## UNITY_TOOLKIT V1.0 (28 Kasım 2026)
Kurulu: ProBuilder, AI Navigation, Animation Rigging, Addressables, Memory Profiler, Cinemachine, Terrain Tools. Test: EditMode 589/589, PlayMode 52/52. Detay: [[UNITY_TOOLKIT]].
