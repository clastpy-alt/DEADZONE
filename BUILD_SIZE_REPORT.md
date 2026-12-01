# BUILD_SIZE_REPORT — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Sınır: **5.000.000.000 bayt (5 GB), kurulu oyun + tüm indirilen içerik dahil**

## 1. Ölçülen değerler

| Öğe | Boyut | Kanıt |
| --- | --- | --- |
| Windows Playtest v0.20.0 (Development) | **286 MB** | `Builds/Windows/Playtest` klasörü, 2026-12-01 23:30 (savaş çevresi dahil); `-hqtour` ve `-logintour` PASS. Genişletilmiş login turu (02_servers) build'i sistem bellek baskısıyla durduruldu; **önceki çalışan build korunuyor** |
| Editör `Assets/` toplamı | **400,2 MB** | `python -I Tools/asset_audit.py` |
| 10 MB üzeri tek dosya | 0 | aynı denetim |
| Android kurulu boyut | **ölçülmedi** | Android build ortamı/cihaz yok (TOOL-006) |
| iOS kurulu boyut | **ölçülmedi** | macOS/iOS ortamı yok |

> Windows Development build boyutu, mağaza kurulum boyutunun vekili değildir; yalnız geliştirme doğrulamasıdır. Android ölçümü yapılmadan 5 GB hedefi "doğrulandı" sayılmaz.

## 2. Bütçe kategorileri (PERFORMANCE_BUDGET.md)

| Kategori | Plan (MB) | Not |
| --- | --- | --- |
| Doku/materyal | 1.350 | Fab dokuları 1024 px'e düşürüldü |
| 3D model | 900 | Blender binalar düşük poligon; Marcus LOD'lu |
| Animasyon + sinematik | 450 | Sinematik video yok; klip boyutu küçük |
| Harita/sahne/ortam | 500 | Dünya haritası kodla üretiliyor |
| Müzik/efekt/seslendirme | 450 | Şu an prosedürel (neredeyse 0 dosya) |
| Arayüz + font + VFX | 300 | İkonlar 128 px |
| Motor + kod + platform | 250 | Windows Development 286 MB (ölçüm) |
| Cihazda tutulan veri/önbellek | 300 | Save + önbellek |
| Gelecek güncellemeler | 500 | Rezerv |
| **Toplam** | **5.000** | Planlanan kullanım 4,5 GB, rezerv 0,5 GB |

## 3. Koruma mekanizmaları

- `ProjectBudgetTests`: 5 GB mutlak sınır, kategori toplamı, büyük dosya kopyası ve lisanssız `Resources` setleri.
- `asset_audit.py`: 10 MB üzeri dosya raporu, çift GUID, kırık referans.
- Fab dokuları içe aktarmada 4096 → 1024/2048 px, ASTC hedefi (`FabConstructionImportRules`, `FabPremiumModels`).
- Build klasörü git dışı (`.gitignore: /Builds/`).

## 4. Dürüst sonuç

- Windows Development build **286 MB**; 5 GB sınırının çok altında.
- Android/iOS kurulu boyut ölçülmedi; mağaza yayını için ayrıca ölçülmelidir.
- Gelecek 8.txt sanat paketi ve lisanslı ses eklendiğinde bütçe yeniden raporlanmalıdır.
