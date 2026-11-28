# ⚔️ DEADZONE: LAST EMPIRE

## 📊 Project Control Center

| Başlık | Güncel karar |
| --- | --- |
| Motor | Unity 6 URP |
| Hedef platform | Android ve iOS, portre ekran |
| Oynanabilir sürüm | Windows Playtest **v0.12.1** |
| Maksimum oyun boyutu | **5 GB (5.000.000.000 bayt)**, cihazda kurulu oyun ve indirilebilir oyun içeriği dahil |
| Kalite ve akıcılık hedefi | **Rise of Kingdoms** düzeyinde görsel tutarlılık, okunabilir arayüz, akıcı harita ve anlaşılır büyük savaşlar. DEADZONE kendi kıyamet sonrası dünyasını, karakterlerini ve görsel kimliğini kullanır. |
| Aktif iş | **PHASE 09** profesyonel grafik kalite örneği, **PHASE 10.6** mobil ölçüm hazırlığı, **PHASE 08** gerçek sunucu kapsamı |
| Durum fotoğrafı | **27 Kasım 2026** · Bina ve üretim testi `8662a94` · Grafik üretim hattı `cff455c` |

**Kullanım.** `+` tamamlandı ve kapsamına uygun kanıtı var. `-` bekliyor, devam ediyor veya doğrulama gerekiyor. Bir satırın durumunu değiştirirken kısa bir kanıt ekle (commit, test sonucu, cihaz ölçümü veya onaylanan varlık). Görev numaraları bu panoda düzenlendi. Eski iş kayıtları mevcut numaralarıyla arşivde durur. Her görev tek satır. Yeni satır ekleyebilir, gereksiz satırı silebilir ve mevcut kimlikleri koruyabilirsin.

**Bu pano ana yol haritası.** [[NEXT_TASK]] sıradaki işi, [[TASK_STATUS]] teknik ilerleme kaydını, [[DEVELOPMENT_LOG]] yapılan değişiklikleri tutar. [[ROADMAP]] ve [[STRATEGIC_EXPANSION]] önceki planlara referans verir. Geçerli mobil tavan 5 GB. Bütçe ve ölçüm yöntemi [[PERFORMANCE_BUDGET]] belgesinde.

**Güncel doğrulama.** Oyun çekirdeğine ilişkin son doğrulanan toplam **526 EditMode ve 43 PlayMode başarılı**, 1 isteğe bağlı PlayMode testi atlandı. Grafik hattı bundan sonra ayrı bir commit ile eklendi. Kurulu Android/iOS boyutu ve mobil FPS henüz ölçülmedi. Windows ölçümleri PC’ye ait.

> [!todo] Sıradaki oynanabilir teslim · 09.5
> **Claude Code’un işi.** Karargâh, Marcus ve küçük bir harita bölgesini tek oynanabilir örnekte birleştir.
> **Oyuncunun deneyeceği akış.** Karargâhtan haritaya geç, bir sefer hedefi seç, kısa zombi savaşını tamamla ve ödülle üsse dön.
> **`+` koymak için.** Akış güncel Windows Playtest’te baştan sona çalışsın. Üs, kahraman ve haritayı aynı kamera açılarından önce/sonra görüntüle, test sonucunu kaydet ve görsel örneği proje sahibine sun. Mobil ölçümü varsa cihaz ve grafik profiliyle birlikte yaz.

### Sıradaki işler

1. **09.5** — Marcus, bir üs binası ve bir harita karesinden yayın kalitesi örneği çıkar. Üçü de onaylandığında diğer varlıklara geç.
2. **10.6** — Android ve iOS derleme ortamlarını hazırla. Gerçek cihazda ilk açılış, kurulu boyut, FPS, bellek ve ısınma ölçümlerini al.
3. **08.01–08.04** — Sunucu kapsamını belirle ve iki gerçek hesapla çalışan küçük bir test ortamı kur.
4. **10.1** — Sosyal hesaplar ve marka dosyaları için hazırlığa başla. Herkese açık hesap açma ve ilk paylaşım proje sahibi onayıyla yapılır.

**09.5 sonrası.** Aynı harita bölgesinde riskli sefer → radar uyarısı → üs savunması akışını `05.08` ve `04.3.4` ile dene. Görsel yön onaylandıktan sonra `09.15–09.17` ile oyunun açılışını tamamla.

### 5 GB boyut bütçesi

Aşağıdaki dağılım 4,5 GB planlanan kullanım ve 0,5 GB güncelleme rezervi içerir. Bir kalemde artış gerektiğinde başka bir kalemden pay ayrılır. 5 GB tavanı her mağaza ve cihaz için ayrıca doğrulanır.

| Kalem | Bütçe |
| --- | ---: |
| Dokular ve materyaller | 1.350 MB |
| Karakter, bina, araç ve diğer 3D modeller | 900 MB |
| Animasyon ve sinematikler | 450 MB |
| Harita, sahne ve ortam verisi | 500 MB |
| Müzik, efekt ve seslendirme | 450 MB |
| Arayüz, yazı tipleri ve görsel efektler | 300 MB |
| Motor, kod ve platform bileşenleri | 250 MB |
| Cihazda tutulan oyun verisi ve önbellek | 300 MB |
| Gelecek güncellemeler için pay | 500 MB |
| **Toplam** | **5.000 MB** |

Ölçümde ilk indirme, ilk oynanabilir kurulum, tüm içerik indirildikten sonraki boyut, güncelleme indirmesi ve güncelleme sırasındaki geçici boş alan ihtiyacı ayrı yazılır. İlk indirme için mevcut **300–500 MB** hedefi korunur ve mağaza paketleme testinde yeniden değerlendirilir.

### Kalite kabul ölçütleri

