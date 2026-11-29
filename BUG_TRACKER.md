# BUG_TRACKER

> 2026-11-29 V5 — AÇIK denge bulgusu (DZ-022): Sv.125–150 (HQ 25–30) Nadir Marcus katkısı SR ortalamasını geçiyor (526 vs 308, HQ30 5★), SSR'ye yetişiyor. `HeroRules.MaxLevel = 150` genişlemesinin sonucu; mevcut test Sv.100'de ölçtüğü için kırmızı değil. Düzeltme yöntemi ürün kararı. ENGEL (DZ-021): build/gerçek uygulama/temiz klon, boş RAM < 1 GB ve Editor açık.

> 2026-11-29 Karargâh V4 — çözülenler: HQ dokunuşunda eski alt sayfa; eski/yeni ekranda farklı süre (temel/bonuslu); bilgi tablosu arkasından yazı görünmesi ve modal arkasına tıklama; önizleme dokusunun gerilmesi; tamamlanma bildirim zemininin yazıyı örtmesi; U+2212 glifi; `Guid.ToString("N")`. AÇIK (engel): Windows build + gerçek uygulama turu, boş RAM < 1 GB ve Editor açık (DZ-021).

> 2026-11-29 Karargâh V2 — çözülenler: (1) `HeroCombatBalanceTests.CombatContribution_FollowsRarity` kırmızıydı. Kök neden `HeroRules.MaxLevel=150` DEĞİL (kontrol noktası Sv.100, kırpma değişmiyor); Nadir Marcus'a eklenen iki orduya yayılan pasif (+%12 savunma, +%15 can) son seviyede katkıyı 268 → 600'e çıkarıyordu (Epik ort. 279). Tarama: +%2 pasif bile 287 veriyor. Çözüm: iki yetenek aktif/süreli (savunma %10 15 sn, iyileştirme %10, 60 sn bekleme) → orta 184 / son 270; test değiştirilmedi. (2) Eski HQ 31–35 kayıtları eski eğriden ~14 bin güç alıyordu (HQ 30 V1 = 842.300) → güç en az HQ 30 satırı. (3) `DEVELOPMENT_LOG.md` satır numarası önekleri (RepoHygieneTests yakaladı) temizlendi. (4) HQ ekranında alttaki HUD sızıyordu ve başlık kırpılıyordu (ekran görüntüsünde görüldü) → opak arka plan, otomatik başlık boyutu.
> Açık: subay saldırı/SP/savunma savaşa uygulanmıyor (SP tanımsız, ürün kararı). Android/cihaz ölçümü yok.

> 2026-11-29 GitHub checkpoint BLOCKED: PowerShell/Bash git/gh/LFS denetimleri izin sınıflandırıcısı zaman aşımıyla çalışmadı. Güvenlik izinleri değiştirilmedi. Stage/commit/push yok; repository görünürlüğü ve uzak hash doğrulanamadı. `.gitattributes` LFS filtreleri içermiyor. Kaynak 0.16.0 değişiklikleri Unity'de doğrulanmamış; tam çalışan checkpoint olarak sunulamaz.

