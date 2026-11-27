# ART_PRODUCTION_PIPELINE — DEADZONE: LAST EMPIRE

Güncelleme 2026-11-27 · Blender 5.3 · Unity 6000.6.10f1 (URP). Üretim boru hattı kuruldu; **toplu model üretimi kalite onayına kadar BAŞLAMAZ** (§12).

## 1. Kurulum doğrulaması (ölçülmüş)
| Öğe | Durum |
|---|---|
| Blender | `C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`, `--background --version` = 5.3.0 çalışıyor |
| uv/uvx | `C:\Users\Clast\.local\bin\uvx.exe` var |
| Blender MCP | Resmi repo `ahujasid/mcp-for-blender` (PyPI: `mcp-for-blender`). `claude mcp add blender -s local -e DISABLE_TELEMETRY=true -e BLENDER_MCP_SAFE_MODE=1 -- uvx.exe mcp-for-blender` ile yerel (kullanıcı) yapılandırmaya eklendi; eklenti `…\Blender\5.3\scripts\addons\blender_mcp.py` |
| Güvenli test | GUI Blender + `Tools/Blender/mcp_smoke_start.py` (yalnız localhost:9876) → `Tools/Blender/mcp_smoke_client.py`: `ping` = pong, `get_scene_info` = başarılı. Kod çalıştırma komutu GÖNDERİLMEDİ; test sonrası Blender kapatıldı |

Notlar: MCP sunucusu `blender -b` (arka plan) modunda çalışmaz, GUI gerekir; soket kimlik doğrulamasızdır → yalnız localhost; `BLENDER_MCP_SAFE_MODE=1` riskli betikleri engeller; telemetri kapalı. **Claude Code yeniden başlatılınca** `blender` MCP araçları görünür (bu oturumda yüklenmedi). Dosya/kod üretimi için arka plan betikleri (`Tools/Blender/*.py`) kullanılır; MCP yalnız etkileşimli sahne düzenleme içindir.

## 2. Klasör düzeni
```
ArtSource/Blender/      .blend kaynaklar + build_base_buildings.py
Tools/Blender/          inspect_model.py, make_lods.py, clean_character.py, export_fbx.py, mcp_smoke_*.py
Assets/_Game/Art/Characters/<Ad>/      yeni karakterler (Humanoid, otomatik import ayarı)
Assets/_Game/Art/Characters/Shared/    Humanoid_Shared.controller
Assets/_Game/Art/Imported/             statik harici modeller (otomatik import ayarı)
Assets/_Game/Art/Textures/PBR/<Set>/   CC0 doku setleri + LICENSE.txt
Assets/_Game/Art/Effects/, Prefabs/Effects/   mobil VFX
Assets/_Game/Scenes/CharacterPreview.unity    karakter önizleme (build'e EKLİ DEĞİL)
```

## 3. 3D karakter import ve optimizasyon
`Tools/Blender/clean_character.py` (Blender, arka plan): FBX içe aktarır, iskelete bağlı olmayan serseri mesh'leri siler, iskelet + animasyonları korur, metre/leaf-bone-yok olarak dışa aktarır. `ArtImportPostprocessor` yalnız **yeni** klasörlerde (Characters/Imported/Textures) ilk importta: kamera/ışık yok, Read/Write kapalı, mesh sıkıştırma Medium, animasyon sıkıştırma Optimal. Eski klasörlere dokunmaz. Bütçe: karakter ≤ 8000 üçgen, bina ≤ 12000, prop ≤ 2000 (ArtValidator hata verir).

