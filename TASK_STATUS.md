1	# TASK_STATUS  (PENDING · IN_PROGRESS · TEST_REQUIRED · COMPLETED · BLOCKED)
2	Aktif faz: PHASE 09/10 kullanıcı onayı gerektirmeyen kısımlar bitti (v0.11.0); kalan işler harici araç/cihaz/sunucu/izin ister
3	Son güncelleme: 2026-11-28 (UNITY_TOOLKIT V1.0)
4	
5	Ortam: Unity 6000.6.10f1, URP 17.6.0, Input System 1.20.1, uGUI 2.6.0. EditMode 589/589, PlayMode 52/52 (+1 isteğe bağlı atlandı) — 2026-11-28 batch (UNITY_TOOLKIT V1.0).
6	
7	## PHASE 02 görevleri
8	- COMPLETED      02.00 Cila: bilgi sayfası yerleşimi, toast konumu, kamera yakınlığı, TMP taşma
9	- COMPLETED      02.01 Veri tabanlı bina sistemi (BuildingDefinition/Database/Instance, azami seviye 35); Validate Buildings temiz; BuildingDataTests 10 test
10	- COMPLETED      02.02 22 bina türü veri olarak; HQ, Kışla, Hastane, Araştırma Lab., Gıda Çiftliği, Çelik Fabrikası ve (02.5) Depo işlevsel (diğerleri Planned, UI'da kilitli)
11	- COMPLETED      02.03 Askerî üs ortamı: yer tutucu props (pist, varil, çit, jeneratör, radar, çalı) + bina detayları; ASSET_REGISTER.md notu. TEST_REQUIRED: gerçek cihaz performansı
12	- COMPLETED      02.04 Bina bilgi sayfası (mevcut/sonraki seviye, maliyet, süre, gereksinim, neden, Topla/Bilgi/Geliştir)
13	- COMPLETED      02.05 Ekonomi: üretim, Topla, kapasite (bina deposu + Depo bonusu), çevrimdışı 8 saat sınırı, negatif bakiye yok
14	- COMPLETED      02.06 Gerçek zamanlı yükseltme (UTC, tek yuva, iptal %80, anında bitirme elmasla, çevrimdışı tamamlanma, çift işlem engeli). Yerel saat sınırları ECONOMY_BALANCE.md §7'de; `IGameClock` sunucu zamanına hazır
15	- COMPLETED      02.07 İnşaat kuyruğu UI'ı (ilerleme, kalan süre, Hızlandır, İptal; onaylı)
16	- COMPLETED      02.08 ECONOMY_BALANCE.md; test ekonomisi yalnız yeni kayıtlarda (5000/5000/5000/2500/1000/200/100); süre tablosu 30sn/2dk/5dk/15dk; HQ diğer binaları sınırlar
17	- COMPLETED      02.09 Save V2 + v1→v2 kayıpsız göç (testli); kayıt/yedek asla silinmez
18	- COMPLETED      02.10 PlayerPower (bina + IPowerSource kancaları); HUD güç göstergesi
19	- COMPLETED      02.11 Editor otomasyonu (Tools > DEADZONE: Setup Phase 02, Generate Building Database/Level Data/Military Base/Building UI, Validate Buildings/Economy/Save Migration); yeniden çalıştırma kopya üretmez
20	- COMPLETED      02.12 Testler: 105/105 EditMode. PlayMode testi 02.5'te eklendi
21	- COMPLETED      02.13 Dokümanlar güncellendi; commit/push (commit a195753 "PHASE 02: askeri us ve ekonomi sistemi (v0.2.0)", GitHub clastpy-alt/DEADZONE main)
22	
23	## PHASE 02.5 görevleri
24	- COMPLETED      02.50 Hata düzeltmeleri: çevrimdışı inşaat toast'ı (B-005), Depo işlevsel + `StorageTooSmall` (B-009), Collect/Cancel toast süresi, TMP uyarısı yok, 9 PlayMode testi, `Game.ResetForTests`, seçim durumu hatası (B-013), tek zaman kaynağı (B-014). Cihaz saati manipülasyonu ECONOMY_BALANCE.md §7'de belgeli; sunucu zamanı multiplayer fazına bırakıldı.
25	- COMPLETED      02.51 PERFORMANCE_BUDGET.md + kalıcı kurallar (CLAUDE.md/MASTER_PROMPT.md). Hedefler HEDEFTİR; gerçek cihaz/Android ölçümü yapılmadı
26	- COMPLETED      02.52 ART_DIRECTION.md
27	- COMPLETED      02.53 Blender kontrolü (TESPİT EDİLEMEDİ; kurulum kullanıcı iznine bağlı) + BLENDER_PIPELINE.md
28	- COMPLETED      02.54 7 bina için ayrıntılı askeri model (Unity içinde primitif birleşimi, malzeme başına birleştirilmiş mesh); HQ + Kışla + Hastane + Lab + Çiftlik + Çelik Fabrikası + Depo; kimlik/seviye/collider/seçim korunur (Unity'de görsel doğrulandı)
29	- COMPLETED      02.55 7 kademeli görsel sistem (`BuildingVisualTiers`, L1–5…L31–35, eklemeli). Kademe 1 Unity'de görüldü; kademe 2–7 yalnızca EditMode testle doğrulandı, Play'de görsel olarak HENÜZ görülmedi
30	- COMPLETED      02.57 25 `Mil_*` URP/Lit materyal kütüphanesi (GPU instancing)
31	- COMPLETED      02.56 Ortam (Upgrade Base Environment, jeneratör işaretli parçalar)
32	- COMPLETED      02.58 Işık donanımı + LOW/MEDIUM/HIGH profilleri (bake yapılmadı)
33	- COMPLETED      02.59 Kamera (zoom 26/40, atalet, seçimde odak)
34	- COMPLETED      02.60 Premium HUD + ikon seti + inşaat sayaç hapı
35	- COMPLETED      02.61 Bina UI v3: canlı önizleme, karşılaştırma, küçük rozet, Hızlandır
36	- COMPLETED      02.62 Grafik ayarları paneli (kayıtlı, FPS hedefleri "ölçülmedi" notlu)
37	- COMPLETED      02.63 Menü araçları (Setup 02.5, Premium HUD, LOD, Validate Graphics, Performance Report — statik)
38	- COMPLETED      02.64 QA: EditMode 140/140, PlayMode 14/14, 8 ekran görüntüsü 1080x1920
39	- COMPLETED      02.65 Dokümanlar güncellendi
40	- TEST_REQUIRED  Gerçek cihaz/Android build FPS ve bellek ölçümleri — ölçülmedi; hiçbir performans hedefi karşılandı olarak raporlanmaz
41	
42	## PHASE 03.1 görevleri
43	- COMPLETED      03.10 Kahraman altyapısı: SO tabanlı HeroDefinition/HeroDatabase; ID, isim, portre (geçici), R/SR/SSR/UR (mevcut Rarity), seviye 1–100, yıldız 1–5, saldırı/savunma/sağlık/liderlik, XP, güç, aktif/pasif yetenek verisi. Marcus (R), Raven (SR), Viktor (SSR)
44	- COMPLETED      03.11 UI: Kahramanlar butonu açık (FeatureRouter); liste, detay, istatistik (+artış), XP çubuğu, maliyet satırları, Eğit / Seviye Yükselt (Unity Play'de elle görüldü ve denendi)
45	- COMPLETED      03.12 Entegrasyon: Save V3 (v2→v3 geriye uyumlu, SanitizeHeroes), kahraman gücü PlayerPower'a (IPowerSource), seviye maliyeti TrySpendAll (hepsi ya da hiç), `busy` korumalı, çift seviye atlama/kaynak çoğaltma yok
46	- COMPLETED      03.13 Testler: HeroTests (22) + SaveV2 sürüm güncellemesi (gevşetme değil); Phase031PlayModeTests (5)
47	- TEST_REQUIRED  Eğit = geçici XP kaynağı; yıldız yükseltme ve yetenek kullanımı sonraki fazlarda; EN dilde ekran elle görülmedi
48	
49	## PHASE 03.2 görevleri
50	- COMPLETED      03.20 Envanter altyapısı: ItemDefinition/ItemDatabase (SO), InventoryItemData, InventoryService; 8 kategori, ID/isim/açıklama/ikon/nadirlik/miktar/maks. yığın; Validate Items
51	- COMPLETED      03.21 İşlevsel eşyalar: kaynak paketleri → ResourceWallet, XP kitapları → kahraman XP, inşaat hızlandırma → inşaat kuyruğu; "Eğit" artık XP kitabı kullanır; geliştirilmemiş sistem eşyaları kullanılamaz (`_PH`)
52	- COMPLETED      03.22 Envanter UI: kategori filtresi, kart ızgarası, miktar, detay, hedef seçici, Kullan, çoklu kullanım, nadirlik renkleri; Unity Play'de elle denendi (paketler, XP kitabı, seviye atlama)
53	- COMPLETED      03.23 Kayıt/güvenlik: Save V4 (v3→v4 geriye uyumlu, SanitizeInventory), negatif/çift kullanım/çoğaltma/kayıp korumaları, başlangıç eşyaları bir kez
54	- COMPLETED      03.24 Testler: InventoryTests (24) + HeroTests/SaveV2 güncellemesi (gevşetme yok) + Phase032PlayModeTests (6)
55	- TEST_REQUIRED  Tost mesajları, yer tutucu eşya detayı ve EN dil elle görülmedi; araştırma/eğitim hızlandırma, ekipman, parça, özel eşya sonraki fazlarda
56	
57	## PHASE 03.3 görevleri
58	- COMPLETED      03.30 Ekipman altyapısı: EquipmentDefinition/Database (SO), merkezi EquipmentConfig (seviye 1–50, büyüme, maliyet), EquipmentInstanceData, EquipmentService; 6 yuva, 12 parça (R/SR/SSR/UR); Validate Equipment
59	- COMPLETED      03.31 İşlemler: tak/çıkar/değiştir, kaynakla geliştirme (hepsi ya da hiç), istatistik ve güç HeroManager+PlayerPower'a yansır; bir örnek tek kahramanda
60	- COMPLETED      03.32 UI: hero detayında 6 yuva, ekipman görünümü (liste, karşılaştırma, Tak/Çıkar/Geliştir); Unity Play'de elle görüldü ve denendi (Viktor, silah)
61	- COMPLETED      03.33 Kayıt V5 (v4→v5 geriye uyumlu, SanitizeEquipment, servis onarımı), başlangıç parçaları bir kez
62	- COMPLETED      03.34 XP kitabı düzeltmesi: israfsız seçim ve MaxUsable; azami seviyede kitap harcanmaz (testli)
63	- COMPLETED      03.35 Testler: EquipmentTests (21), InventoryTests (XP kitabı, +2), SaveV2 sürüm güncellemesi (gevşetme yok), Phase033PlayModeTests (4)
64	- TEST_REQUIRED  EN dilde ekipman ekranı elle görülmedi; ikonlar geçici; ekipman kaynağı (ganimet/mağaza) ve savaş etkisi sonraki fazlarda
65	
66	
67	## PHASE 03.4 görevleri
68	
69	- COMPLETED  03.4.1 Tekli, 10’lu ve günlük ücretsiz alım, ağırlıklı nadirlik havuzu, alım bileti ve tekrar ödülü.
70	- COMPLETED  03.4.2 Altı kahraman, mevcut kimlikler, portre/prefab bağlantıları ve parçayla açma.
71	- COMPLETED  03.4.3 Merkezi parça maliyetleri ve yıldız bonusu, 1–5 yıldız, istatistik ve güç önizlemesi.
72	- COMPLETED  03.4.4 Aktif/pasif yetenekler için 1–10 seviye, altın maliyeti, yıldız ve kahraman seviyesi gereksinimleri.
73	- COMPLETED  03.4.5 Mevcut kahraman panelinde TR/EN alım, sonuç, kilitli kadro, parça ilerlemesi, yıldız ve yetenek ekranları.
74	- COMPLETED  03.4.7 PlayMode animasyon testi düzeltildi: başsız çalışmada kamera yok, Animator CullUpdateTransforms poz dondurdu; testte AlwaysAnimate. EditMode 219/219, PlayMode 34/34 (+1 isteğe bağlı).
75	- COMPLETED  03.4.6 Save V6, V5 göçü, çift işlem ve kaynak kaybı testleri. 219 EditMode, 34 PlayMode başarılı.
76	- COMPLETED  Windows derlemesi 127,6 MB ve 0 hata.
77	- TEST_REQUIRED  Android kurulu boyutu ve cihaz performansı ölçülmedi.
78	
79	## Unity'de elle doğrulananlar (Play, Portrait 1080x1920 Game görünümü)
80	Bina seçimi + bilgi sayfası, yükseltme (maliyet düşer/ilerleme/tamamlanma, güç artar), HQ gereksinimi uyarısı, Bilgi penceresi, İnşaat penceresi, İptal (onay+iade), Hızlandır (onay, 1 Elmas, seviye arttı), Topla (cüzdan arttı), kayıt kalıcılığı.
81	
82	## Doğrulanmayanlar / açık (bkz. BUG_TRACKER.md)
83	- TEST_REQUIRED  Topla/İptal toast'ları ekran görüntüsünde elle doğrulanmadı (B-008)
84	- TEST_REQUIRED  Safe Area gerçek çentikli cihazda; dokunma hissi/performans
85	- TEST_REQUIRED  EN dil, Yeni Oyun onayı (kullanıcının kaydı silinmesin diye denenmedi), UIGallery
86	
87	## Önemli tasarım kararları (tekrar sorgulamadan devam et)
88	- Statik oyun verisi = ScriptableObject (GameConfig, BuildingDefinition/Database, HeroDatabase, ItemDatabase, EquipmentDatabase/EquipmentConfig), oyuncu verisi = PlayerData (JSON, v5). Kaynaklar yalnız `ResourceWallet` ile değişir.
89	- Zaman tek kaynaktan: `IGameClock` (UTC saniye); `BuildingManager.Now()` geri gitmez.
90	- Servisler `Game` statik tutucusunda: Config, Saves, Player, Wallet, BuildingDb, Buildings, Upgrades, HeroDb, Heroes, ItemDb, Inventory, EquipDb, Equipment, Clock. Tek GameManager yok.
91	- Hangi HUD butonunun çalıştığı tek yerde: `FeatureRouter.IsAvailable` (HudFeature.cs).
92	- Sahneler/prefablar/SO'lar Editor araçlarıyla üretilir; var olan üzerine yazılmaz. Eski sahneler `Setup Phase 02` ile yamalanır (info paneli layoutVersion).
93	- Placeholder geometri/ikon adlarında `_PH` / `[PLACEHOLDER]`.
94	- Kod İngilizce, dokümanlar Türkçe. Yalnız yeni Input System.
95	
96	## PHASE 04 görevleri
97	- COMPLETED  04.1 Birlik verisi (16 tür x T1-T10, yalnız T1-T3 aktif), eğitim kuyruğu (bina başına tek parti, iptal %80, elmasla bitirme, çevrimdışı teslim), terfi, birlik gücü (PowerCategory.Troop). Save V7 + V6 göçü. EditMode 236/236.
98	- COMPLETED  04.1-UI Birlik eğitim paneli girişi: Kışla/Tank Fabrikası/Hava Üssü bilgi sayfasından Birlikler sekmesi, Hastane sayfasından Hastane sekmesi (EditMode 571/571; görsel doğrulama yapılmadı)
99	- COMPLETED  04.2 Takım: 3 kahraman, ön/arka hat, kapasite (liderlik), formasyon ön ayarları, sinerji
100	- COMPLETED  04.3 9 zombi türü (3 aktif), ZombieBrain durum makinesi
101	- COMPLETED  04.4 Deterministik savaş motoru (karşıtlıklar, kritik, buff/debuff, kahraman yetenekleri), 30 bölüm, ödül, kayıp, hastane (yaralı/tedavi), üs savunma dalgaları, savaş raporları. Save V8. EditMode 267/267
102	- COMPLETED  04 UI: MilitaryPanel (kodla kurulur; Birlikler/Eğitim düğmeleri açık): eğitim+terfi, takım, savaş/savunma/raporlar, hastane. PlayMode 36/36 (+1 isteğe bağlı), EditMode 267/267
103	
104	
105	## PHASE 05 görevleri
106	- COMPLETED  05.1 Yerel 32x32 dünya haritası (100 yer, sis, arama, koordinat), sefer sistemi (varış/toplama/dönüş, ödül yalnız dönüşte, geri çağırma, çevrimdışı), zombi sürüsü/patron/harabe savaşları
107	- COMPLETED  05.2 Radar (seviye, enerji, görev yenileme, 7 görev türü, ödül tabloları)
108	- COMPLETED  05.3 Araştırma (6 kategori, 12 teknoloji, ön koşul, laboratuvar seviyesi, savaş/sefer etkileri, güç)
109	- COMPLETED  05.4 Arayüz: MilitaryPanel Dünya/Seferler/Radar/Araştırma sekmeleri; Save V9. EditMode 290/290, PlayMode 37/37 (+1 isteğe bağlı)
110	- TEST_REQUIRED  Gerçek cihaz performansı ve görsel doğrulama yapılmadı
111	
112	## PHASE 06 görevleri
113	- COMPLETED  06.1 Gerçek oyun sayaçları (GameStats/ProgressTracker), 25 görev (ana hikâye, bölüm, günlük, haftalık, yan, başarım, eğitim), tek seferlik ödül, dönem sıfırlama
114	- COMPLETED  06.2 Günlük ödüller: 7 günlük giriş, günlük sandık, haftalık, yeni oyuncu, geri dönüş
115	- COMPLETED  06.3 Veri tabanlı etkinlikler (Resources/Events.json, 11 etkinlik), takvim, durumlar, geri sayım, kilometre taşı ödülleri; sıralama ödülleri sunucu gerektirir (yapılmadı)
116	- COMPLETED  06.4 Komutan profili (güç kategorileri, istatistikler, unvan, çerçeve); Save V10; arayüz sekmeleri. EditMode 325/325, PlayMode 38/38 (+1 isteğe bağlı)
117	- COMPLETED  Windows playtest: Builds/Windows/Playtest/DEADZONE.exe, WindowsBuildTools, build_windows.ps1, masaüstü kısayolu, sürüm etiketi
118	
119	## PHASE 07 görevleri
120	- COMPLETED  07.1 VIP 0–20 (puan: giriş/görev/etkinlik/paket; avantaj: günlük sandık, inşaat -%10, toplama +%15, +1 sefer, çerçeveler), mağaza kataloğu (22 ürün, sınır/sıfırlama), sahte ödeme sağlayıcı (başarı/iptal/hata/beklemede/mükerrer/geri yükleme/iade), üyelik, Savaş Bileti (30 gün, 50 seviye). Save V11. EditMode 361/361
121	- COMPLETED  07.2 Arayüz sekmeleri (VIP/Mağaza/Bilet, sahte mağaza kontrolleri); PlayMode 39/39 (+1 isteğe bağlı), EditMode 361/361; v0.7.0
122	- NOT_STARTED 07 Gerçek IAP: kullanıcı onayı gerekir (yapılmayacak)
123	
124	## Stratejik genişleme V2 (STRATEGIC_EXPANSION.md)
125	- COMPLETED  05.5 Gelişmiş İlerleme: HQ kuralları (1–3 yok, 4–9 Çelik Fab.+dönüşümlü 2. bina, 10–35 Lab+dönüşümlü 2. bina, seviye hedef−1), kilitlenme simülasyon testi (tüm işlevsel binalar azami seviyeye ulaşır), T1–T10 açma tablosu (T10: HQ30+, Kışla 34, Elit Doktrin), 30 araştırma/10 kategori; etkiler ekonomi (üretim, depo, toplama, ödül), inşaat/eğitim/tedavi hızı, savaş (saldırı/savunma/can, branşa özel, kritik, biyolojik savunma) ve etkinlik puanına bağlı. EditMode 379/379, PlayMode 39/39 (+1 isteğe bağlı). v0.7.5
126	- COMPLETED  06-E Günlük Arms Race (6 dilimli, Resources/ArmsRace.json), Red Alert zombi dalga savunması (Events.json'da red_alert + RedAlertService, üs savunması savaşı), radar düşman/ödül tabloları veriye taşındı (RadarTables.json). EditMode 393/393, PlayMode 39/39 (+1 isteğe bağlı). v0.8.0
127	- SIMULATED  08 İttifak (çevrimdışı test simülasyonu, GERÇEK SUNUCU YOK; tamamlandı sayılmaz): R1–R5 yetkiler, yardım (simüle üyeler), teknoloji ve bağış, mağaza, Rally, garnizon/takviye, Titan Hunt, haftalık rekabet, raporlar. Save V12. EditMode 429/429, PlayMode 40/40 (+1 isteğe bağlı). v0.9.0. Gerçek sürüm için yetkili sunucu gerekir.
128	- SIMULATED  08.5 Bölge Kontrolü (çevrimdışı simülasyon, sunucu yok; tamamlandı sayılmaz): 12 bölge (4x3), işgal (komşuluk, kalkan, savaş), ileri operasyon üsleri (ortak inşaat + simüle üyeler), garnizon, simüle rakip baskınları (ev bölgesi korumalı), bölge puanları ve haftalık sıra ödülü. Save V13. EditMode 451/451, PlayMode 40/40 (+1 isteğe bağlı). v0.9.5
129	- SIMULATED  11 Sezonluk Fetih (çevrimdışı simülasyon, sunucu yok; tamamlandı sayılmaz): 28 günlük sezon, Operation Black Cargo (3 risk seviyesi), haftalık cephe (simüle müttefikler), karantina bölgeleri ve mutant avı, sezon kristali/mağazası/kilometre taşları, simüle sunucu sıralaması; sezon geçişi yalnız sezon verisini sıfırlar, kalıcı ilerleme (bina, kahraman, araştırma, birlik, kozmetik) korunur ve testle doğrulanır. Save V14. EditMode 475/475, PlayMode 41/41 (+1 isteğe bağlı). v0.10.0
130	
131	## PHASE 09/10 görevleri (kullanıcı onayı gerektirmeyen kısımlar)
132	- COMPLETED  09 ASSET_LIST.md: 35 varlık, İngilizce Meshy/Tripo/Blender promptları, bütçe/collider/rig/LOD alanları. Gerçek model ÜRETİLMEDİ (harici araç erişimi yok)
133	- COMPLETED  09 Yer tutucu ses: ProceduralAudio + AudioDirector (sahne müziği, buton tıkı, ödül/hata sesi, müzik/efekt ayarı). Lisanslı müzik/ses PENDING
134	- COMPLETED  10 Ultra kalite + 30/60 FPS seçeneği; ObjectPool + harita karo havuzu; panel yenileme azaltıldı
135	- COMPLETED  10 PerformanceProbe + `measure_windows.ps1`: Windows PC ölçümü 60 FPS (RX 580, 540x960, 164 MB). MOBİL ÖLÇÜM YOK
136	- COMPLETED  10 Yerelleştirme paketleri (Resources/Localization/*.json, yeni dil kod gerektirmez); LiveDataValidator; ECONOMY_TABLES.md + denge testi (ücretsiz oyuncu ödeyenin %71'ini kazanır)
137	- COMPLETED  UI: sekme kırmızı noktaları (alınabilir ödül)
138	- PENDING   09 gerçek 3D/animasyon/VFX/ses (harici araç ve lisans gerekir) · 10 Android cihaz ölçümü · yönetim paneli (sunucu gerekir) · yayın (onay gerekir)
139	
140	## UNITY_TOOLKIT V1.0 (2026-11-28)
141	- COMPLETED  Resmî paketler: ProBuilder 6.1.4, AI Navigation 2.0.17, Animation Rigging 6.6.0, Addressables 5.0.0, Memory Profiler 1.2.1, Cinemachine 6.6.0, Terrain Tools 5.3.4; Burst/Collections/Mathematics/Shader Graph zaten vardı. `UNITY_TOOLKIT.md`, `UnityToolkitTests` (EditMode 589/589, PlayMode 52/52 +1 isteğe bağlı). Entities/DOTS eklenmedi.
142	- PENDING    Addressables grup/build profile, Memory Profiler mobil snapshot, paket boyut etkisi Windows/Android ölçümü, sahne/prefab entegrasyonu (PHASE 09–10)
143	
144	## AI toolchain (öncelikli görev, tamamlandı)
145	- COMPLETED  Serena 2.1.0, Context7, Unity Agent Plugin 0.1.10-beta, Unity MCP 10.3.0 doğrulandı (bkz. AI_TOOLCHAIN.md); `.claude/` skills/agents/hooks; EXTERNAL_REFERENCES.md. Hostinger MCP hataları eski, ilgisiz.
146	- COMPLETED  Yeni oyuncu hedef ipucu (NextGoal), panel başlığında; PerformanceProbe `-perftab`; v0.12.0. EditMode 507/507, PlayMode 42/42 (+1 isteğe bağlı)
147	
148	Obsidian: [[OBSIDIAN_TEST]] · [[AI_TOOLCHAIN]] · [[EXTERNAL_REFERENCES]] · [[NEXT_TASK]] · [[DEVELOPMENT_LOG]] · [[00_DASHBOARD]]
149	
150

## Dünya haritası 3D yükseltmesi (2026-11-28)
- COMPLETED  Dünya sekmesi canlı 3D low-poly harita: arazi yüksekliği, sektör ızgarası, savaş sisi (kısmen keşif), yol, kaynak/orman/petrol/şehir/hastane/kamp/lab/stratejik/zombi/patron işaretçileri, seviye noktaları, sefer rotaları, hafif animasyonlar, seçim halkası, yakınlaştırma/kaydırma/dokunma. Yedek: eski düz ızgara. EditMode 595/595, PlayMode 56/56 (+1 isteğe bağlı).
- TEST_REQUIRED  Gerçek cihazda dokunma/sıkıştırma ve FPS ölçülmedi; "zombi eklentisi" projede yok (yer tutucu zombiler)
