# GRAPHICS_AUDIT — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Kapsam: 7.txt FINAL.01 (tam denetim) · Unity 6000.6.10f1 · URP 17.6.0

## 1. Yöntem

Bu denetim yalnız izlenim değil, tekrar çalıştırılabilir kanıta dayanır:

| Kanıt | Araç / komut | Sonuç |
| --- | --- | --- |
| Statik varlık denetimi | `python -I Tools/asset_audit.py` | 25.072 meta GUID tarandı; **0 yinelenen GUID**, **0 boş materyal yuvası**, **0 oyun koduna ait çözülemeyen script referansı** |
| Çözülemeyen referanslar | aynı araç | 21 kayıt; URP sürüm farkından kalan debug shader referansları ve kullanılmayan şablon/TMP varsayılanları; oyun prefab'ı ve gameplay kodu değil |
| Oyun içi otomatik testler | temiz klon `qa_all.ps1 -Clean` | EditMode **1223 test / 1206 geçti / 0 hata / 17 atlandı**; PlayMode **115 / 107 / 0 / 8** (HEAD ff7ca87). Güncel çalışma ağacı: EM **1238 / 1236 / 0**, PM **117 / 114 / 0** (REGRESSION_TEST_REPORT.md) |
| Windows oynanabilir sürüm | `Builds/Windows/Playtest` v0.19.0 | Derlendi, gerçek exe `-hqtour` turu PASS (8 görüntü `Docs/Screenshots/hq_v6/`) |
| Görsel kanıt | `Docs/Screenshots/` | hq_v4, hq_v5, hq_v6, graphics_overhaul_v20, worldmap3d, hero_detail, research, loading |

## 2. Bulgular (P0–P3)

### P0 — Oyunu kıran hata
- **Yok.** Temiz klonda derleme hatası 0, EditMode hatası 0. Önceki turlarda bulunan gerçek hatalar (B-016 Icosphere kalıntısı, Battle sahnesine dönüş) düzeltilmiş ve testlerle korunuyor.

### P1 — Büyük oynanış/ilerleme sorunu
- **Yok (statik + otomatik kanıt).** Otomatik testler kayıt, ekonomi, savaş ve dünya haritası akışlarını kapsıyor. Cihazda oynanış doğrulaması yapılmadı (aşağıdaki sınırlamalar).

### P2 — Görsel, kullanılabilirlik, performans
1. **Placeholder sanat yoğunluğu:** 94 dosya `_PH`/`[PLACEHOLDER]` işaretli. Bunlar CLAUDE.md kuralına uygun olarak isimde işaretli; final sanat paketi gelince değişecek.
2. **Eksik harici sanat paketi:** `ArtIncoming/DEADZONE_Pack_01/` (4×4 ikon atlası + sinematik arka plan) projede yok → 8.txt bloke (B-034).
3. **Uzak mesafe/kalabalık doğrulaması:** Dünya haritası ve savaş sahnesi derinliği gerçek Android cihazda ölçülmedi; editör ölçümü cihaz ölçümü değildir.
4. **Sinematik açılış ve splash:** 7.txt §30–31'deki pre-render sinematik yok; premium giriş katmanı (7.txt §32) çalışıyor, yükleme ekranı gerçek ilerleme gösteriyor. Video üretimi 5 GB bütçesinde ayrı karar gerektirir.

### P3 — Küçük cila
1. **Kullanılmayan şablon varlıkları:** `Assets/Fab_plugin/`, `Assets/Settings/DefaultVolumeProfile.asset` içindeki eski URP test bileşeni referansı (21 kayıt). Oyun prefab'larında değil; silme yerine kayıt altına alındı (kullanıcı dosyaları korunur).
2. **Yerleşik (built-in) Standard shader kullanımı:** Mountain Terrain örnek malzemelerinde 1 kayıt; oyunda kullanılmıyor (GFX-005'te URP'ye dönüştürülen set ayrı).
3. **InitTestScene artıkları:** Test koşucularının bıraktığı 4 geçici sahne `Assets/` kökünde; build'e girmiyor.

## 3. Kaynak ve lisans durumu

`ASSET_REGISTER.md` güncel: kendi üretimimiz (Blender/Unity prosedürel), Fab/Asset Store lisanslı setler ve bloke paketler ayrı listelenir. **NoAI** işaretli Dekogon setleri hiçbir AI hizmetine gönderilmedi; yalnız dosya işleme yapıldı.

## 4. Placeholder envanteri (özet)

| Tür | Örnek | Durum |
| --- | --- | --- |
| Arayüz ikonları | `Resources/Icons/*_PH.png` | Prosedürel; final atlas 8.txt'de |
| Efektler | `Art/Effects/SoftDot_PH.png`, `Fx_*_PH.prefab` | Mobil parçacık yer tutucu |
| Dünya haritası | Kodla üretilen arazi/işaretçiler | Gerçek model değil, performans dostu |
| Kahraman portreleri | `Art/Commanders/Portraits/*` | Kendi üretimimiz, stil birliği bekliyor |

## 5. Sınırlamalar (dürüst kayıt)

- Bu denetim **gerçek Android/iOS cihazda** yapılmadı; FPS/RAM/VRAM ölçümü yok.
- Unity Editor konsolunun canlı taranması bu oturumda yapılmadı; statik denetim + batch test logları kullanıldı.
- Görsel kalite puanlaması için PLAYER_EXPERIENCE_REPORT.md'ye bakın; puanlar yalnız gerçek gözlemle verilir.
