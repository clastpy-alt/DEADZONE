# PERFORMANCE_REPORT

> **V21 GFX-005 (masaüstü batch, cihaz değil):** doğa katmanı en kötü durum 128.341 üçgen (HIGH, tüm harita), başlangıçta 24.081 üçgen / +4 renderer (toplam 52 < 80). LOW: %50 yoğunluk, dağ yok.

> **V20 (masaüstü, batch, cihaz değil):** bir inşaat sahası = 11 prop; LOD0 üçgen bütçe testi (prop ≤ 30.000, saha ≤ 120.000) geçti. Draw call/SetPass/GPU süresi ölçülmedi (profiler koşusu yok). Mobil FPS doğrulanmadı.

> **V19 varlık ölçümü (2026-11-29, Blender ile gerçek üçgen; Unity/cihaz ölçümü DEĞİL):** Construction Vol.1 alt kümesi 15 prop / 46.233 üçgen / doku 56,5 MB (ham 750,8 MB) · Vol.2 12 prop / 73.163 üçgen / 45,6 MB (ham 565,3 MB) · Stone Golem 21.892 üçgen / 37,3 MB (ham 113,8 MB). Ham Fab toplamı ~981 MB disk; build'e yalnız sahnede/Resources'ta başvurulanlar girer, ASTC 6×6 sıkıştırmayla. Draw call / SetPass / doku belleği / FPS **ölçülmedi** (Unity batch RAM engeli).

Üretim: 2026-11-26 20:36 (Unity 6000.6.10f1). **Statik analiz**: proje dosyaları ve editörde açılan Base sahnesi. Cihaz FPS / RAM / ısınma ölçümü DEĞİLDİR; bu satırlar PERFORMANCE_BUDGET.md'de "ÖLÇÜLMEDİ" kalır.

**Rapor notu · 28 Kasım 2026.** Aşağıdaki tablo o tarihteki ölçümleri ve tarihsel 3 GB bütçeyi korur. Güncel mobil yayın tavanı tüm indirilen içerik dahil 5 GB (5.000.000.000 bayt). Plan 4,5 GB, rezerv 0,5 GB, ilk indirme hedefi 300–500 MB. Mobil cihaz ölçümü bekliyor. Bkz. PERFORMANCE_BUDGET.md.

## Proje varlık boyutları (Assets/_Game, kaynak dosya; build boyutu değil)
| Kategori | MB | Bütçe (MB) |
|---|---|---|
| Doku | 0,44 | 900 |
| 3D modeller (mesh) | 9,62 | 650 |
| Materyal | 0,29 | - |
| Ses | 0,00 | 250 |
| Prefab / sahne | 3,92 | - |
| Kod | 0,65 | 200 |
| Diğer | 0,28 | - |
| **Toplam** | **15,20** | 3000 |

## Base sahnesi (editör, aktif nesneler)
- Aktif MeshRenderer: 593 (statik: 478)
- Üçgen (LOD0, tüm bina katmanları dahil; kamera kırpması yok): 191.676 (bütçe: Düşük ≤150 bin, Orta ≤250 bin, Yüksek ≤400 bin)
- Benzersiz materyal: 51
- Draw call sayısı burada HESAPLANMAZ; Game > Stats / Frame Debugger ile editörde ölçülür.

## Grafik profilleri (ayar; hedef FPS ölçülmedi)
- Low: hedef 30 FPS, LOD bias 0,7, post-process kapalı, yumuşak gölge kapalı, sis kapalı
- Medium: hedef 45 FPS, LOD bias 1,0, post-process açık, yumuşak gölge kapalı, sis açık
- High: hedef 60 FPS, LOD bias 1,4, post-process açık, yumuşak gölge açık, sis açık


## Ölçüm — Windows playtest (2026-11-27, v0.10.0) — YALNIZ PC
Araç: `measure_windows.ps1` (PerformanceProbe, `-perfprobe 20 -perfscene Base`). Bu bir **mobil cihaz ölçümü DEĞİLDİR**; hiçbir mobil hedef karşılandı sayılmaz.

