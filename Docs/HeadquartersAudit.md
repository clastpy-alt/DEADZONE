# Karargâh V1 Denetimi

Tarih: 2026-11-29 · **Güncel durum: V2 ile çalışma zamanına bağlandı ve doğrulandı (v0.17.0).** Aşağıdaki "mevcut gerçek durum" bölümü ilk denetimin kaydıdır. Kapılar: 1 (31–35 korunur, güç ≥ HQ 30, eski işler tamamlanır) ✓ · 3 (subay sınırı 150, mevcut seviyeler kırpılmaz) ✓, subay stat bonusu savaşa bağlanmadı (bilinçli) · 4 (atomik ödeme, çift tıklama, kalan süre fiyatı) ✓ · 5 (premium ekran, Git, 1–30 tablo, 8 görüntü) ✓. Kapı 2'deki kontrollü +1 tesis istisnası uygulanmadı: mevcut genel kural (tesis N, HQ ≥ N−1) korundu ve 1–30 yolunun kilitlenmediği testle doğrulandı.

## Mevcut gerçek durum
- BuildingDefinition.AbsoluteMaxLevel = 35. Seviye satırları ScriptableObject içinde; GetLevel liste indeksinden okur.
- HeroRules.MaxLevel = 100. HeroManager HQ × 5 sınırı uygular; eski üst sınır yüzünden HQ 20 sonrasında kahraman sınırı artmaz.
- SaveMigration.Sanitize bina seviyesini 35'e, kahramanı HeroRules.MaxLevel'e kırpar. HQ maksimumunu doğrudan 30'a indirerek bu sabiti değiştirmek diğer binaları ve eski kayıtları bozar.
- PlayerPower binanın o anki powerContribution değerini yeniden toplar; her seviye yükseltmesinde tüm değeri yeniden eklemez. Yeni sistem de bu modeli korumalı.
- BuildingBalanceCurve normal tesis için N - hqLevelOffset gereksinimi üretir; varsayılan offset 1 olduğundan mevcut yapı zaten genel +1 izni verir. Yeni kontrollü istisna bu genel izinle birlikte uygulanmamalı.
- HeadquartersRules mevcut ek gereksinimleri hedef seviye eksi 1 olarak üretir; mevcut seviye satırlarının requirements listesiyle birleştirilir. Yeni gereksinim planı eski satırlarla çakışmamalı.
- ResourceWallet.TrySpendAll önce toplu yeterlilik bakar ama kesimleri TrySpend üzerinden tek tek yapar; Changed olayları ara bakiyeleri açığa çıkarır. Yeniden giriş savunması olmadan kaynak+elmas işlemini buna bağlamak atomiklik kanıtı değildir.
- BuildingUpgradeService.TryStartUpgrade ödeme sonrasında iş kaydı oluşturur; servis busy kilidi yoktur. Anında tamamlama mevcut iş için vardır, dakika başına ücret kullanır; başlamamış yükseltme için atomik ödeme akışı yoktur.
- İnşaat UTC başlangıç/bitişi ve ödenen maliyetler kaydedilir; tamamlamada iş önce kaldırılır. Bu altyapı korunmalı.
- GoldMine seed işlevsel, HQ 2'de açılır ve saatte 300 altın üretim tabanı vardır; yeni HQ altın maliyeti kullanılabilir, yine de kapasite/tempo simülasyonu gerekir.
- Kahraman alanları attack/defense/health/leadership. Kod taramasında tanımlı bir SP oyun niteliği bulunmadı. SP sağlık veya subay gücü olarak varsayılmadı; ayrı tasarım alanı tutuldu, savaşa uygulanmadı.

## Hazırlanan bağımsız veri taslağı
HeadquartersProgressionConfig: 30 düzenlenebilir seviye satırı, istenen eğriler/yuvarlama, hedef seviyeye göre kaynak maliyetleri, süre, 5 dakika başına elmas hesabı. Test dosyası uç değerleri, monoton artışı, maliyet eşiklerini ve yuvarlamayı denetler. Henüz asset oluşturulmadı ve çalışma zamanı verisine bağlanmadı. Testler çalıştırılmadı.

## Entegrasyon kabul kapıları
1. HQ 31–35 eski kayıtları seviyeyi düşürmeden korunmalı; yeni yükseltmeler 30'da durmalı. Eski aktif işler veri kaybı olmadan tamamlanmalı; eski güç satırları tutulmalı. Yeni save sürümü/migration testi gerekir.
2. Normal tesisin geçerli sınırı HQ; yalnız bir sonraki HQ satırında zorunlu tesis için min(HQ+1, gereken seviye) istisnası. İşlevsellik ve unlockHeadquartersLevel doğrulanmalı, gerçek üretim verisiyle 1–30 erişilebilirlik simülasyonu yapılmalı.
3. Subay tavanı 150; mevcut seviyeler HQ düşüklüğü nedeniyle kırpılmamalı. HQ istatistiklerinin hero base/equipment/skill/squad katmanları arasında tam bir kez uygulanması kanıtlanmadan büyük global bonus bağlanmamalı.
4. Wallet ve yükseltme servisinde yeniden giriş/atomiklik, yetersiz kaynak, çift tıklama, kalan süre fiyatı ve save/load testleri yeşil olmalı.
5. Mevcut bina önizlemesi korunarak HQ özel safe-area/scroll/sabit aksiyon UI, gereksinim Git ve 30 satırlık bilgi tablosu yapılmalı. Sekiz istenen görüntü PlayMode'da alınmalı.

## Engel
Unity eylemleri ve terminal doğrulaması izin sınıflandırıcısı zaman aşımına takılıyor. İkinci Editor veya açık Editor yanında batch test başlatılmadı. Başarı iddiası, push, kurulum veya ücretli işlem yok. 5 GB kurulu oyun tavanı değişmedi; gerçek cihaz ölçümü yok.
