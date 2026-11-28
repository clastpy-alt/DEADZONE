# THIRD_PARTY_LICENSES — haklar ve lisans envanteri (10.4.4, taslak, hukuki inceleme gerekir)

Güncelleme: **2026-11-28** · Kaynak: `Packages/packages-lock.json`, paket lisans dosyaları, `ASSET_REGISTER.md`, `AI_TOOLCHAIN.md`. Bu belge hukuki görüş DEĞİL; ticari yayın öncesi her satır sorumlusuyla doğrulanır.

## 1. Özet

- **Oyundaki içerik bizimdir:** 3D modeller, dokular, ikonlar, ses ve müzik kodla/prosedürel üretilir veya Blender'da bizim tarafımızdan üretilir (`ASSET_REGISTER.md`). Satın alınmış, indirilmiş veya yapay zekâyla üretilmiş harici model/doku/ses **yok**. Meshy, Tripo, Mixamo, FREE Zombie Male AAB ve Poly Haven varlıkları **eklenmedi**.
- **Yazı tipi:** TextMesh Pro'nun varsayılanı **Liberation Sans** (SIL Open Font License 1.1). OFL, yazı tipini dağıtırken telif ve lisans metninin birlikte verilmesini ister. Metin `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt` dosyasında; derlemeye `Resources/ThirdPartyNotices.txt` ile de girer (bkz. §5).
- **Unity paketleri:** çoğu **Unity Companion License (UCL)**, birkaçı **Unity Terms of Service**, ikisi **MIT**. Ayrıntı §3.
- **Harici sahibi olunmayan, kullanılmayan varlık:** `Assets/Mountain Terrain rocks and tree/` (Asset Store, ücretsiz, 56 MB). Oyunda kullanılmıyor; kullanılacaksa Asset Store EULA kapsamı, URP dönüşümü ve lisans kaydı gerekir (`ASSET_REGISTER.md`).
- **Geliştirme araçları** (Blender, Serena, Context7, Unity MCP, Codex/Claude, uv, PowerShell) oyuna **girmez**; yalnız geliştirici makinesinde çalışır (§4).

## 2. Kontrol listesi (ticari yayın öncesi)

| # | Kontrol | Durum | Sorumlu |
| --- | --- | --- | --- |
| L1 | Unity Editor abonelik düzeyi ve gelir/finansman eşikleri yayın planına uygun mu | AÇIK, ürün sahibi kendi hesabından doğrular | Ürün sahibi |
| L2 | Her Unity paketinin lisansı ticari kullanıma uygun (§3 tablosu) | 34 paket otomatik tanındı. 3 paket elle doğrulanır: `com.unity.burst` (lisans dosyası yok, Unity paketi), `com.unity.graph-authoring` (yalnız Editor, dosya yok), `com.coplaydev.unity-mcp` (MIT, GitHub LICENSE bağlantısı; Editor aracı) | Mühendislik |
| L3 | OFL yazı tipi lisans metni derlemede var (`ThirdPartyNotices.txt`) | Dosya var, ekranda gösterim `10.4.2` ile | Mühendislik |
| L4 | Derleme paket listesi: yalnız gerekli çalışma zamanı paketleri | AÇIK: Android derlemesinde `BuildReport` ile doğrula (`TOOL-006`) | Mühendislik |
| L5 | `com.coplaydev.unity-mcp` (MIT) ve `com.unity.ai.assistant` gibi geliştirme paketleri yayın derlemesine girmesin | AÇIK: §3 "Çalışma zamanı kodu" sütunu ve BuildReport ile doğrula; gerekirse yayın dalında paketi çıkar | Mühendislik |
| L6 | Marka: oyun adı, logo ve simge için marka/alan adı taraması, `AppIcon_PH.png` yer tutucusu değişecek | AÇIK (`09.15`) | Ürün sahibi |
| L7 | Müzik, ses, seslendirme: şu an kod üretimi; lisanslı içerik eklenirse sözleşme/lisans kanıtı `ASSET_REGISTER.md`'ye | Bekliyor (`09.10`) | Ürün sahibi |
| L8 | Karakter/zombi/bina modelleri: üretim yöntemi kararı sonrası kaynak ve lisans kanıtı | Bekliyor (`09.13`) | Ürün sahibi |
| L9 | Üçüncü taraf sunucu yazılımı (Nakama, Apache-2.0) istemciye girmez; sunucu barındırma sözleşmeleri ayrı | Karar bekliyor (`08.01`) | Ürün sahibi |

## 3. Unity paketleri (otomatik üretilir)

`python -I Tools/generate_license_table.py` komutu bu tabloyu `Packages/packages-lock.json` ve paket önbelleğinden yeniden üretir. Satır "İNCELE" diyorsa lisans dosyası tanınmadı veya yok, elle bakılır.

