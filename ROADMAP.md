# ROADMAP

## 2026-11-29 checkpoint önceliği
Yeni geliştirme durduruldu. Önce güvenli checkpoint incelemesi/commit/push (kullanıcı bu görev için açıkça izin verdi); terminal izin sınıflandırıcısı engeli nedeniyle tamamlanmadı. Sonra açık kahraman detay işi, ardından 06.7 yerelleştirme. Kaynak 0.16.0, çalışan build 0.15.0. Lisanslı ham varlıklar GitHub kapsamı dışıdır; 5 GB kurulu oyun tavanı değişmedi.
01 Temel (bu paket) · 02 Üs & Ekonomi · 03 Kahramanlar/Envanter · 04 Asker/Zombi/Savaş · 05 Dünya haritası · 06 Görev/Etkinlik · 07 VIP/Mağaza (mock IAP) · 08 Multiplayer/İttifak (onayla) · 09 Profesyonel grafik/ses · 10 Optimizasyon/Admin/Yayın

Öncelik: önce çalışan dikey dilim (vertical slice), sonra genişlik.

## Güncel yol haritası (2026-11-27, ayrıntı: STRATEGIC_EXPANSION.md)
- TAMAM: 01 · 02/02.5 · 03 · 04 · 05 · 06 çekirdek (görev, günlük ödül, veri tabanlı etkinlik, profil)
- DEVAM: 07 VIP/Mağaza/Savaş Bileti (sahte IAP; arayüz testte)
- GÜNCEL: 05.5, 06-Etkinlikler ve 07 tamam; 08, 08.5, 11 çevrimdışı SİMÜLASYON (sunucu yok). Kalan: 09 grafik/ses, 10 optimizasyon/yayın, gerçek sunucu mimarisi.
- (eski plan) 05.5 Gelişmiş İlerleme (HQ 35, bina gereksinimleri, T1–T10, 30 araştırma) → 06-Etkinlikler (Arms Race, Red Alert, radar tabloları) → 08 İttifak (SIMULATED) → 08.5 Bölge Kontrolü (SIMULATED) → 11 Sezonluk Fetih (SIMULATED) → 09 Grafik/ses → 10 Optimizasyon/Yayın
- Çok oyunculu fazlar gerçek sunucu otoritesi olmadan "tamamlandı" sayılmaz; çevrimdışı test simülasyonu olarak etiketlenir.
