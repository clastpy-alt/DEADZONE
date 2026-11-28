# DATA_INVENTORY — veri envanteri (10.4.1, taslak, hukuki inceleme gerekir)

Güncelleme: **2026-11-28** · Kaynak: v0.13.1 kodu ve proje ayarları · Bu belge hukuki metin ve mağaza beyanı DEĞİL; beyanlar (`10.4.3`) bu envanterden üretilir ve inceleme ister.

## 1. Özet (bugünkü istemci)

- **Ağ çağrısı yok.** Oyun kodunda `UnityWebRequest`, `HttpClient`, `WebClient`, reklam veya kimlik SDK'sı bulunmuyor. Hiçbir veri cihazdan çıkmıyor.
- **Unity hizmetleri kapalı.** `ProjectSettings/UnityConnectSettings.asset`: Analytics, Crash Reporting, Performance Reporting `m_Enabled: 0`. `com.unity.ai.assistant` ve `ai.inference` yalnızca geliştirme/çıkarım paketleridir, oyuna veri toplayıcı eklemez (yine de sürüm adayında paket listesi gözden geçirilir, bkz. `THIRD_PARTY_LICENSES.md`).
- **Gerçek ödeme yok.** Satın alma sahte sağlayıcıdır (`MockPurchaseProvider`).
- **Sohbet, konum, kişi listesi, kamera, mikrofon, reklam kimliği, cihaz benzersiz kimliği kullanılmıyor.**
- Ölçüm (`AnalyticsService`) **varsayılan kapalı**: ilk açılışta onay istenir; onaydan önce hiçbir olay kaydedilmez ve çıkış yalnızca yerel dosyadır (`ANALYTICS_PLAN.md`).

## 2. Bugün cihazda işlenen veriler