| Değer | Sonuç |
|---|---|
| Cihaz | MS-7D14, Radeon RX 580, 16 GB RAM |
| Çözünürlük / kalite | 540x960, Yüksek (development build) |
| Sahne | Base, 20 sn |
| Ortalama FPS | 60,0 (kare 16,67 ms; p50/p95/p99 16,67–16,68 ms; en kötü 16,81 ms) |
| Ayrılan bellek | 164 MB (Mono 5,3 MB) |

Not: 60 FPS hedefi bu PC'de kilitli çalışıyor; bu, gerçek 4 GB Android cihazlarda 30/60 FPS hedefinin sağlandığını GÖSTERMEZ. Android ölçümü için cihaz ve Android Build Support gerekir.

### Panel açıkken ölçüm (2026-11-27, v0.12.0, PC — mobil DEĞİL)
`measure` bayrakları: `-perfprobe 15 -perfscene Base -perftab <Sekme>`. RX 580, 540x960, Yüksek.

| Sekme | Ortalama FPS | p99 | En kötü kare | Bellek |
|---|---|---|---|---|
| Harita (1024 karo, havuzlu) | 60,0 | 16,7 ms | 17,0 ms | 172 MB |
| Birlikler (1 sn yenileme) | 59,7 | 21,6 ms | 23,6 ms | 170 MB |
| Sezon | 60,0 | 16,7 ms | 16,7 ms | 169 MB |
| İttifak | 60,0 | 16,7 ms | 16,8 ms | 168 MB |

Not: Birlikler sekmesindeki küçük sıçrama (23,6 ms) saniyelik yeniden çizimden gelir; mobilde ölçülmedi, ölçülene kadar risk olarak not edilir (azaltma: satır havuzu).

## v0.20.0 PC ölçümü (2026-12-02, gece/gündüz + hava + proplar) — mobil DEĞİL
`Builds/Windows/Playtest` gerçek build, `-perfprobe 15 -perfscene Base -perftab Map -perfquit`.

| Ölçüt | Değer |
| --- | --- |
| Ortalama FPS | **59,99** |
| Ortalama / p50 / p95 / p99 | 16,67 / 16,67 / 16,67 / 16,67 ms |
| En kötü kare | 17,04 ms |
| Ayrılan bellek | **225 MB** (Mono 14 MB) |
| Çözünürlük / kalite | 540×960 / High |
| GPU / RAM | Radeon RX 580 / 16 GB (MS-7D14) |

Not: Bu bir Windows PC ölçümüdür; 4 GB Android cihaz performansının kanıtı değildir. Android ölçümü TOOL-006 nedeniyle yapılamıyor.

## v0.20.0 preset ölçümü (2026-12-02 14:0x) — PC, mobil DEĞİL
Gerçek build, `-perfprobe 12 -perfscene Base -perftab Map -perfquality <preset> -perfquit`, RX 580, 540×960.

| Preset | Ortalama FPS | p99 | En kötü | Bellek |
| --- | --- | --- | --- | --- |
| LOW | **30,0** | 33,36 ms | 33,51 ms | 225 MB |
| MEDIUM | **45,0** | 22,23 ms | 22,42 ms | 225 MB |
| HIGH | **60,0** | 16,70 ms | 16,95 ms | 226 MB |

Profil hedefleri (30/45/60) bu PC'de tam olarak tutuyor; bellek presetler arasında ~225 MB'ta sabit. Android cihaz ölçümü hâlâ yok (TOOL-006).

### Son build teyidi (2026-12-02 15:18, HUD/minimap + amblem dahil)
| Preset | FPS | p99 | Bellek |
| --- | --- | --- | --- |
| LOW | 30,0 | 33,37 ms | 225 MB |
| MEDIUM | 45,0 | 22,23 ms | 225 MB |
| HIGH | 59,99 | 16,77 ms | 225 MB |
