# FAB_ASSET_LIBRARY — Fab ve Epic varlık kütüphanesi

> **V19 (2026-11-29):** `C:\packet\VaultCache\FabLibrary` içinde 3 paket: `Construction_Site_VOL__1_-_Supply_and_Material_Props-ba44a508`, `Construction_Site_VOL__2_-_Tools__Parts__and_Machine_Props-079a0cd7`, `Stone_Golem-89b16c3a` (her biri `unity/*.unitypackage` + metadata + küçük resim). Önbellek değiştirilmedi; çalışma kopyaları `C:\packet\DEADZONE_ASSET_FACTORY\{01_Source,04_Blender_Optimized,05_Unity_Ready,08_Reports}`. Ayrıntı: [[ASSET_REGISTER]] V19, `Docs/FabManifests/library.json`.

> Güncelleme: 2026-11-29 · Kayıt dosyası: `Docs/FabManifests/library.json` (kurallar: `AssetManifestRules`, testler: `AssetManifestTests`). **Güncel durum:** iki yeni Unity Asset Store paketi önbellekte, UE 5.8 kurulum dosyası mevcut; henüz import/lisans doğrulaması yapılmadı. Fab paketlerinin önceki denetimi aşağıda tarihsel kayıt olarak korunur. V4.0 yeniden doğrulaması önceliklidir.

## V4.0 yeniden doğrulama (bu çalışma)
- **FREE Zombie Male AAB** artık Asset Store önbelleğinde doğrulandı: `Studio New Punch/3D ModelsCharactersHumanoids/FREE Zombie Male AAB.unitypackage`.
- **First Person / Third Person Character Controllers** artık önbellekte doğrulandı: `Unity Technologies/3D ModelsCharacters/First Person Third Person Character Controllers.unitypackage`.
- **Unreal Engine 5.8:** `C:/Program Files/Epic Games/UE_5.8/Engine/Build/Build.version` mevcut. Çalıştırılmadı; Fab/Bridge eklentileri henüz doğrulanmadı.
- Paketlerin içeriği, lisans metni, sürümü ve rig/animasyonları henüz incelenmedi; **indirilmiş olmak entegrasyon veya lisans onayı değildir**. Aşağıdaki eski “yok” satırları önceki denetimin tarihsel sonucudur.
- **60 Free Game UI Icons: KULLANICI TARAFINDAN REDDEDİLDİ.** İndirilmeyecek, import edilmeyecek ve kullanılmayacak. Eski aday kaydı bu kararla geçersizdir.
- Ağır işlem öncesi RAM/commit ölçümü ve paket açma komutları araç izin denetiminin zaman aşımı nedeniyle çalıştırılamadı. Import/build başlatılmadı.

## 1. Makinede neye erişilebildi

| Kontrol | Sonuç |
| --- | --- |
| Epic Games Launcher | Kurulu (`C:\Program Files\Epic Games\Launcher`). **V10.1:** Industrial Area Hangar otomatik indirilemedi (TOOL-009 + boş VaultCache); bkz. `Tools/V10_HANGAR_DOWNLOAD.md`. |
| Fab yerel önbelleği `ProgramData\Epic\EpicGamesLauncher\VaultCache\FabLibrary\listings_v1.db` | Var, ama **0 kayıt** (`local_listing`, `download_meta`, `listing_acquisition` boş). İndirilmiş Fab paketi yok. |
| `*.uasset`, `*.umap`, `*.unitypackage`, `*.uplugin` (Belgeler, Masaüstü, İndirilenler, Unity AppData) | Yok. Tek önbellekli Asset Store paketi `Mountain Terrain, Rocks and Tree` (zaten projede, kullanılmıyor). |
| `FREE Zombie Male AAB` | Projede ve önbellekte **yok** (`ASSET_REGISTER.md` de "henüz import yok" diyor). |
| Fab eklentisi (`AppData\Local\FabPlugins`) | DCC dışa aktarma eklentisi; indirme için kullanıcının Fab oturumu gerekir. |

Sonuç: paketleri edinmek veya indirmek kullanıcı hesabıyla yapılabilir; bu görev hesaplara müdahale etmeyi, satın almayı ve abonelik açmayı yasakladığı için yapılmadı.

## 2. Herkese açık liste sayfasıyla doğrulananlar (29 Kasım)

| Paket | Satıcı | Fiyat | Motor/biçim | Lisans metni | Yapay zekâ bayrakları | Durum |
| --- | --- | --- | --- | --- | --- | --- |
| **Sci-Fi Character 08 (Renegade)** (Marcus) | Bugrimov Maksim | Ücretsiz | Unreal Engine ve **Unity** | Sayfada boş ("-") | AI kullanımına izin: evet · AI üretimi: hayır | DOĞRULAMA BEKLİYOR. Satıcıya göre keskin nişancı tüfeği ayrı dış bağlantıdan iniyor. |
| Free Game Sound Effects Starter Pack (65 ses) | Tiny Bat Products | Ücretsiz | Unity ve Unreal; **WAV 48 kHz 24 bit** | Boş; açıklama "royalty-free" diyor | AI kullanımına izin: evet · **AI üretimi: EVET** | DOĞRULAMA BEKLİYOR. Sesler yapay zekâyla üretilmiş; mağaza beyanında not edilecek. |
| 60 Free Game UI Icons | Rasterloom | Ücretsiz | Unity (256 px PNG, beyaz/siyah) | Açıklama: ticari serbest, atıf gerekmez, paket olarak yeniden dağıtılamaz | **AI kullanımına izin: HAYIR** · AI üretimi: hayır | DOĞRULAMA BEKLİYOR. **YALNIZ DOSYA İŞLEME:** hiçbir yapay zekâ aracı dosyaları açmaz, görüntülemez, ekran görüntüsüne almaz. |
| Moss Texture & Material Vol. 01 | ehsan vaezi | Yapılandırılmış veride 0 TRY (fiyat lisans seçicisinin arkasında) | Unity (4096 px PNG, .sbsar, .unitypackage, URP) | Boş | **AI kullanımına izin: HAYIR** · AI üretimi: hayır | DOĞRULAMA BEKLİYOR. YALNIZ DOSYA İŞLEME. 4096 px haritalar mobil için 1024/512 px'e düşürülecek. |