- **Görsel kalite.** İlk üs, harita ve savaş sahnesi aynı sanat dilini taşır. Binalar ve birlik türleri normal oyun kamerasında silüetlerinden ayırt edilir. Yayına giren ekranlarda geçici model, ikon veya metin bırakılmaz.
- **Harita ve arayüz.** Üs → dünya → sefer → savaş → ödül akışı kopmadan tamamlanır. Yakınlaştırma ve kaydırma tepkisel olur. Seçim, hedef, kaynak, kalan süre ve sonuç tek bakışta okunur.
- **Mobil akıcılık.** Düşük profilde 30 FPS, uygun orta profilde 45 FPS, desteklenen üst profilde 60 FPS hedeflenir. Ortalama FPS ile birlikte kare süresi sapmaları, RAM, ısınma ve pil tüketimi ölçülür. Yüksek yoğunluklu savaş ayrıca test edilir.
- **Dayanıklılık.** Kayıt güncelleme, zayıf ağ, bağlantı kopması, arka plana alma ve uygulamayı yeniden açma durumlarında ilerleme korunur. Ödül ve ödeme işlemleri tekrar geldiğinde iki kez uygulanmaz.
- **Yayın kapısı.** Android ve iOS sonuçları ayrı kanıtlanır. Açık kritik hata, kayıt kaybı, satın alma hatası veya 5 GB tavan ihlali varken yayın kararı verilmez.

---

## PHASE 01 — Temel altyapı ve geliştirme düzeni

- **+** **01.1 · Proje iskeleti.** Unity URP, açılış sahnesi, ana menü, üs sahnesi ve yeni Input System kuruldu.
- **+** **01.2 · Kayıt omurgası.** Sürümlü oyuncu kaydı, eski kayıt göçleri, yedek ve veri doğrulama altyapısı kuruldu.
- **+** **01.3 · Kaynak cüzdanı.** Harcamalar ve ödüller merkezi sistemden işleniyor.
- **+** **01.4 · Windows geliştirme paketi.** Yerelde derleme, sürüm etiketi ve `DEADZONE - PLAY` akışı hazır.
- **+** **01.5 · Geliştirme araçları.** Serena, Context7, Unity Agent Plugin ve Unity MCP kurulumu kayda geçti.
- **-** **01.6 · Otomatik kalite kontrolü.** Temiz ortamda derleme, EditMode/PlayMode, rapor arşivi ve merge öncesi kontrolleri otomatikleştir.
- **-** **01.7 · Ortamlar ve sır yönetimi.** Geliştirme, test ve canlı ortam ayarlarını ayır. İmzalama bilgilerini ve servis anahtarlarını güvenli sakla. Yedekten yeni çalışma ortamı kurmayı dene.
- **+** **01.8 · Doküman eşitleme.** [[AGENTS]], [[CLAUDE]], [[PERFORMANCE_BUDGET]], [[MASTER_PROMPT]] ve ilgili tasarım notları 5 GB kararını kullanıyor. Cihaz ölçümü 10.6.5'te bekliyor.

## PHASE 02 — Askerî üs, ekonomi ve ilk oturum

- **+** **02.01 · Bina çekirdeği.** Bina kimlikleri, seviyeler, güç, üretim, maliyet ve gereksinim verileri hazır.
- **+** **02.02 · İnşaat kuyruğu.** Yükseltme, hızlandırma, iptal, çevrimdışı bitiş ve kaynak kontrolü çalışıyor.
- **+** **02.03 · Kaynak toplama.** Üretim tamponu, depo kapasitesi ve çevrimdışı üretim sınırı mevcut.
- **+** **02.04 · Ek bina grubu.** Odun Kesimhanesi, Petrol Rafinerisi, Altın Madeni, Radar, Tank Fabrikası, Hava Üssü, Savunma Kulesi ve Savunma Duvarı başlangıç üssüne eklendi (`50026f1`).
- **+** **02.05 · İlk oturum testi.** Başlangıç üssünde sekiz binanın varlığı, odun/yakıt/altın toplama ve radar erişimi test edildi (`8662a94`).
- **+** **02.06 · İlk hedef ipucu.** Yeni oyuncunun sıradaki adımı arayüzde görünür.
- **-** **02.07 · İlk 15 dakika.** İlk yükseltme, ilk toplama, ilk eğitim ve ilk harita seferini gerçek oyuncularla izle. Takılma noktalarını düzelt.
- **-** **02.08 · Ekonomi dengesi.** 1., 7. ve 30. gün kaynak giriş/çıkışı, darboğazlar, güç artışı ve ücretsiz oyuncu ilerlemesi için test senaryoları oluştur.
- **-** **02.09 · Bina kapsamı.** Kalan planlı binaların oyun döngüsündeki amacını belirle. İşlevselleştirilecekleri, ertelenecekleri ve kaldırılacakları kaydet.
- **-** **02.10 · Mobil üs kullanımı.** Küçük ekranda bina seçimi, seçim çakışması, yükseltme geri bildirimi, kaydırma ve çentikli ekranı doğrula.
- **-** **02.11 · Konvoy Garajı.** Üsse hafif ve ağır araç seçimi sunan bir bina ekle. İlk sürümde `05.08` kapsamındaki tek yakıt deposu seferinde oyuncuya kalkıştan önce hafif aracın hızını, ağır aracın yük kapasitesini ve seçilen rotanın riskini göster. Bina açılışını, araç seçiminin süre ve ganimete etkisini ve sefer ödülünün bir kez teslim edildiğini test et.
- **-** **02.12 · Hurda Atölyesi.** Seferden dönen hurdaları envantere ekle ve üs içinde tek bir başlangıç reçetesiyle bir araç iyileştirme parçasına dönüştür. Ekranda gereken hurdayı ve çıkacak parçayı göster. Yetersiz hurda, çift tıklama ve kaydı yeniden yükleme sırasında malzeme ile ödülün tutarlı kaldığını test et.

## PHASE 02.5 — HUD, kamera ve erişilebilirlik

- **+** **02.5.1 · HUD temeli.** Kaynak sayaçları, bina bilgi paneli, inşaat süreleri, bildirimler ve ana menü akışı hazır.
- **+** **02.5.2 · Kamera temeli.** İzometrik kamera, yakınlaştırma, atalet ve bina odaklama eklendi.
- **+** **02.5.3 · Görsel prototip.** İlk binaların kademeli görünümleri, materyal kütüphanesi, üs ortamı ve grafik profilleri oluşturuldu.
- **+** **02.5.4 · TR/EN altyapısı.** Yerelleştirme anahtarları, dil paketleri ve temel doğrulama testleri mevcut.
- **-** **02.5.5 · Mobil arayüz cilası.** Dokunma alanları, tek elle kullanım, Safe Area, uzun çeviriler, düşük çözünürlük ve tablet oranları test edilecek.
- **-** **02.5.6 · Erişilebilirlik.** Yazı boyutu, kontrast, renk dışı durum göstergeleri, titreşim, ekran sarsıntısı ve yoğun efekt seçenekleri.
- **-** **02.5.7 · Arayüz durumları.** Yükleniyor, boş, kilitli, beklemede, bağlantı koptu ve tekrar dene durumlarını tasarla. Bildirimleri önem sırasına koy.
- **-** **02.5.8 · Kamera hissi.** Harita/üs geçişini, yakınlaştırma eşiklerini ve seçim tepkisini cihazda ölç. Hareket takılmalarını ve yanlış dokunuşları gider.

