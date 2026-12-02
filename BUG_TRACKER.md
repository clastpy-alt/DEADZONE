# BUG_TRACKER

> 2026-12-01 V24 — ÇÖZÜLDÜ: (1) **Satır numarası ön eki (kalıcı):** 4 dosya bozuktu (`BuildingInfoPanel.cs`, `UIPrefabGenerator.Buildings/Components.cs`, bu dosya) → proje derlenmiyordu. Eski onarım betiği üç kez sarılmış boş satırlarda çıplak sayı (`6`) bırakıyordu. Yeni kapı `Tools/file_integrity.py` (onarım + JSON/C#/Markdown/çakışma denetimi, 12 öz test) + PostToolUse kancası (her Write/Edit sonrası otomatik onarım) + `.githooks/pre-commit` (bozuk dosya commit'lenemez) + `qa_all.ps1` adımı. (2) **TOOL-009/B-022:** bu oturumda kabuk, Unity batch ve `git commit` çalıştı (sınıflandırıcı zaman aşımı dış kaynaklı, kalıcı garanti yok). `_run_em_local.ps1`: zaman aşımı, derleme hatası ve başarısız test özetini yazar. (3) Test derlemesi: `BattleFlowPlayModeTests` `Deadzone.Buildings` using eksikti; EditMode asmdef `Unity.TextMeshPro` referansı eksikti. (4) **DZ-022 / DZ-012** uygulandı (ECONOMY_BALANCE §0.0).

> 2026-11-30 V21 — AÇIK (DZ-021): Windows build sırasında sistem belleği kritik düştü, Claude Code arka plan build'ini durdurdu. Yetim Unity build süreci durduruldu, `Resources_NotInBuild` klasörleri geri alındı, v0.17.0 build sağlam. Lisans koruması log'da doğrulandı. Build'i kullanıcı başlatmalı.

> 2026-11-30 V21 GFX-005 — ÇÖZÜLDÜ: Blender kopyalarında yön (Unity `bakeAxisConversion` ayarı `.meta`'da kalınca ikinci dönüşüm → ters dağ); kural artık `false` sabitler ve iki yön testi (ağaç tacı üstte, dağ kenarı altta) korur. KARAR: gerçekçi ağaç harita ölçeğinde kötü görünüyor → kapalı.

> 2026-11-29 V20 — ÇÖZÜLDÜ: test derlemesi kırıktı (`LocalizationScreenKeyTests` using); 3 bozuk `.meta` testleri sessizce dışarıda bırakıyordu; `HeroQuestAbilityBookTests` using; Fab doku klasörlerinde LICENSE yoktu; Golem 4096 import; batch ekran görüntüsünde `WaitForEndOfFrame` takılması. AÇIK (küçük): Raven yetenek sekmesinde "Yakında" yazısı karakterin üstünde düşük kontrastlı (okunur, arka plan şeridi önerilir). AÇIK (karar): Dekogon gerçekçi propların düşük poligon üs stiline uyumu kullanıcı tarafından görsel olarak değerlendirilmeli (NoAI).

> 2026-11-29 V19 — (1) **Unity batch engeli:** boş RAM 4,4–4,7 GB < 6 GB (devamm kaynak koruması); en büyük tüketiciler OmniRoute ~1,4 GB, Epic Launcher ~1 GB, ChatGPT ~0,95 GB. Yeni C# derlenmedi/test edilmedi. (2) **Çözüldü (kodla):** Dekogon Construction `.meta` dosyalarında `_MS`/`_AO` veri haritaları sRGB → metal/pürüzsüzlük yanlış; `FabConstructionImportRules` doğrusal yapar. (3) **Çözüldü:** `Tools/devamm.ps1` yalnız `DZ-` kimliklerini okuyordu, GFX satırları kuyrukta görünmüyordu → `(DZ|GFX)-\d+`. (4) **Önlendi:** Mountain Terrain/FreeGameSounds/Rasterloom/Fab_plugin klasörleri git dışı değildi (Asset Store lisansı yeniden dağıtımı yasaklar) → `.gitignore`. (5) Kullanıcı "push yapıldı" dedi; `origin/main` hâlâ `d8f1a99`, yerel 214 commit önde — push gerçekleşmemiş.

> 2026-11-29 V15 — Gemini-first free routing şablonları + `V15_omniroute_provider_audit.ps1`; canlı `v15_omniroute_benchmark.json` **yok** (TOOL-009). CheaperInference combo legacy askıda. Bash: `$env:` kullanmayın (`V15_RECOVERY_COMMANDS.txt`).

> 2026-11-29 V13 — Canlı benchmark **yok** (`Logs/v12_omniroute_benchmark.json`); terminal reddi/TOOL-009. `deadzone-free-analysis` şablonu eklendi; combo’lar UI’da hâlâ kapalı.

> 2026-11-29 V12 — CheaperInference Flint/Glyph: canlı benchmark ve combo oluşturma **TOOL-009** nedeniyle yapılmadı; şablon `Docs/OmniRoute/deadzone_test_combos.json`, runbook `Docs/OmniRoute/V12_CHEAPERINFERENCE.md`, betik `Tools/V12_omniroute_free_models.ps1`. `deadzone-free-code` UI'da **kapalı** (`verified: false`).

> 2026-11-29 V10.1 — **Industrial Area Hangar** (`843b02a2-efd6-4932-8959-291bec8733e3`): otomatik indirme **yapılmadı**. Epic Launcher/Fab oturumu ve GUI indirme bu ajan oturumunda kullanılamıyor; `listings_v1.db` hâlâ boş (FAB_ASSET_LIBRARY.md). UE 5.8 yolu belgede var. **TOOL-009** tüm shell/MCP bash engelliyor → `fix_repo_line_prefix.py` yerel `!` veya Claude Code terminali gerekir. GFX-002 `[ ]` kalır.

> 2026-11-29 V9 P0 — Kök `.md`/JSON satır ön eki (`N\t…`) bozulması: `Tools/fix_repo_line_prefix.py` / `.ps1`. **Kalan:** `library.json`, `BUG_TRACKER.md`, `00_DASHBOARD.md`, `NEXT_TASK.md`, `TASK_STATUS.md`, `DEVELOPMENT_LOG.md`, `AI_TOOLCHAIN.md`, vb. İkinci tarama: betik 0 dosya değiştirmeli.

> 2026-11-29 V5 — ÇÖZÜLDÜ 2026-12-01 (nadirliğe göre geç büyüme, Sv.150 denetim testi) denge bulgusu (DZ-022): Sv.125–150 (HQ 25–30) Nadir Marcus katkısı SR ortalamasını geçiyor (526 vs 308, HQ30 5★), SSR'ye yetişiyor. `HeroRules.MaxLevel = 150` genişlemesinin sonucu; mevcut test Sv.100'de ölçtüğü için kırmızı değil. Düzeltme yöntemi ürün kararı. ENGEL (DZ-021): build/gerçek uygulama/temiz klon, boş RAM < 1 GB ve Editor açık.

> 2026-11-29 Karargâh V4 — çözülenler: HQ dokunuşunda eski alt sayfa; eski/yeni ekranda farklı süre (temel/bonuslu); bilgi tablosu arkasından yazı görünmesi ve modal arkasına tıklama; önizleme dokusunun gerilmesi; tamamlanma bildirim zemininin yazıyı örtmesi; U+2212 glifi; `Guid.ToString("N")`. AÇIK (engel): Windows build + gerçek uygulama turu, boş RAM < 1 GB ve Editor açık (DZ-021).

> 2026-11-29 Karargâh V2 — çözülenler: (1) `HeroCombatBalanceTests.CombatContribution_FollowsRarity` kırmızıydı. Kök neden `HeroRules.MaxLevel=150` DEĞİL (kontrol noktası Sv.100, kırpma değişmiyor); Nadir Marcus'a eklenen iki orduya yayılan pasif (+%12 savunma, +%15 can) son seviyede katkıyı 268 → 600'e çıkarıyordu (Epik ort. 279). Tarama: +%2 pasif bile 287 veriyor. Çözüm: iki yetenek aktif/süreli (savunma %10 15 sn, iyileştirme %10, 60 sn bekleme) → orta 184 / son 270; test değiştirilmedi. (2) Eski HQ 31–35 kayıtları eski eğriden ~14 bin güç alıyordu (HQ 30 V1 = 842.300) → güç en az HQ 30 satırı. (3) `DEVELOPMENT_LOG.md` satır numarası önekleri (RepoHygieneTests yakaladı) temizlendi. (4) HQ ekranında alttaki HUD sızıyordu ve başlık kırpılıyordu (ekran görüntüsünde görüldü) → opak arka plan, otomatik başlık boyutu.

> 2026-12-01: subay saldırı/savunma askerlere en fazla +%10 komuta bonusu olarak uygulanıyor (DZ-012 A + C); SP yalnız gösterim. Android/cihaz ölçümü yok.

> 2026-11-29 GitHub checkpoint BLOCKED: PowerShell/Bash git/gh/LFS denetimleri izin sınıflandırıcısı zaman aşımıyla çalışmadı. Güvenlik izinleri değiştirilmedi. Stage/commit/push yok.

> 2026-11-29 · Kahraman detay (DZ-001): QA testleri yazıldı (`HeroQuestAbilityBookTests`, ItemSourceTests, HeroPreviewPlayModeTests`). EditMode/PlayMode ve yerel commit hâlâ yapılmadı — TOOL-009. DZ-001 tamamlandı sayılmaz.

| ID | Durum | Açıklama |
| B-022 | ÇÖZÜLDÜ (2026-12-01, V24 notu) | Bash/PowerShell izin sınıflandırıcısı sürekli zaman aşımı (claude-sonnet-5/auto mode check). `git add`/`git commit`, Unity batch (`_run_em_local.ps1`) ve Windows build çalıştırılamıyor. Read/Write/Grep/ReadMcpResourceTool çalışır. Çözüm: kullanıcı `!` ile komutu çalıştırır veya sınıflandırıcı erişimi恢復 eder. DZ-023 PlayMode testleri (BattleFlowPlayModeTests, BattlePresentationPlayModeTests) ve yerel commit bu engelle bekliyor. |

|---|---|---|
| B-001 | ÇÖZÜLDÜ | Faz 02: `BuildingWorldLabel`/`HudFeature` eski API (CS0618/CS0619) → düzeltildi, derleme temiz. |
| B-002 | ÇÖZÜLDÜ | Bina bilgi sayfasında ilerleme/neden metni düğmelerin üstüne biniyordu → yerleşim yeniden ayarlandı, `layoutVersion` ile eski sahneler otomatik yenilenir. |
| B-003 | ÇÖZÜLDÜ | Toast, uzun bilgi sayfasının arkasında kalıyordu → 470 → 1140 ve son kardeş yapıldı (`BuildingUiTools.PatchBaseScene`). |
| B-004 | ÇÖZÜLDÜ | Varsayılan kamera yakınlığı portrede fazla yakındı → startZoom 14 → 22. |
| B-005 | ÇÖZÜLDÜ (02.5) | Çevrimdışı biten inşaat bildirimi: `Game.OfflineCompletions` listesi tutuluyor, HUD açılışta tüketip toast gösteriyor. PlayMode testi (`SaveReload_KeepsProgress_AndOfflineCompletionIsReported`) doğruladı. |
| B-006 | ÇÖZÜLDÜ (kod) | `ConfirmationDialogView.PrepareMessageText` (sarma, autosize, ellipsis) + pencere 680px + `ConfirmationDialogLayoutTests`. Eski prefab için Unity: Tools > DEADZONE > Generate UI Prefabs (overwrite onaylı). Onay: batch test bekliyor (B-022). |
| B-007 | AÇIK | Safe Area gerçek çentikli cihazda denenmedi (simülatör/Game görünümü yalnız). |
| B-008 | AÇIK (kısmi) | Topla/İptal toast'ı süresi 2.6 sn'ye çıkarıldı; hâlâ ekran görüntüsünde elle doğrulanmadı. |
| B-009 | ÇÖZÜLDÜ (02.5) | Depo işlevsel (depolama 20.000 × 1.42^(L-1)); `StorageTooSmall` nedeni açık mesaj. |
| B-010 | BİLGİ | Konsolda "Error reason is 'NoSubscription'" Unity AI gürültüsü. |
| B-011 | BİLGİ | Cihaz saatini ileri almak çevrimdışı ilerlemeyi hızlandırır (ECONOMY_BALANCE.md §7). |
| B-012 | ÇÖZÜLDÜ (02.5) | Otomatik PlayMode testleri 9/9 geçti. |
| B-013 | ÇÖZÜLDÜ (02.5) | Seçim durumu `GameEvents.RaiseBuildingSelected` içinde statik. |
| B-014 | ÇÖZÜLDÜ (02.5) | `SaveService.Clock` tek zaman kaynağı. |
| B-015 | BİLGİ | Test Runner ayrı penceredeyken derleme gecikir. |
| B-016 | ÇÖZÜLDÜ (02.5) | Bina önizleme kamerası ayrı nesne. |
| B-017 | ÇÖZÜLDÜ (02.5) | HUD ikonları SerializedObject ile yazılıyor. |
| B-018 | ÇÖZÜLDÜ (kod) | Bina bilgi şeridi: gereksinim/ilerleme aralığı sıkılaştırıldı (`CurrentLayout=4`, `UIPrefabGenerator.Buildings`). Sahne: `Tools > DEADZONE > Patch Base Scene` yenileme. Onay: batch test bekliyor (B-022). |
| B-019 | BİLGİ | LOD/cihaz ölçümü gerekli. |
| B-020 | AÇIK | Tank Fabrikası / Hava Üssü TF/AB yer tutucu. |
| B-021 | ÇÖZÜLDÜ | `HeroPreviewScreen.RemoveStrayPrimitives` skinned mesh varken varsayılan Blender icosphere'ı kaldırır/gizler. |

## Bilinen riskler

- Gerçek cihazda performans/dokunma hissi ölçülmedi.
- Proje OneDrive içinde: Library/Temp senkron sorunu riski.

## AI toolchain notları (2026-11-27)

- **TOOL-001 (bilgi)** Hostinger MCP `CONNECTION_CLOSED`; dokunulmadı.
- **TOOL-002 (bilgi)** UnityMCP Editor kapalıyken `ECONNREFUSED`.
- **TOOL-003 (çözüldü)** Serena health-check: `PYTHONUTF8=1`.
- **TOOL-004 (açık, düşük)** Context7 anahtarsız düşük hız.
- **TOOL-005 (açık)** OmniRoute deadzone HTTP 200; fallback kanıtı sınırlı.
- **TOOL-006 (açık)** Android SDK/NDK yok; kullanıcı izni gerekir.
- **TOOL-007 (açık)** Cloud Codex DEADZONE bağlı değil.
- **TOOL-008 (açık, Fab)** VaultCache `listings_v1.db` boş; Hangar yerel kopya yok.
- **TOOL-009 (açık, V9–V10)** Auto mod Bash/PowerShell/MCP shell → sınıflandırıcı timeout. Read/Write/Grep çalışır. **Geçiş:** kullanıcı `! python -I Tools/fix_repo_line_prefix.py`; Epic indirme için kullanıcı Launcher veya `Tools/V10_HANGAR_DOWNLOAD.md`; sınıflandırıcıyı atlama yok.

## B-032 · Tam PlayMode süiti takılıyor (2026-12-01) — ÇÖZÜLDÜ (4a2d7c6)
- Belirti: `_run_em_local.ps1 -Platform PlayMode -Filter Deadzone.Tests` 20+ dk sonra log yazmayı durduruyor, XML üretmiyor; iki Unity süreci kalıyor.
- Etki: tam PlayMode kapısı bu oturumda alınamadı. EditMode temiz klonda 1108/1108.
- Geçici çözüm: hedefli PlayMode filtreleri (ör. HudBadgePlayModeTests, ResearchScreenPlayModeTests) ve gerçek exe turu.
- Kök neden: `WaitForEndOfFrame` batch PlayMode'da hiç tamamlanmıyor; `Phase025ScreenshotTests` ve `ResearchScreenPlayModeTests` süiti kilitliyordu.
- Düzeltme: ekran görüntüsü testlerinde `yield return null`; grup bisect (7 grup) ile doğrulandı. Tam PlayMode sonucu rapora işlenecek.


## B-033 · 6.txt boş (2026-12-01)
- `C:/Users/Clast/OneDrive/Desktop/6.txt` 0 bayt; uygulanacak gereksinim yok. Sıra atlanmadı, dosya içeriği olmadığı için geliştirme yapılamadı; 7.txt'ye geçildi.

## B-034 · 8.txt girdi görselleri yok (2026-12-01)
- 8.txt, `ArtIncoming/DEADZONE_Pack_01/` içindeki 4×4 ikon atlası ve sinematik arka planı bekliyor; klasör projede yok.
- Etki: ikon dilimleme, login/yükleme arka planı ve efekt entegrasyonu yapılamadı. Mevcut prosedürel ikonlar ve yükleme illüstrasyonu kullanılmaya devam ediyor.
- Çözüm: kullanıcı paketi `ArtIncoming/DEADZONE_Pack_01/` altına koyduğunda 8.txt uygulanacak.

## B-035 · Savaş parçacıkları magenta çiziliyordu (2026-12-01) — ÇÖZÜLDÜ (d53c0d8)
- Belirti: `Docs/Screenshots/graphics_overhaul_v20/13_battle_zombie_line.png` içinde zombilerin üzerinde parlak magenta dikdörtgenler.
- Kök neden: `BattleVfxPresets.Create()` kodla `ParticleSystem` ekliyor ama materyal atamıyordu; Unity'nin built-in varsayılan parçacık materyali URP'de desteklenmediği için magenta çiziyordu. Test yalnız "boş kare değil" ve "hata logu yok" kontrol ettiği için hatayı kaçırmıştı.
- Düzeltme: `Fx_Additive_PH.mat` `Assets/_Game/Resources/Effects/` altına taşındı (GUID korunur); `BattleVfxPresets.ParticleMaterial` URP Particles/Unlit materyalini yükler, yoksa çalışma zamanında URP shader'ıyla oluşturur.
- Test güvencesi: `BattleVfxPoolTests.Presets_UseAUrpCompatibleParticleMaterial`; `BattlePresentationPlayModeTests` karede magenta piksel = 0 kontrolü.

## B-036 · Giriş katmanı yanlış canvas'a ekleniyordu (2026-12-01) — ÇÖZÜLDÜ
- Belirti: gerçek v0.20.0 build'inde `-logintour` görüntüsünde ana menü başlığı ve Oyna/Yeni Oyun/Dil düğmeleri görünmüyordu; yalnız yeni hesap/misafir/sunucu/ayarlar/destek düğmeleri vardı.
- Kök neden: `LoginScreenDecorator` `FindFirstObjectByType<Canvas>()` kullanıyordu; AfterSceneLoad sırasında oluşan kalıcı `VersionOverlay` canvas'ı (sortingOrder 500, CanvasScaler yok) MainMenu canvas'ından önce bulunabiliyordu. Dekorasyon o canvas'a eklenince opak arka plan MainMenu'yü örtüyordu. PlayMode testi doğrudan MainMenu yüklediği için hatayı yakalamamıştı.
- Düzeltme: `FindMenuCanvas()` yalnız adı "Canvas" olan, CanvasScaler + GraphicRaycaster taşıyan sahne canvas'ını seçer.
- Test güvencesi: `LoginScreenPlayModeTests` artık dekore edilen canvas'ta "DEADZONE" başlığını ve "PlayButton"u arar; gerçek build `-logintour` turu tekrar koşulur.

## B-037 · Destroy edit modda hata (savaş sahnesi test; 2026-12-01) — ÇÖZÜLDÜ
- Belirti: `BattleVfxPool/WorldMapZombieCrowd.Dispose` EditMode testlerinde `Destroy may not be called from edit mode` hatası.
- Düzeltme: `Kill()` yardımcısı (`isPlaying ? Destroy : DestroyImmediate`); `BattlePresentationStage.Piece` ve `WorldMapZombieCrowd.Dispose` yönlendirdi.

## B-038 · Windows build bellek guard'ına takılıyor (2026-12-02)
- Belirti: `build_windows.ps1` art arda `Free RAM ~5.9–6.1 GB < 6.144 GB` ile engelleniyor; harici uygulamalar (msedgewebview2 ~1,26 GB, OmniRoute ~1,18 GB, birden çok Claude süreci) belleği tutuyor.
- Etki: zaman/hava duyarlı sanat ve `-perfquality` kodu hedefli testlerden geçti (9/9) ama yeni build + üç preset ölçümü yapılamadı. **Çalışan v0.20.0 (07:14, 287 MB) korunuyor**, kısmi build yok.
- Çözüm: kullanıcı uygulamaları kapatmadan guard zorlanmaz. Boş RAM ≥ 6,4 GB olduğunda `pwsh -File build_windows.ps1` → `-hqtour`, `-logintour`, `-perfprobe 12 -perfquality low/medium/high` koşulacak.

## B-039 · Savaş sahnesi propları görünmüyordu (2026-12-02) — ÇÖZÜLDÜ
- Belirti: `BasePropsArt.Clone` konumu dünya koordinatı olarak atıyordu; savaş sahnesi kökü dünyada (-5500,-7000) olduğu için proplar sahne dışına düşüyordu (Base'de görünüyordu).
- Düzeltme: klon `localPosition`/`localRotation` kullanır. Kamera çerçevesi (FOV 40, z -9.5) ve ön plan varil/kum torbası ile kompozisyon iyileştirildi; PlayMode kare testi 1/1.
