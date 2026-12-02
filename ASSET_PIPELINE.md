# ASSET_PIPELINE — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Kaynak dokümanlar: `BLENDER_PIPELINE.md`, `ART_PRODUCTION_PIPELINE.md`, `ART_DIRECTION.md`, `ASSET_REGISTER.md`

## 1. Üretim hattı

```
ArtSource/Blender/*.py  (kaynak, git dışı değil — repoda)
        │  blender --background --python <script> -- <out>
        ▼
Assets/_Game/Art/Models/**  (FBX + dokular)
        │  Unity import ayarları (aşağıda)
        ▼
Prefabs/**  →  sahneler (Base, Battle, World)
```

- Blender 5.3.0: `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe` (komut satırı doğrulandı).
- Mevcut üretici betikler: `Tools/Blender/build_base_buildings.py` (7 bina), `build_hq.py` (HQ Core+Tier1–7), `build_marcus.py` (mevcut iskeleti koruyan Marcus), `build_tile.py` (22×22 m harita karosu), `make_lods.py` (statik modeller için LOD1/2), `ArtSource/Blender/build_base_props.py` (8 üs donatı propu, tek 1024 atlas).
- Marcus mobil LOD ayrı araçla üretildi: `Assets/_Game/Scripts/Editor/MarcusMobileLodTools.cs` → `Marcus_Renegade_Mobile.prefab`.

## 2. Zorunlu kurallar (kod ve testlerle korunur)

| Kural | Uygulama |
| --- | --- |
| Bina kimliği/seviye/kayıt/collider/seçim değişmez | Yeni model mevcut prefab kökü altında `Visual` alt nesnesi olarak eklenir (`BlenderBuildingModels.Apply`) |
| 1 birim ≈ 1 metre, pivot bina tabanı | Blender ihracı `apply_scale_options='FBX_SCALE_ALL'`, `bake_space_transform=True` |
| Ortak materyal kütüphanesi | `Mil_*` materyalleri `MilitaryMaterials.Get` ile eşlenir; rastgele materyal yasak |
| Doku tavanı | Karakter 1024/2048, ikon 128, büyük harita atlasları sınırlı; `ArtPipelineTests` ve `AssetManifestTests` ihlali yakalar |
| Lisans kaydı | Her harici varlık `ASSET_REGISTER.md` + `Docs/FabManifests/library.json`; NoAI varlıklar AI hizmetine gönderilmez |
| 5 GB bütçe | `ProjectBudgetTests` kategorileri ve büyük dosya koruması; build boyutu raporlanır |
| Placeholder işareti | `_PH` / `[PLACEHOLDER]`; final sanat gelince isimden düşürülür |

## 3. Unity import ayarları

- Texture Type: Sprite (2D and UI) — ikonlarda mipmap kapalı, Read/Write kapalı, ASTC (Android).
- Model: Read/Write kapalı, Generate Colliders kapalı, Optimize Mesh açık, Mesh Compression Medium.
- Animasyon: Humanoid retarget; `Humanoid_Shared.controller` + komutan başına controller.
- Sprite Atlas: ikonlar `Resources/Icons` altında toplanır; 8.txt atlası gelince `SpriteAtlas` grubu eklenecek.

## 4. Doğrulama

1. Blender ihracı sonrası `asset_audit.py` (kırık referans/çift GUID).
2. Unity batch: ilgili EditMode testleri (`ArtPipelineTests`, `FabConstructionAssetTests`, `BuildingKademeTests`).
3. Görsel: gerçek oynanabilir build'de `-hqtour` turu + ekran görüntüsü.
4. Cihaz ölçümü ayrı ve zorunludur; editör ölçümü cihaz yerine geçmez.

## 5. Bilinen sınırlar

- Altı komutan modeli düşük poligonlu prototiptir; 7.txt'nin 12–25 K üçgenlik sinematik kalite hedefi karşılanmadı.
- Asker/araç ailesi ve zombi varyantları için ayrı üretim seti yok (tek premium `Zombie_Walker` + prosedürel kalabalık).
- Fab/Asset Store paketleri git dışında tutulur; temiz klonda lisanslı varlık testleri atlanır (bilinçli).