## PHASE 03 — Kahraman, envanter, ekipman ve alım

### PHASE 03.1 — Kahramanlar

- **+** **03.1.1 · Kahraman çekirdeği.** Veri tabanı, XP, seviye, nadirlik, güç, istatistik ve detay ekranı çalışıyor.
- **+** **03.1.2 · Animasyon regresyonu.** Mevcut komutanların animasyon testi düzeltildi ve geçti.
- **-** **03.1.3 · Yayın kadrosu.** Her kahraman için özgün görünüm, portre, karakter hikâyesi, animasyon, ses ve savaş rolü tamamla.
- **-** **03.1.4 · Kahraman dengesi.** Etkin takım dizilimlerini, kullanılmayan kahramanları ve güç farklarını başlangıç, orta ve son oyunda test et.

### PHASE 03.2 — Envanter

- **+** **03.2.1 · Envanter çekirdeği.** Eşya tanımları, oyuncu envanteri, kayıt entegrasyonu ve temel eşya kullanımı hazır.
- **+** **03.2.2 · Eşya ekranı.** Kategori filtresi, hedef seçimi, kaynak paketi, XP kitabı ve çoklu kullanım test edildi.
- **-** **03.2.3 · Ödül izlenebilirliği.** Eşya kaynağını, kullanım alanını ve süresini göster. Yeni katalogla yığın sınırı, taşma ve eski kayıtları test et.

### PHASE 03.3 — Ekipman

- **+** **03.3.1 · Ekipman çekirdeği.** Altı yuva, donatma, çıkarma, karşılaştırma ve kaynakla güçlendirme hazır. İstatistikler kahraman gücüne yansıyor.
- **-** **03.3.2 · Ekipman ilerlemesi.** Üretim, sökme, set bonusu ve kaynak iadesi tasarımını tamamla. Güçlendirme maliyetini test et.
- **-** **03.3.3 · Kullanım güvenliği.** Kilit, favori, toplu işlem ve yanlış parçalamayı önleyen onayları tasarla ve test et.

### PHASE 03.4 — Kahraman alımı

- **+** **03.4.1 · Alım döngüsü.** Altı kahraman, günlük ücretsiz bilet, nadirlik tablosu ve parçayla açma hazır.
- **+** **03.4.2 · Yıldız ve yetenekler.** Yıldız, aktif/pasif yetenek, mükerrer kahramanın parçaya dönüşmesi ve kayıt ilerlemesi çalışıyor.
- **-** **03.4.3 · Alım adaleti.** Olasılık gösterimi, garantili açma, tekrarlı ödül, havuz takvimi ve ücretsiz ilerleme dengesini doğrula.
- **-** **03.4.4 · Canlı alım güvenilirliği.** Sonuçları gerçek sunucuda kaydet. Kopan bağlantı veya yinelenen istek aynı bilet ya da ödülü ikinci kez tüketmesin.

## PHASE 04 — Birlikler, zombi yapay zekâsı ve savaş

### PHASE 04.1 — Asker üretimi

- **+** **04.1.1 · Birlik kataloğu.** 160 birlik tanımı, eğitim, iptal, hızlandırma, terfi ve güç hesabı hazır.
- **-** **04.1.2 · Branş dengesi.** Piyade, zırhlı, hava ve destek rollerini maliyet, üretim süresi ve karşıt birliklere göre oyna ve doğrula.

### PHASE 04.2 — Birlik formasyonu

- **+** **04.2.1 · Takım kurma.** Kahraman ve birliklerle takım, formasyon ve savaş paneli oluşturulabiliyor.
- **-** **04.2.2 · Komuta deneyimi.** Takım şablonları, pozisyon geri bildirimi, hızlı seçim, yetenek kontrolü ve formasyonu bozma kuralları yayın kalitesinde doğrulanacak.

### PHASE 04.3 — Zombi yapay zekâsı

- **+** **04.3.1 · Zombi çekirdeği.** Zombi kataloğu, hedef seçimi ve üs savunma dalgaları hazır.
- **-** **04.3.2 · Düşman çeşitliliği.** Sürü, elit ve patron rolleri için ayırt edilebilir saldırı uyarıları, zayıflıklar ve zorluk eğrisi hazırla.
- **-** **04.3.3 · Stres testi.** Kalabalık dalgalarda takılma, yol bulma, hedef kaybı ve aynı karede doğan düşmanların performansını ölç.
- **-** **04.3.4 · Zombi tehdidi üsse yansısın.** Riskli seferden dönen oyuncuya radardan erken uyarı ver. Üretimi sürdürme, savunmayı güçlendirme veya yaralıları tedavi etme kararını tek bir zombi dalgasıyla dene. Red Alert ve radar sistemini kullan, tehdidi ve sonucunu açıkça göster.

### PHASE 04.4 — Savaş sistemi

- **+** **04.4.1 · Savaş çekirdeği.** Kara savaşı, 30 bölüm, üs savunması, ödüller, kayıplar, yaralılar, tedavi ve raporlar mevcut.
- **+** **04.4.2 · Yerel savaş tekrarı.** Tur tur zaman çizelgesi ve grup güç çubuklarıyla tekrar izleme eklendi.
- **-** **04.4.3 · Savaş sunumu.** Birlik silüetleri, hedef işaretleri, isabet hissi, kamera seçimleri, ses ve mobil efekt yoğunluğu düzenlenecek.
- **-** **04.4.4 · Büyük savaş doğrulaması.** Yoğun karşılaşmalarda simülasyon doğruluğu, performans, senkronizasyon ve tekrar izleme tutarlılığını test et.
- **-** **04.4.5 · Savaş ekonomisi.** Yaralı kapasitesi, tedavi, ganimet, yenilgi sonrası toparlanma ve yeni oyuncu korumasını dengele.
- **-** **04.4.6 · Savaş raporu yol göstersin.** Savaş verisinden çıkan bir nedeni sade dille göster. Örneğin ön hat erken düştüyse oyuncu tekrarın ilgili turunu açabilsin ve takımını yeniden düzenleyebilsin.

