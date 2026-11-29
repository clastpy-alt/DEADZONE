1	# DEVELOPMENT_LOG — DEADZONE: LAST EMPIRE
2	
3	### 2026-11-29 — HQ V1 runtime (Phase 02–05 kısmi)
- Ekonomi: ResourceWallet atomik TrySpendAll; QuestService kitap ödülü envanter yoksa reddediyor, claimed ödeme sonrası. HeroRules.MaxLevel=150 ve dosya bozulması giderildi.
- Karargâh: HeadquartersProgression köprüsü; yükseltme tavanı 30, maliyet/süre/güç overlay, HQ anında bitirme elması V1 formülü; PlayerPower ve BuildingInfoPanel bağlandı.
- EditMode yerel: 906/907 geçti (Logs/em_local.xml). Tek kalan: HeroCombatBalanceTests.CombatContribution_FollowsRarity (kahraman denge, HQ dışı).
- PlayMode/build/HQ 8 görüntü/premium tablo henüz koşulmadı; push yok.

### 2026-11-29 — Karargâh V1 ilk denetim / tamamlanmadı
4	- Kullanıcı yeni öncelik verdi: yalnız HQ/bina gelişimi; push yok. Mevcut dosyalar ve tamamlanmamış kahraman değişiklikleri korundu.
5	- HQ/bina tavanı 35, subay 100; migration clamp, genel +1 tesis gereksinimi ve wallet ara olayları incelendi. SP'nin tanımlı anlamı bulunamadı; savaşa keyfî bonus eklenmedi. Ayrıntı [[Docs/HeadquartersAudit]].
6	- 30 satırlık düzenlenebilir HeadquartersProgressionConfig taslağı ve uç değer/maliyet/elmas testleri yazıldı, runtime'a bağlanmadı. Mevcut kayıt/ekonomi/Marcus/Zombie değiştirilmedi.
7	- Başlangıç git diff --check geçti; son kontrol ve Unity işlemleri izin sınıflandırıcısı zaman aşımında engelli. Yeni kod derlenmedi/test edilmedi; tablo/simülasyon/8 görsel/commit tamamlanmadı. Başarı iddiası yok.
8	
9	
10	### 2026-11-29 — Güvenli GitHub checkpoint denemesi (ENGELLİ)
11	- Yeni geliştirme yapılmadı. Kullanıcı bu görev için commit/push izni verdi.
12	- `.git/HEAD/config/refs` incelendi: main, origin https://github.com/clastpy-alt/DEADZONE.git, yerel ref cc0773b81a27d7ee6c725444999b1d7ff8833730. Kaynak bundleVersion 0.16.0; son çalışan Windows 0.15.0 / 233 MB.
13	- `.gitignore` build/cache/log/secrets ve Art/Fab ham varlıklarını dışlıyor. Premium Marcus/Zombie prefab ve meta dosyaları diskte bulundu; bağımlılık bütünlüğü doğrulanmadı. `.gitattributes` LFS filtreleri içermiyor; LFS kurulum/kota doğrulaması yok.
14	- Terminal/GitHub/LFS denetimleri izin sınıflandırıcısı zaman aşımında engellendi: görünürlük, tam diff/sır taraması, stage/commit/push ve uzak hash eşleşmesi yapılamadı. Yeni yüklenen dosya 0; yeni test koşusu yok. Önceki 891/891 EditMode ve 2/2 hedefli hero PlayMode sonuçları tarihsel kayıttır, güncel kirli ağacı doğrulamaz.
15	- İstenen sekiz durum belgesi gerçek kısıtlarla güncellendi. Lisansı belirsiz terrain/ArtSource ve incelenmemiş MCP/workspace değişiklikleri commit için onaylanmadı. 5 GB kurulu mobil tavanı korundu; yeni boyut ölçümü yok.
16	
17	
18	### 2026-11-29 — Kahraman detay ekranı / kısmi çalışma
19	- Son devam: eski altın yetenek maliyeti API'si kaldırıldı, config asset kitap maliyetine geçirildi. Görev kartlarında kitap ödülü gösteriliyor. Kayıtlı ekipman yuvaları korunarak sınıfa özel silah etiketleri eklendi. Marcus dışı detay yetenek sekmesi Yakında gösteriyor (eski yetenek verileri henüz silinmedi). Dört yetenek/sınıf silahı/HQ Git PlayMode testi yazıldı. `git diff --check` geçti (satır sonu uyarıları hariç); Unity test ve dal oluşturma çağrıları sınıflandırıcı zaman aşımında engellendi. Derleme/test/görsel kontrol ve commit yok; görev hâlâ açık.
20	- Devam adımı: kitap asset/meta/veritabanı bağlantısı, görev kaynakları (günlük savaş 3 / yan sefer 5), Game bağlaması, boş yetenek sekmesinde Yakında, atomik bildirim ve geçersiz maliyet testleri eklendi. Henüz test edilmedi. Unity stop/refresh ve terminal yeniden aynı izin sınıflandırıcısı zaman aşımıyla engellendi; commit yok. Kullanıcı sırası korunuyor: kahraman tamamlanmadan 06.7 başlamaz.
21	- Öncelik kullanıcı tarafından belirlendi: kahraman detayı, ardından 06.7 yerelleştirme.
22	- Yetenek kitabı kimliği/kategorisi, veri üretici tohumu, mağaza ürünü ve TR/EN metinleri eklendi. Yetenek tüketimi envanterde sessiz işlem + ilerleme sonrası bildirimle değiştirildi; altın harcanmıyor. Kitap asset'i henüz üretilmedi.
23	- HQ Git yönlendirmesi ve kamera seçim API'si kaynakta uygulandı. Marcus'a iki ek yetenek verisi eklendi (toplam dört); görev bütünü tamamlanmadı.
24	- Yanlışlıkla kaynak dosyaya taşınan satır numarası önekleri HeroProgressionService'ten temizlendi.
25	- Terminal/Unity MCP izin sınıflandırıcısı zaman aşımı engeli: derleme, test, görsel kontrol, asset üretimi ve commit yapılmadı. Başarılı sonuç iddiası yok. Kalan işler [[NEXT_TASK]], engel [[BUG_TRACKER]].
26	
27	
28	Son güncelleme: 2026-11-26 · Aktif faz: PHASE 01.5 · Genel durum: **KOD YAZILDI, UNITY'DE HENÜZ DERLENMEDİ/TEST EDİLMEDİ**
29	
30	> Bir sonraki oturum: önce CLAUDE.md → NEXT_TASK.md → bu dosyanın "Oturum 1" ve "Oturum 2" bölümlerini oku. Projeyi baştan analiz etmek gerekmez; dosya envanteri ve mimari kararlar aşağıda.
31	
32	---
33	
34	## Oturum 1 — 2026-11-26 (PHASE 01 temel paketi)
35	
36	### Ortam (doğrulandı: Packages/manifest.json + ProjectSettings/ProjectVersion.txt okundu)
37	- Unity **6000.6.10f1**, URP **17.6.0**, Input System **1.20.1**, uGUI **2.6.0** (TextMeshPro bu pakette), şablon: Universal 3D (SampleScene, Mobile_RPAsset/PC_RPAsset var).
38	- **com.unity.test-framework manifest'te YOK** → kurulmadan testler derlenmez (test asmdef `UNITY_INCLUDE_TESTS` kısıtıyla korunuyor, projeyi bozmaz).
39	- Unity proje kökü (iç içe): `C:\Users\Clast\OneDrive\Desktop\DEADZONE-LAST-EMPIRE\DEADZONE-LAST-EMPIRE`. Tüm dosyalar buraya yazıldı. Git burada başlatılmalı.
40	- Yeni proje eski DEADZONE'dan bağımsız (eski: Downloads\DEADZONE-LAST-EMPIRE-Tek-Klasor) — eski dosyalara dokunulmadı.
41	- Kod/dosyalar bilgisayara `device_commit_files` ile yazıldı; Unity Editor'e, C# derleyicisine ve bilgisayarda komut satırına erişim YOKTU.
42	
43	### Tamamlanan (YAZILDI — doğrulanmadı)
44	Hiçbiri "COMPLETED" değildir; hepsi TEST_REQUIRED.
45	- Mimari: 3 asmdef (Runtime, Editor, Tests.EditMode), klasör yapısı `Assets/_Game/...`
46	- Core: Game (servis tutucu), GameRuntime (30 sn otomatik kayıt, pause/quit kaydı), GameEvents, GameState, SceneLoader/SceneNames, GameBootstrap, AudioService (klip yok), Loc (TR/EN, 40 anahtar)
47	- Save: PlayerData, SaveService (versiyonlu JSON, SHA256, yedek, Migrate kancası, bozuk kayıt karantinası, tmp→main taşıma)
48	- Economy: ResourceWallet (negatif/geçersiz miktar engeli, kapasite, Changed olayı)
49	- Kamera: IsometricCameraController (fare sürükle, dokunma sürükle, pinch, tekerlek zoom, yumuşatma, XZ sınır, tıklayarak bina seçimi; yeni Input System)
50	- UI runtime: HudController, ResourceCounterView, NavButton + FeatureRouter (yalnız "Base" açık, diğerleri kilitli), BuildingInfoPanel, ToastView, SafeAreaFitter, LocalizedText, MainMenuController, UIColors, NumberFormatter
51	- Editor araçları (Tools > DEADZONE): Setup Phase 01, Validate Project, Generate UI, Generate Building Prefabs, Create Base Scene, Build Development APK
52	- Üretilecek içerik (Setup sonrası oluşur): 5 sahne, 6 placeholder bina prefabı, 4 UI prefabı, URP materyalleri, GameConfig.asset, placeholder üs ortamı (duvar, yol, kule, ağaç, araç, konteyner, ev, enkaz)
53	- EditMode testleri yazıldı (çalıştırılmadı): ResourceWalletTests (7), SaveServiceTests (6), UtilityTests (≈10 durum)
54	- Dokümanlar + Git dosyaları: CLAUDE.md, MASTER_PROMPT.md (V3.0 tam metin), GAME_DESIGN, ARCHITECTURE, ROADMAP, TASK_STATUS, BUG_TRACKER, ECONOMY_BALANCE, UI_DESIGN_SYSTEM, ASSET_REGISTER, TEST_PLAN, KURULUM, NEXT_TASK, .gitignore, .gitattributes
55	
56	### Oluşturulan dosyalar (proje köküne göre)
57	- Kök: `.gitignore`, `.gitattributes`, `CLAUDE.md`, `MASTER_PROMPT.md`, `GAME_DESIGN.md`, `ARCHITECTURE.md`, `ROADMAP.md`, `DEVELOPMENT_LOG.md`, `TASK_STATUS.md`, `NEXT_TASK.md`, `BUG_TRACKER.md`, `ECONOMY_BALANCE.md`, `UI_DESIGN_SYSTEM.md`, `ASSET_REGISTER.md`, `TEST_PLAN.md`, `KURULUM.md`
58	- `Assets/_Game/Scripts/Deadzone.Runtime.asmdef`
59	- `Scripts/Core/`: AudioService, Game, GameBootstrap, GameEvents, GameRuntime, GameState, IsometricCameraController, Loc, SceneLoader, SceneNames
60	- `Scripts/Data/`: GameConfig, Language, ResourceType · `Scripts/Save/`: PlayerData, SaveService · `Scripts/Economy/`: ResourceWallet · `Scripts/Buildings/`: BuildingSelectable
61	- `Scripts/UI/`: BuildingInfoPanel, HudController, HudFeature (içinde FeatureRouter), LocalizedText, MainMenuController, NavButton, NumberFormatter, ResourceCounterView, SafeAreaFitter, ToastView, UIColors
62	- `Scripts/Editor/`: Deadzone.Editor.asmdef, BuildTools, BuildingPrefabGenerator, DeadzoneMenu, EditorPaths, MaterialLibrary, ModelBuilder, PlaceholderModels, ProjectSetup, ProjectValidator, SceneGenerator, UIFactory, UIPrefabGenerator
63	- `Tests/EditMode/`: Deadzone.Tests.EditMode.asmdef, ResourceWalletTests, SaveServiceTests, UtilityTests
64	- Toplam 61 dosya. Mevcut proje dosyaları DEĞİŞTİRİLMEDİ. (Setup Phase 01 çalışınca ProjectSettings'te yön=Portrait ve ürün adı değişir, EditorBuildSettings'e sahneler eklenir.)
65	
66	### Test sonuçları
67	- Unity derlemesi: **ÇALIŞTIRILMADI**
68	- EditMode testleri: **ÇALIŞTIRILMADI**
69	- Play Mode: **ÇALIŞTIRILMADI**
70	- Yapılan tek kontrol (Unity dışı): tüm .cs dosyalarında {} () [] dengesi tamam; asmdef dosyaları geçerli JSON.
71	
72	### Mevcut hatalar / riskler (hiçbiri doğrulanmadı — Console çıktısı yok)
73	1. Derleme hatası olasılığı: Unity 6.6 + uGUI 2.6 API farkları (özellikle `TMP_Settings.instance`, `InputSystemUIInputModule.AssignDefaultActions()`, `FindFirstObjectByType`, `Outline`/TMP türleri). İlk iş Console'a bakmak.
74	2. Test Framework paketi yok → testler derlenmez/çalışmaz (beklenen).
75	3. Türkçe karakterler (İ ş ğ ı) TMP varsayılan fontunda eksik görünebilir → font atlası/fallback gerekebilir.
76	4. Proje OneDrive içinde: OneDrive `Library/` ve `Temp/` klasörlerini senkronlayıp kilit/yavaşlık sorunu çıkarabilir. Öneri: projeyi OneDrive dışına taşı veya Library'yi senkrondan hariç tut.
77	5. Sahne/prefab üretimi hiç çalışmadı; HUD yerleşimi (1080x1920) görsel olarak doğrulanmadı, taşma/çakışma olabilir.
78	6. Kamera hissi (sürükleme hızı, sınırlar, tıklama-sürükleme eşiği) ayarsız; mobil dokunma gerçek cihazda test edilmedi.
79	7. Save: dosya yolu `Application.persistentDataPath/saves`; Windows'ta `File.Move` hedef varsa hata verir diye main önce siliniyor (çok kısa pencerede kayıt kaybı riski var, yedek bunu karşılıyor).
80	
81	### Yarım kalan / yapılmayan görevler (PHASE 01)
82	- UI prefabları: Popup, ProgressBar, NotificationBadge, ItemCard, HeroCard, EventCard, ShopCard, TabNavigation, ConfirmationDialog, LoadingScreen (yalnız PrimaryButton, SecondaryButton, IconButton, ResourceCounter yapıldı)
83	- Editor araçları: Import Game Assets, Generate Test Data, Run Validation
84	- Kayıt: oyuncu adı/avatar düzenleme yok; kaynak değişimi için henüz oynanış yok (kaynak sabit)
85	- İkonlar ve avatar metin placeholder; ses/VFX yok
86	- Gerçek cihaz performans ölçümü, PlayMode testleri yok
87	- Git deposu başlatılmadı (`git init` kullanıcıda)
88	
89	### Önemli tasarım kararları (tekrar sorgulamadan devam et)
90	- Statik oyun verisi = ScriptableObject (GameConfig, `Resources/GameConfig`), oyuncu verisi = PlayerData (JSON). Kaynaklar yalnız `ResourceWallet` ile değişir; `Game.Wallet.Changed` → `GameEvents.ResourceChanged`.
91	- `Game.EnsureInitialized()` her sahnede güvenle çağrılır (Base'de doğrudan Play çalışır). Domain reload kapalıysa statikler `ResetStatics` ile sıfırlanır.
92	- Hangi HUD butonunun çalıştığı tek yerde: `FeatureRouter.IsAvailable` (HudFeature.cs). Yeni sistem gelince buraya ekle; buton otomatik açılır.
93	- Sahneler Editor araçlarıyla üretilir; mevcut sahne/prefab üzerine yazılmaz (yalnız "Create Base Scene" onayla yazar). Sahneyi elle düzenlersen araçları yeniden çalıştırmak güvenlidir.
94	- Placeholder geometri adlarında `_PH` / `[PLACEHOLDER]` var; gerçek modeller PHASE 09.
95	- Resources klasörü yalnız GameConfig için kullanılır. Checksum hile koruması değil (PHASE 08'de sunucu otoriter).
96	- Kod İngilizce, dokümanlar/rapor Türkçe. Eski `Input.*` yok, yalnız Input System.
97	
98	### Bu oturumdaki süreç notu
99	Çalışma alanı bir kez sıfırlandı ve ilk yazılan kod kayboldu; aynı kod yeniden yazıldı (kamera tekerlek zoom'u normalize edildi). Kaynak gerçeği artık kullanıcının proje klasörüdür.
100	
101	---
102	
103	## Oturum 2 — 2026-11-26 (PHASE 01.5: tamamlama ve entegrasyon)
104	
105	Yine Unity/derleyici erişimi YOK. Aşağıdakilerin hiçbiri derlenmedi/çalıştırılmadı; yapılan tek otomatik kontrol: tüm .cs dosyalarında {} () [] denge kontrolü.
106	
107	### Yeni dosyalar (kod)
108	- `Data/Rarity.cs` · `UI/`: RarityStyle, ButtonPressAnimator, UIPanel, ProgressBarView, NotificationBadgeView, TabNavigationView, PopupPanelView, ConfirmationDialogView, RewardPopupView, TooltipView, TooltipTrigger, LoadingScreenView, ItemCardView, HeroCardView, EventCardView, ShopCardView, UIOverlay, UIGalleryController
109	- `Editor/UIPrefabGenerator.Components.cs` (15 yeni prefab), `Editor/ReferenceValidator.cs`
110	- Testler: PlayerDataSerializationTests, CameraConfigurationTests, UiReferenceValidationTests
111	
112	### Değiştirilen dosyalar
113	Loc (+~35 anahtar), NumberFormatter (+Duration), HudFeature (+BattlePass), HudController (avatar→profil), MainMenuController (onay penceresi, null koruması), ResourceCounterView (tooltip), IsometricCameraController, SceneLoader, SceneNames (+UIGallery), UIFactory (basma animasyonu, Bevel, Window), UIPrefabGenerator (partial), SceneGenerator (HUD düzeni, UIOverlay, UIGallery), PlaceholderModels (beton zemin), DeadzoneMenu (yeniden yazıldı), ProjectValidator (19 prefab + referans kontrolü), test asmdef (+Deadzone.Editor), UtilityTests (+Duration, kaynak adı anahtarları), KURULUM/TASK_STATUS/NEXT_TASK/ARCHITECTURE/UI_DESIGN_SYSTEM/TEST_PLAN.
114	
115	### Düzeltilen hatalar / riskler (kod incelemesiyle, Unity'de doğrulanmadı)
116	1. Kamera UI engeli: `IsPointerOverGameObject(-1)` yerine `EventSystem.RaycastAll` (InputSystemUIInputModule ile pointer id sorunu riski). Tekerlek zoom'unda da UI üstü kontrolü eklendi.
117	2. `SceneLoader`: Build Settings'te olmayan sahne yüklenmeye çalışılınca artık hata mesajı verip duruyor (Setup yönlendirmesiyle), sahne geçişi bozulmuyor.
118	3. `MainMenuController`: buton referansı eksikse NullReference yerine açıklayıcı hata ve devre dışı kalma.
119	4. "Yeni Oyun": çift dokunma yerine ConfirmationDialog (overlay yoksa log uyarısı verir; bkz. bilinen eksikler).
120	5. HUD: sol/sağ buton setleri istenen listeye getirildi (sol: İnşaat, Araştırma, Görevler; sağ: Etkinlik, Takvim, VIP, Günlük Ödül, Battle Pass, Özel Teklif). Birlik Eğitimi sol butonlardan çıktı (alt barda Birlikler var).
121	6. Test Framework yokken test asmdef'in derlemeyi bozmaması `defineConstraints` ile güvenceye alındı (Oturum 1'den; Test Framework sürümü sabitlenmedi, Unity 6.6 çekirdek paketi).
122	
123	### Tamamlanan UI bileşenleri
124	PrimaryButton, SecondaryButton, IconButton, PopupPanel, ConfirmationDialog, ProgressBar, ResourceCounter (tooltip'li), HeroCard, ItemCard, EventCard, ShopCard, NotificationBadge, TabNavigation, Tooltip, LoadingScreen, RewardPopup, ScrollablePanel, SafeAreaController + UIOverlay (birleşik). Tümü prefab olarak üretilir (Setup Phase 01); görsel doğrulama yapılmadı.
125	
126	### Test durumu
127	- Derleme: ÇALIŞTIRILMADI · EditMode: ÇALIŞTIRILMADI · Play Mode: ÇALIŞTIRILMADI.
128	- Yeni testler (yazıldı): PlayerData gidiş-dönüş (4), Kamera yapılandırması (4), UI referans doğrulama (2), Duration (6+), kaynak adı yerelleştirme (1).
129	
130	### Bilinen eksikler
131	- Yeni Oyun onayı yalnız UIOverlay ile çalışır; sahnede overlay yoksa buton bir uyarı loglar ve işlem yapmaz (eski çift dokunma yedeği kaldırıldı; MainMenu/Base/UIGallery sahnelerinde overlay Setup ile gelir).
132	- Derleme hataları olabilir (Unity 6.6 / uGUI 2.6 API farkları); ikonlar/avatarlar metin placeholder; Türkçe karakter glyph'leri doğrulanmadı.
133	- Hero/Item/Event/Shop kartları yalnız UIGallery'de örnek verili; oyun içinde henüz kullanılmıyor (PHASE 03+).
134	- PlayMode testi yok; gerçek cihaz performansı ölçülmedi; `git init` kullanıcıda.
135	- Prefab/sahne düzeni görsel olarak doğrulanmadı (taşma/çakışma olabilir).
136	
137	
138	---
139	
140	## Oturum 3 — 2026-11-26 (PHASE 01.6: Unity entegrasyonu ve hata ayıklama)
141	
142	Bu oturumda Unity 6000.6.10f1 Editor'ü kullanıcının bilgisayarında bizzat çalıştırıldı.
143	
144	### Yapılanlar / sonuçlar
145	1. GitHub: clastpy-alt/DEADZONE main, 2b8c291 push edildi (GitHub Desktop, kullanıcı telefon onayıyla).
146	2. Derleme: tek hata CS0122 (`EditorPaths` erişilemez, UiReferenceValidationTests.cs) -> test dosyasında yerel sabit yol kullanıldı. Sonrasında 0 hata.
147	3. Test Framework: Test Runner mevcut; 39 test listeleniyor.
148	4. TextMeshPro: Window > TextMeshPro > Import TMP Essential Resources ile içe aktarıldı, Setup Phase 01 yeniden çalıştırıldı.
149	5. Setup Phase 01: Bootstrap, MainMenu, Base, WorldMap, Battle, UIGallery sahneleri oluştu. Validate Project: 0 hata, 1 uyarı (içeriği okunmadı).
150	6. Validate References: 'No problems found'.
151	7. EditMode: 39/39 geçti. Test silinmedi, devre dışı bırakılmadı.
152	8. Play: Bootstrap -> MainMenu ('Oyna', 'Yeni Oyun', 'Dil: Türkçe') -> Base. Üst bar, 6 kaynak sayacı, kilitli yan/alt butonlar, Türkçe karakterler (İnşaat, Araştırma, İttifak, Mağaza...) düzgün. Bina seçimi (Hastane, Seviye 1/35) ve 'Geliştir' bilgi toast'ı çalıştı; kamera sürükleme + zoom çalıştı; avatar -> 'Komutan Profili' penceresi açılıp kapandı; Kaydet düğmesi hata vermedi.
153	9. Kayıt kalıcılığı: ilk Play 'Save load outcome: CreatedNew' logladı; durdurup yeniden başlatınca bu log çıkmadı (Game.cs yalnız Loaded dışı sonuçlarda loglar) -> kayıt yüklendi.
154	10. Play sırasında Console'da hata yok; yalnız TMP Ellipsis uyarıları.
155	
156	### Doğrulanmayan
157	Yeni Oyun onay penceresi, dil değiştirme (EN), tooltip, UIGallery, kilitli butona dokunma geri bildirimi, 1080x1920 portre yerleşim, gerçek cihaz/dokunma, kaynak değişimi sonrası kayıt (kaynak oynanışı yok), Validate Project uyarısının içeriği.
158	
159	### Bilinen sorunlar
160	- TMP 'Ellipsis' uyarıları (bkz. TASK_STATUS.md); kozmetik.
161	- İlk TMP içe aktarımında tek seferlik 'Essential Resources are missing' hatası; tekrarlamadı.
162	- LiberationSans.ttf.meta importer sürüm uyarısı (kozmetik).
163	- Proje OneDrive içinde; Library/Temp senkron sorunu riski.
164	
165	### PHASE 02 hazırlığı
166	Derleme hatası yok, ilk oynanabilir prototip (menü -> üs -> bina seçimi -> kayıt) doğrulandı. Yukarıdaki 'doğrulanmayan' maddeler PHASE 02 öncesi kısa manuel kontrol olarak önerilir; engelleyici değil.
167	
168	
169	---
170	
171	## Oturum 4 — 2026-11-26 (PHASE 02: Askerî Üs ve Ekonomi, v0.2.0)
172	
173	### Yapılanlar
174	1. **Veri modeli** (Scripts/Buildings): BuildingDefinition (SO), BuildingDatabase (SO, `Validate()`), BuildingLevelData, BuildingProductionData, BuildingRequirement, BuildingBalanceCurve (maliyet/süre/güç/üretim/depolama formülleri), BuildingInstanceData, ConstructionJobData. 22 tür; azami seviye 35.
175	2. **Servisler**: `BuildingManager` (örnekler, üretim, Topla, kapasite bonusu, güç yeniden hesabı, geri gitmeyen `Now()`), `BuildingUpgradeService` (CheckUpgrade/TryStartUpgrade/Cancel/ApplySpeedup/TryInstantFinish/CompleteFinished), `PlayerPower`, `IGameClock`/`SystemGameClock`. `Game` ve `GameRuntime` bunları başlatır, tick eder ve çevrimdışı tamamlanmayı yükleme sonrası çalıştırır.
176	3. **Kayıt V2**: `SaveService.CurrentVersion = 2`; `SaveMigration.Migrate` (v1→v2: başlangıç binaları L1, zaman damgaları; kaynaklar değişmez) ve `Sanitize`. Kayıt/yedek silinmez, v1 karantinaya alınmaz.
177	4. **UI**: yeniden yazılan `BuildingInfoPanel` (mevcut/sonraki seviye farkları, maliyet kırmızı/yeşil, gereksinimler, neden, Topla/Bilgi/Geliştir), yeni `ConstructionQueuePanel` (ilerleme, Hızlandır, İptal; onaylı), HUD güç göstergesi ve tamamlanma toast'ı, 6 yeni Loc anahtarı, kamera startZoom 14→22, toast konumu.
178	5. **Ortam**: `MilitaryBaseGenerator` — bina detayları (`Details_PH`) ve "Military Base Props [PLACEHOLDER]" grubu; yalnız Unity primitifleri.
179	6. **Editor**: `BuildingDatabaseGenerator`, `Phase02Setup`, `Phase02Validators`, `UIPrefabGenerator.Buildings`, `BuildingUiTools.PatchBaseScene`, DeadzoneMenu girdileri (Setup Phase 02, Generate Building Database/Level Data/UI/Military Base, Validate Buildings/Economy/Save Migration). Hepsi idempotent; mevcut sahne/prefab/asset korunur.
180	7. **Testler**: 66 yeni EditMode testi (TestWorld ortak düzeni + FakeClock). Test Runner: **105/105 geçti**.
181	8. **Dokümanlar**: ECONOMY_BALANCE, TEST_PLAN, ASSET_REGISTER, BUG_TRACKER, TASK_STATUS, NEXT_TASK, ARCHITECTURE, KURULUM güncellendi.
182	
183	### Unity'de doğrulananlar
184	Derleme 0 hata; Validate Buildings/Economy/Save Migration/References temiz; EditMode 105/105; Play (1080x1920): seçim, bilgi sayfası, yükseltme akışı (güç 335→433→466), HQ gereksinimi, Bilgi penceresi, İnşaat penceresi, İptal (%80 iade), Hızlandır (1 Elmas), Topla, kayıt kalıcılığı. Console'da 0 hata.
185	
186	### Karşılaşılan sorunlar ve çözümler
187	- CS0618/CS0619 (BuildingWorldLabel/HudFeature eski API) → düzeltildi.
188	- Bilgi sayfası yerleşim çakışması ve toast gizlenmesi → yeni ofsetler + `layoutVersion` ile eski sahneyi otomatik yenileme.
189	- Cihaza yazılan dosyanın eski kopya olması (BuildingInfoPanel boyut farkı) → düzenlemeden sonra birkaç sn bekle, boyutu `device_list_dir` ile doğrula.
190	- Menü otomasyonunda modal "No problems found" pencereleri tıklamayı engelledi → OK ile kapatıldı.
191	
192	### Bilinen eksikler
193	Bkz. BUG_TRACKER.md (B-005…B-012) ve ECONOMY_BALANCE.md §7–8: çevrimdışı tamamlanma toast'ı, otomatik PlayMode testi, Safe Area cihaz testi, L18 üstü maliyet/kapasite dengesi, yerel saat ileri alma sınırı.
194	
195	### Sonraki
196	PHASE 03'e yalnızca kullanıcı komutuyla geçilir (NEXT_TASK.md).
197	
198	
199	## Oturum 5 — PHASE 02.5, Grup 1: Hata düzeltmeleri (02.50)
200	### Yapılanlar
201	- Çevrimdışı biten inşaat bildirimi (`Game.OfflineCompletions`, HUD toast), Topla/İptal toast süresi 2.6 sn.
202	- Depo işlevsel (veri + GameConfig başlangıç binası + sahne yerleşimi); `StorageTooSmall` yükseltme nedeni ve UI mesajı; Validate Economy depolama ilerlemesi.
203	- Test altyapısı: `Game.ResetForTests`, `Game.SaveDirectoryOverride`; 9 PlayMode testi.
204	- PlayMode testinin bulduğu gerçek hatalar: (1) `BuildingSelectionController` hiçbir sahnede yoktu → statik izleme `GameEvents.RaiseBuildingSelected` içinde; (2) yeni kayıt gerçek sistem saatini kullanıyordu → `SaveService.Clock`, `PlayerData.CreateNew(config, nowUtc)`.
205	- Test düzeltmesi (gevşetme değil): çevrimdışı üretim testi artık min(8 saat sınırı, bina tamponu) bekler — tampon (4000) 8 saatlik üretimden (9600) önce devreye giriyor; bu davranış tasarıma uygun.
206	- Sabit "6 bina" beklentileri dinamik/7 yapıldı (daha sıkı).
207	### Doğrulama (ölçüldü)
208	Derleme 0 hata/0 uyarı; Setup Phase 02 → Depo sahneye yerleşti, Validate Buildings/Economy/Save Migration OK; EditMode 108/108; PlayMode 9/9; Play'de seçim + Kapat doğrulandı.
209	### Açık
210	B-008 (toast'ın elle görsel doğrulaması), Safe Area cihaz testi. Blender bu makinede tespit edilemedi (02.53). Gerçek cihaz FPS ölçümü yapılmadı.
211	
212	
213	## Oturum 5 — PHASE 02.5, Grup 3: Modeller, kademeler, materyaller (02.54 / 02.55 / 02.57)
214	### Yapılanlar
215	- Blender yok → `MilitaryModelGenerator` (+ `MilitaryModelBuildings.cs`) her bina prefab'ına `Mil_Visual` (Core + Tier1..Tier7) üretir; parçalar `MeshMerger` ile malzeme başına tek mesh'e birleştirilir (draw call/renderer azalır); eski primitifler SİLİNMEZ, devre dışı bırakılır; Foundation, SelectionRing, collider, `BuildingSelectable` değişmez.
216	- Silüetler: HQ (kule + çanak + beacon), Kışla (uzun/alçak kademeli çatı), Hastane (merkez + kanatlar, kırmızı haç, helipad, ambulans), Araştırma Lab. (kubbe + reaktör), Çiftlik (ahır + 2 silo + yel değirmeni + tarla), Çelik Fabrikası (testere dişi çatı + 2 baca + fırın ışıltısı), Depo (beşik çatılı hangar + rampa + konteynerler).
217	- `BuildingVisualTiers`: 7 eklemeli kademe (L1–5→1 … L31–35→7), seviye değişince/inşaat bitince güncellenir. Ortak kademe eklentileri: bariyer+ışık, kum torbası, çevre duvarı+kapı, güneş paneli+jeneratör, depo+haberleşme, zırh+taret, altın çerçeve+plaket.
218	- 25 `Mil_*` materyal (`MilitaryMaterials`); menü: Generate Military Materials / Generate Military Models / Rebuild Military Models (Generated Parts Only) — idempotent.
219	### Doğrulama (ölçüldü)
220	Derleme 0 hata; EditMode 124/124 (108 + 16 yeni kademe testi); PlayMode 9/9; Scene'de 7 binanın tamamı görsel olarak incelendi (kademe 1 görünür); collider ve BuildingSelectable bilgileri aynı.
221	### Açık / dürüst notlar
222	- Kademe 2–7'nin Play'de görsel doğrulaması ve oyun içi (Game view, 1080x1920) ekran görüntüleri sonraki adımda.
223	- Dikey kare/üçgen sayısı ve FPS ölçülmedi; LOD henüz yok (02.63 Generate LOD Models).
224	- Modeller primitif birleşimidir; gerçek sanatçı modeli değildir (PHASE 09).
225	
226	
227	## Oturum 6 — PHASE 02.5, Grup 4–6: HUD, bina UI, kamera, grafik ayarları, LOD, QA (02.56 / 02.58–02.65)
228	### Yapılanlar
229	- Premium HUD (`PremiumHudGenerator`, SerializedObject ile kalıcı yama): 34 prosedürel SDF ikon (`Resources/Icons`), kaynak sayaçları ikonlu, avatar+çerçeve+seviye rozeti, VIP, sağ üstte dişli (eski Kaydet düğmesi → Ayarlar), alt gezinme ve yan menü ikonları, kilit ikonu, inşaat zamanlayıcı hapı + sayaç balonu (`HudStatusView`).
230	- Ayarlar paneli (`SettingsPanel`): DÜŞÜK/ORTA/YÜKSEK (PlayerPrefs `deadzone.graphics.quality`), dil, "Şimdi Kaydet"; FPS hedefleri "cihazda ölçülmedi" notuyla.
231	- Grafik: URP_Low/Medium/High, `GraphicsSettingsService`, `GraphicsProfileSet`, ışık donanımı (Setup Lighting Profiles). Işık/probe bake YAPILMADI.
232	- Bina UI v3: büyük canlı önizleme (`BuildingPreview`, RenderTexture 384², 15 FPS, yalnız seçiliyken), mevcut/sonraki karşılaştırma, küçük seviye rozeti (`BuildingWorldLabel`: kademe rengi, inşaatta ince ilerleme + süre), inşaat sırasında Hızlandır onayı.
233	- Kamera: başlangıç zoom 26, maks 40, atalet, seçimde odaklanma (`focusOnSelect`).
234	- LOD: `Generate LOD Models` (LOD1 kutu vekili %2 ekran yüksekliğinde; pratikte nadiren devreye girer). `Generate Performance Report` statik analiz üretir (cihaz ölçümü değil).
235	### Bulunan/çözülen hatalar
236	- Önizleme boş kare: kamera, modelin pivotunun kardeşi değil AYNI nesnedeydi → model kamerayla birlikte kayıyordu. Kamera ayrı alt nesneye alındı (PlayMode regresyon testi var). Ayrıca sahne örneği statik batch'li olduğundan klonlama prefab varlığından yapılır.
237	- HUD sayaç ikonları play sonrası düz renge dönüyordu (prefab-instance değişikliği kaydedilmiyordu) → `SerializedObject` ile yazım.
238	### Doğrulama (ölçüldü)
239	Derleme 0 hata; EditMode 140/140; PlayMode 14/14 (+1 isteğe bağlı ekran görüntüsü testi); Validate Graphics OK; Play'de ayarlar paneli (3 kalite, dil, kaydet), önizleme ve inşaat rozeti görüldü; 8 dikey ekran görüntüsü 1080x1920 → `Docs/Screenshots/Phase025/` (01_base_overview … 08_high_mode).
240	### Açık / dürüst notlar
241	- Gerçek cihaz FPS/RAM/ısınma ÖLÇÜLMEDİ; hedefler (30/45/60) yalnız hedef. Statik rapor: 191.676 üçgen (LOD0, tüm katmanlar; Yüksek bütçesi ≤400 bin), 593 aktif MeshRenderer, 51 materyal; Low profili için üçgen bütçesi (≤150 bin) kamera kırpması olmadan aşılmış görünür — cihaz ölçümü şart.
242	- "Önce/sonra" karşılaştırması: Faz 02 görüntüsü kayıtlı olmadığından üretilmedi.
243	- Bina bilgi panelinde karşılaştırma ile maliyet arasında boş bir şerit var (kozmetik).
244	
245	## PHASE 03.4 — Kahraman alımı ve yıldız sistemi (v0.3.4)
246	
247	- Konfigürasyon tabanlı ücretsiz bilet, günlük ödül, altı kahraman ve parçayla açma mevcut envantere bağlandı.
248	- Yıldız geliştirme savaş gücüne yansır. Aktif ve pasif yetenek gelişimi kayıt altına alınır.
249	- Save V6 eski ilerlemeyi korur. 219 EditMode ve 34 PlayMode testi geçti.
250	- Windows oyuncu derlemesi başarılı. BuildReport 127.592.728 bayt, 0 hata. Android kurulu boyutu ölçülmedi.
251	
252	## 2026-11-27 — PHASE 03.4 doğrulama oturumu
253	
254	- Codex'ten kalan yarım 03.4 işi bulunmadı; alım, yıldız ve yetenek sistemleri `2b43e92` içinde tamam.
255	- EditMode 219/219 geçti.
256	- PlayMode 35 testten 33 geçti, 1 atlandı, 1 BAŞARISIZ: `CommanderPackPlayModeTests.AllCommandersAnimateThroughEveryState` (marcus/Idle "pose did not animate"). Commit'lenmemiş izlenen değişiklikler geçici kaldırılınca da aynı hata sürdü; neden henüz bulunmadı. Test gevşetilmedi.
257	- Yeni özellik eklenmedi. PHASE 04.1 başlatılmadı.
258	
259	- Düzeltme: `AllCommandersAnimateThroughEveryState` kök neden = kameraya görünmeyen Animator `CullUpdateTransforms` ile pozu güncellemiyordu; test örneğinde `AlwaysAnimate` ayarlandı. PlayMode 34/34 geçti.
260	
261	## PHASE 04.1 — Birlikler ve eğitim (v0.4.1)
262	- `Scripts/Troops`: TroopCatalog (160 tanım, formülle üretilir), TroopService (eğitim, iptal, hızlandırma, terfi, güç). Save V7. Loc.Troops.cs TR/EN.
263	- EditMode 236/236. Android/cihaz ölçümü yok. UI paneli sonraki adım.
264	
265	## PHASE 04.2–04.4 — Takım, zombi, savaş (v0.4.4)
266	- `Scripts/Combat`: SquadService, ZombieCatalog/ZombieBrain, CombatEngine, HospitalService, BattleService (bölümler + üs savunma). Save V8, Loc.Combat. EditMode 267/267. UI ve sahne bağlantısı bekliyor; cihaz ölçümü yok.
267	
268	- PHASE 04 UI: `MilitaryPanel` (4 sekme) + FeatureRouter açıldı; PlayMode 36/36, EditMode 267/267. Görsel ekran doğrulaması yapılmadı.
269	
270	## PHASE 05 — Dünya, radar, araştırma (v0.5.0)
271	- `Scripts/World`: WorldMap, MarchService, RadarService, ResearchService; MilitaryPanel 4 yeni sekme. Save V9. EditMode 290/290, PlayMode 37/37. Görsel/cihaz doğrulaması yok.
272	
273	## PHASE 06 — Görevler, etkinlikler, takvim, profil (v0.6.0)
274	- `Scripts/Progress`: GameStats, ProgressTracker, QuestService, DailyRewardService, EventService (Events.json), ProfileService; MilitaryPanel 5 yeni sekme; Save V10.
275	- Windows playtest build aracı (WindowsBuildTools, build_windows.ps1, VersionOverlay). EditMode 325/325, PlayMode 38/38.
276	
277	## PHASE 07 — VIP, mağaza, savaş bileti (v0.7.0)
278	- `Scripts/Shop`: VipService, ShopCatalog (22 ürün), PurchaseService + MockPurchaseProvider, BattlePassService; Save V11. Gerçek IAP yok (kullanıcı onayı gerekir). EditMode 361/361, PlayMode 39/39.
279	- Tasarım kararları: STRATEGIC_EXPANSION.md (Stratejik Genişleme V2).
280	
281	## PHASE 05.5 — Gelişmiş İlerleme (v0.7.5)
282	- `HeadquartersRules` (dinamik HQ gereksinimleri, mevcut kayıt/asset değişmez), T1–T10 açma tablosu, 30 teknolojili araştırma kataloğu (10 kategori, eski 12 kimlik korundu) ve `ResearchEffects`; etkiler Game.Bind'de ekonomi/savaş/etkinlik sistemlerine bağlandı.
283	- Kilitlenme yok: simülasyon testi tüm işlevsel binaların azami seviyeye ulaşabildiğini doğrular. EditMode 379/379, PlayMode 39/39.
284	
285	- Windows playtest v0.7.5 üretildi (217 MB, Builds/Windows/Playtest/DEADZONE.exe). Not: kullanıcının Unity oturumu ProjectSettings'i eski sürüme (0.7.0) çevirmişti; geri alındı. Kullanıcı oturumunun Packages/manifest.json (unity-mcp paketi) ve Settings değişikliklerine dokunulmadı, commit'lenmedi. 1eb06bd içindeki MilitaryPanel satır sonu hatası 490901e ile düzeltildi.
286	
287	## PHASE 06-Etkinlikler (v0.8.0)
288	- `ArmsRaceService` (+ArmsRace.json), `RedAlertService` (+Events.json red_alert; BattleService.FightCustom savunma kipi), radar tabloları `RadarTables.json`. Arayüz: Etkinlikler sekmesinde Arms Race ve Red Alert. EditMode 393/393, PlayMode 39/39.
289	
290	## PHASE 08 — İttifak (SIMULATED, v0.9.0)
291	- `Scripts/Alliance`: AllianceService (R1–R5, aid, teknoloji/bağış, mağaza, rally, garnizon, takviye, Titan Hunt, rekabet) + MilitaryPanel İttifak sekmesi. Diğer üyeler saate bağlı deterministik simülasyon; ekranda ve kodda `IsSimulated` etiketi. Save V12. EditMode 429/429, PlayMode 40/40.
292	- Sunucu otoritesi olmadan tamamlanmış sayılmaz.
293	
294	## PHASE 08.5 — Bölge Kontrolü (SIMULATED, v0.9.5)
295	- `TerritoryService`: 12 bölge, işgal, ileri üs, garnizon, rakip baskını, puan/haftalık ödül; İttifak sekmesinde Bölge bölümü. Save V13. EditMode 451/451, PlayMode 40/40. Sunucu yok.
296	
297	## PHASE 11 — Sezonluk Fetih (SIMULATED, v0.10.0)
298	- `Scripts/Season/SeasonalService`: Black Cargo konvoyları, haftalık cephe, karantina avı, sezon mağazası/kilometre taşı, simüle sunucu sıralaması; Sezon sekmesi. Save V14. EditMode 475/475, PlayMode 41/41. Sunucu yok; sezon geçişi kalıcı ilerlemeyi korur (test).
299	
300	- Windows playtest v0.10.0 derlendi (Builds/Windows/_Staging); oyun açık olduğu için Playtest klasörüne alınamadı (önceki v0.9.5 yerinde). Oyun kapanınca `build_windows.ps1` bekleyen sürümü kurar.
301	
302	## PHASE 09/10 — ses, performans, yerelleştirme, ekonomi (v0.11.0)
303	- AudioDirector/ProceduralAudio (yer tutucu), Ultra + FPS seçeneği, ObjectPool, PerformanceProbe (+PC ölçümü), LanguagePack, LiveDataValidator, EconomyReport/ECONOMY_TABLES.md, ASSET_LIST.md, sekme kırmızı noktaları. EditMode 506/506, PlayMode 41/41.
304	
305	## AI toolchain + hedef ipucu (v0.12.0)
306	- Serena/Context7/Unity plugin/Unity MCP kuruldu ve doğrulandı; `.claude/` yapılandırıldı; yeni oyuncu hedef ipucu; panel açıkken PC ölçümü (hepsi ~60 FPS).
307	
308	## v0.12.1 — Planlı binalar işlevsel (2026-11-27)
309	- Odun Kesimhanesi, Petrol Rafinerisi, Altın Madeni, Radar, Tank Fabrikası, Hava Üssü, Savunma Kulesi ve Duvarı artık Functional: prefab (_PH), başlangıç üssü ve Base sahnesi (Phase026Setup, idempotent; Tools > DEADZONE > Activate Functional Buildings).
310	- Odun/yakıt/altın üreticileri açılış HQ ≤ 2; radar/tank/hava artık kullanılabilir. Testler: EditMode 526/526, PlayMode 42/42 (+1 isteğe bağlı). Windows build v0.12.1.
311	
312	## Grafik uretim hatti (2026-11-27)
313	Blender 5.3 + Blender MCP dogrulandi (guvenli soket testi). ART_PRODUCTION_PIPELINE.md; Tools/Blender (inspect/LOD/clean/export), ArtValidator + ArtImportPostprocessor, Humanoid_Shared controller, Marcus_Proto (Humanoid, serseri Icosphere temizlendi), CharacterPreview sahnesi, mobil VFX, PBR materyal araci. Kalite: prototip teknik olarak calisiyor, gorsel kalite dusuk -> toplu uretim baslatilmadi. Meshy entegre edilmedi, kredi harcanmadi.
314	
315	## PHASE 09.5 kalite örneği (2026-11-27, v0.12.2)
316	HQ_Q, Marcus_Q, Tile_Q (Blender, pişirilmiş tek atlas), QualitySample sahnesi + kontrolcü, önce/sonra ekran görüntüleri, ArtValidator genişletildi (Icosphere uyarısı), testler: EditMode 530/530, PlayMode 44/44 (+1 isteğe bağlı). PC ölçümü ~60 FPS; mobil ölçülmedi. Oyun prefab/sahneleri değişmedi; onay bekleniyor.
317	
318	## ⏱ Uzun oturum (10 saat, yerel) — başlangıç 2026-11-27 20:55 (+03:00) · en geç bitiş 2026-11-28 06:55 · son 30 dk (06:25) test/Windows build/rapor
319	Öncelik: 05.08+02.11 yakıt seferi + Konvoy Garajı → 04.3.4 üs tehdidi → 02.12 Hurda Atölyesi → 04.4.6 savaş raporu → 09.17 / 01.8 / arayüz. Başkasının yarım işi (Komutan Profili: HudController, Loc.Progress, CommanderProfilePanel*, CommanderProfilePlayModeTests) korunuyor, commit edilmiyor.
320	
321	## UNITY PROFESSIONAL TOOLKIT V1.0 (2026-11-28)
322	Resmî Unity paketleri manifest'e eklendi (ProBuilder, AI Navigation, Rigging, Addressables, Memory Profiler, Cinemachine, Terrain Tools). UnityToolkitTests ile paket başına küçük işlev testi; EditMode 589/589, PlayMode 52/52 (+1 isteğe bağlı). Entities/DOTS eklenmedi. UNITY_TOOLKIT.md güncellendi. Sahne/prefab ve Addressables profili dokunulmadı.
323	
324	## Dünya haritası 3D yükseltmesi (2026-11-28)
325	- Dünya sekmesindeki 32x32 düz tile ızgarası yerine canlı 3D low-poly diorama: `WorldMapView` (RenderTexture + ortografik izometrik kamera, kaydırma/sıkıştırma/tekerlek/+− yakınlaştırma, dokunarak seçim), `WorldMapTerrain` (yükseklik alanı, 384² prosedürel doku: biyom, gölgeleme, yol, tehdit lekesi, 4x4 sektör ızgarası, savaş sisi), `WorldMapMarkers/Shapes/Materials` (primitiflerden `_PH` işaretçiler, malzeme başına birleştirilmiş mesh).
326	- Eklenenler: zombi sürüleri (sallanan kalabalık + kırmızı kirlenme), mutant patron (mor parıltı), kaynak mücevherleri, radar dönüşü, laboratuvar/işaret feneri parıltısı, sefer rotası ve hareketli nokta, seçim halkası, hafif sis. Eski düz ızgara, 3D kurulamazsa yedek olarak korundu. Oyun mantığı (WorldMap, MarchService, kayıt) değişmedi.
327	- Sınırlar: dokular/modeller yerleşik primitiflerden üretilir, harici varlık yok; "zombi eklentisi" projede bulunamadı, yer tutucu zombi geometrisi `WorldMapMarkers.AddZombie` içinde ve gerçek modelle değiştirilebilir. Android/cihaz ölçümü YOK (masaüstü editör: temel boyama 212 ms, sis yenileme 33 ms, başlangıçta 32 renderer).
328	- Testler: EditMode 595/595 (`WorldMapVisualTests` +6), PlayMode 56/56 (+1 isteğe bağlı) (`WorldMapViewPlayModeTests` +4, panel ekran görüntüleri `Docs/Screenshots/worldmap3d/`).
329	
330	## Dünya haritası: tam ekran arayüz, animasyonlu modeller, harita paketi (2026-11-28)
331	- Neden gri harita: oyun derlemesinde çalışma zamanında üretilen URP/Lit malzemeler `_SURFACE_TYPE_TRANSPARENT` ve `_EMISSION` varyantlarını kaybediyordu; saydam sis opak çiziliyor ve haritayı kaplıyordu (editörde sorun yok). Çözüm: `Resources/WorldMapPack/*.mat` (39 malzeme, `Tools/DEADZONE/Setup World Map Pack`, eksikse editör açılışında da otomatik) + güvenilmezse sisi atlama (`WorldMapMaterials.Mist`).
332	- Dünya sekmesi artık tam ekran (`WorldMapScreen`): her konumun üstünde seviye rozeti ve isim etiketi (yakınlaşınca), üst çubuk (Seferler / kapat), yakınlaştırma +/−, Üs düğmesi (üs → dış görünüm), katlanabilir alt panel (tür sekmeleri, en yakın 4 kart, en az seviye kaydırıcısı, "Ara" = sıradaki eşleşmeye yakın plan), seçili konum kartı ve "Ordu Gönder". Oyun mantığı değişmedi.
333	- Animasyonlu modeller: sallanan ağaçlar, sallanan petrol pompası + alev, çömelmiş zombiler (parlayan gözler), arazi dağılımı (ağaç/kaya). Hepsi koddan üretilmiş `_PH` geometri; gerçek sanatçı modeli DEĞİL.
334	- Testler: EditMode 599/599, PlayMode 56/56 (Test Runner sayıları görünümler arasında 56-58 oynadı; ilk EditMode koşusunda 1 test kırmızıydı, derleme yarışından sonra tekrar koşuda hepsi yeşil; kırmızı testin adı yakalanamadı). Cihaz/Android ölçümü YOK.
335	- Kullanıcının yüklediği varlık: Jermesa Studio "Mountain Terrain, Rocks and Tree" (ücretsiz, Asset Store) `Assets/Mountain Terrain rocks and tree/` altına alındı; gerçekçi PBR/Standard malzemeli, düşük-poli haritaya uymadığı ve ağır dokular (4K) taşıdığı için henüz haritada KULLANILMADI.
336	
337	## Teknoloji ekranı (altıgen ağ), Komuta Merkezi sadeleştirme, araştırma çipi (2026-11-28)
338	
339	- **Teknoloji ekranı** (`TechTreeScreen`, `HexArt`): Araştırma sekmesi artık tam ekran bal peteği; 10 kategori altıgeni (yüzde, kilit, çalışan araştırmada altın hale + "1" rozeti), kategoriye dokununca teknoloji kartları (seviye noktaları, bonus, maliyet, süre, engel nedeni, "Araştır"), altta çalışan araştırma (süre, ilerleme, elmasla bitir, iptal), laboratuvar seviyesi ve araştırma gücü, sağ üstte "Güçlendirme Bilgileri" (aktif bonus dökümü). Kurallar `ResearchService`'te kalır; ekran sadece gösterir ve düğmeleri iletir.
340	- **Komuta Merkezi**: 19 düğmelik ızgara yerine iki kademeli gezinme (Ordu / Dünya / Gelişim / Hesap + seçili grubun sekmeleri); seçili sekme okunur renkte; bekleyen ödül noktası grup düzeyinde de görünür.
341	- **Üs ekranı**: sol HUD sütununun altında çalışan araştırma çipi (`HudQueueChip`, süre + ilerleme, dokununca Teknoloji); sahne dosyasına dokunulmadı.
342	- Görseller kodla üretilmiş yer tutucudur (`_PH`); nihai sanat için ressam varlığı gerekir. Cihazda ölçüm yapılmadı.
343	- Test: EditMode 599/599 (ilk koşuda 1 başarısız, sonraki iki koşuda 0; sebep belirlenemedi), PlayMode 56 geçti / 1 atlandı. Yeni ekranlar için otomatik test yazılmadı; elle Play'de doğrulandı.
344	- **Teknoloji ağacı görünümü**: kategoriye girince liste yerine ağaç (kademe satırları, bağlantı çizgileri, altıgen düğümler, "Maksimum" / n/5 etiketi, kilit, çalışan araştırmada hale); düğüme dokununca alt panel (etki, maliyet, süre, engel, Araştır). Başka kategoriden ön koşul kısa çizgiyle gösterilir.
345	- **Güç kazanımı efekti** (`PowerGainEffect`): savaş gücü artınca (araştırma bitti, birlik eğitildi, bina yükseldi) halka darbesi, kıvılcımlar ve sayan "+N" bandı; en üst katmanda, girişi engellemez. Araştırma için başlık ayrı ("Araştırma Tamamlandı · Güç"). Play'de 150 güçle doğrulandı.
346	
347	## PHASE 06.3 — Canlı etkinlik planı (2026-11-28)
348	
349	- **Veri**: `Resources/LiveOps.json` (lansman günü, 30 gün, 4 bölge, haftalık bakım penceresi). Doğrulayıcı `LiveDataValidator.ValidateLiveOps` (menü: Validate Live Data) ve test.
350	- **Kod**: `LiveOpsPlan` (etkinlik koşuları, bakım aralıkları, telafi süresi, lansman ayı planı, kural kontrolü, bölge saatleri), `LocaleFormat` (cihaz kültüründen bağımsız tarih, saat, sayı, para: TR `15:00` / EN `3:00 PM`, `1.234.567` / `1,234,567`, `₺49,99` / `$4.99`).
351	- **Arayüz**: Takvim artık cihazın saat diliminde gösterir ("UTC+3" etiketi), sonraki bakımı ve bakımla çakışan etkinlikleri belirtir. Etkinlik listesindeki tarihler de aynı biçimleyiciyi kullanır.
352	- **Belge**: `LIVE_OPS_PLAN.md` (hedef, 30 günlük takvim, puan/ödül/tekrar, bölge saatleri, bakım senaryoları, kontrol listesi).
353	- **Test**: `LiveOpsPlanTests` 11 test. EditMode toplam 611/611 geçti. Plan her gün ≥ 2 etkinlik, bakımda başlangıç yok, 15 Kırmızı Alarm, 5 bakım günü; plan koşuları `EventService.GetCalendar` ile aynı.
354	- **Sınır**: çevrimdışı simülasyon. Telafi kuralı hesaplanır ve test edilir ama `EventService` bitişi henüz uzatmaz (sunucu kararı bekliyor). `launchUtc` yer tutucu (2026-12-07). Bölge dağılımı betada ölçülecek.
355	- **Bulunan hatalar**: (1) `LocaleFormat` ilk yazımda "€" kullandı; arayüz yazı tipinde yok, `UiGlyphTests` yakaladı; EUR artık "1.234,50 EUR" yazılıyor. (2) Önceki oturumdan: harita paketindeki `terrain.mat` kaydedilmiş dosyada `_EMISSION` anahtarı yoktu (varsayılan "emisyon siyah" bayrağı, URP içe aktarmada anahtarı siliyor). `WorldMapPackTests.PackMist_IsTransparent_AndTerrainIsEmissive` bu yüzden bazı koşularda kırmızıydı; "sebep belirlenemedi" notu bu idi. `WorldMapMaterials.TerrainBase` bayrağı `RealtimeEmissive` yapıyor, paket yeniden üretildi (Tools > DEADZONE > Rebuild World Map Pack), anahtar kayıtlı.
356	
357	## PHASE 06.4 — Posta ve bildirimler (2026-11-28)
358	
359	- **Posta** (`MailService`, Hesap > Posta sekmesi): süreli mesaj, ödülün bir kez alınması, alınmamış ödüllü postanın silinememesi, 50'lik kutu sınırı, gönderen anahtarıyla tekrar gönderim kuralı, otomatik postalar (hoş geldin, etkinlik ödülü hatırlatması, bakım duyurusu). Kayıt: `ProgressSaveData.mail`; eski kayıt boş alanla açılır.
360	- **Bildirim** (`NotificationPlanner`, `NotificationSources`, `NotificationService`): anahtar + izin, 8 kategori, sessiz saatler (gece yarısını aşar, cihaz saat dilimi, sona erteleme), tekrar gönderim, günlük 5 sınırı, iptal edilen işin bildiriminin geri çekilmesi. Ayarlar ekranı Posta sekmesinin altında. Belge: `MAIL_AND_NOTIFICATIONS.md`.
361	- **Test**: `MailAndNotificationTests` 29 test; EditMode toplam 640/640 geçti. PlayMode bu oturumda tekrar koşulmadı.
362	- **Bulunan hata**: `MailService.Sync` ilk çağrıda çalışmıyordu (`long.MinValue` çıkarma taşması); `Sync_IsThrottled` testi yakaladı, düzeltildi. Ayrıca arayüz yazı tipinde "●" yok (`UiGlyphTests` kuralı), okunmamış işareti "!" ile gösteriliyor.
363	- **Sınır**: gerçek telefon bildirimi YOK; yalnızca kural/planlama ve `NullNotificationScheduler`. Mobile Notifications paketi, izin istemi ve cihaz denemesi yapılmadı. Sunucudan posta yok. Ekran yalnızca masaüstü editörde değerlendirildi.
364	
365	## PHASE 06.5 — Oyuncu rehberi (2026-11-28)
366	
367	- **Servis** (`GuideService`, `GuideCatalog`): 7 adımlık atlanabilir eğitim (sayaçla kendiliğinden ilerler, kaldığı yerden sürer, Yardım'dan yeniden izlenir; tecrübeli kayıt sormadan tamamlandı sayılır), 7 bağlamsal ipucu (eğitimde yok, bir kez, 180 sn arayla, günde 3, koşul bitince geri çekilir, kapatılabilir), geri dönen oyuncu özeti (3+ gün, günde bir). Kayıt: `ProgressSaveData.guide`; eski kayıt varsayılanla açılır.
368	- **Arayüz**: Hesap > **Yardım** sekmesi (`MilitaryPanel.Help`), kendi katmanında `GuideOverlay` (koç kartı / ince şerit / ipucu kartı / "Tekrar hoş geldin" ekranı). Metinler `Loc.LiveOps` içinde TR/EN (+79 anahtar). Belge: `PLAYER_GUIDE.md`.
369	- **Test**: `GuideServiceTests` 24 test; EditMode toplam 664/664 geçti. PlayMode bu oturumda tekrar koşulmadı.
370	- **Bulunan hatalar**: (1) Testlerde sınıf örneği paylaşıldığı için bir testin açtığı ipucu koşulları sonrakine sızdı (3 test kırmızı); SetUp'ta sıfırlandı, test gevşetilmedi. (2) Play'de: ipucu ana menüde görünüyordu, Yardım düğmesi paneli kapatınca tıklama alttaki binaya geçiyordu, koç kartı bina penceresinin Geliştir düğmesini örtüyordu; üçü de düzeltildi (sahne sınırı + test, özet panelin üstünde, bina seçiliyken saklanma).
371	- **Sınır**: yalnızca masaüstü editörde gözle doğrulandı; dokunulacak yeri vurgulayan ok/spotlight yok; ölçüm kancası (`Report`) boş, toplama 06.6'da; eğitim metinleri taslak, EN metinler anadili konuşan biri tarafından okunmadı.
372	
373	## PHASE 06.6 — Ölçüm (2026-11-28)
374	
375	- **Servis** (`AnalyticsService`, `AnalyticsCatalog`, `JsonlFileSink`, `RetentionMath`): 29 olaylık sabit liste (listede olmayan ad kaydedilmez). Eğitim adımları ve bitişi, ilk bina/eğitim/savaş/araştırma/sefer gibi "ilk kez" anları (ilk bina yükseltme, ilk birlik eğitimi, ilk savaş zaferi, ilk araştırma, ilk sefer; kurulumdan kaç dakika sonra), D1/D7/D30 dönüşü (kurulum gününden tam N UTC günü sonra), etkinlik hunisi (görüldü, başladı, kilometre taşına ulaştı, ödül alındı; bırakma noktası: hiç başlamadı / taş yok / ödül alınmadan pencere kapandı). Kuyruk 200 ile sınırlı, 50'lik paket, 20 olay ya da 60 sn'de gönderim. Kayıt: `ProgressSaveData.analytics`; eski kayıt boş alanla açılır.
376	- **Gizlilik**: onay cihazda tutulur (`AnalyticsDevice`), varsayılan "sorulmadı" ve bu durumda hiçbir şey kaydedilmez. Reddetme/geri çekme gönderilmemiş kuyruğu siler. Onaydan önce yapılmış işler sonradan raporlanmaz. İlk açılışta onay kartı (`GuideOverlay`), Hesap > Yardım > "Anonim ölçüm" satırında açma/kapama ve sayaçlar. Ad, konum, cihaz kimliği yok.
377	- **Çıktı**: şimdilik yalnızca yerel dosya (`analytics/events.jsonl`, 512 KB'ta döner). Sunucu yok.
378	- **Plan**: `ANALYTICS_PLAN.md` (olay tabloları, huniler, D1/D7/D30 tanımı klasik/kayan, sektör ölçütleri, beta öncesi hedefler, kohort büyüklükleri, beta kontrol listesi). Hedefler (en az D1 %30, D7 %10, D30 %4) bir ÖNERİDİR; ürün sahibi onayı bekliyor.
379	- **Test**: `AnalyticsServiceTests` 30 test; EditMode toplam 694/694, PlayMode 56/56 geçti (1 test elle çalıştırılan ekran görüntüsü aracı, koşulmuyor). Plan belgesinin her katalog olayını içerdiğini ayrıca bir test denetliyor.
380	- **Bulunan hata**: `JsonlFileSink_ReportsFailureInsteadOfThrowing` ilk yazımda geçersiz karakterli yol kuruyordu; `Path.Combine` sink'e varmadan atıyordu (test hatası, üretim kodu doğruydu). Dosyanın altında klasör açılamayan gerçek bir yazma hatası üretecek biçimde yeniden yazıldı, beklenen sonuç (false döner, atmaz) değişmedi.
381	- **Play doğrulaması**: onay kartı ilk açılışta çıkıyor, Kabul sonrası olaylar dosyaya gidiyor (Yardım'da "Kaydedilen" 9, sonraki oturumda 11), Kapat "Kapalı" gösteriyor, yeniden Aç çalışıyor (aynı noktaya art arda tık bir kez işlemedi, fare oynatılınca çalıştı; otomasyon etkisi sanılıyor).
382	- **Sınır**: dosyanın içeriği gerçek `persistentDataPath` altında okunmadı (yazmanın başarılı olduğunu sayaç gösteriyor, dosya biçimini birim testleri denetliyor); sunucu ve kişisel veri yönetimi yok; onay kartı metni taslak, hukuki metin değil; EN metinler anadili konuşan biri tarafından okunmadı; hedef rakamlar ürün onayı bekliyor.
383	
384	## 08.01 Sunucu kararı (2026-11-28)
385	- **Seçim**: `00_DASHBOARD.md` öncelik tablosunda 09.5 ürün sahibi onayı, 06.6 zaten `c84bf4a` ile kodlanmış, 10.6.3 Android ortamı eksik olduğu için uygulanabilir sıradaki iş 08.01 oldu.
386	- **Teslim**: `SERVER_DECISION.md` (karar belgesi, kod yok). Önerilen: Nakama kendi barındırma (hazır ittifak/sıralama/sohbet, veri bizde, kilitlenme düşük); alternatif: ASP.NET Core + PostgreSQL ile paylaşılan C# kural kütüphanesi. Savaş motoru (`CombatEngine`, 359 satır) TypeScript'e taşınırsa kural sapması riski altın test vektörleriyle azaltılır. Teknik iddialar Nakama ve Unity Gaming Services resmî belgeleriyle (Context7) kontrol edildi.
387	- **Bulgu**: 32×32 dünya ortak çok oyunculu için yetmez, `05.04` ile birlikte planlanmalı (belgede D4).
388	- **Sınır**: maliyetler varsayım, teklif/fiyat doğrulanmadı; hiçbir hizmet kurulmadı, hesap açılmadı, harcama yok; kararlar ürün sahibinde.
389	- **Belge onarımı**: önceki oturumlarımda `AI_TOOLCHAIN.md`, `ASSET_REGISTER.md` ve `TASK_STATUS.md` yazılırken her satırın başına okuma aracının satır numarası (`12	`) yanlışlıkla işlenmişti (`b829949` içinde). Üç dosyadan önekler temizlendi, içerik değişmedi.
390	- **Test**: kod değişmedi, test koşulmadı (son kayıtlı EditMode 664/664, PlayMode 56/56).
391	
392	## 05.05 Sefer kontrolü (2026-11-28)
393	- **Doğrulama**: `MarchService` için 8 yeni test (`MarchControlTests`), hepsi ilk koşuda mantığı onayladı; oyun kodunda hata bulunmadı. Test yazarken iki varsayımım yanlıştı (gather seferinin `returnUtc` değeri işe başlayınca yeniden hesaplanır); testler düzeltildi, gevşetilmedi.
394	- **Hata (kendi kodum)**: 3D haritada geri çağrılan bir seferin noktası dönüş yolunda yanlış konumdan başlıyordu (`MarchService.Recall` yalnız `returnUtc` ve fazı değiştirir). `WorldMapView.MarchProgress` kaydedilmiş veriden dönüş noktasını çıkarıp doğru konumdan yürütür; 4 durum testle sabitlendi.
395	- **Test**: EditMode 702/702 (Unity MCP ile açık Editor'de; Editor açıkken toplu mod çalışmaz). PlayMode bu oturumda tekrar koşulmadı.
396	- **Sınır**: rota değişikliği oyunda yok; ağ kopması sunucu gelince (08.04); cihaz testi 05.07.
397	
398	## Gece oturumu (2026-11-28, kullanıcı uyurken) — kalite kapısı, doğrulama testleri, belgeler
399	- **01.6/01.7**: `Tools/qa_all.ps1` (temiz klon, PASS/FAIL/BLOCKED, `Reports/qa/` arşivi), `Tools/qa_quick.ps1` (kalıcı klonda hızlı test, açık Editor'e dokunmaz), `ENVIRONMENTS.md`, `env/*.example.env`, `.gitignore` sır kapsamı, `RepoHygieneTests`. **Temiz klon ilk koşuda gerçek bir hatayı yakaladı**: `cb963ad` Game.cs'te `FuelRunService.IsMutating` kullanıyordu ama FuelRunService.cs değişikliği commit dışı kalmıştı, HEAD derlenmiyordu. Commit edildi; ikinci koşu PASS (EditMode 702/702, PlayMode 55 + 1 atlanan).
400	- **Doğrulama testleri** (hepsi geçti, oyun kodunda hata bulunmadı): `MarchControlTests` (05.05, 8), `LargeBattleTests` (04.4.4/04.3.3, 11), `RecruitmentFairnessTests` (03.4.3, 5), `MonetizationRulesTests` (07.3, 8), `PrivacyGuardTests` (3), `ThirdPartyNoticesTests` (2). Önceki oturumdan commit edilmemiş `ProgressionSimulationTests` ve `BranchBalanceTests` kayda alındı.
401	- **Belgeler**: `SERVER_DECISION.md` (08.01), `DATA_INVENTORY.md` (10.4.1), `THIRD_PARTY_LICENSES.md` + `Tools/generate_license_table.py` (10.4.4), `MONETIZATION_DESIGN.md` (07.3). OFL bildirimi `Resources/ThirdPartyNotices.txt` ile derlemeye giriyor.
402	- **06.7**: `LocalizationLayoutPlayModeTests`: TR/EN, 1080×1920, 19 sekme + paneller, 5298 görünür metin, 0 taşma; denetçi bilerek taşan metni yakalıyor.
403	- **Bulgular**: (1) elmas paketlerinde hacim bonusu yok, büyük paket çok az daha kötü değer (veri değişmedi, öneri `MONETIZATION_DESIGN.md` M5). (2) Android derleme ortamı yok (`TOOL-006`). (3) PlayMode, Unity MCP ile açık Editor'de başlamadı (derleme hatası + odak); bu yüzden `qa_quick.ps1` yazıldı.
404	- **Olay**: commit zaman damgalarında 14:23 → 23:24 arası 9 saatlik bir boşluk var, planlanan 10 saatlik çalışmanın büyük kısmı yapılamadı. Neden belirlenemedi: masaüstü bilgisayar, AC uyku ayarı "hiçbir zaman" (`powercfg`), olay günlüğünde güç olayı bulunamadı; araç çağrısı beklemesi veya askıya alma olabilir. Kalan süre için en değerli işler yapıldı.
405	- **Sınır**: masaüstü Windows testleri; Android/iOS ölçümü yok. Push yok.
406	
407	- **PC ölçümü (3D harita)**: `-perfprobe 15 -perfscene Base -perftab Map`: 60,0 FPS (vsync), p99 16,67 ms, 188 MB, RX 580 (mobil değil). `PERFORMANCE_BUDGET.md`'ye işlendi.
408	
409	## 05.07 Sefer rotası önizlemesi (2026-11-28)
410	- **Durum kontrolü**: kaynak `0bbc43e`, doğru proje. `WorldMapView` yalnız seçim halkası ve aktif sefer çizgisi çiziyordu; hedef seçilince ordu gönderilmeden rota gösterilmiyordu (tam ekran harita `WorldMapScreen` zaten vardı, yeniden yazılmadı).
411	- **Yapılan**: `WorldMapView.UpdateRoutePreview/RoutePoints` (noktalı rota, tek birleştirilmiş mesh, `routePreview` parıltı malzemesi + harita paketine `routePreview.mat`), `WorldMapScreen` konum kartında "Rota önizlemesi" satırı (mesafe + tek yön süre, salt okunur), TR/EN `world.route.preview/noarmy`, `MilitaryPanel.CurrentSquadArmy()` (ordu gönderme ile ortak, durumu değiştirmez). Önizleme ordu göndermez, kaynak/birlik harcamaz; seçim temizlenince, hedefe sefer gidince kalkar; aktif sefer çizgileri sürer.
412	- **Test**: `RoutePreviewTests` (EditMode 3), `WorldMapRoutePreviewPlayModeTests` (PlayMode 4), mevcut harita ve yerleşim testleri; temiz klonda EditMode 740/740, PlayMode 61 + 1 atlanan. Ekran görüntüsü `Docs/Screenshots/worldmap3d/route_preview.png`.
413	- **Bulunan sorunlar**: (1) `WorldMapPackTests` yeni malzemeyi pakette bulamadı; `Tools > DEADZONE > Setup World Map Pack` ile eklendi. (2) Bir PlayMode koşusunda Unity AI Assistant izleme günlüğü ("Bus validation failed") teste sızıp kırdı; yeniden koşuda geçti (ortam kaynaklı). (3) Yerleşim testi bir koşuda İngilizce Savaş sekmesinde 2 kesilme gördü, yeniden koşuda 0; bekleme 3 → 5 kare yapıldı.
414	- **Sınır**: yalnız Windows masaüstü; dokunmatik kaydırma, iki parmak yakınlaştırma ve mobil FPS cihazda doğrulanmadı.
415	
416	- **Rota önizlemesi, ikinci adım**: `MarchService.EstimateMarch` (salt okunur): gidiş, çalışma, gidiş-dönüş toplamı ve taşınacak yük; `Arrive` ile aynı `GatherSeconds` formülünü kullanır, bu yüzden duyurulan süre ve yük gerçek seferle aynıdır (`MarchControlTests` +3: toplama, savaş, yük sınırı; durum değişmiyor). Konum kartı satırı "Rota N kare · gidiş X · toplam Y · +yük". Test altyapısı: `qa_quick.ps1` çalışma klonunu güncellemeden önce sıfırlar (önceki test çıktıları `git pull`'u engelliyor ve testler eski commit'te koşuyordu); yerleşim testi ölçmeden önce yerleşimi zorlar, rastgele "kesilme" bulguları böylece bitti. Temiz klon: EditMode 743/743, ilgili PlayMode 10/10.
417	
418	## 02.5.6 Azaltılmış hareket (2026-11-29)
419	- `Core/AccessibilitySettings` (PlayerPrefs, cihaza özel, `Changed` olayı, `AmbientTime`), Profil ekranında seçenek (TR/EN), `WorldMapView` ortam animasyonları `AmbientTime` ile durur, `PowerGainEffect` kıvılcım ve halkayı atlar. Kamera, yürüyen ordular ve ilerleme hareketleri etkilenmez.
420	- Test: EditMode 3 + PlayMode 2 (kalabalık durur/oynar, profil düğmesi ayarı değiştirir); temiz klon EditMode 746/746, ilgili PlayMode 4/4, yerleşim denetimi 0 taşma.
421	- Açık: yazı boyutu, kontrast, renk dışı durum göstergeleri, titreşim; cihaz testi.
422	
423	## 02.5.7 Bildirim önceliği (2026-11-29)
424	- Sorun: tek yuvalı toast, aynı anda gelen daha az önemli bir mesajla anında değişiyordu (oyuncunun reddedilen işleminin nedeni "bina tamamlandı" ile siliniyordu). Çözüm: `ToastQueue` (saf durum makinesi) + `ToastView.Show/Warn/Background`. Uyarı kesintiye uğratır, aynı seviye değiştirir, düşük seviye bekler; kesilen arka plan mesajı kuyruğun başına döner; kuyruk 3 ile sınırlı, tekrarlar birleşir.
425	- 32 engel/kilit mesajı `Warn`, inşaat tamamlandı `Background` oldu. `HudController.cs`'teki başkasının commit dışı değişikliklerine dokunulmadı: yalnız 3 satırım HEAD sürümüne uygulanıp dizine alındı.
426	- Test: EditMode 7, PlayMode 1; temiz klon EditMode 753/753, PlayMode 64 + 1 atlanan.
427	
428	## 04.2.2 Takım şablonları (2026-11-29)
429	- `SquadTemplateData` (kayıtta isteğe bağlı liste, sürüm artışı gerekmedi), `SquadService.SaveTemplate/LoadTemplate/GetTemplate` (3 yuva). Yükleme her zaman geçerli takım üretir: sahip olunmayan kahraman atlanır, birlik sayıları stok ve kapasiteye kısılır, rapor (`TemplateLoad`) neyin ayarlandığını söyler. Takım sekmesinde "Takım Şablonları" bölümü (`MilitaryPanel.SquadTemplates.cs`), TR/EN metinler.
430	- Test: EditMode 8 (tam geri yükleme, anlık görüntü, eksik kahraman/birlik, kapasite, boş/geçersiz yuva, harcama yok, kayıt gidiş-dönüş + eski kayıt, savaş grupları aynı) + PlayMode 1 (düğmelerle kaydet, değiştir, yükle); temiz klon EditMode 761/761, ilgili PlayMode 3/3, yerleşim 0 taşma.
431	
432	## 03.1.4 Kahraman dengesi (2026-11-29)
433	- `HeroBalanceTests` (güç merdiveni, nadirlik içi dağılım, büyüme, rol çeşitliliği) ve `HeroCombatBalanceTests` (savaş katkısı: aynı sabit ordu + 9 zombi türü, 5 sabit tohumun ortalaması, kahramanlı ve kahramansız savaş farkı; `SquadService.HeroGroup` gerçek savaşla ortak). Başlangıç/orta/son = Sv.1 1★, Sv.50 3★, Sv.100 5★.
434	- Bulgular: (1) Nyx/Mühendis/Mira aynı yer tutucu istatistikteydi, Mitik Mira güçte Nadir Marcus'tan düşüktü → 3 kahramanın istatistiği ayrıştı. (2) Savaşta Raven ilk savaşta etkisizdi (-7; pasifi 2★ gerektiriyordu, aktifi ise kahraman erken ölünce hiç çalışmıyor), Epik Nyx Efsanevi Viktor/Mühendis'ten, Mitik Mira son seviyede Nadir Marcus'tan zayıf/yakındı.
435	- Ayar (yalnız veri; kimlik, kayıt, portre/animatör korundu): Raven kartal gözü 1★'dan itibaren %12→%20, nokta atışı %250→%600; Nyx müdahale %15→%10, direnç %8→%6; Viktor yağmur %180→%300, zırh %12→%24; Mühendis %18→%32 / %10→%28; Mira %20→%40 / %12→%20. Sonuç (ortalama katkı, Nadir/Epik/Efsanevi/Mitik): orta 173/250/251/496, son 268/279/390/567 (orta seviyede Efsanevi ile Epik arası dar: 251 > 250).
436	- Sınır: ordu bileşimi ve ufuk sabit; bu bir veri/simülasyon kontrolüdür, oynanış hissi veya cihaz ölçümü değildir. Formasyon önayarları (Dengeli/Saldırı/Kale) ve sinerji için ayrı karşılaştırma yapılmadı.
437	- Test: temiz klon EditMode 772/772, PlayMode 65 başarılı + 1 atlanan (88abe78). UnityMCP bu oturumda alan yeniden yüklemesinde bağlantıyı kaybetti; testler `qa_quick` ile koştu.
438	
439	## 03.3.2 / 03.3.3 Ekipman sökme ve kullanım güvenliği, 04.1.2 branş maliyeti (2026-11-29)
440	- `EquipmentService`: `SetLocked`, `DismantleRefund` (önizleme = ödeme), `CanDismantle/Dismantle` (takılı → `InUse`, kilitli → `Locked`, iade depoya sığmıyorsa `StorageFull`; çift çağrı ikinci kez ödemez), `DismantleMany`/`Spare`. İade kuralı `EquipmentConfig`te: rarity çarpanlı sabit hurda (Çelik 30, Altın 5) + harcanan geliştirmelerin %50'si. `EquipmentInstanceData.locked` isteğe bağlı alan; sürüm artışı gerekmedi.
441	- Arayüz: ekipman görünümünde `Kilitle | Sök | Boştakileri Sök` satırı. Önüne bir yerleşim hatası çıktı (satır pencerenin Kapat düğmesine biniyordu); test bunu yakaladı. Hazır prefab'a dokunmadan çalışma anında neden satırı ve eylem satırı yukarı alındı, satır 1080×1920'de pencere içinde. Ekran görüntüsü: dz-qa Reports (repoda tutulmadı).
442	- `BranchCostTests`: branş başına güç/kaynak ve güç/saniye sınırları, kademeler arası tutarlılık, hava birimlerinin hız karşılığı.
443	- Test: EditMode 796/796 (+24), PlayMode 66 + 1 atlanan (+1). UnityMCP kapalı (Editor açık değil); testler `qa_quick` ile koştu.
444	
445	## 04.2.2 Hızlı dizilim, 03.3.2 set bonusu, 04.3.2 zorluk eğrisi, sürüm 0.14.0 (2026-11-29)
446	- `SquadService.AutoAssemble`: önce farklı sınıftan en güçlü kahramanlar (sinerji), sonra güç sırasıyla birlikler kapasiteye kadar; ilk turda bir branş en çok %45, ikinci tur kalanı doldurur. İki kez basmak aynı takımı verir ve "değişiklik yok" der. Kahraman kartında yetenek satırı: yıldız bekleyen yetenek "(*N gerekir)". Önceki hero dengesi çalışmasında yetenekler yıldıza bağlı olduğu için bu bilgi görünür olmalıydı.
447	- Ekipman setleri: `EquipmentDefinition.setId`, `EquipmentConfig.sets` (Devriye: 2p +10 sav +100 sağ, 4p +15 sld +15 sav +4 lid; Keşif: 2p +20 sld +4 lid, 4p +40 sld +250 sağ +10 lid). `SumStats` set adımlarını ekler, `Preview` aynı yoldan geçtiği için önizleme ile gerçek sonuç eşit. `EquipmentDatabase.Validate` bilinmeyen set ve ulaşılamayan üst adım için uyarır.
448	- Hata düzeltmesi: ekipman güvenlik düğmeleri panel kapanıp açılınca dinleyicisini kaybediyordu (`OnDisable` kaldırıyor, `EnsureSafetyButtons` yalnız ilk seferde bağlıyordu). Her açılışta bir kez bağlanıyor, PlayMode testi ekledi.
449	- `StageDifficultyTests`: ilk sürümde benzetimden gelen adım oranları tam sayı birlik sayımından dolayı sahte "uçurum" gösterdi (1→2 birlik = 2×). Kural düz tehdit ölçüsüne taşındı, benzetim yalnız eğilim ve patron aralığı için kullanılıyor. Kural gevşetilmedi: yeni düşman türü girişi (Runner 2, Zırhlı 4, Alfa 10) dışında 1,6× sınırı korunuyor.
450	- Sürüm 0.14.0: temiz klonda (`dz-qa`, kaynak 85dd40a) Windows Playtest derlendi, 233 MB, 790 sn; `Builds/Windows/Playtest` yerine kondu (önceki sürüm sürdürüldü, çalışan oyun yoktu), başsız 20 sn açılış hatasız. Başka bir aracın aynı klonda test koşusu derlemeyi bir kez engelledi; bekleyip tekrar denendi. Test: EditMode 822/822, PlayMode 68 + 1 atlanan.
451	
452	## 03.1.4/04.2.2 Formasyon önayarları, konum ipuçları; 05.5.4 yükseltme yolları (2026-11-29)
453	- Bulgu: `FormationPresetBalanceTests` ölçümünde Saldırı (+%10 sld/−%10 sav) her savaşta Dengeli'den iyi, Kale (−%10 sld/+%10 sav) hiçbirinde iyi değildi; fark ~%1 idi çünkü savunma çarpanı (100/(100+sav)) küçük birlik savunmalarında etkisiz. Sağlık çarpanı ekleyip taramayla 12 aday değerlendirildi; seçilen L: Saldırı 1,20/0,90/0,85, Kale 0,90/1,15/1,08 (saldırı/savunma/sağlık). Sağlık çarpanı `ScaleHealth` ile kahraman ve birlik gruplarına işlenir. `CombatTests`teki Saldırı ×1,10 sabiti kuralı veriden okuyacak şekilde güncellendi (kural: Saldırı saldırıyı artırır).
454	- `FormationAdvisor`: saf kural sınıfı + `SquadService.Advice()`; `HeroRow` kahraman satırı kuralı tek yerde.
455	- `UpgradePathTests`: bina verisinde döngü/kilitlenme yok, depo kendini yükseltebilir, depo tavanı en pahalı yükseltmenin üstünde.
456	- Test: EditMode 847/847, PlayMode 68 + 1 atlanan (798fc18). Birlikte çalışan başka araç aynı QA klonunu kullandığı için derleme/test çakışmaları oldu; ayrı klon `dz-qa-claude` kuruldu (qa_quick `-Work`).
457	- Sürüm 0.15.0: ayrı klonda (`dz-qa-claude`, kaynak 66a7695) Windows Playtest derlendi (233 MB, 768 sn), `Builds/Windows/Playtest` yerine kondu, 20 sn başsız açılış hatasız. Renk dışı maliyet göstergesi (kahraman/ekipman ekranı) eklendi.
458	- 06.7 sayı biçimi: `LocaleFormat.Decimal/Percent` eklendi. Cihaz kültürüne bağlı biçimlendirme 7 yerde bulundu (yetenek değerleri, beceri etkisi, sürpriz: kahraman çekilişi olasılık yüzdeleri "P2", yakıt aracı hızı, sinerji, teknoloji yüzdesi, mağaza fiyatı) ve oyun diline bağlandı. Kaynak taraması testi regresyonu önler. Test: EditMode 855/855, PlayMode 69 + 1 atlanan (b98836e).
459	- 03.2.3: `ItemSources` ve envanter detayında "Kaynak" satırı. Önemli bulgu: XP kitapları, 10 kaynak paketi, hızlandırıcılar ve özel sandık yalnızca başlangıç hediyesiyle geliyor, sonrası için hiçbir sistem vermiyor (ölü uç). Gizlememek için oyuncuya "Şimdilik yalnız başlangıç hediyesi" yazıyor ve test kayıtlı boşluk listesiyle koruyor. Çözüm bir ürün kararı (hangi sistem verecek).
460	- Hata kaynağı not: bash heredoc içinde Python metnine yazılan `
461	` gerçek satır sonuna dönüşüyor ve C# dizesini kırıyor; betikleri Write aracıyla dosyaya yazmak ya da düzenlemeyi Edit ile yapmak gerekiyor (bu oturumda 4 kez yaşandı, hepsi derleme sırasında yakalandı).
462	- 02.5.5: yeni `AspectRatioLayoutPlayModeTests` 4 en-boy oranında 0 sorun buldu ama en küçük dokunma hedefini 64 birim olarak raporladı; 3 grup düğme büyütüldü (kartların yükseklikleri uyumlandı), taban 80 birim. Temiz klon kapısı (`qa_all -Clean`) 2097d96'da geçti. Test: PlayMode 73 + 1 atlanan, EditMode 857 (b354e92 / f0b729c).
463	- Yeni PlayMode araçları: `UiClickSmokePlayModeTests` (24 ekranda 397 etkin düğmeye basıldı, hata/istisna yok; bir arayüz değişikliğinden sonra gizli null başvurularını yakalar), `ScreenTourPlayModeTests` (son değişen ekranların PNG'si `Logs/tour` altına yazılır, yalnız görsel inceleme), `AssetBudgetTests` (kaynak varlık boyutu koruması). Derleme uyarıları sıfırlandı. Test: EditMode 865/865, PlayMode 75 + 1 atlanan (af1f939).
464	
465	## Fab göçü başlangıcı, OmniRoute denetimi, ses yöneticisi (2026-11-29)
466	- **Fab:** makinede indirilmiş Fab/Epic paketi yok (`listings_v1.db` 0 kayıt, `.uasset`/`.unitypackage` yok, `FREE Zombie Male AAB` yok); hesap işlemleri yasak olduğundan paketler kullanıcı tarafından indirilmeli. Dört liste sayfası herkese açık olarak okundu: Marcus (Renegade, Unity+Unreal, ücretsiz), ses paketi (65 WAV, **yapay zekâ üretimi**), ikonlar ve yosun (**AI kullanımına izin: hayır**, yalnız dosya işleme). Lisans metni sayfalarda boş; hiçbiri Hazır sayılmadı. `AssetManifestRules` + `library.json` (24 kayıt) + `.gitignore` kuralları + FAB_ASSET_LIBRARY.md.
467	- **OmniRoute:** 854 M token'ın %99,3'ü cache okuması; neden ortalama 382 K token'lık bağlam; model/araç/kod testleri geçti; Grok 4.6 Cursor'da 404; test combo'ları yetki olmadığı için oluşturulamadı (DB yazma izni reddedildi, aşılmadı). Ayrıntı AI_TOOLCHAIN.md.
468	- **Ses yöneticisi:** `AudioService` yeniden yazıldı (kategoriler, katalog, kurallar). Hata düzeltmesi: oyun sıfırlaması tüm `GameEvents` abonelerini sildiği için servis her başlatmada yeniden bağlanıyor. Test: EditMode 885/885, PlayMode 78 + 1 atlanan (8e1fe34).
469	- **Premium kahraman ekranı (3D önizleme):** `HeroPreviewScreen` (kendi Marcus modeliyle). Görsel doğrulama gerçek bir hata buldu: komutan FBX'leri varsayılan Blender Icosphere'i taşıyor, karakter topun üstünde duruyordu (B-016); önizleme parçayı gizliyor, ışıklar kısıldı, zemin koyulaştırıldı. Test: EditMode 885/885, PlayMode 80 + 1 atlanan (4580aaa). Ekran görüntüleri: `Logs/tour/hero_preview_*.png` (repoda tutulmaz).
470	- Sürüm 0.16.0 derlemesi (temiz klon `dz-qa-claude`) sistem bellek baskısı nedeniyle sistem tarafından durduruldu; Unity süreci kalmadı, `Builds/Windows/Playtest` (v0.15.0) dokunulmadan duruyor. Kendiliğinden yeniden başlatılmadı.
471	
472	## 04.3.2 — Etkin olmayan düşman türleri (2026-11-29, oturum)
473	- `ZombieCatalog.IsSpawnable`, `StageCatalog.BuildZombies` filtreleme; boss stage/dalga yedekleri Alpha/Titan kapalıyken Zırhlı (veya Mutant Brute dalga boss).
474	- `StageDifficultyTests.Threat` yalnız `active` düşman sayar; `ZombieSpawnPolicyTests` eklendi.
475	- `build_windows.ps1` ve `Tools/qa_all.ps1` `heavy_operation_guard.ps1` ile sarıldı (guard birim testleri henüz koşulmadı, TOOL-009).
476	- Doğrulama: açık Editor'de Unity MCP ile EditMode 889/889 (dalga 10 testi yeni politikaya göre güncellendi: aktif olmayan tür listelenmez, boss dalgası bir öncekinden büyük, tür başına tek giriş).
477	
478	## V4.0 Premium Marcus + FREE Zombie Male AAB (2026-11-29)
479	- Kullanıcı paketleri indirmişti (İndirilenler + Asset Store önbelleği). Lisans: Renegade → Fab Standard License (ilan alanı boş, fab.com/eula alıntılandı), zombi → Standard Unity Asset Store EULA. `library.json`/`ASSET_REGISTER.md` güncel; `AssetManifestTests` artık yalnız bu iki paketin Ready olmasına izin veriyor.
480	- Unity dışı hazırlık: `Tools/inspect_unitypackage.py`, `Tools/extract_unitypackage.py` (GUID korunur), `Tools/Blender/downscale_textures.py` (Renegade 36 TGA 4096 px = 1,95 GB → 48 MB PNG 1024 px; zombi 2048 → 1024). HDRP/test sahneleri alınmadı. Ham dosyalar git dışı `Assets/_Game/Art/Fab/`.
481	- `FabMaterialConverter` (Standard → URP/Lit, 2 test), `FabPremiumModels` (LICENSE.txt, doku tavanı 1024/ASTC, `Marcus_Renegade` = varyant 04 yüz, 3 ağır parça gizli; `Zombie_Walker`; Humanoid_Shared animatörü). `HeroDefinition.premiumModelPrefab` + `PreviewModel`: temiz klonda eski Marcus modeli kullanılır.
482	- Bulgular: `ArtPipelineTests` vendor dokularda LICENSE eksikliğini ve 4096 içe aktarma tavanını yakaladı (araç düzeltti, test gevşetilmedi). Marcus ~132 K üçgen: mobil için ağır, LOD bekliyor. Animasyon klipleri prototip (Marcus_Proto) ama humanoid retarget iki modelde de çalışıyor.
483	- Test: EditMode 891/891, HeroPreview PlayMode 2/2, ScreenTour 1/1 (açık Editor, Unity MCP). Windows build yapılamadı: Editor açık ve boş RAM ~1 GB.
484	
485	## Kahraman listesi → kart ızgarası (2026-11-29)
486	- İstek: kahraman bölümü, kullanıcının gösterdiği oyun ekranındaki gibi kart ızgarası; içerik oyunumuzun kahramanları. Yerleşim birebir kuruldu (4 sütun, sınıf sekmeleri, sıralama, alt çubuk); o oyunun görselleri, ikonları ve metinleri KOPYALANMADI. Portreler/ikonlar kendi `_PH` yer tutucularımız.
487	- Yeni: `HeroCardTile` (rütbe çerçeveli kart, portre, ad, seviye/parça satırı, 5 yıldız, sınıf etiketi, rütbe kodu, seviye atlama oku, bildirim noktası; sahipsiz kahraman soluk), `HeroGridArt` (kodla üretilen Star/Circle/ArrowUp/ChevronDown sprite'ları; font glifi gerekmez), `HeroGridCellFitter` (4 sütun, oran 1:1,4), `HeroesPanel.Grid.cs` (sekmeler: Tümü + 6 sınıf, sıralama Kalite/Seviye/Güç döngüsü, Kadro ve Kahraman Alımı düğmeleri).
488	- Davranış: sahip olunan kart → ayrıntı ekranı; sahipsiz kart → Kilitli sayfası; Kadro → Squad sekmesi. Eski satır listesi yedek olarak kodda duruyor (`EnsureGrid()` başarısızsa).
489	- Yerelleştirme: `heroes.grid.*` TR/EN anahtarları (`Loc.Heroes.cs`). `Phase033PlayModeTests` artık `HeroCardTile` tıklıyor.
490	- Test: EditMode 891/891, PlayMode 74 geçti / 0 kırık / 1 atlanan (`Phase025ScreenshotTests`, açık Editor'da çalıştırılmaz). Play'de TR+EN elle doğrulandı.
491	- Sınırlar: yalnız masaüstü Editor'da doğrulandı (gerçek cihaz yok); "Kahraman Alımı" düğmesi derleme düzeyinde, tıklanarak denenmedi; kartın seviye rozeti ve "birlik ikonu" anlamları uyarlandı; yeni ızgara için ayrı PlayMode testi henüz yok.
492	
493	
494	## Kahraman detay ekranı: 3D model sahnesi + 3 sekme (2026-11-29)
495	
496	- Sahip olunan kahramana basınca tam ekran `HeroPreviewScreen` açılır: premium model oyuncuya bakar (yaw 180), savaş alanı fonu (gökyüzü, harabeler, duman, ateş parıltısı), altta İstatistikler / Yetenekler / Parçalar sekmeleri.
497	- İstatistikler: güç, yıldız, seviye + seviye sınırı, XP çubuğu, saldırı/can/savunma/kuvvet büyüklüğü, karargah gereksinim kartı.
498	- Karargah sınırı: her karargah seviyesi kahraman seviyesini 5 yükseltir (`HeroRules.LevelCapFor`, `HeroActionResult.HeadquartersTooLow`).
499	- Parçalar: ekipman yuvaları; dokununca ekipman ekranına gider.
500	- Testler: EditMode 892/892; PlayMode 82 test, 81 geçti, 0 hata, 1 atlandı.
501	- Bilinen eksikler: yetenek kitabı para birimi yok (altınla yükseltme), Marcus'a özel 4 yetenek yok, sınıfa özel ekipman yuvaları yok, "Git" düğmesi karargaha yönlendirmiyor (kapatır + bildirim).
502	