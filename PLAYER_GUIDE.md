# Oyuncu rehberi (PHASE 06.5)

Yeni oyuncuyu ilk dakikalarda yönlendirmek, sonra rahatsız etmeden doğru anda hatırlatmak ve uzun aradan dönen oyuncuyu karşılamak için dört parça var. Kurallar `GuideService`'te (`Scripts/Progress/GuideService.cs`), görünüm `GuideOverlay` ve Hesap > Yardım sekmesinde. Servis arayüzden bağımsızdır ve testlerle sınanır.

## 1. Atlanabilir eğitim (7 adım)

| # | Adım | Biter ne zaman | Aç düğmesi |
|---|------|----------------|-----------|
| 1 | Hoş geldin, komutan | İleri'ye basınca | — |
| 2 | Bir bina yükselt | `BuildingUpgrades` ≥ 1 | — (bina penceresi) |
| 3 | 10 birlik eğit | `TroopsTrained` ≥ 10 | Birlikler |
| 4 | Bir savaş kazan | `BattlesWon` ≥ 1 | Savaş |
| 5 | Bir araştırma bitir | `ResearchCompleted` ≥ 1 | Araştırma |
| 6 | Haritada sefer gönder | `MarchesSent` ≥ 1 | Harita |
| 7 | Etkinlikler | İleri'ye basınca | Etkinlikler |

- Adımlar **sayaçla** ilerler: oyuncu bir şeyi zaten yaptıysa o adım kendiliğinden geçilir. Yalnızca bilgi adımları (1 ve 7) İleri bekler.
- **Atla** her adımda vardır; hangi adımda bırakıldığı kaydedilir. Atlanan eğitim kendiliğinden geri gelmez.
- Oyun kapanıp açılınca eğitim kaldığı adımdan sürer, baştan başlamaz.
- **Yeniden izle**: Hesap > Yardım > "Rehberi yeniden başlat". Ödül ikinci kez verilmez (ödüller `tut_*` görevlerinde, onlar zaten alınmış kalır).
- Eski/tecrübeli kayıt (`BuildingUpgrades` ≥ 3 veya `TroopsTrained` ≥ 10 veya `LoginDays` ≥ 4) ilk açılışta sormadan "tamamlandı" sayılır.
- Görünüm: panel kapalıyken tam kart (başlık, metin, ilerleme, Aç / İleri / Atla); Komuta Merkezi açıkken ince şerit. Bina bilgi penceresi açıkken kart saklanır (Geliştir düğmesini örtmez).

## 2. Bağlamsal ipuçları (7 ipucu)

`builders_idle` (inşaat sırası boş), `storage_full` (depo dolmak üzere), `rewards` (alınmamış ödül), `hospital` (yaralı var), `research_idle` (araştırma boş), `march_free` (boş sefer yuvası), `mail` (okunmamış posta).

Kurallar (testli):
- Eğitim sürerken ve başlamamışken ipucu **çıkmaz**.
- Her ipucu **bir kez** gösterilir; kayıtla saklanır, tekrarlanmaz.
- İki ipucu arası en az **180 sn**, günde en fazla **3**.
- Aynı anda tek ipucu. Koşul artık doğru değilse (ör. inşaat başladı) ipucu **geri çekilir**.
- Oyuncu "İpuçlarını kapat" ile hepsini kapatabilir; Yardım'dan tekrar açılır ve "İpuçlarını yeniden göster" gösterilenleri sıfırlar.
- Yalnızca üs ve dünya haritası sahnelerinde konuşur; ana menüde, yükleme ve savaş sahnesinde susar.

## 3. Yeniden izlenebilir yardım

Hesap > **Yardım**: eğitim durumu (+ yeniden başlat / atla), ipuçları (aç-kapat, yeniden göster), "Geri dönüş özetini göster" ve 8 açılır konu: Üs ve binalar, Birlikler ve savaş, Araştırma, Dünya haritası ve seferler, Etkinlikler ve görevler, Posta ve bildirimler, Günlük ödüller, İttifak. Metinler `help.*` anahtarlarında (TR/EN).