## PHASE 05 — Dünya haritası, sefer ve araştırma

- **+** **05.01 · Dünya ve yürüyüş.** Harita, sefer, kaynak toplama ve bunların arayüz sekmeleri mevcut.
- **+** **05.02 · Radar.** Görev, düşman ve ödül tabloları çalışıyor. Başlangıç üssündeki radar erişimi test edildi.
- **+** **05.03 · Araştırma.** Araştırma hizmeti ve arayüz hazır. Ekrandaki maliyet ve süre gerçek işlemle aynı kaynaktan geliyor (`a1e57f6`).
- **-** **05.04 · Ölçeklenebilir harita.** Görünür parçaları yükle, uzaktakileri boşalt. Görüş mesafesi, ayrıntı kademesi, rota ve işaretleri cihazda test et.
- **-** **05.05 · Sefer kontrolü.** Çoklu sefer, rota değişikliği, geri çağırma, çarpışma/sınır kuralları ve ağ kopmasından sonra toparlanmayı doğrula.
- **-** **05.06 · Dünya içeriği.** Biyom, geçit, karantina alanı, kaynak düğümü, keşif ve harita işaretleri için özgün içerik üret.
- **-** **05.07 · Harita deneyimi.** Hızlı kaydırma, yakınlaştırma, kalabalık ikonlar, sefer seçimi ve üs-dünya geçişine yönelik cihaz testi yap.
- **-** **05.08 · Seferde risk seçimi.** Radarın bulduğu bir yakıt deposu için güvenli uzun rota ve yüksek ödüllü riskli kısa rota ekle. Göndermeden önce süreyi, beklenen ödülü ve sürü tehdidini göster. İlk örneği tek hedefle sınayıp `04.3.4` ile bağla. Bu görev, `02.11` Konvoy Garajı’nın ilk araç seçimi senaryosu olsun.

### PHASE 05.5 — İleri seviye gelişim

- **+** **05.5.1 · HQ 35.** Dinamik bina ön koşulları ve ilerlemenin kilitlenmediğini denetleyen simülasyon testi var.
- **+** **05.5.2 · T1–T10 ve teknoloji.** Birlik açma tablosu, 10 kategoride 30 araştırma ve ekonomi/savaş etkileri hazır.
- **-** **05.5.3 · İlerleme dengesi.** Oyuncu verisiyle yükseltme sürelerini, depo kapasitesini, geç oyun kaynak birikimini ve teknoloji dallarını ayarla.
- **-** **05.5.4 · İlerleme rehberi.** Kilit nedenleri, ön koşula gitme, teknoloji dalları ve sonraki açılımlar mobilde okunabilir olsun.

## PHASE 06 — Görevler, etkinlikler ve oyuncu deneyimi

- **+** **06.1 · Görev ve profil.** Günlük ödüller, görev takibi, profil, istatistikler ve etkinlik takvimi hazır.
- **+** **06.2 · Etkinlik prototipleri.** Arms Race, Red Alert ve radar ödül tabloları veri üzerinden çalışıyor.
- **-** **06.3 · Canlı etkinlik planı.** Açılış ayı için hedef, takvim, bölgesel saat, puan, ödül, tekrar ve bakım senaryoları oluştur.
- **-** **06.4 · Posta ve bildirimler.** Oyun içi posta, ödül alımı, mesaj süresi, silme, bildirim izni, sessiz saatler ve tekrar gönderme kuralları.
- **-** **06.5 · Oyuncu rehberi.** Duruma göre ipucu, atlanabilir eğitim, tekrar bakılabilen yardım ve geri dönen oyuncu akışı hazırla.
- **-** **06.6 · Ölçüm.** İlk eğitim bitirme, ilk sefer, günlük dönüş ve etkinlik terk noktalarını ölç. D1/D7/D30 hedeflerini beta öncesinde belirle.
- **-** **06.7 · Yerelleştirme testi.** TR ve EN tüm ekranları, tarih/saat/para biçimleri, taşmalar ve mağaza metinleri dahil kontrol et.

## PHASE 07 — VIP, mağaza ve savaş bileti

- **+** **07.1 · Yerel mağaza.** 22 ürünlük katalog, VIP, satış limitleri, üyelik ve savaş bileti prototipi hazır.
- **+** **07.2 · Sahte ödeme.** Başarı, iptal, hata, bekleme, mükerrer işlem ve geri yükleme yerel test sağlayıcısında kapsanıyor.
- **-** **07.3 · Gelir tasarımı.** Ücretsiz ve ücretli ilerleme yolları, kozmetik seçenekler, bölgesel fiyatlandırma ve teklif sıklığı için denge kuralları yaz.
- **-** **07.4 · Gerçek ödeme.** Proje sahibi onayıyla mağaza IAP ürünleri, sunucu taraflı işlem doğrulaması ve satın alma/geri yükleme entegrasyonu.
- **-** **07.5 · Makbuz ve iade.** Yinelenen bildirim, bekleyen işlem, iade, iptal, cihaz değişimi ve müşteri desteği senaryoları.
- **-** **07.6 · Mağaza testi.** Android ve iOS test ortamlarında ürün, fiyat, verilecek içerik ve işlem sonrası teslimi doğrula. Lansman ürünlerini ekranda tek tek kontrol et.

## PHASE 08 — Hesap, gerçek çok oyunculu altyapı ve ittifak