<!-- AUTO:packages:begin -->
| Paket | Sürüm | Kaynak | Lisans | Üçüncü taraf bildirimi | Çalışma zamanı kodu |
| --- | --- | --- | --- | --- | --- |
| `com.coplaydev.unity-mcp` | file:com.coplaydev.unity-mcp | embedded | İNCELE:  https://github.com/CoplayDev/unity-mcp/blob/main/LICENSE | - | evet |
| `com.unity.2d.sprite` | 1.0.0 | builtin | Unity Package Distribution License | - | hayır (yalnız Editor) |
| `com.unity.addressables` | 5.0.0 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.ai.assistant` | 2.22.0-pre.1 | registry | Unity Terms of Service | var | evet |
| `com.unity.ai.inference` | 2.6.1 | registry | Unity Terms of Service | var | evet |
| `com.unity.ai.navigation` | 2.0.17 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.animation.rigging` | 6.6.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.burst` | 2.0.0 | builtin | İNCELE: lisans dosyası bulunamadı | - | evet |
| `com.unity.cinemachine` | 6.6.0 | builtin | Unity Companion License (UCL) | var | evet |
| `com.unity.collab-proxy` | 2.14.0 | registry | Unity Package Distribution License | var | hayır (yalnız Editor) |
| `com.unity.collections` | 6.6.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.dt.app-ui` | 2.3.1 | registry | Unity Companion License (UCL) | var | evet |
| `com.unity.editorcoroutines` | 6.6.0 | builtin | Unity Companion License (UCL) | - | hayır (yalnız Editor) |
| `com.unity.ext.nunit` | 2.1.0 | builtin | Unity Package Distribution License | var | hayır (yalnız Editor) |
| `com.unity.graph-authoring` | 1.0.0 | builtin | İNCELE: lisans dosyası bulunamadı | - | hayır (yalnız Editor) |
| `com.unity.ide.rider` | 3.1.0 | registry | MIT | - | hayır (yalnız Editor) |
| `com.unity.ide.visualstudio` | 2.0.28 | registry | MIT | - | hayır (yalnız Editor) |
| `com.unity.inputsystem` | 1.20.1 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.mathematics` | 1.4.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.memoryprofiler` | 1.2.1 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.nuget.mono-cecil` | 1.11.6 | registry | Unity Companion License (UCL) | var | hayır (yalnız Editor) |
| `com.unity.nuget.newtonsoft-json` | 3.2.2 | registry | Unity Companion License (UCL) | var | hayır (yalnız Editor) |
| `com.unity.pipeline` | 1.0.1 | registry | Unity Terms of Service | var | evet |
| `com.unity.probuilder` | 6.1.4 | registry | Unity Companion License (UCL) | var | evet |
| `com.unity.profiling.core` | 1.0.3 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.render-pipelines.core` | 17.6.0 | builtin | Unity Companion License (UCL) | var | evet |
| `com.unity.render-pipelines.universal` | 17.6.0 | builtin | Unity Companion License (UCL) | var | evet |
| `com.unity.render-pipelines.universal-config` | 17.6.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.scriptablebuildpipeline` | 4.0.4 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.searcher` | 4.9.5 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.settings-manager` | 2.1.1 | registry | Unity Companion License (UCL) | - | hayır (yalnız Editor) |
| `com.unity.shadergraph` | 17.6.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.splines` | 2.9.2 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.terrain-tools` | 5.3.4 | registry | Unity Companion License (UCL) | - | evet |
| `com.unity.test-framework` | 1.8.0 | builtin | Unity Companion License (UCL) | - | evet |
| `com.unity.test-framework.performance` | 6.6.0 | builtin | Unity Companion License (UCL) | var | hayır (yalnız Editor) |
| `com.unity.ugui` | 2.6.0 | builtin | Unity Companion License (UCL) | - | evet |
<!-- AUTO:packages:end -->

## 4. Geliştirme araçları (oyuna girmez)

| Araç | Lisans (bildirilen) | Not |
| --- | --- | --- |
| Blender 5.3 | GPL | Araç lisansı üretilen modelin lisansını belirlemez; çıktı bizimdir |
| Serena MCP | GPL-3.0 (uygulama), MIT (SolidLSP) | Yalnız geliştirme aracı |
| Context7, OmniRoute, Claude Code, Codex, Cursor | Hizmet/ürün koşulları | Yapay zekâ çıktılarının telif durumu hukuki danışmanla netleştirilir; kod ve belge üretiminde kullanıldı |
| Unity MCP (CoplayDev) | MIT | Editor paketi, çalışma zamanı kodu içerirse yayın derlemesinden çıkarılır (L5) |
| uv, PowerShell 7 | MIT / Apache | Geliştirici makinesi |
| Nakama (planlanan sunucu) | Apache-2.0 | İstemciye girmez (`SERVER_DECISION.md`) |

## 5. Derlemeye giren bildirimler

`Assets/_Game/Resources/ThirdPartyNotices.txt` derlemeyle gelir: Liberation Sans OFL bildirimi, Unity paketleri için "Unity Companion License ve Unity Terms of Service altında kullanılan paketler" notu ve bu belgenin bağlantısı. Oyun içi "Lisanslar" ekranı `10.4.2` yayın metinleriyle birlikte yapılır; ekran bu dosyayı gösterir. `ThirdPartyNoticesTests` dosyanın var olduğunu ve OFL metnini içerdiğini denetler.

## 6. Yeniden üretme

```text
Paket tablosu : python -I Tools/generate_license_table.py   (proje bir kez Unity ile açılmış olmalı)
Varlık kaydı  : ASSET_REGISTER.md (her harici varlık lisansıyla)
Araç kaydı    : AI_TOOLCHAIN.md
```

Obsidian: [[00_DASHBOARD]] · [[ASSET_REGISTER]] · [[DATA_INVENTORY]] · [[AI_TOOLCHAIN]] · [[SERVER_DECISION]]