| Veri | Yer | Amaç | Kişisel veri? | Saklama | Silme | Erişim |
| --- | --- | --- | --- | --- | --- | --- |
| Oyuncu kaydı (`PlayerData` JSON: rastgele `playerId` (GUID), görünen ad, dil, bina/kahraman/birlik/envanter/araştırma, ittifak ve sezon simülasyonu, posta, sahte satın alma kayıtları, istatistikler) | `persistentDataPath/saves` (ana dosya + yedek + karantina), SHA256 sağlama | Oyunun devamı | Görünen ad oyuncunun yazdığı bir ad olabilir; kimlik rastgele | Uygulama kaldırılana veya oyuncu silene kadar | "Yeni Oyun" (onaylı) veya uygulamayı kaldırma | Yalnızca cihaz |
| Kurulum kimliği (rastgele 32 karakter) ve ölçüm onayı | `PlayerPrefs` (cihaza ait, kayda değil) | Ölçüm kohortu, onay hatırlama | Hayır (rastgele, cihazla eşleşmez) | Onay verilene kadar oluşmaz | Onayı geri çekmek kuyruğu siler | Yalnızca cihaz |
| Ölçüm olayları (`{"u","n","t","d","s"}`: kurulum kimliği, olay adı, UTC saniye, tek kısa değer, sıra; ad, konum, metin YOK) | `persistentDataPath/analytics/events.jsonl` (512 KB'ta döner, bir eski kopya) | Eğitim/ilk sefer/geri dönüş/etkinlik terk analizi | Takma adlı teknik veri | En çok iki dosya (≈1 MB), onay geri çekilince silinir | Onayı kapatma | Yalnızca cihaz (arka uç bağlanınca bu satır değişir) |
| Ayarlar | `PlayerPrefs`: `deadzone.graphics.quality`, `deadzone.graphics.fps`, müzik/efekt ses düzeyi, dil paketi | Kişiselleştirme | Hayır | Kalıcı | Uygulamayı kaldırma | Yalnızca cihaz |
| Performans raporu (cihaz modeli, GPU, RAM, FPS) | `persistentDataPath` yerel dosya; yalnızca geliştirici bayrağıyla (`PerformanceProbe`) | Geliştirme ölçümü | Cihaz bilgisi | Oyuncu sürümünde oluşmaz | Dosyayı silme | Yalnızca cihaz |
| Posta ve bildirim planı | Oyuncu kaydı içinde | Oyun içi mesaj, yerel hatırlatma kuralları | Hayır | Kayıtla | Kayıtla | Yalnızca cihaz |

**Not:** İşletim sistemi bildirim izni, reklam, konum ve izleme izni **henüz istenmiyor**. Mobil derlemede bu alanlar eklenirse bu tablo ve mağaza beyanı güncellenir.

## 3. Planlanan veri akışları (sunucu ve mağaza gelince; karar bekliyor)

`SERVER_DECISION.md` kararlarına (D1–D10) bağlı. Süreler **öneridir**, hukuki danışmanla netleştirilir.

| Sistem | İşlenecek veri | Amaç | Saklama (öneri) | Silme / dışa aktarma | Sorumlu |
| --- | --- | --- | --- | --- | --- |
| Hesap (08.02) | Misafir hesap kimliği, bağlanan sağlayıcı kimliği (e-posta/Google/Apple), cihaz kimlikleri, oturum belirteçleri | Giriş, cihaz değişimi, kurtarma | Hesap açıkken; silme sonrası en çok 30 gün (yedek döngüsü) | Hesap silme akışı (uygulama içi), veri dışa aktarma isteği | Ürün sahibi (veri sorumlusu), sunucu işletmeni |
| Oyun durumu | İttifak, bölge, sezon, kaynak defteri, sıralama | Çok oyunculu oynanış | Hesapla birlikte | Hesap silinince anonimleştirme (sıralama bütünlüğü için takma ad) | Sunucu işletmeni |
| Sohbet (08.06) | Mesaj metni, gönderen kimliği, kanal, zaman, şikâyet ve engelleme kayıtları | İletişim, moderasyon | Mesaj 90 gün, moderasyon kaydı 1 yıl | Hesap silinince mesajlar anonimleşir; şikâyet kayıtları hukuki gerekçeyle tutulabilir | Moderasyon sorumlusu |
| Ödeme (07.4) | Mağaza işlem kimliği, ürün, tutar/para birimi, makbuz doğrulama sonucu, iade durumu | Teslim, iade, muhasebe, dolandırıcılık | Mali mevzuat süresi (hukuki danışman) | Silinemez kısım gerekçeyle belirtilir | Ürün sahibi, muhasebe |
| Telemetri (06.6 sunucu) | Ölçüm olayları (§2), sürüm, platform | Ürün iyileştirme | Ham olay 13 ay, toplulaştırılmış süresiz | Onay geri çekme + kurulum kimliği silme talebi | Ürün sahibi |
| Hata raporu (seçilirse) | Çökme izi, cihaz modeli, işletim sistemi, sürüm | Hata giderme | 90 gün | Kimlik içermez; talep üzerine silme | Mühendislik |
| Destek (12.x) | E-posta/hesap kimliği, mesaj, işlem günlüğü | Destek | Talep kapanışından sonra 1 yıl | Silme talebi | Destek sorumlusu |
| İtme bildirimi (06.4 gerçek) | Platform bildirim belirteci | Bildirim gönderme | Belirteç geçerli olduğu sürece | Bildirimi kapatınca silinir | Sunucu işletmeni |
| Sunucu günlükleri | IP adresi, istek zamanı, hata | Güvenlik, anti-hile (08.07) | 30 gün | — | Sunucu işletmeni |

Kart bilgisi hiçbir aşamada oyun tarafından işlenmez; ödeme mağaza tarafında yapılır.

## 4. Veri akışı (bugün → planlanan)

```mermaid
flowchart LR
    P[Oyuncu cihazı] -->|bugün| L[(Yerel kayıt, ayarlar, yerel olay dosyası)]
    P -.->|ölçüm onayı + backend seçilince| A[Telemetri arka ucu]
    P -.->|08.02-08.04 sonrası| S[Oyun sunucusu: hesap, ittifak, sohbet, ödeme doğrulama]
    S -.-> M[Mağaza makbuz doğrulama]
    S -.-> B[(Veri tabanı + yedek)]
```
Çizgisiz kesik oklar henüz yok; karar ve onay gerektirir.

## 5. Yaş, çocuk verisi ve içerik

- Hedef yaş grubu **kararlaştırılmadı**. Zombi şiddeti, rekabetçi sıralama, sohbet ve gerçek parayla satın alma birlikte yaş derecelendirmesini (IARC/PEGI/ESRB) ve çocuk gizliliği kurallarını (ör. COPPA, GDPR-K) etkiler.
- Çocuklara yönelikse sohbet, kişiselleştirilmiş reklam ve belirli telemetri kısıtlanır. Öneri: genel kitle 13+ ile başla, sohbeti yaş kapısının ardına koy (karar gerekir).

## 6. Açık sorular (karar ve doğrulama)

| # | Soru | Sorumlu |
| --- | --- | --- |
| Q1 | Hedef yaş grubu ve derecelendirme | Ürün sahibi + hukuki danışman |
| Q2 | Veri sorumlusu kimlik bilgisi, barındırma bölgesi (AB/yurt içi) ve KVKK/GDPR dayanağı | Ürün sahibi + hukuki danışman |
| Q3 | Saklama sürelerinin onayı (§3) | Hukuki danışman |
| Q4 | Hata raporlama aracı seçimi (hangi veri çıkar) | Mühendislik |
| Q5 | Telemetri arka ucu ve `IAnalyticsSink` | Mühendislik + ürün sahibi |
| Q6 | Gizlilik politikası, kullanım koşulları, topluluk kuralları metinleri (10.4.2) | Hukuki danışman |
| Q7 | Mağaza veri güvenliği/gizlilik beyanları (10.4.3) | Ürün sahibi, resmî form gereklilikleri yayın sırasında yeniden doğrulanır |

## 7. Kanıt ve yeniden üretme

```text
Ağ kodu yok         : Assets/_Game/Scripts içinde UnityWebRequest | HttpClient | WebClient araması (Editor hariç) → sonuç boş
Unity hizmetleri    : ProjectSettings/UnityConnectSettings.asset (Analytics/CrashReporting/PerformanceReporting m_Enabled: 0)
Yerel kayıt         : Game.cs → persistentDataPath/saves ; Save/SaveService.cs (SHA256, yedek, karantina)
Ölçüm               : Progress/AnalyticsService.cs, ANALYTICS_PLAN.md, AnalyticsServiceTests (30 test)
Ayarlar             : Visuals/GraphicsSettingsService.cs, Core/AudioDirector.cs, Core/Loc.Packs.cs (PlayerPrefs)
```

Obsidian: [[00_DASHBOARD]] · [[ANALYTICS_PLAN]] · [[SERVER_DECISION]] · [[ENVIRONMENTS]] · [[THIRD_PARTY_LICENSES]]
