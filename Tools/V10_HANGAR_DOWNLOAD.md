# V10.1 — Industrial Area Hangar (otonom indirme runbook)

**Listing:** [Industrial Area Hangar](https://www.fab.com/listings/843b02a2-efd6-4932-8959-291bec8733e3) · `fab-industrial-area-hangar` · `843b02a2-efd6-4932-8959-291bec8733e3`

## Neden ajan indiremedi (2026-11-29)

| Kontrol | Sonuç |
| --- | --- |
| TOOL-009 | Shell/PowerShell/OmniRoute Bash → sınıflandırıcı timeout; Launcher başlatılamadı |
| VaultCache | `ProgramData\Epic\EpicGamesLauncher\VaultCache\FabLibrary\listings_v1.db` boş |
| Projede Hangar dosyası | Yok (`**/*Hangar*` taraması 0) |
| UE 5.8 | `C:/Program Files/Epic Games/UE_5.8` (belgede; bu oturumda çalıştırılmadı) |

Epic indirme **hesap oturumu + Launcher GUI** veya Epic’in resmi istemcisi gerektirir; CDN korsan yolu yok.

## Yöntem A — Epic Games Launcher (tercih)

1. `C:\Program Files\Epic Games\Launcher\Portal\Binaries\Win64\EpicGamesLauncher.exe` aç.
2. **Fab** → **Library** → *Industrial Area Hangar*.
3. Sahiplik doğrula → **Download**.
4. Format: **Unity** varsa onu seç; yoksa **Unreal** + sonra export (Yöntem C).
5. İndirilen arşivi kopyala:
   - `DEADZONE_ASSET_FACTORY/01_Source/IndustrialAreaHangar/` veya
   - `FabInbox/fab-industrial-area-hangar/` (proje `.gitignore`).

## Yöntem B — Fab web (oturum açık)

1. Listing URL → **Add to Library** (zaten var) → **Download**.
2. Lisans seçicisinden metni kopyala → `DEADZONE_ASSET_FACTORY/07_License_Records/industrial-area-hangar.txt`.

## Yöntem C — UE 5.8 staging

Geçici proje: `DEADZONE_Asset_Staging` (Unity repo **dışında**).

1. UE 5.8 ile boş proje oluştur.
2. Fab / Epic eklentisi ile paketi Content’e ekle.
3. FBX/PNG export → `DEADZONE_ASSET_FACTORY/03_Exported/IndustrialAreaHangar/`.
4. UE kapat → Blender LOD → `05_Unity_Ready/IndustrialAreaHangar/`.
5. Unity: `Assets/_Game/Art/Environment/IndustrialAreaHangar/` (onaylı lisans sonrası).

## Sonraki otomasyon (dosya indikten sonra)

```powershell
# P0 önce
python -I Tools\fix_repo_line_prefix.py

# Kayıt güncelle (indirme + lisans metni sonra)
# Docs/FabManifests/library.json → fab-industrial-area-hangar: downloaded, licenseQuote, licenseVerified

# Unity batch (Editor kapalı)
pwsh -NoProfile -File Tools\_run_em_local.ps1 -Platform EditMode -Filter "Deadzone.Tests.AssetManifestTests"
```

## Kuyruk (PHASE 10)

Modular Building Set, Procedural Nature, Construction 1/2, Treasures Vol. 1, Fine Gold Bar — aynı akış; ücretli satın alma yok.