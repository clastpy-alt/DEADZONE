# Ölçüm planı (PHASE 06.6)

Amaç: beta öncesinde "oyuncular nerede bırakıyor?" sorusunu veriyle yanıtlamak. Dört soru: eğitim bitiyor mu, ilk sefer ne zaman, oyuncular ertesi gün / hafta / ay dönüyor mu, etkinliklerde nerede ayrılıyorlar. Kod: `Scripts/Progress/AnalyticsService.cs` (servis, katalog, dosya çıkışı, tutundurma hesabı). Bu belgedeki olay adları kodla aynı olmak zorundadır; `AnalyticsServiceTests.ThePlan_NamesEveryEvent_AndTheRetentionTargets` bunu denetler.

## Gizlilik ve onay (önce bu)

- Onay verilene kadar **hiçbir olay kaydedilmez**. İlk açılışta tam ekran kart sorar (Kabul et / Reddet); sonra Hesap > Yardım > "Anonim ölçüm" ile değiştirilir.
- Onay ve rastgele kurulum kimliği **cihaza** aittir (`PlayerPrefs`), kayda değil: "Yeni Oyun" onayı ve kohortu sıfırlamaz.
- Evet denince kaydedilen ilk olay `consent_granted`'dır; ardından o oturumun `session_start`'ı ve (eğitim yeni başladıysa) `tutorial_started` eklenir, çünkü bunlar cevaptan önce yaşanmıştır.
- Reddetmek veya geri çekmek, henüz teslim edilmemiş kuyruğu **siler**.
- Olaylarda ad, konum, cihaz kimliği, metin girdisi yoktur. Kimlik, ilk açılışta üretilen rastgele 32 karakterdir.
- Onaydan önce yapılmış işler (ör. zaten yapılmış ilk sefer) sonradan raporlanmaz; yanlış zaman damgası taşırlardı.
- **Şimdiki çıkış yalnızca yerel dosyadır** (`persistentDataPath/analytics/events.jsonl`, 512 KB'ta döner, bir eski kopya tutulur). Hiçbir şey cihazdan çıkmaz. Onay kartındaki ve Yardım'daki metin buna göre yazıldı; bir arka uç bağlanınca metin ve hukuki inceleme (KVKK/GDPR, çocuk oyuncular, saklama süresi, silme talebi yolu) yeniden yapılmalıdır.

## Olaylar

Her olayın tek bir kısa ayrıntısı olabilir (`detail`, en çok 64 karakter). Katalog dışı ad kayda alınmaz.

### Eğitim ve ilk adımlar

| Olay | Ne zaman | Ayrıntı |
|------|----------|---------|
| `tutorial_started` | Yeni oyuncu için eğitim başladı (onaydan sonra başladıysa onay anında) | — |
| `tutorial_auto_completed` | Tecrübeli kayıt için eğitim sormadan tamamlandı sayıldı | — |
| `tutorial_step` | Bir adım geçildi | adım kimliği (`welcome`, `build`, `train`, `battle`, `research`, `march`, `events`) |
| `tutorial_completed` | Son adım geçildi | — |
| `tutorial_skipped` | Oyuncu atladı | atladığı adımın kimliği |
| `tutorial_restarted` | Yardım'dan yeniden başlattı | — |
| `first_building_upgrade` | İlk bina yükseltmesi | `m<kurulumdan beri dakika>` |
| `first_troops_trained` | İlk eğitilen birlik | `m<dakika>` |
| `first_battle_won` | İlk kazanılan savaş | `m<dakika>` |
| `first_research_completed` | İlk biten araştırma | `m<dakika>` |
| `first_march` | İlk sefer | `m<dakika>` |

`first_*` olayları sayaçlardan (aynı sayaçlar görevlerde de kullanılır) 5 saniyede bir yoklanır, **kayıt başına bir kez** gönderilir. "Yeni Oyun" yeni bir kayıt açtığından aynı kurulum kimliğinde `first_*` yeniden görünebilir; analizde her kimliğin **ilk** olayı alınır.

### Dönüş

| Olay | Ne zaman | Ayrıntı |
|------|----------|---------|
| `session_start` | Oyun her açıldığında | `d<kurulumdan beri gün>` (UTC günü) |
| `return_d1` | Kurulumdan **tam 1 gün** sonra ilk oturum | `d1` |
| `return_d7` | Tam 7. gün ilk oturum | `d7` |
| `return_d30` | Tam 30. gün ilk oturum | `d30` |
| `return_brief` | 3+ gün aradan sonra "Tekrar hoş geldin" ekranı hazırlandı | kaç gün yok |
| `return_dismissed` | Ekran kapatıldı | — |

### İpuçları

`tip_shown`, `tip_dismissed` (ayrıntı: ipucu kimliği), `tips_on`, `tips_off`.

### Etkinlikler (bırakma noktaları)

Oyuncunun karşılaştığı her etkinlik koşusu izlenir. Aşama sayıları: **0** görüldü, **1** puan aldı, **2** en az bir kilometre taşına ulaştı, **3** en az birini aldı.

| Olay | Ne zaman | Ayrıntı |
|------|----------|---------|
| `event_seen` | Koşu sürerken oyuncu oyundaydı | koşu kimliği (`kimlik#döngü`) |
| `event_started` | İlk puan | koşu kimliği |
| `event_reached` | İlk kilometre taşı | koşu kimliği |
| `event_claimed` | İlk ödül alındı | koşu kimliği |
| `event_ended` | Koşu bitti | `koşu kimliği:aşama` |
| `event_missed` | Koşu, oyuncu hiç görmeden bitti (onaydan sonra başlayanlar) | koşu kimliği |
| `event_unclaimed` | Alma süresi kapandı, ulaşılan ama alınmamış ödül kaldı | `koşu kimliği:adet` |

Okuma: `event_ended:…:0` = hiç başlamadı (etkinliği anlamadı veya ilgilenmedi), `:1` = başladı ama kilometre taşına varamadı (hedefler yüksek olabilir), `:2` = ulaştı ama almadı (ödül alma akışı kaçıyor; `event_unclaimed` ile birlikte okunur), `:3` = tamamladı.

## Huniler

1. **İlk dakikalar**: `session_start d0` → `tutorial_started` → `first_building_upgrade` → `first_troops_trained` → `first_battle_won` → `first_research_completed` → `first_march` → `tutorial_completed`. Her adımın `m` değeri, oyuncunun ne kadar sürede geldiğini verir. Atlama noktası: `tutorial_skipped` ayrıntısı.
2. **Dönüş**: `session_start` ayrıntısındaki gün + `return_d1/d7/d30`; 3+ günlük aradan sonra `return_brief` → oturumun sürmesi.
3. **Etkinlik**: `event_seen` → `event_started` → `event_reached` → `event_claimed`, çıkış: `event_ended` aşaması ve `event_unclaimed`.

Başlangıç hipotezleri (kanıt değil; betada ölçülüp ayarlanacak): eğitimi bitirenlerin oranı `tutorial_completed / tutorial_started` ≥ %60; ilk sefer ilk 30 dakika içinde (`first_march` `m` ≤ 30) oyuncuların çoğunda; görülen etkinliklerin çoğunda `event_ended` aşaması ≥ 1.

## Tutundurma (retention) tanımı

- Gün = **UTC günü** (oyunun günlük sıfırlamalarıyla aynı). Türkiye'de gün sınırı yerel 03:00'tür; bu bilinen bir sapmadır.
- **Klasik DN**: kurulum gününden tam N gün sonra en az bir oturum. Kaynak: `session_start` ayrıntısı veya `return_dN`.
- **Esnek DN** (rolling): N. gün veya sonrasında bir oturum. `RetentionMath.Rolling`.
- Yalnızca N. gününü yaşayabilecek kadar eski oyuncular paydaya girer (`RetentionMath.Classic/Rolling`); genç oyuncu "kaybedilmiş" sayılmaz.
- Hesap: `u` (kurulum kimliği) ile grupla; kurulum günü = ilk olayın UTC günü; oturum günleri = `session_start` olan günler.

## Beta öncesi D1 / D7 / D30 hedefleri (öneri, onay bekliyor)

Referans (gevşek, ikincil kaynaklardan; birincil raporlarla doğrulanmadı):

| | D1 | D7 | D30 | Kaynak |
|--|----|----|-----|--------|
| Tüm mobil oyunlar, medyan | ≈ %22 | ≈ %3,4–3,9 | ≈ %0,7–0,8 | GameAnalytics 2025/2026, [gamegrowthadvisor.com](https://gamegrowthadvisor.com/blog/2026-03-17-mobile-game-kpis-benchmarks-2026/) özeti |
| Tüm mobil, üst çeyrek | %25–27 (Android), %31–33 (iOS) | %7–8 | yayımlanmamış | aynı |
| Strateji türü | %25,4 | %8,1 | %3,1 | Mistplay'e atfedilmiş, yıl belirtilmemiş, [segwise.ai](https://segwise.ai/blog/mobile-gaming-app-user-retention-strategies.md) |

Önerilen hedefler (strateji türü referansının biraz üstü; üretim kalitesi hedefi "Rise of Kingdoms kalitesi" olduğu için asgari düzey referansın altına inmemeli):

| | Asgari (betaya devam) | Hedef | Güçlü |
|--|----|----|----|
| D1 | ≥ %30 | %38 | %45 |
| D7 | ≥ %10 | %14 | %20 |
| D30 | ≥ %4 | %7 | %10 |

Kurallar:
- Kararı ürün sahibi verir; bu tablo öneridir.
- **Örnek büyüklüğü**: D1 %30'u ± 5 puan okumak için ≈ 323 oyuncu (± 10 puan için 81); D7 %10'u ± 5 puan için ≈ 139 (± 3 puan için 385); D30 %4'ü ± 2 puan için ≈ 369. 200 oyunculu bir kohortta D1 için güven aralığı yaklaşık ± 6 puandır (`RetentionMath.CohortFor` / `MarginOfError`, normal yaklaşım). Küçük kohortta tek bir oranla karar verilmez.
- Arkadaş/iç ekip oyuncuları tutundurmayı şişirir; **tanımadığımız oyuncular ayrı raporlanır**.
- D1/D7/D30 yanında eğitim bitişi, ilk sefer süresi ve etkinlik bırakma aşamaları birlikte okunur; tek rakam için oyun değiştirilmez.

## Teslimat

`AnalyticsService` olayları kayıtta (`ProgressSaveData.analytics`) en çok 200'lük bir kuyrukta tutar (taşarsa en eskisi düşer ve sayılır) ve 50'lik gruplarla `IAnalyticsSink`'e verir: kuyrukta 20 olay birikince veya 60 saniyede bir. Çıkış reddederse hiçbir olay kaybolmaz, kuyrukta kalır. Şimdiki çıkış `JsonlFileSink` (yerel dosya). Arka uç seçilince yalnızca yeni bir `IAnalyticsSink` yazılır.

Oyun içi kontrol: Hesap > Yardım > "Anonim ölçüm" onayı, bekleyen ve kaydedilen olay sayısını gösterir. Dosyadaki bir satır: `{"u":"<kimlik>","n":"first_march","t":<UTC saniye>,"d":"m42","s":<sıra>}`.

## Beta öncesi kontrol listesi

- [ ] Arka uç seçildi; `IAnalyticsSink` yazıldı ve gerçek cihazdan olay geldiği görüldü.
- [ ] Onay kartı metni hukuken gözden geçirildi (arka uç bağlandıktan sonra metin değişecek).
- [ ] Telefonda (Android/iOS) onay, kuyruk ve teslimat denendi; çevrimdışı iken kuyruğun birikip sonra gittiği görüldü.
- [ ] Kohort panosu: D1/D7/D30 (klasik ve esnek), eğitim hunisi, etkinlik aşamaları, tanıdık / tanımadık oyuncu ayrımı.
- [ ] Hedef tablosu ürün sahibi tarafından onaylandı veya değiştirildi.
- [ ] Silme talebi: bir kurulum kimliğinin verisi nasıl silinir yazıldı.

## Bilinen sınırlar

- Arka uç, panolar ve uzaktan yapılandırma **yok**; olaylar yalnızca yerel dosyaya yazılır. Gerçek tutundurma verisi henüz yok; yukarıdaki sayılar hedef ve referanstır, ölçüm değildir.
- Onay kartı yer tutucu tasarımdır; yalnızca masaüstü editörde gözle denendi.
- Satın alma, ekonomi, savaş sonucu ve çökme/hata olayları bu sürümde ölçülmüyor.
- `detail` tek bir kısa değerdir; çok parametreli analiz gerekirse katalog genişletilir.
- İzleme yalnızca oyuncu oyundayken çalışır; oyun kapalıyken biten etkinlik, ilk açılışta `event_missed` (onaydan sonra başlamışsa) veya `event_ended` olarak görünür.