## 4. Geri dönen oyuncu

- Son girişten **3 gün veya daha fazla** sonra, günde bir kez "Tekrar hoş geldin, komutan" ekranı çıkar: kaç gün yok olunduğu, alınabilir geri dönüş paketi (aramız **7 gün ve üzeri** ise, `DailyRewardService`), süren etkinlik sayısı, okunmamış posta, eğitim bitmediyse hatırlatma.
- Düğmeler: Paketi al (yalnızca paket hazırsa), Yardım, Devam et.
- Ekran komuta panelinin üstünde açılabilir; kapatılana kadar kayıtta bekler (oyun kapanıp açılsa da).

## Kayıt ve izleme

- Kayıt: `ProgressSaveData.guide` (`GuideSaveData`): eğitim durumu/adımı, başlama-bitiş zamanı, yeniden başlatma sayısı, ipucu ayarı, gösterilen ipuçları, günlük sayaç, geri dönüş bekleyen/son gün. Eski kayıt varsayılanla açılır; bozuk alan `Ensure` ile onarılır (bilinmeyen ipucu silinir).
- Ölçüm kancası `GuideService.Report(olay, ayrıntı)`; olaylar: `tutorial_started`, `tutorial_auto_completed`, `tutorial_step`, `tutorial_completed`, `tutorial_skipped`, `tutorial_restarted`, `tip_shown`, `tip_dismissed`, `tips_on/off`, `return_brief`, `return_dismissed`. 06.6'da `ANALYTICS_PLAN.md` bunlara bağlanacak. Şu an kanca boş (hiçbir yere gönderilmiyor).

## Testler

`GuideServiceTests`: 24 test (başlatma, tecrübeli kayıt, sayaçla ilerleme, İleri, atla, yeniden başlat, yeniden yükleme, ipucu kuralları, günlük sınır, geri çekme, geri dönüş özeti, gerçek günlük ödül servisiyle paket, katalog TR/EN tamlığı ve gerçek sayaç anahtarları, kayıt gidiş-dönüşü, sahne sınırı). EditMode toplam 664/664 geçti.

## Bilinen sınırlar (dürüst durum)

- Yalnızca masaüstü editörde Play'de gözle doğrulandı (1080x1920 Game görünümü). Telefonda, farklı en-boy oranında ve gerçek yeni oyuncuyla denenmedi.
- Dokunulacak yeri **vurgulayan** ok/ışık (spotlight) yok; kart yalnızca ne yapılacağını söyler ve "Aç" ile ilgili sekmeye götürür.
- Eğitim ödülü ayrı verilmez; ilk adımlar mevcut `tut_*` görevleriyle örtüşür. Eğitim metinleri taslaktır, oyuncu testiyle sadeleştirilmeli.
- "Tecrübeli kayıt" eşiği tahmindir; gerçek D1 verisiyle ayarlanmalı.
- Erişilebilirlik (ekran okuyucu, büyük yazı) ve tam ekran düzen kontrolü 06.7'de ele alınacak; EN metinler henüz ana dilini konuşan biri tarafından okunmadı.
- Ölçüm olayları üretilir ama toplanmaz (06.6).

## Play'de bulunup düzeltilen hatalar

1. İpucu kartı ana menüde de görünüyordu → yalnızca Base ve WorldMap sahnelerinde (`GuideOverlay.ShowsInScene`, test var).
2. Yardım'daki "Geri dönüş özetini göster" paneli kapatınca aynı tıklama alttaki binaya geçip bina penceresini açıyordu → panel kapatılmıyor, özet panelin üstünde açılıyor.
3. Rehber kartı bina penceresinin Geliştir düğmesini örtüyordu → bina seçiliyken kart saklanıyor.
