# LIVE_OPS_PLAN — Canlı etkinlik planı (PHASE 06.3)

Güncelleme 2026-11-28 · veri: `Resources/Events.json`, `ArmsRace.json`, `LiveOps.json` · kod: `LiveOpsPlan`, `LocaleFormat` · test: `LiveOpsPlanTests`

> Durum: **çevrimdışı simülasyon.** Gerçek sunucu yok. Bakım ve telafi kuralları planlanmış, hesaplanmış ve test edilmiştir. Oyun içi etkinlik servisi (`EventService`) henüz telafi süresini uygulamaz: bakım şimdilik takvimde gösterilir. Sunucu kararı verilince telafi kuralı servise bağlanır.
> `launchUtc` yer tutucudur (2026-12-07 Pzt 00:00 UTC). Gerçek lansman tarihi belli olunca yalnızca `LiveOps.json` değişir.

## 1. Hedef

Lansman ayının her gününde oyuncunun oynayacağı en az iki etkinlik olmalı, her gün en az bir yeni başlangıç anı bulunmalı ve haftanın ritmi tahmin edilebilir olmalı.

| Hedef | Kural | Kontrol |
|---|---|---|
| Boş gün yok | Her gün ≥ 2 aktif etkinlik | `LiveOpsPlan.Check` + test |
| Bakımda başlangıç yok | Hiçbir etkinlik bakım penceresinde başlamaz veya ödül süresi orada bitmez | `LiveOpsPlan.Check` + test |
| Tahmin edilebilir ritim | Kırmızı Alarm 2 günde bir 12:00 UTC, Silah Yarışı her gün | Test (15 alarm / 30 gün) |
| Erişilebilir saat | Her etkinlik dört bölgede makul saate düşer | Bölge tablosu (bölüm 4) |

D1/D7/D30 elde tutma hedefleri bu belgede değil, PHASE 06.6 ölçüm planındadır (`ANALYTICS_PLAN.md`).

## 2. Takvim (lansman ayı, 30 gün)

Her satır: günün kaç etkinliği aktif, hangileri o gün başlıyor, bakım var mı. Kaynak: veri dosyalarından üretilmiş, `LiveOpsPlan.BuildLaunchMonth` ile aynı mantık.

| Gün | Tarih | Aktif | Başlayan etkinlikler | Bakım (UTC) |
|---|---|---|---|---|
| 1 | 07.12 Pzt | 4 | Zombi Avı, İttifak Seferberliği, Kırmızı Alarm | — |
| 2 | 08.12 Sal | 4 | Mutant İstilası, Güç Artışı | 03:00–04:00 |
| 3 | 09.12 Çar | 4 | Kaynak Toplama, Kırmızı Alarm | — |
| 4 | 10.12 Per | 4 | Kahraman Eğitimi, Bölge Savaşı | — |
| 5 | 11.12 Cum | 4 | Birlik Eğitimi, Kırmızı Alarm | — |
| 6 | 12.12 Cmt | 2 | Bina Geliştirme | — |
| 7 | 13.12 Paz | 3 | Araştırma Yarışı, Kırmızı Alarm | — |
| 8 | 14.12 Pzt | 2 | Zombi Avı | — |
| 9 | 15.12 Sal | 3 | Güç Artışı, Kırmızı Alarm | 03:00–04:00 |
| 10 | 16.12 Çar | 2 | Kaynak Toplama | — |
| 11 | 17.12 Per | 3 | Kahraman Eğitimi, Kırmızı Alarm | — |
| 12 | 18.12 Cum | 2 | Birlik Eğitimi | — |
| 13 | 19.12 Cmt | 4 | Bina Geliştirme, Sunucu Yarışması, Kırmızı Alarm | — |
| 14 | 20.12 Paz | 3 | Araştırma Yarışı | — |
| 15 | 21.12 Pzt | 5 | Zombi Avı, İttifak Seferberliği, Kırmızı Alarm | — |
| 16 | 22.12 Sal | 4 | Mutant İstilası, Güç Artışı | 03:00–04:00 |
| 17 | 23.12 Çar | 4 | Kaynak Toplama, Kırmızı Alarm | — |
| 18 | 24.12 Per | 4 | Kahraman Eğitimi, Bölge Savaşı | — |
| 19 | 25.12 Cum | 4 | Birlik Eğitimi, Kırmızı Alarm | — |
| 20 | 26.12 Cmt | 2 | Bina Geliştirme | — |
| 21 | 27.12 Paz | 3 | Araştırma Yarışı, Kırmızı Alarm | — |
| 22 | 28.12 Pzt | 2 | Zombi Avı | — |
| 23 | 29.12 Sal | 3 | Güç Artışı, Kırmızı Alarm | 03:00–04:00 |
| 24 | 30.12 Çar | 2 | Kaynak Toplama | — |
| 25 | 31.12 Per | 3 | Kahraman Eğitimi, Kırmızı Alarm | — |
| 26 | 01.01 Cum | 2 | Birlik Eğitimi | — |
| 27 | 02.01 Cmt | 3 | Bina Geliştirme, Kırmızı Alarm | — |
| 28 | 03.01 Paz | 2 | Araştırma Yarışı | — |
| 29 | 04.01 Pzt | 4 | Zombi Avı, İttifak Seferberliği, Kırmızı Alarm | — |
| 30 | 05.01 Sal | 4 | Mutant İstilası, Güç Artışı | 03:00–04:00 |

