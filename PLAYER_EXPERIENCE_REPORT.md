# PLAYER_EXPERIENCE_REPORT — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Değerlendiren: geliştirme ekibi (tek değerlendirici) · Kanıt: `Docs/Screenshots/` gerçek Unity kareleri + otomatik testler + Windows playtest

> Bu puanlar oyuncu telemetrisi değildir. Her puanın yanında hangi kanıta dayandığı yazılıdır. Gerçek Android cihazda ve uzun oturumda oynanış yapılmadı; bu kategorilerde puanlar temkinli tutuldu.

| Kategori | Puan | Gerekçe (kanıt) |
| --- | --- | --- |
| İlk izlenim | 8/10 | Açılış splash'i (logo + amber çizgi, atlanabilir), premium giriş ekranı (illüstrasyon, logo, misafir/hesap/sunucu/ayarlar/dil/sürüm) ve üç dönen yükleme arka planı; gerçek v0.20.0 build'inde `-logintour` PASS (`Docs/Screenshots/login/build/01_login.png`, `02_servers.png`); splash kanıtı `Docs/Screenshots/splash/01_splash.png`. Sinematik 3D açılış yok. |
| Grafik kalitesi | 6/10 | Üs genel görünümü tutarlı low-poly; Blender üs propları (sandık, varil, kum torbası, jeneratör, anten) ve PBR inşaat propları detay katıyor. Gece aydınlatması okunaklı. |
| Karakter kalitesi | 4/10 | Premium Marcus (Fab Renegade) iyi; diğer beş komutan düşük poligonlu prototip. |
| Animasyon kalitesi | 4/10 | Idle/Walk/Run/Attack/Hit/Death çalışıyor; nefes/oturma/zafer animasyonu yok, idle statik. |
| Bina görselleri | 7/10 | Yedi bina Blender modeli + HQ Core/Tier1–7 + üs donatı propları; kimlikler ve seviyeler okunaklı. |
| Dünya haritası | 5/10 | Prosedürel low-poly, işlevsel; zombi sürüleri ve kaynak düğümleri ayırt edilebilir. |
| Savaş sunumu | 5/10 | Harabe silüeti, moloz, barikat ve ışıklı pencereler eklendi; zombi hattı gerçek modellerle ve üç boyut varyantıyla çiziliyor. Magenta parçacık hatası (B-035) düzeltildi; efektler hâlâ yer tutucu. |
| Arayüz kalitesi | 6/10 | Tutarlı renk/buton dili, TR/EN, okunaklı sayılar; bazı ekranlarda bilgi yoğunluğu yüksek. |
| Gezinme kolaylığı | 5/10 | Sekmeler ve paneller tutarlı; ilk kez oynayan için derinlik fazla olabilir. Otomatik tıklama testi 24 ekranda 397 düğmeyi hatasız gezdi. |
| Eğitim | 4/10 | `GuideService`/hedef ipucu var; 7.txt'deki 18 adımlı ilk oyuncu akışı uçtan uca doğrulanmadı. |
| Oynanış derinliği | 7/10 | İnşaat, araştırma (72 teknoloji), birlik, savaş, dünya görevleri, ittifak, etkinlik, VIP, mağaza kod ve test düzeyinde mevcut. |
| İlerleme tatmini | 6/10 | HQ/teknoloji/kahraman eğrileri yapılandırılmış ve simülasyonla test edilmiş; gerçek oyuncu oturumunda tempo ölçülmedi. |
| Etkinlik çeşitliliği | 6/10 | 11 veri tabanlı etkinlik, takvim, günlük çark, günlük giriş; sunucu sıralaması yok. |
| İttifak deneyimi | 3/10 | Tamamı çevrimdışı simülasyon; gerçek çok oyunculu doğrulanmadı (dürüst sınır). |
| Ses kalitesi | 4/10 | Zafer/yenilgi/sandık/araştırma için sentezlenmiş efektler eklendi; hâlâ lisanslı ses paketi yok. |
| Performans | 5/10 | Windows PC: 60 FPS (RX 580, 540×960, 164 MB). Android cihaz ölçümü **yok**. |
| Kararlılık | 6/10 | Temiz klon EditMode 1238/1221 (0 hata), PlayMode 118/110 (0 hata); 60 dk soak testi yapılmadı. |
| Adalet | 5/10 | Ekonomi simülasyonunda ücretsiz oyuncu ödeyen oyuncunun ~%71'ine ulaşıyor; gerçek PvP dengesi sunucu gerektirir. |
| Genel keyif | 6/10 | Sağlam sistem iskeleti, okunaklı arayüz, splash/giriş/savaş sahnesi ve ses efektleriyle daha bütünlüklü; görsel/animasyon/ses ve ilk oyuncu akışı hâlâ prototip seviyesinde. |

## Oyuncuyu nerede kaybedebilir?

1. **İlk 5 dakika:** Sinematik/karakter tanıtımı yok; oyuncu doğrudan üs ekranıyla karşılaşır.
2. **Savaş:** Parçacık hatası düzeltilmeden önce magenta kareler güveni sarsıyordu; şimdi sade efektler var ama hâlâ yer tutucu.
3. **Kahraman ekranı:** Beş komutanın modeli premium Marcus'un yanında zayıf kalıyor.
4. **Ses:** Uzun oturumda prosedürel tonlar tekdüze.
5. **İttifak:** Oyuncu gerçek arkadaşlarıyla oynayamıyor; yalnız simülasyon olduğu oyunda açıkça belirtilmeli.

## En yüksek etkili sonraki işler

1. Kalan beş komutan için kaliteli model (lisans/bütçe onayı).
2. Lisanslı ses paketi (kullanıcı dosyası bekleniyor, DZ-014).
3. Gerçek Android cihazda FPS/RAM ölçümü ve dokunma testi.
4. 8.txt sanat paketiyle ikon/arka plan birliği.
5. İlk oyuncu eğitim akışının uçtan uca PlayMode senaryosu.
