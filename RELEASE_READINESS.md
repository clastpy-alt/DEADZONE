# RELEASE_READINESS — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Durum: **Release candidate DEĞİL** · Sürüm: Windows Playtest v0.19.0

## 1. 7.txt §54 kabul ölçütleri

| Ölçüt | Durum | Kanıt / engel |
| --- | --- | --- |
| Oyun başarıyla açılıyor | PASS | Windows playtest exe; `-hqtour` RESULT: PASS |
| Giriş ve yükleme ekranları çalışıyor | PARTIAL | Premium giriş katmanı (logo, misafir, hesap bilgisi, sunucu seçimi, ayarlar, dil, sürüm) çalışıyor; hesap girişi arka uç gerektiriyor (geliştirme modu açıkça yazıyor) |
| Ana üs yükleniyor | PASS | PlayMode testleri + playtest turu |
| Çekirdek oynanış döngüsü | PASS | EditMode 1229 (1227 geçti), PlayMode 115 (107 geçti) |
| İlk oyuncu eğitimi | PARTIAL | `GuideService` ve hedef ipucu var; 18 adımlı akış uçtan uca doğrulanmadı |
| Karakter model + animasyon | PARTIAL | Premium Marcus + temel humanoid klipler; beş komutan prototip |
| Binalar görsel olarak tutarlı | PASS (prototip kalitesi) | 7 Blender binası + HQ tier'ları |
| Dünya haritası işlevsel ve cilalı | PARTIAL | İşlevsel; görsel derinlik sınırlı |
| Savaş efektleri işlevsel | PASS (düzeltme sonrası) | Magenta parçacık hatası düzeltildi ve magenta-piksel testiyle korunuyor |
| Envanter ve ikon tutarlılığı | PARTIAL | Prosedürel `_PH` ikonlar; 8.txt atlası bekleniyor |
| Ana UI ekranları okunaklı | PASS | Otomatik tıklama testi + ekran görüntüleri |
| Grafik ayarları çalışıyor | PASS | LOW/MEDIUM/HIGH + FPS seçimi; cihazda ölçülmedi |
| Çözülmemiş kritik hata yok | PASS | Temiz klon 0 hata |
| Kayıt/yükleme güvenilir | PASS | Save migration + göç testleri |
| Ekonomi işlemleri doğrulanıyor | PASS | ResourceWallet tek kapı, denge testleri |
| Çok oyunculu güvenlik (çevrimiçi yayın) | **BLOCKED** | Gerçek sunucu yok; ittifak/çok oyunculu simülasyon |
| Platform satın alımları doğrulandı | **BLOCKED** | Mağaza/IAP kurulumu yok, gerçek ödeme yasak |
| Lisanslar ve harici varlıklar belgeli | PARTIAL | `ASSET_REGISTER.md`; Fab lisans kademesi fab.com'da doğrulanmalı |
| Otomatik testler geçiyor | PASS | EditMode 1223/1206, PlayMode 115/107 (temiz klon) |
| Performans ölçüldü | PARTIAL | Windows PC 60 FPS; Android cihaz ölçümü yok |
| Kurulu boyut ≤ 5 GB | PARTIAL | Windows dev build 286 MB; Android mağaza boyutu ölçülmedi |

## 2. Yayın engelleri (kritik)

1. **Gerçek arka uç yok** — hesap, ittifak, çok oyunculu, sıralama ve satın alma doğrulaması sunucu gerektirir (`SERVER_DECISION.md`, D1–D10 kararları bekliyor).
2. **Android ölçümü yok** — TOOL-006 (Android Build Support/SDK/cihaz).
3. **Sanat paketi yok** — 8.txt `ArtIncoming/DEADZONE_Pack_01` (B-034).
4. **Lisans doğrulaması** — Fab Standard lisans kademesi ve NoAI kuralları yayından önce teyit edilmeli.
5. **Ses** — lisanslı müzik/SFX paketi yok (DZ-014 kullanıcı dosyası bekliyor).

## 3. Yayın öncesi zorunlu işler

1. Android build + gerçek cihazda FPS/RAM/ısı ölçümü ve dokunma testi.
2. Sunucu kararları ve çevrimiçi güvenlik doğrulaması.
3. 8.txt sanat entegrasyonu ve ikon atlası.
4. İlk oyuncu eğitim akışının uçtan uca testi.
5. Mağaza/IAP ve gizlilik/yaş derecelendirme süreçleri (kullanıcı onayı).

## 4. Sonuç

Proje **geliştirme prototipi** olarak sağlam ve test edilmiş durumda; **ticari yayın adayı değildir**. Yukarıdaki beş engel çözülmeden mağaza yayını yapılmamalıdır.
