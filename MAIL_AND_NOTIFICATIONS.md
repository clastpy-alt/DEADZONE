# Posta ve bildirimler (PHASE 06.4)

Durum: oyun içi posta **çalışıyor ve test edildi**. Telefon bildirimleri için **kurallar ve planlayıcı** hazır ve test edildi; gerçek cihaza bildirim gönderen paket henüz eklenmedi (aşağıda "Sınırlar").

## 1. Posta

Ekran: Komuta Merkezi > Hesap > **Posta**. Okunmamış/ödüllü posta varsa sekmede ve Hesap grubunda kırmızı nokta çıkar.

| Kural | Davranış |
|---|---|
| Mesaj süresi | Her postanın bitiş zamanı vardır (varsayılan 30 gün, hoş geldin postası 90 gün). Süre dolunca posta silinir; içindeki alınmamış ödül kaybolur, bu yüzden listede kalan süre gösterilir. |
| Etkinlik postası | Etkinlik ödülü hazır olunca bir hatırlatma gelir; süresi etkinliğin ödül alma penceresiyle aynı anda biter. |
| Ödül alma | Ödül **bir kez** ödenir (kayıt, ödemeden önce yazılır; yeniden yükleme veya çift dokunuş tekrar ödemez). Depo doluysa ödül alınmaz, posta durur ve "yer yok" uyarısı çıkar. |
| Silme | Alınmamış ödülü olan posta **silinemez**. "Okunanları sil" yalnızca okunmuş ve ödülü kalmamış postayı siler. "Hepsini al" sığan her ödülü alır, sığmayanları sayar. |
| Kutu sınırı | En çok 50 posta. Doluysa en eski **okunmuş ve ödülsüz** posta silinerek yer açılır; yoksa yeni posta gönderilemez (ödül hiçbir zaman sessizce silinmez). |
| Tekrar gönderim | Her gönderenin bir anahtarı vardır (örn. `welcome`, `evreward:<koşu>`, `maint:<pencere>`). Aynı anahtar bir kez gönderilir; yalnızca gönderen "N saat sonra tekrar" derse yeniden gelir. Gönderilmiş anahtarlar kayıtta tutulur (en çok 300). |
| Otomatik postalar | Hoş geldin (1 kez), etkinlik ödülü hatırlatması (koşu başına 1), planlı bakım duyurusu (bakımdan 24 saat önce, pencere başına 1). `Game.Tick` içinde en çok 30 saniyede bir çalışır. |
| Dil | Posta metni anahtar olarak saklanır, gösterirken seçili dile çevrilir (TR/EN). Etkinlik adı gibi bağımsız değişkenler iki dilde taşınır. |

Kod: `MailService` (kurallar), `MilitaryPanel.Mail.cs` (yalnızca gösterim ve düğmeler), kayıt: `ProgressSaveData.mail` (eski kayıtlarda alan yoksa boş açılır).

## 2. Bildirimler

Bildirim **zamanlayıcı kaynakları**: inşaat, araştırma, eğitim, şifa, sefer (varış/çalışma sonu/dönüş), 24 saat içinde başlayacak etkinlik, ertesi günün giriş ödülü. Her kaynağın kararlı bir anahtarı vardır (`con:<iş>`, `res:<teknoloji>@<seviye>`, `march:<sefer>:<faz>` ...); aynı iş iki kez planlanmaz, iptal edilen işin bildirimi geri çekilir.

`NotificationPlanner` kuralları (hepsi test edildi):

| Kural | Davranış |
|---|---|
| Anahtar ve izin | Oyuncu anahtarı kapalıysa veya sistem izni reddedildiyse hiçbir şey planlanmaz ve bekleyenler geri çekilir. |
| Kategori | 8 kategori ayrı ayrı kapatılabilir (inşaat, araştırma, eğitim, şifa, sefer, etkinlik, günlük ödül, posta). |
| Sessiz saatler | Varsayılan 22:00–08:00, gece yarısını aşan pencere desteklenir, cihazın saat dilimine göre. Pencereye düşen bildirim pencerenin sonuna (08:00) ertelenir. Ekrandaki düğme ön ayarlar arasında döner: kapalı / 22–08 / 23–07 / 00–09. |
| Tekrar gönderim | Zamanı gelip çalmış bir anahtar tekrar planlanmaz (gönderen N saat izin vermedikçe). Henüz çalmamış olan, zamanı değiştiyse yeniden planlanır. |
| Günlük sınır | Yerel günde en çok 5 bildirim (en erken olanlar önce); o gün zaten çalmış olanlar sayıya girer. |
| Geçmiş | Geçmiş zamanlı bildirim atılır. |

Kod: `NotificationPlanner` (saf kural, saat dışarıdan verilir), `NotificationSources` (oyun durumundan aday üretir), `NotificationService` (ayarlar + planlayıcı + platform zamanlayıcısı), ekran: Posta sekmesinin altındaki "Bildirimler" bölümü. Kayıt: `ProgressSaveData.notifications`.

## 3. Sınırlar (dürüst durum)

- **Cihaza bildirim gitmiyor.** Platform tarafı `INotificationScheduler` arayüzüdür; şu an yalnızca `NullNotificationScheduler` var (kural testleri ve editör için). Android/iOS için Unity "Mobile Notifications" paketi bağlanmadı, bu yüzden **izin istemi ve gerçek bildirimler telefonda hiç denenmedi**. Ekran bunu açıkça yazar ("Bu sürümde telefon bildirimi henüz gönderilmiyor...").
- iOS aynı anda en çok 64 yerel bildirim tutar; mevcut kaynaklar bunun çok altında kalır ama paket bağlanınca ölçülmeli.
- Posta çevrimdışı ve yereldir: sunucudan gelen posta (oyuncuya özel ödül, duyuru) yok; oyun sunucusu kararı bekliyor. Şimdilik yalnızca oyunun kendi ürettiği postalar var.
- Bakım postası, bakım verisi (`LiveOps.json`) yer tutucu tarihlere dayanır.
- Mesaj metinleri ve simgeler yer tutucu içeriktir; pazarlama/yerelleştirme gözden geçirmesi 06.7'de.
- Ekranın görsel kalitesi yalnızca masaüstü editörde bakıldı; telefonda ölçülmedi.

## 4. Testler

`MailAndNotificationTests` (29 test): posta gönderme/yinelenen/geçersiz, süre dolumu, mutlak son tarih, ödülün bir kez ödenmesi, depo dolu, yeniden yüklemede çift ödeme yok, silme engeli, okunanları sil, hepsini al, kutu sınırı, tekrar gönderim penceresi, otomatik postalar, senkron sıklığı, iki dil metinleri; planlayıcı: anahtar/izin, kategori, sessiz saat (gece yarısı, saat dilimi, boş pencere), sıralama, tekrar kuralı, aynı anahtarın en erkeni, günlük sınır, çalmış bildirimin sınıra girmesi, bozuk kayıt onarımı; servis: kaynaklar, tek planlama ve geri çekme, izin kaydı, ayar değişince anında uygulama; kayıt gidiş-dönüş.

Test sırasında bulunan hata: `MailService.Sync` ilk çağrıda hiç çalışmıyordu (son senkron zamanı `long.MinValue` olduğundan çıkarma taşıyor, süre "dolmamış" sayılıyordu). Oyunda hoş geldin ve etkinlik postası hiç gelmeyecekti. Düzeltildi, `Sync_IsThrottled` artık geçiyor.