## 4. Humanoid rig ve ortak Animator Controller
Yeni karakterler Humanoid (Characters klasörü otomatik). Kemik adları `Hips/Spine/Chest/Neck/Head/L_UpperArm/L_Forearm/L_Hand/L_Thigh/L_Shin/L_Foot…` biçiminde olunca Unity avatarı otomatik eşler. `Humanoid_Shared.controller` (Idle/Walk/Run/Attack/Hit/Death, `Speed` parametresi) tüm Humanoid karakterlerde ortak çalışır; klip kaynağı Marcus_Proto.fbx. Altı eski komutan (Generic rig, kendi controller'ları) çalışmaya devam eder; Humanoid'e geçiş kalite onayından sonra, tek tek ve animasyon testiyle (ArtValidator bunları uyarı olarak listeler).

## 5. Mixamo retargeting
Mixamo (ücretsiz Adobe hesabı gerekir, indirme kullanıcı eylemidir). Adım: karakteri Mixamo'ya yükle veya Mixamo karakteriyle klibi indir (FBX for Unity, "Without Skin") → `Art/Characters/<Ad>/Anims/` → import'ta Humanoid + "Copy From Other Avatar" = karakterin avatarı → klibi `Humanoid_Shared` durumuna ata. Lisans: Mixamo animasyonları oyunda ticari kullanılabilir, ham dosya olarak yeniden dağıtılamaz → yalnız build içinde, repoya kaynak olarak değil kayıt (ASSET_REGISTER) ile eklenir. Henüz Mixamo varlığı İNDİRİLMEDİ.

## 6. FBX/GLB import, PBR materyal kütüphanesi, Poly Haven / ambientCG
- FBX: Blender `export_fbx.py` (`Bld_*`/`Chr_*` koleksiyonları; `--glb` ile GLB). GLB: Unity'de glTFast (EXTERNAL_REFERENCES.md; kurulum onayı bekler) — o zamana dek GLB'yi Blender'da FBX'e çevir.
- Poly Haven ve ambientCG **CC0** (ticari kullanım serbest, atıf zorunlu değil; yine de kaydedilir). Doku setini `Art/Textures/PBR/<Set>/` içine koy + `LICENSE.txt` (kaynak URL, lisans, tarih). `Tools > DEADZONE > Generate PBR Materials` URP/Lit materyal üretir (Color/Normal/AO; roughness→smoothness paketleme sonraki adım). LICENSE'sız set atlanır ve ArtValidator **hata** verir. Doku boyutu varsayılan 1K, en çok 2K (hata). Henüz harici doku İNDİRİLMEDİ.

## 7. LOD üretimi
`make_lods.py` (statik model): Decimate ile LOD1 %50, LOD2 %20 FBX üretir. Ölçüldü: Headquarters.fbx 1684 → 842 → 304 üçgen. İskeletli karakterde çalıştırılmaz (çıkış kodu 3): karakter LOD'u elle. Unity'de LODGroup bağlama bina prefab'ına eklenir (`Mil_LOD1` vekilleri mevcut).

## 8. Texture compression
Yeni dokular: Android ASTC 6x6, mip + streaming, normal map ve veri haritaları sRGB kapalı. Mevcut modeller doku kullanmaz (düz renk Mil_* materyaller) → doku belleği ≈ 0.

## 9. Mobil Particle System
`Tools > DEADZONE > Generate Mobile Effects`: 5 `_PH` efekt (MuzzleFlash, HitSpark, Dust, Smoke, HealPulse). Ortak 64px yumuşak nokta dokusu + tek additive unlit materyal, ≤ 32 parçacık, çarpışma/ışık/iz/alt yayıcı YOK, gölge kapalı. `MobileEffectsTools.Validate()` EditMode testiyle zorunlu.

## 10. Karakter önizleme ve otomatik doğrulama
- `Tools > DEADZONE > Build Marcus Humanoid Prototype`: controller + `Prefabs/Characters/Marcus_Proto.prefab` + `CharacterPreview.unity` (dönen platform, 6 durumu sırayla oynatır). Idempotent.
- `Tools > DEADZONE > Validate Art Assets` ve EditMode testi `ArtPipelineTests`: üçgen bütçesi, Humanoid avatar geçerliliği (yeni karakter), Read/Write, doku boyutu/sıkıştırma, **lisans kaydı** (her model ASSET_REGISTER.md'de; ThirdParty/Textures için LICENSE dosyası), efekt bütçesi, controller klip doluluğu.
- Blender tarafı: `inspect_model.py -- <model> --png out.png --budget-tris N --humanoid` üçgen/materyal/kemik/ölçü raporu + önizleme renderı; kural ihlalinde çıkış kodu 1.

## 11. Meshy API değerlendirmesi
Metinden/görselden 3D üretir; kredi/abonelik ücretlidir ve çıktı lisansı plana bağlıdır (ücretsiz katman genelde CC BY / ticari kullanıma kısıtlı). Sonuç mesh'ler topolojisiz/yüksek poligonlu olduğundan mobil bütçeye retopoloji + UV + rig gerekir. **Karar: ENTEGRE EDİLMEDİ, kredi HARCANMADI.** Kullanıcı onay verirse yalnız tek seferlik bir deneme (ör. 1 prop) yapılır, lisansı ASSET_REGISTER'a işlenir. API anahtarı istemci koduna/repoya konmaz.

## 12. İlk kalite prototipi — dürüst değerlendirme
| Varlık | Ölçüm | Karar |
|---|---|---|
| Marcus_Proto.fbx (Humanoid) | 5000 üçgen, 18 kemik, 11 materyal, boyut 0.8×1.37×1.92 m, avatar geçerli; eski FBX'teki 80 yüzlü **serseri Icosphere** temizlendi | Teknik hat ÇALIŞIYOR; görsel kalite **düşük** (kutu parçalı, UV yok, 11 materyal = 11 draw call) → toplu üretim için YETERSİZ |
| Headquarters.fbx | 1684 üçgen, 8 Mil_ materyal, LOD ölçüldü | Teknik uygun; tasarım **zayıf** (düz kutu; tepedeki direk haç/kilise gibi okunuyor) → yeniden tasarlanmalı |

**Toplu model üretimi BAŞLATILMADI.** Çıkış kriteri (öneri): karakter ≤ 8k üçgen, tek materyal/atlas + UV, el ile düzenlenmiş silüet, onaylı ekran görüntüsü; bina için aynı + LOD. Kalite için gerçek sanatçı eli/Blender MCP ile etkileşimli modelleme veya onaylı AI üretimi (Meshy) gerekir. Placeholder modeller korunur, hiçbiri silinmedi.

## 13. Boyut bütçesi
Yeni varlıklar toplam ≈ 1 MB (Characters ≈ 1 MB, Effects < 0.1 MB). 5 GB sınırı korunur (güncel karar); doku/model bütçe kalemleri PERFORMANCE_BUDGET.md'dedir.

## 14. PHASE 09.5 — kalite örneği (ONAY BEKLİYOR)
Üç varlık Blender'da yeniden üretildi (`sh Tools/Blender/build_showcase.sh`; ortak kütüphane `dz_lib.py`): her parça palet anahtarıyla (yüzey türü) boyanır, tek atlasa UV paketlenir, Cycles ile **renk + prosedürel kirlenme/kenar aşınması + AO + emisyon** pişirilir → bina/karakter/harita başına **tek doku, tek materyal** (URP/Lit). Oyunun mevcut prefab/sahneleri DEĞİŞTİRİLMEDİ; örnek yan yana durur (`Prefabs/Showcase`, `Prefabs/Characters/Marcus_Q`, `Scenes/QualitySample`).

| Varlık | Üçgen | Doku | Not |
|---|---|---|---|
| Headquarters_Q | 11.1k (Core 2.1k + 7 kademe) | 1K + emisyon | Core + Tier1–7 sözleşmesi korundu; ek kademeler: kum torbası, nöbet kuleleri, radar, anten, zırh, bayrak/projektör |
| Marcus_Q | 5.8k | 1K | Mevcut iskelet ve 8 animasyon korundu; Humanoid avatar geçerli |
| Tile_Q (22×22 m) | 13.8k | 2K + emisyon | Prosedürel zemin (toprak/ot/asfalt), kontrol noktası, harap bina, kamyon, çadır |

**Ekran görüntüleri** (aynı kamera: oyunun izometrik ortografik açısı 35.26°/45°; `Docs/Screenshots/09.5/`): `hq_tier1|tier7_before|after`, `base_context_*`, `marcus_game_angle|front|back_*`, `tile_game_angle_*` (önce = Base sahnesinin mevcut ortam parçası, sonra = Tile_Q; aynı işlev değil, yer tutucu ortam ile karşılaştırma), `tile_close_after`, `sample_*_after`. Yeniden üretim: `QualityShots.Before/After` (Unity -batchmode, GPU gerekir).

**Oynanabilir örnek:** `play_quality_sample.cmd` (Windows build, `-qualitysample`) veya Unity'de `QualitySample.unity`: sağ sürükle döndür, sol sürükle kaydır, tekerlek yakınlaştır, 1/2/3 odak, T = HQ kademesi, Boşluk = Marcus saldırısı; Marcus yolda devriye gezer.

**Ölçümler** (Windows build v0.12.2, **PC**, RX 580, 540×960, 20 sn, vsync ~60 FPS): QualitySample p95 16.7 ms, en kötü 19.9 ms, ayrılan bellek 165 MB; Base p95 17.0 ms. **Mobil FPS/bellek/ısınma: ÖLÇÜLMEDİ** (Android modülü ve cihaz yok). Build boyutu 227 MB (örnek dahil).

**Bulgular / sınırlar:** (1) Eski komutan prefab'larında 2 m'lik görünür bir `Icosphere` var (6 prefab; ArtValidator uyarı verir; dokunulmadı). (2) Marcus_Q hâlâ kutu parçalı stilize; yayın kalitesi için sanatçı elinde cilalama gerekir (yüz, kumaş kıvrımı, normal map). (3) Idle klibi silahı dik tutar (eski animasyon tasarımı). (4) Tile_Q 13.8k üçgen: harita ölçeğinde çoklu kullanım için LOD/instancing gerekir. (5) Oyuna geçiş (HQ prefab değişimi, hero modelleri) onaydan sonra ayrı adım.