- **+** **08.00 · İttifak simülasyonu.** R1–R5, yardım, bağış, teknoloji, ittifak mağazası, rally, garnizon, Titan Hunt ve haftalık rekabet çevrimdışı prototipte çalışıyor.
- **-** **08.01 · Sunucu kararı.** Hedef oyuncu sayısı, bölge, çalışma maliyeti, veri tabanı, barındırma, veri sahipliği ve geliştirme/test/canlı ortam kararlarını yaz.
- **-** **08.02 · Hesap akışı.** Misafir, hesap bağlama, giriş/çıkış, cihaz değişimi, kurtarma, hesap silme ve bulut kayıt çakışması.
- **-** **08.03 · Sunucu otoritesi.** Kaynak, ödül, zaman, hareket ve savaş kararlarını sunucuya taşı. Bağlantı tekrarı ve yarış durumlarında kayıp veya çoğaltma oluşmasın.
- **-** **08.04 · Gerçek iki oyunculu dilim.** İki hesapla aynı dünyayı gör, ittifaka katıl, yardım iste, sefer başlat, bağlantıyı kesip geri dön.
- **-** **08.05 · İttifak operasyonları.** Davet, başvuru, roller, ittifak duyurusu, lider devri, izinler, takım savaşı ve oyuncu arkadaş listesi.
- **-** **08.06 · Sohbet ve moderasyon.** Dünya/ittifak/özel kanal kapsamını belirle. Engelleme, susturma, şikâyet, spam sınırlama ve moderasyon kuyruğunu test et.
- **-** **08.07 · Rekabet güvenliği.** Hile ve bot sinyalleri, işlem günlüğü, yasak ve itiraz süreci, ekonomi suistimali tespiti. Sunucu doğrulaması ve yetki sınırlarını test et.
- **-** **08.08 · Yük ve işletim.** Yoğun giriş, eşzamanlı rally, yedek, veri geri yükleme, bakım penceresi ve olay uyarılarını test et.
- **-** **08.09 · İttifak kurtarma seferi.** `08.04` sonrasında iki gerçek hesapla bir konvoy kurtarmayı dene. Bir oyuncu geçidi açar, diğeri konvoyu çıkarır. Katkı, ödül ve bağlantı kopması durumlarını doğrula.

### PHASE 08.5 — Bölge kontrolü

- **+** **08.5.1 · Bölge simülasyonu.** 12 bölge, komşuluk işgali, ileri üs, garnizon, rakip baskını ve haftalık puan çevrimdışı çalışıyor.
- **-** **08.5.2 · Gerçek bölge durumu.** Sınır, sahiplik, koruma, savaş penceresi ve ödülleri ortak sunucu durumuna bağla.
- **-** **08.5.3 · Rekabet dengesi.** Güçlü ittifakların haritayı erken kilitlemesi, düşük nüfus, saat farkı, yeni ittifak koruması ve karşı hamle seçeneklerini sınayarak dengele.
- **-** **08.5.4 · Çok oyunculu kabul.** Bağımsız ittifaklar ve farklı cihazlarla sahiplik değişimini, eşzamanlı saldırıyı ve kesinleşen skoru doğrula.

## PHASE 09 — Profesyonel grafikler, animasyon ve ses

- **+** **09.1 · Sanat yönü ve envanter.** Görsel yön, 3D ihtiyaç listesi, kaynak dosya düzeni ve varlık kayıt yapısı mevcut.
- **+** **09.2 · Blender → Unity hattı.** Blender bağlantısı doğrulandı. İnceleme, temizleme, LOD, FBX aktarımı ve Unity içe aktarma kuralları eklendi.
- **+** **09.3 · Karakter teknik prototipi.** Marcus Humanoid prototipi, ortak animasyon sistemi ve karakter önizleme sahnesi hazır (`cff455c`).
- **+** **09.4 · Ses ve efekt temeli.** Yer tutucu müzik/efekt altyapısı, ses ayarları, mobil VFX ve PBR materyal aracı mevcut.
- **-** **09.5 · Kalite örneği.** Bir yayın kalitesinde kahraman, bir ana üs binası ve bir harita karesi üret. Aydınlatma, kamera, silüet, doku, animasyon ve telefon ekranı okunurluğunu onayla.
- **-** **09.6 · Kahraman ve düşman setleri.** Yayın kadrosunu yüksek/düşük ayrıntı, rig, yüz/poz, portre, animasyon ve renk paletiyle tamamla.
- **-** **09.7 · Bina ve araç setleri.** Üs bina kademeleri, piyade, tank, uçak, savunma, hasar ve yıkım görünümleri. Uzak kamerada tanınabilirlik testi.
- **-** **09.8 · Dünya sanat setleri.** Biyomlar, geçitler, yıkıntılar, yollar, bitki ve arazi dokuları, harita sis/ışık katmanları. Var olan prototipleri üretim varlıklarıyla değiştir.
- **-** **09.9 · Animasyon ve VFX cilası.** Yürüme, koşma, saldırı, isabet, ölüm ve yetenek geçişleri. Görsel efektler yoğun savaşta okunabilir ve düşük profilde ölçeklenebilir olsun.
- **-** **09.10 · Ses üretimi.** Özgün müzik, ortam sesleri, savaş geri bildirimi, arayüz efektleri, gerekiyorsa seslendirme, mobil miks ve lisans kayıtları.
- **-** **09.11 · Marka ve arayüz sanatı.** Ortak renk, tipografi ve ikon dili belirle. Harita ikonları, açılış görselleri, ekran geçişleri ve mağaza materyalleri bu dili izlesin. Logo ve uygulama ikonu `09.15` altında hazırlanacak.
- **-** **09.12 · Varlık kalite kapısı.** Lisans, kaynak dosya, üçgen/doku bütçesi, LOD, hatalı import, çizim çağrısı, bellek ve paket boyutu kontrolleri.
- **-** **09.13 · Üretim yöntemi kararı.** Sanatçı, lisanslı varlık veya üretim aracı seçeneklerini tek bir kalite örneği üzerinden değerlendir. Harcama ve toplu üretim için onay al.
- **-** **09.14 · Üssün gelişimi görünür olsun.** Karargâh için erken, orta ve ileri seviye görünümleri hazırla. Geçici bariyerlerden beton tahkimata, ardından radar kulesi ve aydınlatılmış girişe geçiş normal oyun kamerasında ayırt edilsin. Bina kimliği ve mevcut kayıtla uyumu doğrula.
- **-** **09.15 · DEADZONE logosu ve oyun ikonu.** Ana yazı logosu, küçük ekran için sade amblem, açık/koyu zemin sürümleri ve uygulama ikonunu hazırla. Düzenlenebilir kaynak dosyasını sakla. Logoyu açılış, ana menü, küçük ikon ve mağaza önizlemesinde kontrol et.
- **-** **09.16 · Oyun giriş animasyonu.** Mevcut başlangıç akışına kısa, atlanabilir bir açılış ekle. Örnek sahne, radar taraması ve acil durum ışığıyla görünen DEADZONE logosu. Ses kapalı ve hareket azaltılmış sürümü destekle. Tekrar açılışta oyuna giriş gecikmesin.
- **-** **09.17 · Yükleme ekranı ve geçişler.** Mevcut `LoadingScreen` ekranını logo, üs illüstrasyonu ve okunabilir TR/EN durum metinleriyle yenile. Ölçülebilen yüklerde gerçek ilerlemeyi, diğerlerinde bekleme göstergesini kullan. Uzun yükleme, bağlantı kopması ve yeniden denemeyi göster. İlk açılış, kayıt yükleme ve üs–harita geçişinde görüntüyü ve süreyi kontrol et.

