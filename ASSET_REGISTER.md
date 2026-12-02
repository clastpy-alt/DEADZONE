# ASSET_REGISTER

> **V21 GFX-005:** Mountain Terrain (Jermesa Studio) dünya haritasında: 4 kaya + dağ arka planı. Türetilmiş kopyalar (git dışı) `Assets/_Game/Art/Fab/WorldMapNature/`: `mountain_terrain_01_map.fbx` (2.883 üçgen, `Tools/blender_map_mountain_decimate.py`), `tree_01_map.fbx` (1.954 üçgen, `Tools/blender_map_tree_thin.py`, şu an kullanılmıyor). Paket dokuları harita için 1024 px + Android ASTC. Lisans: Asset Store EULA, metin onayı bekliyor.

> Checkpoint denetimi 2026-11-29: aşağıdaki eski “harici varlık yok” ifadeleri tarihsel aşama notlarıdır; güncel projede lisanslı Marcus Renegade ve Zombie Male AAB vardır. Premium prefabları ve `.meta` dosyaları diskte bulundu; bağımlılıkların tamamlığı/Unity yüklemesi bu denemede doğrulanmadı. `Assets/_Game/Art/Fab/` Git dışında kalır; ham model/doku/animasyon/premium prefab GitHub'a yüklenmez. Takip edilmeyen `Assets/Mountain Terrain rocks and tree/` ve `ArtSource/` lisans/kaynak incelemesi tamamlanmadan stage edilmemeli. Gizli/public repository fark etmeksizin kaynak varlık paylaşım hakkı varsayılmaz.
Tüm 3D modeller ve ikonlar PLACEHOLDER'dır: Unity primitiflerinden (Cube, Cylinder, Sphere, Capsule) Editor kodu ile üretilir; harici model, doku, ses, font veya ücretli varlık YOKTUR. Hepsi proje sahibine aittir (üretim kodu bu repodadır). Ticari yayın öncesi PHASE 09'da değiştirilecek.

| Varlık | Durum | Kaynak / Lisans |
|---|---|---|
| 7 işlevsel bina (HQ, Kışla, Hastane, Lab, Çiftlik, Çelik Fab., Depo) + `Details_PH` (pencere, kapı çerçevesi, saçak, havalandırma, anten, HQ çanağı/direği) | Placeholder | Unity primitifleri, kendi içeriğimiz |
| "Military Base Props [PLACEHOLDER]": helikopter pisti, varil kümeleri, çit, jeneratör, radar çanağı, çalılar | Placeholder | Unity primitifleri, kendi içeriğimiz |
| Duvar, yol, kule, lamba, ağaç, kamyon, tank, konteyner, ev | Placeholder | Unity primitifleri, kendi içeriğimiz |
| PHASE 02.5: 7 bina için `Mil_Visual` (Core + Tier1..7), birleştirilmiş mesh asset'leri `Art/Models/Generated/` (bina başına yaklaşık 30–35; toplam boyut henüz ölçülmedi) | Geçici (Blender yok) | Unity primitifleri + Editor kodu, kendi içeriğimiz |
| PHASE 02.5: 25 `Mil_*` materyal (renk + metallic/smoothness, doku yok) | Geçici | Unity'nin yerleşik URP/Lit shader'ı, kendi içeriğimiz |
| Malzemeler (URP/Lit, düz renk) | Placeholder | Unity'nin yerleşik URP shader'ı, kendi içeriğimiz |
| UI ikonları (binalarda 2 harflik etiket, ör. "FD") | Placeholder (metin) | Kendi içeriğimiz |
| Yazı tipi | Unity'nin TMP varsayılanı (LiberationSans SDF) | SIL OFL (Unity paketiyle gelir; üçüncü taraf ekleme yok) |
| Ses / VFX | Yok | — |

Mobil uyumluluk notları: URP, çoğu prop `BatchingStatic`, gölge ve ışık sayısı düşük; gerçek cihaz performansı ölçülmedi.