> 2026-11-29 · Kahraman detay görevi doğrulama engeli: izin sınıflandırıcısı `claude-sonnet-5 ... temporarily unavailable (timed out)` hatası nedeniyle terminal ve Unity MCP eylemlerini çalıştıramıyor. Kaynakta kitap tüketimi/HQ yönlendirmesi kısmen uygulandı; derleme, EditMode/PlayMode, asset üretimi ve commit yapılmadı. Tamamlandı sayılmaz. Satır numarası önekleriyle bozulan HeroProgressionService temiz içerikle onarıldı; derleme doğrulaması hâlâ gerekli.
| ID | Durum | Açıklama |
|---|---|---|
| B-001 | ÇÖZÜLDÜ | Faz 02: `BuildingWorldLabel`/`HudFeature` eski API (CS0618/CS0619) → düzeltildi, derleme temiz. |
| B-002 | ÇÖZÜLDÜ | Bina bilgi sayfasında ilerleme/neden metni düğmelerin üstüne biniyordu → yerleşim yeniden ayarlandı, `layoutVersion` ile eski sahneler otomatik yenilenir. |
| B-003 | ÇÖZÜLDÜ | Toast, uzun bilgi sayfasının arkasında kalıyordu → 470 → 1140 ve son kardeş yapıldı (`BuildingUiTools.PatchBaseScene`). |
| B-004 | ÇÖZÜLDÜ | Varsayılan kamera yakınlığı portrede fazla yakındı → startZoom 14 → 22. |
| B-005 | ÇÖZÜLDÜ (02.5) | Çevrimdışı biten inşaat bildirimi: `Game.OfflineCompletions` listesi tutuluyor, HUD açılışta tüketip toast gösteriyor. PlayMode testi (`SaveReload_KeepsProgress_AndOfflineCompletionIsReported`) doğruladı. |
| B-006 | AÇIK | Onay penceresinin (ConfirmationDialog) uzun metinlerde taşma riski var; mevcut metinler sığıyor. |
| B-007 | AÇIK | Safe Area gerçek çentikli cihazda denenmedi (simülatör/Game görünümü yalnız). |
| B-008 | AÇIK (kısmi) | Topla/İptal toast'ı süresi 2.6 sn'ye çıkarıldı; hâlâ ekran görüntüsünde elle doğrulanmadı (Play'de Topla'ya basılıp anında görüntü alınmalı). İşlevleri (kaynak artışı) testlerle doğrulandı. |
| B-009 | ÇÖZÜLDÜ (02.5) | Depo işlevsel (depolama 20.000 × 1.42^(L-1)); `StorageTooSmall` nedeni, kapasiteyi aşan maliyeti açık mesajla bildirir; Validate Economy depolama ilerlemesini denetler. |
| B-010 | BİLGİ | Konsolda "Error reason is 'NoSubscription'" (generators.ai.unity.com) Unity AI Assistant gürültüsüdür; projeyle ilgisiz. |
| B-011 | BİLGİ | Cihaz saatini ileri almak çevrimdışı ilerlemeyi hızlandırır (yerel saat sınırı, ECONOMY_BALANCE.md §7); geri alma korunur. |
| B-012 | ÇÖZÜLDÜ (02.5) | Otomatik PlayMode testleri eklendi (9 test, 9/9 geçti). |
| B-013 | ÇÖZÜLDÜ (02.5) | Seçim durumu (`BuildingSelectionController`) hiçbir sahnede bileşen olmadığı için tutulmuyordu; bilgi panelinin Kapat tuşu seçim halkasını temizlemiyordu. Durum artık `GameEvents.RaiseBuildingSelected` içinde statik tutuluyor (PlayMode testi buldu). |
| B-014 | ÇÖZÜLDÜ (02.5) | Yeni kayıt başlangıç zamanını gerçek sistem saatinden alıyordu (`PlayerData.CreateNew`); oyun saatiyle 1 sn kayma → üretim 1199 yerine 1200. `SaveService.Clock`/`CreateNew(config, nowUtc)` ile tek zaman kaynağı. |
| B-015 | BİLGİ | Test Runner ayrı pencerede açıkken Unity ana pencere odak almadığı için yeni .cs dosyaları derlenmez; Test Runner'ı kapatıp ana pencerede Ctrl+R gerekir (OneDrive klasörü). |
| B-016 | ÇÖZÜLDÜ (02.5) | Bina önizlemesi boştu: önizleme kamerası modelin pivotuyla aynı nesnedeydi, model kamerayla hareket ediyordu. Kamera ayrı nesne; PlayMode testi (`BuildingPreview_RendersTheSelectedBuilding_IntoARenderTexture`) merkezde olmayı denetler. |
| B-017 | ÇÖZÜLDÜ (02.5) | HUD ikonları play sonrası kayboluyordu (prefab-instance değişikliği); SerializedObject ile yazılıyor. |
| B-018 | AÇIK | Bina bilgi panelinde karşılaştırma ile maliyet arasında kozmetik boşluk. |
| B-019 | BİLGİ | `device_commit_files` bazen eski dosya bırakıyor; commit sonrası dosya boyutu doğrulanmalı. LOD1 vekili pratikte nadiren tetiklenir; Low üçgen bütçesi cihazda ölçülmeli. |
| B-020 | AÇIK | 04.1 portre testinde Tank Fabrikası ve Hava Üssü bina kartlarında TF/AB yer tutucusu görünüyor. İki Eğit düğmesi de Birlikler sekmesini açtı. |