## PHASE 10 — Yayına hazırlık, mobil optimizasyon ve lansman

### PHASE 10.1 — Sosyal medya hesapları açma

- **-** **10.1.1 · Hesap listesi.** Discord, X, TikTok, Instagram ve YouTube için kanal önceliği, hedef kitle, yayın dili ve ortak kullanıcı adını belirle.
- **-** **10.1.2 · Hesapları açma.** Proje adına seçilen hesapları aç. Kurumsal e-posta, 2FA, kurtarma erişimi ve ekip rollerini ayarla.
- **-** **10.1.3 · Profilleri hazırlama.** Avatar, kapak, kısa oyun açıklaması ve ortak bağlantıyı ekle. Örnek ilk paylaşım, üs kurma ve zombi dalgası gösteren 20–30 saniyelik oynanış klibi.
- **-** **10.1.4 · Topluluk yönetimi.** Discord kanalları, kurallar, moderatör rolleri, bildirimler, şikâyet yöntemi ve haftalık içerik takvimi hazırla.

### PHASE 10.2 — Web sitesi, tanıtım ve topluluk büyümesi

- **-** **10.2.1 · Tanıtım sayfası.** Oyun açıklaması, özgün ekran görüntüleri, fragman, platform bağlantıları, destek ve basın iletişim bilgisi.
- **-** **10.2.2 · Basın paketi.** Logo, ana sanat, ekran görüntüsü, kısa/uzun açıklama, oynanış videosu, yayıncı bilgisi ve iletişim kiti.
- **-** **10.2.3 · İlk tanıtım paketi.** Dikey kısa videolar, duyuru fragmanı, geliştirici günlüğü, beta davet metni ve içerik üreticisi listesi.
- **-** **10.2.4 · Kampanya ölçümü.** Bağlantıları takip et, tanıtım → mağaza → kurulum dönüşümünü izle. Reklam bütçesi ve içerik ortaklıkları onaydan sonra.

### PHASE 10.3 — Mağaza hesapları ve sürüm altyapısı

- **-** **10.3.1 · Yayıncı hesapları.** Google Play Console ve Apple App Store Connect sahipliği, ekip erişimi, ödeme/kayıt gereksinimleri ve erişim yedeklerini planla.
- **-** **10.3.2 · İmzalama.** Android imza anahtarları, paket adı, iOS Bundle ID, sertifikalar, profiller, güvenli yedek ve erişim kaydı.
- **-** **10.3.3 · Sürüm hattı.** Test ve canlı sürüm tanımları, sürüm numarası, paket doğrulama, değişiklik notu ve iç test dağıtım yolu.
- **-** **10.3.4 · Mağaza sayfaları.** TR/EN açıklamalar, anahtar görsel, ikon, ekran görüntüleri, önizleme videosu, destek/gizlilik bağlantıları ve mağaza arama metinleri.

### PHASE 10.4 — Gizlilik, lisans ve mağaza uyumu

- **-** **10.4.1 · Veri envanteri.** Giriş, ödeme, sohbet, telemetri, hata raporu ve destek sisteminin işlediği verileri ve saklama süresini kaydet.
- **-** **10.4.2 · Yayın metinleri.** Gizlilik, kullanım koşulları, topluluk kuralları, hesap/veri silme, yaş derecelendirmesi ve destek akışını incele.
- **-** **10.4.3 · Mağaza beyanları.** Platformların güncel veri güvenliği, gizlilik, içerik derecelendirmesi, gerçek ödeme ve bölge gerekliliklerini doğrula.
- **-** **10.4.4 · Haklar ve lisanslar.** Model, doku, yazı tipi, müzik, ses, marka, harici araç ve açık kaynak bağımlılıklarının ticari kullanıma uygunluğunu kontrol et.

### PHASE 10.5 — QA, erişilebilirlik ve yayın kalitesi

- **+** **10.5.1 · Otomatik temel.** EditMode ve PlayMode testleri, sürüm etiketi, Windows playtest aracı ve doğrulama raporları mevcut.
- **-** **10.5.2 · Test matrisi.** Düşük/orta/üst Android, iPhone ve desteklenen ekran oranları. Temiz kurulum, yükseltme, eski kayıt ve cihaz değiştirme.
- **-** **10.5.3 · Gerçek kullanım koşulları.** Zayıf ağ, ağ değişimi, bağlantı kopması, boş alan azlığı, arka plana alma, ekran kilidi, çağrı ve uygulamayı yeniden açma.
- **-** **10.5.4 · Uçtan uca test.** Oyuncu hesabı, eğitim, üs, harita, savaş, ödül, ittifak, sohbet, ödeme, iade ve hesap silmeyi gerçek test ortamında doğrula.
- **-** **10.5.5 · Görsel ve dil turu.** Gerçek cihazlarda ekran görüntüsü karşılaştırması, metin taşması, Safe Area, renk dışı durum işaretleri ve görsel tutarlılık.
- **-** **10.5.6 · Hata yönetimi.** Kritik hata tanımı, yeniden üretim adımları, düzeltme sahibi, regresyon testi ve yayın öncesi son kontrol.
- **-** **10.5.7 · İlk oturumu dışarıdan birine oynat.** Oyunu ilk kez gören birkaç kişiye yönlendirmeden 15 dakika ver. Nerede takıldıklarını, neye bastıklarını ve hangi kararı hatırladıklarını kaydet. Tekrarlanan sorunlar için düzeltme görevi aç.

### PHASE 10.6 — Mobil derleme, 5 GB bütçe ve akıcılık

