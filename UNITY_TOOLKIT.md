# UNITY_TOOLKIT — Profesyonel geliştirme paketleri (V1.0)

Güncelleme: **2026-11-28** · Unity **6000.6.10f1** · URP **17.6.0** · Android öncelikli portre.

Bu belge `manifest.json` ile kurulan resmî paketleri, kullanım amacını, test sonucunu ve henüz yapılmayan yapılandırmayı kaydeder. **Ölçülmemiş performans başarılı sayılmaz.**

## Özet

| Sonuç | Açıklama |
|---|---|
| Kurulum | 7 yeni paket + önceden kurulu Burst/Collections/Mathematics/Shader Graph/Test Performance |
| Derleme | `error CS` **0** (batch çözümleme + EditMode koşusu) |
| EditMode | **589/589** (`UnityToolkitTests` + mevcut süit) |
| PlayMode | **52/52** (+1 isteğe bağlı atlandı) |
| Mobil/cihaz | **ölçülmedi** |
| Unity MCP görsel | Editor kapalıyken yapılmadı; işlevsel doğrulama EditMode ile |

## Kurulu paketler

| Paket | Sürüm (lock) | Kaynak | DEADZONE kullanımı | Küçük işlev testi |
|---|---|---|---|---|
| ProBuilder | 6.1.4 | registry | Modüler bina/çevre blokout, karakol/savaş alanı taslağı | Küp mesh oluşturma — **PASS** |
| AI Navigation | 2.0.17 | registry | Zombi/asker yolu, konvoy/rota, boss NavMesh | Plane bake + SamplePosition — **PASS** |
| Animation Rigging | 6.6.0 | builtin | Komutan IK, silah/nişan, humanoid geçişleri | `RigBuilder` ekleme — **PASS** |
| Addressables | 5.0.0 | registry | 5 GB bütçede sonradan içerik, sezon paketleri | `Addressables.RuntimePath` — **PASS** |
| Memory Profiler | 1.2.1 | registry | RAM/texture sızıntısı (Editör aracı) | Paket kurulu — **PASS** (GUI ölçümü yapılmadı) |
| Burst + Jobs | 2.0.0 | builtin | Kalabalık savaş/hesaplama (Monobehaviour yanında) | `IJobParallelFor` — **PASS** |
| Cinemachine | 6.6.0 | builtin | Üs kamerası, boss/sinematik, dokunmatik uyum | `CinemachineCamera` + `Brain` — **PASS** |
| Shader Graph | 17.6.0 | builtin | URP metal/beton/zombi/season materyalleri | Paket kurulu (URP ile) — **PASS** |
| Terrain Tools | 5.3.4 | registry | Dünya haritası arazi (mobil LOD ile) | Paket kurulu — **PASS** |
| Mathematics | 1.4.0 | builtin | Burst/job veri tipleri | Job testi içinde — **PASS** |
| Collections | 6.6.0 | builtin | NativeArray vb. | Job testi içinde — **PASS** |

**Not:** Unity 6 bazı paketleri sürüm numarası yerine editörle birlikte **builtin** çözer (Rigging, Cinemachine). Manifest’te istenen sürümler lock dosyasında güncellenmiş olabilir; tek kaynak `Packages/packages-lock.json`.

**Henüz yapılmadı (bilinçli):**

- Addressables **grupları / build profile** — içerik hattı PHASE 09–10’da; şu an yalnızca paket ve runtime API hazır.
- ProBuilder / Terrain sahne entegrasyonu — oyun sahnelerine dokunulmadı (mevcut primitif bina sistemi korundu).
- Memory Profiler ile gerçek mobil snapshot — cihaz yok.

Test dosyası: `Assets/_Game/Tests/EditMode/Toolkit/UnityToolkitTests.cs` · `Deadzone.Tests.Toolkit.asmdef`.

## İleri seviye değerlendirme (ana projeye EKLENMEDİ)

| Teknoloji | Karar | Gerekçe |
|---|---|---|
| Unity Entities / DOTS | **EKLENMEDİ** | Mevcut servis/Monobehaviour mimarisi çalışıyor; ölçülmüş ölçek sorunu yok |
| GPU Instancing | **Mevcut kod** | URP/materyal tarafında kullanılıyor; ayrı paket gerekmez |
| Animation Jobs | **İzleme** | Rigging + Burst yeterli; tam geçiş PHASE 09 animasyon aşamasında |
| Occlusion Culling | **Built-in** | Sahne bazlı yapılandırma; paket kurulumu yok |
| Adaptive Performance | **Modül** | `com.unity.modules.adaptiveperformance` zaten var; Samsung profili cihazda doğrulanmadı |
| Unity Performance Testing | **Zaten var** | `com.unity.test-framework.performance` 6.6.0 (transitif) |

## Stratejik sistemlerle uyum (ROADMAP sırası bozulmadı)

| Sistem | Paket desteği |
|---|---|
| TITAN HUNT | NavMesh + Cinemachine boss çekimi |
| TERRITORY WAR | ProBuilder karakol blokout + Terrain Tools |
| COMMANDER SPECIALIZATION | Animation Rigging + Addressables (kozmetik paketleri) |
| VIRUS EVOLUTION | Shader Graph sezon materyalleri |
| BLACK CARGO | NavMesh konvoy + Addressables opsiyonel içerik |

## Grafik kalite ve varlık hattı

- Hedef stil: yarı gerçekçi, karanlık askeri-kıyamet sonrası (`ART_DIRECTION.md`).
- **FREE Zombie Male AAB** paketi: zombi silueti için **referans hedef**; repoya eklenmedi (lisans ve kullanıcı onayı PHASE 09’da).
- Blender 5.3.0 + Tripo/Meshy/Mixamo: `BLENDER_PIPELINE.md`, `ART_PRODUCTION_PIPELINE.md`, `EXTERNAL_REFERENCES.md` (glTFast adayı).
- Ücretli model/API kredisi harcanmadı.

## Performans ve boyut

- Toplam tavan **5 GB** (plan 4,5 GB + rezerv 0,5 GB). `PERFORMANCE_BUDGET.md`.
- Paket kurulumu Windows playtest boyutunu **ölçülmedi** (son bilinen ~128 MB önceki build); yeni build bu oturumda alınmadı.
- Android FPS/bellek: **cihaz gerekir**.

## AI geliştirme araçları (korundu)

Claude Code, OmniRoute (`deadzone`), Obsidian vault, Unity MCP 10.3.0, Serena, Context7, Unity Agent Plugin, Blender MCP, `Tools/ai_watchdog.ps1` — ayrıntı `AI_TOOLCHAIN.md`.

Obsidian: [[00_DASHBOARD]] · [[NEXT_TASK]] · [[TASK_STATUS]] · [[PERFORMANCE_BUDGET]] · [[ASSET_REGISTER]]