Lisans alanı üç sayfada da boştur; gerçek lisans (Standard/Professional/UE-only) yalnızca oturum açıp lisansı seçince görünür. Bu yüzden hiçbiri "Hazır" sayılmaz. Kullanıcı indirdikten sonra lisans metni kayda alıntılanır ve `licenseVerified` açılır.

## 3. Öncelik listesindeki 20 paket

Industrial Area Hangar · Modular Building Set · Bunker · Truck and Trailers · FPS Weapon Bundle · Bossy Enemy Animation Pack · Construction Site VOL. 1 · Construction Site VOL. 2 · Pro Icon Pack · City Subway Train Modular · Temperate Vegetation · Winter Forest Set · Necro's Utility Material Pack · Procedural Nature Pack Vol. 1 · Modular SciFi Season 1 Starter · Automotive Materials · City Park Environment Collection · Open World Demo Collection · Tree Bark Collection · Water Planes.

Hepsi için: liste bağlantısı verilmedi, yerel kopya yok, hesap hakkı bu makineden okunamıyor → **ENGELLİ (yerel kopya ve lisans doğrulaması yok)**, kayıtta `Blocked`/`NeedsVerification`. Özel notlar: Procedural Nature Pack ve Water Planes Unreal'a özgü (prosedürel/su gölgesi) olabilir, Unity'ye mesh ve doku olarak pişirilir; Open World Demo Collection büyük olasılıkla Unreal ağırlıklıdır, lisansı kullanımdan önce okunur.

## 4. Kullanıcıdan gereken tek adım

1. Fab'da paketi kütüphaneye ekle ve **Unity biçimini** (ya da FBX/PNG/WAV) indir.
2. Dosyaları `FabInbox/<paket-kimliği>/` klasörüne koy (`library.json`'daki `id`). Bu klasör `.gitignore`'dadır; ham lisanslı dosyalar depoya girmez.
3. Lisans metnini sayfadan kopyalayıp bu kayda yapıştır (ya da bana yapıştır). Ben `licenseVerified`/`downloaded` alanlarını güncelleyip içe aktarma, mobil optimizasyon ve test adımlarını yürütürüm.

AI kullanımına izin verilmeyen paketler (ikonlar, yosun) için ekran görüntüsü doğrulamasını proje sahibi yapar; ben yalnızca dosya düzeyinde içe aktarırım ve otomatik (görüntü göndermeyen) kontroller çalıştırırım.

## 5. Kurallar (kodda zorlanır)

- Unreal-only lisans, ücretli paket, başka oyundan çıkarılmış varlık: her zaman ENGELLİ.
- Lisansı doğrulanmamış ya da dosyası makinede olmayan paket: içe aktarılmaz.
- Unreal Blueprint/Niagara/C++ eklentisi kopyalanmaz; efektler Unity'nin kendi sistemleriyle yeniden kurulur.
- 2048 px üstü doku için kayıtta küçültme planı şarttır; ham koleksiyonlar derlemeye girmez; toplam 5 GB sınırı geçerlidir.
- Ham lisanslı dosyalar herkese açık depoya yüklenmez (push yapılmaz; ayrıca `.gitignore`).

## 6. Bu aşamada Fab'dan bağımsız tamamlanan altyapı
- Tamamlandı: kayıt ve kural altyapısı (`AssetManifestRules`, `Docs/FabManifests/library.json`, `AssetManifestTests` 10 test), `.gitignore` kuralları, bu belge.
- Tamamlandı: **merkezî ses yöneticisi** (`AudioService`, `AudioCategory` 9 grup, `SoundIds` 17 kimlik, `SoundCatalog`, `SoundPlayback` bekleme/üst üste binme/varyasyon kuralları, cihaz başına ana/grup ses ve sessize alma). Klip olmayan kimlik sessizdir; düğme tıklaması (`ui.click`) ve inşaat bitişi (`building.upgrade.done`) bağlı. Ses paketi gelince yalnız `SoundCatalog.asset` doldurulur (klipler `Assets/_Game/Audio/Fab/`, git dışı). Testler: `AudioModelTests` 10, `AudioServicePlayModeTests` 2.
- Tamamlandı: **premium kahraman ekranı** (`HeroPreviewScreen`): gerçek zamanlı 3D önizleme, karanlık hangar sahnesi (yer tutucu `_PH` sahne elemanları), stüdyo ışıkları (anahtar/kenar/dolgu), sürükleyerek döndürme, kıstırma/tekerlekle yakınlaştırma, giyili ekipman ve güç listesi, 1080×1920'de görsel doğrulandı. Hero ekranında portreye (3D etiketli) dokununca açılır. Model `HeroDefinition.modelPrefab` alanından gelir: **Renegade gelince yalnız bu alan değişir**. Görsel doğrulamada komutan FBX'lerinde artık bir Icosphere bulundu (B-016), önizleme gizliyor. Testler: `HeroPreviewPlayModeTests` 2.
- Planlı (yapılmadı): Renegade entegrasyonu ve animasyonlar (paket yok), silah/zırh ayrı mesh bağlama, bina görsel aşamaları, dünya haritası zombi LOD'u. Ayrıntı: `NEXT_TASK.md`.