- **+** **10.6.1 · PC performans araçları.** LOD, havuzlama, grafik profilleri, PerformanceProbe ve Windows ölçüm akışı hazır.
- **+** **10.6.2 · Mobil proje ayarları.** Portre, IL2CPP, ARM64 ve paket kimliği için ilk yapılandırma kaydedildi.
- **-** **10.6.3 · Android derleme.** Unity Android Build Support, SDK/NDK/JDK ve fiziksel cihazı hazırla. İmzalı test AAB/APK ve güncelleme kurulumunu oluştur.
- **-** **10.6.4 · iOS derleme.** macOS/Xcode ve iOS derleme ortamını hazırla. İmzalı fiziksel cihaz paketi ve güncelleme kurulumunu oluştur.
- **-** **10.6.5 · Boyut ve teslimat.** İlk indirme ve 5 GB toplamı cihazda ölç. İçerik paketleri, doku sıkıştırma, gereksiz varlık ayıklama, duraklat/devam et, sürümleme ve önbellek sınırı.
- **-** **10.6.6 · Karşılaştırmalı cihaz ölçümü.** Aynı profilde üs, harita ve savaş için 20–30 dakikalık senaryolarda FPS, kare süreleri, RAM, ısınma, pil ve yükleme sürelerini kaydet.
- **-** **10.6.7 · Darboğaz düzeltmeleri.** Profil verisine göre gölgeler, saydam efektler, animasyon, çizim çağrıları, fizik, varlık yükleme ve harita yoğunluğunu optimize et. Düzeltme sonrası yeniden ölç.
- **-** **10.6.8 · Boyut ve performans kapısı.** Sürüm adayı cihaz sonuçlarıyla 5 GB tavanını doğrula. Hedef cihazlarda ölçülen başarısız senaryolara düzeltme görevi aç.

### PHASE 10.7 — Alpha, beta ve sınırlı yayın

- **-** **10.7.1 · İç alpha.** Hata bildirim kanalı, test hesabı, test dünyası, sıfırlama kuralları ve ekip deneme programı.
- **-** **10.7.2 · Kapalı beta.** Android test grubu ve TestFlight, hedef cihazlar, geri bildirim formu ve sürüm iyileştirme turları.
- **-** **10.7.3 · Sınırlı yayın.** Bölge ve kapasite seçimi, sunucu yükü, eğitim bitirme, D1/D7 geri dönüş, çökme, ödeme başarısı ve destek hacmi hedefleri.
- **-** **10.7.4 · Yayına geçiş kararı.** Performans ve beta bulgularından sonra durdurma, bekletme veya genişletme koşullarını proje sahibiyle kararlaştır.

### PHASE 10.8 — Global lansman ve ilk hafta

- **-** **10.8.1 · Yayın adayı.** Android/iOS paketleri, mağaza materyalleri, sunucu, izleme, destek ve güncelleme planı onaylansın.
- **-** **10.8.2 · Lansman provası.** Yeni kurulum, ilk gün yoğunluğu, bakım, geri alma, eski istemci uyumluluğu, mağaza onayı ve yedekten geri yükleme.
- **-** **10.8.3 · Yayın kararı ve dağıtım.** Onaylanan ülke, saat, kademeli dağıtım ve duyuru takvimi. Durdurma yetkisi ve sorumluluklar net olsun.
- **-** **10.8.4 · İlk hafta operasyonu.** Hata, sunucu, ödeme, puanlama, destek yükü ve mağaza yorumlarını izle. Acil düzeltme ve oyuncu iletişimi hazır olsun.

## PHASE 11 — Sezonluk fetih ve uzun vadeli rekabet

- **+** **11.1 · Sezon simülasyonu.** Black Cargo, haftalık cephe, karantina, mutant avı, simüle sıralama, sezon mağazası ve kalıcı ilerlemeyi koruyan sezon geçişi hazır.
- **-** **11.2 · Canlı sezon.** Gerçek sezon kaydı, dünya eşleşmesi, başlama/bitiş, sıralama, ödüller, sonuç denetimi ve sezon geçişini sunucuya bağla.
- **-** **11.3 · Rekabet kuralları.** Sezon eşleştirmesi, nüfus dengesi, yeni oyuncu katılımı, ittifak/sunucu transferi, saatler ve terk durumları.
- **-** **11.4 · Canlı sezon provası.** Bir sezonun açılışını, son günü, ödül tekrarını, bakım kesintisini ve sonraki sezona geçişi test sunucusunda tamamla.
- **-** **11.5 · İçerik takvimi.** İlk sezonun kahraman, kozmetik, gündelik etkinlik, ödül ve hikâye paketini planla. İkinci sezon için veri ve kaynak payı ayır.

## PHASE 12 — Canlı operasyon ve yayın sonrası büyüme

- **-** **12.1 · Yönetim paneli.** Yetkilere göre oyuncu desteği, etkinlik takvimi, hediye, ekonomi değişikliği ve işlem günlüğü.
- **-** **12.2 · Oyuncu desteği.** Oyun içi destek, kayıp ilerleme, satın alma, hile bildirimi, itiraz ve geri dönüş süreleri.
- **-** **12.3 · İşletim izleme.** Çökme, gecikme, sunucu kapasitesi, ödeme ve veri tutarlılığı uyarıları. Nöbet, olay duyurusu ve olay sonrası değerlendirme.
- **-** **12.4 · İçerik teslimi.** Sürümlü canlı veri, içerik paketleri, kontrollü aç/kapa, geriye alma, eski istemciyle uyumluluk ve önbellek temizliği.
- **-** **12.5 · Oyun sağlığı.** Oyuncu tutma, ekonomi enflasyonu, rekabet adaleti, topluluk davranışı, erişilebilirlik ve cihaz performansını düzenli değerlendir.
- **-** **12.6 · Büyüme.** Yeni dil, bölge, topluluk etkinliği, içerik üreticisi programı ve yeni içerik kararı. Etkisini beta ve canlı oyuncu verisiyle ölç.
- **-** **12.7 · Bakım ve sürdürülebilirlik.** İçerik üretim kapasitesi, sunucu maliyeti, yedek geri yükleme tatbikatı, eskimiş SDK güncellemeleri ve 5 GB bütçesinin sürüm bazında kontrolü.

---

## Proje bağlantıları