Her gün en az 2 aktif etkinlik vardır (en düşük: 2, en yüksek: 5). Aşırı yoğun gün: 15. gün (5 etkinlik). Planlı bakım yalnızca salı günleri 03:00–04:00 UTC arasındadır; bu saatte hiçbir etkinlik başlamaz (etkinlikler 00:00 ve 12:00 UTC'de başlar).

## 3. Etkinlik hedefi, puan, ödül, tekrar

Puanlar gerçek sayaçlardan gelir (`zombies_killed`, `building_upgrades`, ...), etkinlik başladığında sayaç tabanı kaydedilir. Ödül basamakları bir kez, etkinlik sırasında veya ödül süresinde alınabilir. Araştırma "Etkinlik Puanı" bonusu puanı çarpar.

| Etkinlik | Sayaç | Süre | Tekrar | Ödül basamakları (puan) |
|---|---|---|---|---|
| Zombi Avı | zombies_killed | 48 sa | 7 gün | 50, 150, 400 |
| Mutant İstilası | battles_won | 72 sa | 14 gün | 100, 300, 600 |
| Kahraman Eğitimi | hero_level_ups | 48 sa | 7 gün | 150, 300, 500 |
| Birlik Eğitimi | troops_trained | 48 sa | 7 gün | 100, 300, 800 |
| Kaynak Toplama | resources_gathered | 48 sa | 7 gün | 5000, 15000, 40000 |
| Bina Geliştirme | building_upgrades | 48 sa | 7 gün | 200, 500, 1000 |
| Araştırma Yarışı | research_completed | 48 sa | 7 gün | 100, 300, 600 |
| Güç Artışı | power_peak | 48 sa | 7 gün | 1000, 5000, 20000 |
| İttifak Seferberliği | marches_sent | 48 sa | 14 gün | 30, 80, 150 |
| Bölge Savaşı | radar_missions | 48 sa | 14 gün | 30, 80, 150 |
| Sunucu Yarışması | zombies_killed | 72 sa | 21 gün | 200, 600, 1500 |
| Kırmızı Alarm | red_alert_waves | 6 sa | 2 gün | 300, 600, 1000 |

Kurallar:

- **Süre:** 48 saat standart, Mutant İstilası ve Sunucu Yarışması 72 saat, Kırmızı Alarm 6 saat (+18 saat ödül süresi).
- **Tekrar:** 2 gün (Kırmızı Alarm), 7, 14 veya 21 günde bir. Tekrar aralığı süreden kısa olamaz; doğrulayıcı bunu reddeder.
- **Ödül süresi:** etkinlik bittikten sonra 24 saat (Kırmızı Alarm 18 saat). Süre dolunca alınmamış ödül kaybolur.
- **Silah Yarışı:** günlük, 6 dilim × 4 saat, dilim puanları toplanır; ödüller her UTC gününde yenilenir.
- **Sıralama ödülü yok:** sıralama sunucu gerektirir; çevrimdışı oyunda yalnızca basamak ödülü vardır.

## 4. Bölgesel saat

Tüm zamanlar UTC saklanır. Oyuncuya cihazın saat diliminde, dile göre biçimlenmiş olarak gösterilir (TR 24 saat `14:30`, EN 12 saat `2:30 PM`); takvim üstünde "UTC+3" gibi saat dilimi etiketi bulunur. `LiveOps.json` dört bölge tanımlar ve plan çıktıları onlarla yazılır.

| Etkinlik başlangıcı (UTC) | Türkiye (UTC+3) | Avrupa (UTC+1) | ABD Doğu (UTC−5) | Güneydoğu Asya (UTC+7) |
|---|---|---|---|---|
| 00:00 (çoğu etkinlik) | 03:00 | 01:00 | 19:00 (önceki gün) | 07:00 |
| 12:00 (Kırmızı Alarm) | 15:00 | 13:00 | 07:00 | 19:00 |
| 03:00 (haftalık bakım) | 06:00 | 04:00 | 22:00 (önceki gün) | 10:00 |

Bilinen zayıflık: ABD Doğu için 00:00 UTC başlangıcı akşam 19:00'a düşer (kabul edilebilir), Türkiye için 03:00 gece yarısı sonrasıdır. Etkinlikler 48 saat sürdüğü için kaçırılmaz. İlk betada bölge dağılımı ölçülür ve gerekirse Kırmızı Alarm ikinci bir saate (00:00 UTC) eklenir.

## 5. Bakım senaryoları

| Senaryo | Pencere | Etki | Kural |
|---|---|---|---|
| Haftalık planlı bakım | Salı 03:00–04:00 UTC, 60 dk | Etkinlik çalışıyorsa bitişi 60 dk uzar | Telafi: bakım süresi kadar bitiş ertelenir. Duyuru ≥ 24 saat önce (`noticeHours`). |
| Acil bakım (plansız) | Rastgele, ≤ 4 saat | Çalışan tüm etkinlikler kaybedilen süre kadar uzar | `CompensatedEnd` kesintiyi ekler; ödül süresi de aynı kadar uzar. |
| Kırmızı Alarm sırasında bakım | 12:00–18:00 içinde | Alarm 6 saatlik süresini tamamlayana dek uzar | Aynı telafi kuralı; dalga sayacı korunur. |
| Etkinlik bitişi bakıma denk gelir | Bitiş = bakım içi | Oyuncu ödül alamaz | Plan kontrolü bunu yasaklar (ödül süresi bakımda bitemez). |
| Uzayan bakım | Planlanan sürenin iki katı | Bildirim ve telafi yeniden hesaplanır | Bakım > 4 saat ise tüm oyunculara 100 elmas özür ödülü (içerik kararı, onay bekler). |

`LiveOpsPlan.CompensatedEnd` kuralı kesin tanımla uygular: etkinlik tam çalışma süresini tamamlar, bakımda geçen süre sayılmaz. Plansız kesinti de aynı fonksiyona girer.

## 6. Lansman ayı kontrol listesi

- [x] 30 günün her gününde ≥ 2 aktif etkinlik (test)
- [x] Hiçbir etkinlik bakımda başlamaz, ödül süresi bakımda bitmez (test)
- [x] `Events.json` ve `LiveOps.json` doğrulayıcıdan temiz geçer (test)
- [x] Etkinlik takvimi `EventService.GetCalendar` ile aynı koşuları üretir (test)
- [ ] Gerçek lansman tarihi (`launchUtc`) doğrulanacak
- [ ] Sunucu telafisi `EventService` içine bağlanacak (sunucu kararı)
- [ ] Bölge dağılımı betada ölçülecek (06.6)

## 7. Etkinlik ekleme (içerik ekibi için)

1. `Resources/Events.json` dosyasına yeni etkinlik ekle (`id`, `counter`, `anchorUtc`, `durationHours`, `repeatDays`, `milestones`).
2. Menü: Tools > DEADZONE > Validate Live Data. Hata yoksa devam et.
3. `LiveOps.json` içindeki `launchUtc` ve bakım pencereleriyle çakışmayı `LiveOpsPlanTests` yakalar.
4. TR ve EN `nameTr`/`nameEn` doldurulur. Kod değişikliği gerekmez.
