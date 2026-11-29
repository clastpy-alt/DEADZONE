# S+ Graphics Overhaul V1.0

> **V20:** GFX-003 Unity'de çalışıyor ve test edildi (yükseltmede 11 prop, bitince/iptalde kalkar, kayıt-yükle tek grup). Construction/Golem dokuları import kurallarıyla (1024/512, Golem 2048, Android ASTC 6×6, Mesh LOD). Lisans kademesi hâlâ doğrulanmadı → yayın build'ine alınmadan önce fab.com kontrolü.

> **V19 durumu (2026-11-29):** Gerçek kaynaklar bulundu ve işlendi — Construction Vol.1 (GFX-003, inşaat sahası kodu yazıldı), Vol.2 (GFX-004, 12 prop hazır), Stone Golem (GFX-006, sahnede değil), Mountain Terrain URP (GFX-005). Industrial Area Hangar hâlâ yok (GFX-002 `[!]`). Unity derleme/test/ekran görüntüsü RAM engeli nedeniyle bekliyor; hiçbir görsel "tamamlandı" sayılmaz. Mobil FPS ölçülmedi.

Amaç: lisanslı Fab paketleriyle askeri üs ve çevre görsellerini yükseltmek; mekanik, ekonomi ve kayıt bozulmaz. **Başlangıç:** DZ-001/002/003 checkpoint (Unity test + yerel commit) tamamlandıktan sonra.

## Fab paketleri (sahiplik — kullanıcı onayı)

| # | Paket | Yayıncı | Fab |
| --- | --- | --- | --- |
| 01 | Industrial Area Hangar | Kyrylo Sibiriakov | [listing](https://www.fab.com/listings/843b02a2-efd6-4932-8959-291bec8733e3) |
| 02 | Modular Building Set | PurePolygons | kütüphane |
| 03 | Procedural Nature Pack | PurePolygons | kütüphane |
| 04 | Construction Site Vol. 1 | Dekogon Studios | [listing](https://www.fab.com/listings/ba44a508-bfa5-444c-bbf4-69e8b5dee530) |
| 05 | Construction Site Vol. 2 | Dekogon Studios | [listing](https://www.fab.com/listings/079a0cd7-72e5-40d3-bc91-2ffff6bf1782) |
| 06 | Treasures Vol. 1 | — | [Fab](https://fab.com/s/014bb41fe8ac) |
| 07 | Fine Gold Bar | — | [Fab](https://fab.com/s/d3332907d50f) |

İndirme: Epic Fab → Unity formatı (öncelik A). `listings_v1.db` boş olsa bile Epic Launcher / Fab Library ve resmi export yollarını kontrol et. UE-only ve lisansı belirsiz varlık yok. NoAI paketler AI araçlarına gönderilmez.

## devamm kuyruğu (00_DASHBOARD ile senkron)

- `[ ]` P2 **GFX-001** · Asset Factory + 7 paket lisans/yerel dosya · bağımlı: DZ-003 · `DEADZONE_ASSET_FACTORY/`
- `[ ]` P2 **GFX-002** · Industrial Area Hangar — URP dikey dilim · bağımlı: GFX-001
- `[ ]` P3 **GFX-003** · Modular Building Set — şehir test sahnesi · bağımlı: GFX-002
- `[ ]` P3 **GFX-004** · Procedural Nature — bake mesh + mobil LOD · bağımlı: GFX-002
- `[ ]` P3 **GFX-005** · Construction Vol.1/2 — inşaat dekor · bağımlı: GFX-002
- `[ ]` P3 **GFX-008** · Treasures + Fine Gold Bar — ödül/görsel (ekonomi değişmez) · bağımlı: GFX-001
- `[ ]` P2 **GFX-006** · Vertical slice + `Docs/Screenshots/graphics_overhaul_v1/` · bağımlı: GFX-002..005
- `[ ]` P2 **GFX-007** · Regresyon testleri · bağımlı: GFX-006

Mobil: `PERFORMANCE_BUDGET.md`. FPS yalnız cihaz ölçümü.

## İşlem sırası (RAM)

Unreal export → UE kapat → Blender → Unity import. Aynı anda UE+Blender+Unity batch çalıştırılmaz.