- **Takip ve kararlar** · [[NEXT_TASK]] · [[TASK_STATUS]] · [[ROADMAP]] · [[DEVELOPMENT_LOG]] · [[BUG_TRACKER]] · [[STRATEGIC_EXPANSION]]
- **Tasarım ve teknik temel** · [[GAME_DESIGN]] · [[ARCHITECTURE]] · [[ECONOMY_BALANCE]] · [[AGENTS]] · [[CLAUDE]] · [[MASTER_PROMPT]] · [[AI_TOOLCHAIN]]
- **Sanat ve kalite** · [[ART_DIRECTION]] · [[ASSET_REGISTER]] · [[BLENDER_PIPELINE]] · [[ART_PRODUCTION_PIPELINE]] · [[UI_DESIGN_SYSTEM]] · [[TEST_PLAN]] · [[PERFORMANCE_BUDGET]] · [[PERFORMANCE_REPORT]]

## Çalışma kuralları

- Aynı anda yalnızca bir kodlama ajanı proje dosyalarını değiştirir. İşleri commit, test çıktısı veya cihaz ölçümüyle kaydet.
- Mevcut kayıtların ve çalışan oyun akışlarının korunması her fazın kabul ölçütü. Test edilmemiş değişiklik açık kalır.
- Ücretli araç/hizmet, gerçek ödeme, canlı dağıtım, hesap açılışı ve harici paylaşım proje sahibi onayıyla uygulanır.
- Referanslar · [Rise of Kingdoms — Lilith Games](https://rok.lilith.com/) · [Google Play paket ve teslimat incelemesi](https://support.google.com/googleplay/android-developer/answer/9844279) · [Apple TestFlight](https://developer.apple.com/help/app-store-connect/test-a-beta-version/testflight-overview/) · [Apple App Review](https://developer.apple.com/app-store/review/guidelines/)

---

## Onaylanan Stratejik Oyun Sistemleri — Tasarım / Roadmap

**Durum · Planlandı, henüz uygulanmadı.** Aşağıdaki durum, bu bölümde tanımlanan kapsamı ifade eder. Panodaki çevrimdışı prototip kayıtları kendi kapsamları için geçerlidir.

### 1. TITAN HUNT

İttifak üyeleri sezonun mutant patronunu iş birliğiyle avlayacak. Her patronun zayıf noktaları avın taktiğini belirleyecek. Sezona özgü DNA ve diğer av ödülleri oyuncuların katkısına göre dağıtılacak.

### 2. TERRITORY WAR

İttifaklar sınırlarını genişletmek ve savunmak için ileri karakollar kuracak. Stratejik kaynak, sanayi, araştırma ve lojistik bölgeleri farklı işlevler sunacak. Garnizonlar bölgeleri savunacak. Garnizon kapasitesi ve karakolların bakım maliyeti, ittifakın ne kadar bölgeyi elinde tutabileceğini sınırlayacak. Bölge sahipliği sezon geçişinde sıfırlanacak.

### 3. COMMANDER SPECIALIZATION

Marcus savunma ve konvoy korumasında, Raven keşifte, Viktor ağır taarruzda, Nyx baskınlarda, Engineer inşaat ve ileri karakol kurulumunda, Mira tedavide uzmanlaşacak. Birbirini tamamlayan roller birlikte kullanıldığında sinerji sağlayacak. Aynı komutan aynı anda yalnızca bir göreve atanabilecek.

### 4. VIRUS EVOLUTION

Her sezonda mutant ve zombi türleri dönüşümlü olarak değişecek, sezona özgü DNA ve araştırmalar açılacak. **6–8 hafta** geçici bir sezon süresi önerisi. Örnek temalar **Patient Zero**, **Toxic Evolution**, **Frozen Infection** ve **Alpha Mutation**.

Sezon geçişinde karargâh (HQ), kahramanlar, kalıcı ekipman ve normal teknoloji ilerlemesi korunacak. Yalnızca sezonluk kaynaklar, sezonluk araştırmalar, sezonluk bölge sahipliği ve sezonluk bonuslar sıfırlanacak.

### 5. BLACK CARGO

Klan üyeleri kendi eşyalarını ve ortak klan yükünü konvoylarla taşıyabilecek. Diğer üyeler yardıma katılabilecek ve komutanlarıyla birliklerini konvoya refakat ve savunma için atayabilecek. Güvenli ve riskli rotalar seçilebilecek. Konvoylar PvE pusularıyla ve PvP baskınlarıyla karşılaşabilecek. Yükün bir bölümü koruma altında kalacak. Ödüller oyuncuların katkısına göre dağıtılacak.

Eşya transferini sunucu doğrulayıp kaydedecek. Sunucu, yan hesaplarla suistimali ve eşya çoğaltmayı engelleyecek. Yinelenen bir transfer isteği aynı yükü ikinci kez aktaramayacak.

**Oyun döngüsü** · Sezon (VIRUS EVOLUTION) → mutant patron avı ve DNA (TITAN HUNT) → komutanların refakat ettiği konvoy (BLACK CARGO + COMMANDER SPECIALIZATION) → sezonluk araştırma → bölge mücadelesi (TERRITORY WAR) → yeni sezon.

Konvoylar avdan kazanılan DNA’yı sezonluk araştırmalara taşıyacak. Araştırmalar bölge mücadelesinde avantaj sağlayacak. Yeni sezon, bölge sahipliği sıfırlandıktan sonra yeni mutantlar ve DNA ile döngüyü başlatacak.

## AI altyapı denetimi (28 Kasım 2026)
PASS · Codex CLI 0.172.0, mevcut ChatGPT girişi ve salt okunur dosya testi. Blender MCP boş sahne sorgusu ve Unity MCP 10.3.0 iki açılışta doğrulandı. Watchdog artan bekleme ve heartbeat testleri geçti. PARTIAL · OmniRoute birincil HTTP 200 ve dört rotalı yapılandırma doğrulandı. Canlı fallback testi bekliyor. 04.1-UI dört bina rotası 1080×1920 portre testinde geçti (önceki EditMode 571/571). Tank Fabrikası ve Hava Üssü önizlemeleri yer tutucu. Ayrıntı [[AI_TOOLCHAIN]].

## UNITY_TOOLKIT V1.0 (28 Kasım 2026)
Kurulu: ProBuilder, AI Navigation, Animation Rigging, Addressables, Memory Profiler, Cinemachine, Terrain Tools. Test: EditMode 589/589, PlayMode 52/52. Detay: [[UNITY_TOOLKIT]].