## Bilinen riskler
- Gerçek cihazda performans/dokunma hissi ölçülmedi.
- Proje OneDrive içinde: Library/Temp senkron sorunu riski.


## AI toolchain notları (2026-11-27)
- **TOOL-001 (bilgi)** Hostinger MCP sunucuları (8 adet) `CONNECTION_CLOSED` ile bağlanamıyor. Önceden vardı, bu projeyle ilgisiz; dokunulmadı. Gerekirse kullanıcı Hostinger anahtarlarını/komutunu düzeltir.
- **TOOL-002 (bilgi)** UnityMCP Unity Editor kapalıyken `ECONNREFUSED` verir; normal. Editor açıkken ✔ doğrulandı.
- **TOOL-003 (çözüldü)** `serena project health-check` Türkçe konsolda emoji kodlama hatası verir (sonuç geçerli): `PYTHONUTF8=1` ile çalıştır.
- **TOOL-004 (açık, düşük)** Context7 anahtarsız çalışıyor (düşük hız sınırı). Ücretsiz anahtar hesap girişi gerektirir: kullanıcı isterse `npx ctx7 setup --claude`.

- **TOOL-005 (açık)** OmniRoute deadzone birincil rota HTTP 200 ve yedek sıra doğrulandı. Tek istekte fallback kanıtı veya tüm zincir için ücretsiz kullanım güvencesi bulunamadı. Canlı test mevcut kullanım sınırları doğrulanınca yapılabilir.

- **TOOL-006 (açık, 10.6.3–10.6.6 engelleyici)** Android derleme ortamı yok: Unity `PlaybackEngines` yalnızca `windowsstandalonesupport`, `ANDROID_HOME`/`JAVA_HOME` ve `adb` bulunamadı, fiziksel cihaz yok. Android Build Support, SDK/NDK/JDK kurulumu yazılım kurulumudur ve kullanıcı izni ister. İzin ve cihaz gelene kadar mobil boyut ve FPS ölçümü başlatılamaz; Windows/Editor ölçümü mobil kanıt sayılmaz. (2026-11-28)

- **TOOL-007 (açık, 2026-11-29)** Listelenen Cloud Codex ortamlarında DEADZONE bağlı görünmüyor. GitHub `HEAD` yerel geliştirme geçmişinin gerisinde. Cloud doğrulaması güncel depo/dal erişimi, ilk GameCI koşusu Unity lisans sırları ve Nakama sağlık testi Docker Engine gerektiriyor. Hazır dosyalar [[CLOUD_TOOL_SETUP]] içinde.

- **TOOL-008 (açık, 2026-11-29, Fab göçünü engelleyici)** Fab/Epic kütüphanesi bu makineden okunamıyor: `listings_v1.db` boş, indirilmiş paket yok; `FREE Zombie Male AAB` de yok. Hesap işlemleri yasak olduğundan paketleri kullanıcı indirmeli (FAB_ASSET_LIBRARY.md §4). Lisans metni üç liste sayfasında da boş görünüyor (oturum açılınca lisans seçiciyle görünür).

- **TOOL-009 (açık, 2026-11-29)** Cursor/Claude Auto modu Bash/PowerShell sınıflandırıcı zaman aşımı; `git checkout` ve bazı `python -I` çağrıları bloke olabilir. Geçici: `git show HEAD:dosya` + Write aracı; `git show > dosya` satır numarası bozabilir — kullanma. `Tools/fix_lineprefix_corruption.py` ile `N\\tN\\t` önekli markdown onarılır.

| B-016 | AÇIK (düşük, çözüm ön izlemede) | Altı komutan FBX'inin (`Art/Commanders/Models/{marcus,raven,nyx,mira,engineer,viktor}.fbx`) içinde Blender'ın varsayılan **Icosphere** nesnesi (1,5×1,2×1,6 m, 240 köşe, varsayılan Lit materyal) artık olarak kalmış; 3D kahraman önizlemesinde karakter topun üstünde duruyordu (görsel doğrulamada yakalandı). Önizleme bu parçayı gizliyor (`HeroPreviewScreen.RemoveStrayPrimitives`); kalıcı çözüm: modeller Blender'da yeniden dışa aktarılırken Icosphere silinmeli (avatar/animasyon eşlemesi bozulmamalı) ya da Renegade modeli gelince eskisi kaldırılmalı. |