20- **Tripo3D Unity Bridge** (`com.tripo3d.unitybridge` v1.0.14, İndirilenler ZIP): geliştirme aracı, oyunda yok; menü **Tools → Tripo Bridge**. Üretilen Tripo modelleri (HQ denemesi vb.) lisans onayı olmadan `Assets/_Game` altına alınmaz — prototip / FabInbox dışı.

	PHASE 02.5–09: Blender 5.3.0 kurulu; bazı FBX prototipler `Art/` altında (kendi üretimimiz). Nihai zombi hedefi: **FREE Zombie Male AAB** stil referansı (Asset Store; henüz import yok, lisans PHASE 09’da). Harici ticari model satın alınmadı. Tüm harici varlıklar lisansıyla buraya işlenir.


PHASE 02.5 eklenenler (hepsi kendi üretimimiz, dış varlık yok): 34 prosedürel SDF ikon PNG'si (`Resources/Icons`, `UiIconGenerator`); 25 `Mil_*` materyal; 7 bina için `Mil_Visual` prosedürel modeller (Unity içinde); URP_Low/Medium/High varlıkları; `GraphicsProfiles`; LOD1 kutu vekilleri (`Mil_LOD1`). Dış lisanslı varlık: yok.

- [PLACEHOLDER] Assets/_Game/Art/UI/AppIcon_PH.png: ureticilen Windows uygulama ikonu (DEADZONE logosu yok); kendi uretimimiz, lisans sorunu yok. Logo gelince degistirilir.

- [PLACEHOLDER] Scripts/Core/ProceduralAudio.cs: sentezlenmis ses efektleri ve dongu muzikleri (dosya yok, kurulum boyutuna etki etmez); lisans sorunu yok. Yayin surumunde lisansli muzik/ses ile degistirilecek.

## Blender uretimi (kendi icerigimiz, harici/lisansli dis varlik yok)
- Art/Models/BlenderBuildings/ (Barracks, FoodFarm, Headquarters, Hospital, ResearchLab, SteelFactory, Warehouse .fbx): ArtSource/Blender/build_base_buildings.py ile uretildi; sahibi proje. Durum: PROTOTIP (kalite dogrulama ART_PRODUCTION_PIPELINE.md).
- Art/Commanders/Models/ (marcus, mira, nyx, raven, viktor, engineer .fbx) ve Art/Commanders/Props/ (fictional_rocket.fbx, recon_drone.fbx): kendi uretimimiz, kurgusal tasarim; Generic rig (eski). Portreler Art/Commanders/Portraits/.
- Art/Characters/Marcus/Marcus_Proto.fbx: marcus.fbx'ten Tools/Blender/clean_character.py ile temizlenmis (serseri Icosphere silindi) Humanoid prototip; kendi icerigimiz.

- [PLACEHOLDER] Art/Effects/SoftDot_PH.png, Fx_Additive_PH.mat ve Prefabs/Effects/Fx_*_PH.prefab: MobileEffectsTools ile uretilen mobil parcacik efektleri; kendi icerigimiz. Harici doku/model/animasyon (Mixamo, Poly Haven, ambientCG, Meshy) henuz EKLENMEDI.
- PHASE 09.5 kalite ornegi (kendi uretimimiz, harici varlik/lisansli doku YOK; Tools/Blender/build_*.py ile Blender 5.3'te uretilir, dokular Cycles ile pisirilir): Art/Showcase/HQ/Headquarters_Q.fbx (+ _BaseMap/_Emission.png), Art/Showcase/Tile/Tile_Q.fbx (+ dokular), Art/Characters/Marcus_Q/Marcus_Q.fbx (+ _BaseMap.png; mevcut Marcus iskeleti ve animasyonlari korunur). Durum: ONAY BEKLIYOR; oyundaki prefab/sahneler degistirilmedi.


- [PLACEHOLDER] Dünya haritası 3D (WorldMapView/Terrain/Markers): tüm geometri ve doku çalışma zamanında koddan üretilir (primitifler, prosedürel doku); harici varlık, lisans veya kurulum boyutu etkisi yok. Gerçek zombi/bina modelleri PHASE 09'da `WorldMapMarkers` içinde değiştirilir.

- [HARICI, KULLANILMIYOR — V19 URP hazır] Assets/Mountain Terrain rocks and tree/ (Jermesa Studio, Unity Asset Store "Mountain Terrain, Rocks and Tree" 3.0, ücretsiz; kullanıcı hesabından 2026-11-28 alındı, yaklaşık 57 MB): 4 kaya seti, dağ arazisi, 1 ağaç, collision meshleri, PBR dokular, örnek sahne ve kamera scriptleri. **V19:** satıcının `URP Setup/URP Install.unitypackage` malzemeleri uygulandı (4 malzeme Built-in → URP Lit, GUID'ler aynı; orijinaller `C:\packet\DEADZONE_ASSET_FACTORY\01_Source\MountainTerrain_builtin_materials_backup`). Klasör artık `.gitignore` içinde. Henüz oyunda kullanılmıyor (GFX-005). Lisans: Asset Store EULA, ticari kullanım için lisans metni onaylanmalı.

## Fab / Epic paketleri (2026-11-29) — ayrıntı: FAB_ASSET_LIBRARY.md, kayıt: Docs/FabManifests/library.json
- [ENGELLİ — yerel kopya yok] 20 öncelikli Fab paketi (Industrial Area Hangar … Water Planes): liste bağlantısı, indirilmiş dosya ve doğrulanmış lisans yok; hiçbiri içe aktarılmadı.
- [İÇE AKTARILDI 2026-11-29] Sci-Fi Character 08 (Renegade) · Bugrimov Maksim · ücretsiz · **Fab Standard License** (fab.com/eula; ilan sayfasındaki lisans alanı boş, ücretsiz Fab içeriği Standard License) · AI kullanımı serbest, AI üretimi değil. `Art/Fab/Sci_Fi_Character_08/` (git dışı, dokular 4096→1024 px PNG, URP/Lit), oyun prefabı `Art/Fab/Premium/Marcus_Renegade.prefab` (Marcus premium modeli). LICENSE.txt her doku klasöründe.
- [DOĞRULAMA BEKLİYOR] Free Game Sound Effects Starter Pack (65 WAV) · Tiny Bat Products · ücretsiz · Unity+Unreal · lisans metni boş · **AI üretimi: evet**.
- [DOĞRULAMA BEKLİYOR — YALNIZ DOSYA İŞLEME] 60 Free Game UI Icons · Rasterloom · ücretsiz · Unity PNG · "AI kullanımına izin: hayır".
- [DOĞRULAMA BEKLİYOR — YALNIZ DOSYA İŞLEME] Moss Texture & Material Vol. 01 · ehsan vaezi · Unity · 4096 px · "AI kullanımına izin: hayır".
- [İÇE AKTARILDI 2026-11-29] FREE Zombie Male AAB · Studio New Punch · ücretsiz · **Standard Unity Asset Store EULA** (Extension Asset) · `Art/Fab/ZombieMale_AAB/` (git dışı, HDRP/test sahneleri alınmadı, dokular 2048→1024 px), oyun prefabı `Art/Fab/Premium/Zombie_Walker.prefab`. LICENSE.txt her doku klasöründe.

## V19 — gerçek Fab/Asset Store kaynakları (2026-11-29) · kayıt: Docs/FabManifests/library.json
Kaynak: `C:\packet\VaultCache\FabLibrary` (salt okunur kullanıldı) ve `%APPDATA%\Unity\Asset Store-5.x`. Hepsi resmî **Unity biçimi** (.unitypackage); UE içerik/`.uasset` alınmadı. Fab paketlerinde entitlement kaydı var; **lisans kademesi (Fab Standard: Personal/Professional) meta veride yok → yayın build'inden önce fab.com > Library'de doğrulanmalı** (kayıtta `licenseVerified: false`, durum NeedsVerification).
- [İÇE AKTARILDI, DOĞRULAMA BEKLİYOR] Construction Site VOL. 1 · Dekogon Studios · **NoAI** (`isAiForbidden: true` — dosya/render AI hizmetine gönderilmez) · 15 prop → `Assets/_Game/Art/Fab/Construction/` (git dışı) · LOD0 toplam 46.233 üçgen (SM_LightGenerator_01a 26.246) · doku 64×2048 TGA → 1024/512 PNG, 750,8 → 56,5 MB.
- [İÇE AKTARILDI, DOĞRULAMA BEKLİYOR] Construction Site VOL. 2 · Dekogon Studios · **NoAI** · 12 prop → aynı klasör · LOD0 73.163 üçgen (beton mikseri 17.473, silindir 11.111 → içe aktarmada Mesh LOD) · doku 565,3 → 45,6 MB · pakette jeneratör/fan/havalandırma yok.
- [İÇE AKTARILDI, SAHNEDE DEĞİL] Stone Golem · buxoided · AI serbest · `Assets/_Game/Art/Fab/StoneGolem/` (git dışı) · 21.892 üçgen, 60 kemik özel iskelet, **animasyon yok** · doku 9×4096 → 2048 PNG, 113,8 → 37,3 MB · URP Shader Graph.
- [DEĞERLENDİRİLDİ, İÇE AKTARILMADI] Starter Assets FP/TP Character Controllers · Unity Technologies · strateji oyununa katkısı yok; paket `manifest.json` taşıdığı için içe aktarma bağımlılık değiştirebilir.
- Satıcı import hatası düzeltildi: Dekogon `_MS`/`_AO` haritaları sRGB işaretli → `FabConstructionImportRules` doğrusal yapar (+ Android ASTC 6×6, Mesh LOD).


## Araştırma arayüzü ikonları (2026-12-01)
- Teknoloji düğümleri ve beş dal kartı, çalışma anında üretilen `HexArt` prosedürel ikonlarını ve mevcut HUD ikon paketini kullanır (`_PH`).
- Nihai sanat geldiğinde: 5 dal kartı, 72 teknoloji düğümü ve kategori ikonları için atlas (300 MB arayüz bütçesi içinde), ardından `UiIcons` eşlemesi güncellenecek.
- Yeni harici varlık eklenmedi; 5 GB kurulu boyut sınırı korunur.


## Eksik beklenen paket (2026-12-01)
- 8.txt kapsamında `ArtIncoming/DEADZONE_Pack_01/` (4×4 ikon atlası + sinematik kale arka planı) bekleniyor; projede bulunamadı. Gelince 128×128 sprite'lar, atlas import ayarları ve login/yükleme arka planı işlenecek; kaynak görseller `Assets` dışında korunacak.

## Giriş ekranı / gece-gündüz (2026-12-01)
- Premium giriş katmanı (`LoginScreenDecorator`) mevcut `LoadingIllustration_PH` prosedürel dokusunu ve `UIColors` paletini kullanır; yeni harici varlık eklenmedi.
- WM.08 hava parçacıkları mevcut `Resources/Effects/Fx_Additive_PH.mat` + `SoftDot_PH.png` (kendi üretimimiz) üzerinden çalışır; yeni doku yok.
- İkon atlası ve sinematik arka plan hâlâ `ArtIncoming/DEADZONE_Pack_01/` bekliyor (B-034).

## Üs donatı propları (2026-12-02)
- `Assets/_Game/Resources/Models/BaseProps.fbx` + `BaseProps_BaseMap.png`, `BaseProps_Emission.png`: 8 özgün prop (sandık, varil, kum torbası, jeneratör, anten, mühimmat kutusu, yakıt pompası, tezgâh). `ArtSource/Blender/build_base_props.py` ile Blender 5.3'te üretildi; tek 1024 atlas + tek malzeme; sahibi proje, harici varlık yok.
- `BasePropDressing` Base sahnesinde 10 yerleşim; collider yok, seçimi engellemez; düşük poligon, mobil bütçe içinde.
