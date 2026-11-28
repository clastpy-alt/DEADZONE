# SOCIAL_ACCOUNTS_PLAN — sosyal medya hesap listesi taslağı (10.1.1, ÜRÜN SAHİBİ ONAYI GEREKİR)

Güncelleme: **2026-11-28** · Bu belge **taslaktır**. Hiçbir hesap açılmadı, hiçbir kullanıcı adının müsait olduğu doğrulanmadı, hiçbir paylaşım yapılmadı. Hesap açma, profil değiştirme ve paylaşım `10.1.2–10.1.4` ve ürün sahibi onayıyla yapılır. **Parola, kurtarma kodu, 2FA anahtarı ve e-posta erişimi proje dosyalarına girmez** (parola yöneticisi kullanılır).

## 1. Hedef kitle ve dil

- Çekirdek kitle: strateji/4X ve zombi temalı mobil oyun oyuncuları, 16+ (yaş kararı `DATA_INVENTORY.md` Q1'e bağlı).
- Dil: **TR birincil, EN ikincil** (oyunun iki dili). TR içerik ilk günden, EN içerik Discord ve YouTube'da paralel.
- Ton: karanlık, askerî, kıyamet sonrası; abartılı vaat yok, geliştirme günlüğü ve topluluk geri bildirimi öne çıkar.

## 2. Kanal önceliği

| Öncelik | Kanal | Rol | Dil | Not |
| --- | --- | --- | --- | --- |
| 1 | **Discord** | Topluluk merkezi, beta geri bildirimi, duyuru, destek | TR + EN kanalları | Moderasyon kuralları `10.1.4`; sunucu sohbeti oyun içi sohbetle karıştırılmaz |
| 2 | **YouTube** | Oynanış klibi, geliştirme günlüğü, fragman | TR (EN altyazı) | 20–30 sn oynanış klibi (üs kurma, zombi dalgası) |
| 3 | **TikTok** | Kısa klipler, keşif | TR | Aynı klibin dikey sürümü |
| 4 | **Instagram** | Görsel kimlik, hikâye, karakter portreleri | TR + EN | Portre ve sanat paylaşımı (09.x gerçek sanat sonrası güçlenir) |
| 5 | **X** | Duyuru, sürüm notu, basın/yayıncı iletişimi | EN ağırlıklı, TR çeviri | Yayıncı ve basın bağlantıları |

Gerekçe: mobil strateji oyunlarında topluluk ve kısa video keşif birlikte çalışır; Discord geri bildirim ve beta ölçümü (`ANALYTICS_PLAN.md`) için en doğrudan kanaldır.

## 3. Ortak kullanıcı adı adayları (müsaitlik DOĞRULANMADI)

| Aday | Not |
| --- | --- |
| `deadzonelastempire` | Tam ad, tüm kanallarda aynı kalıp |
| `deadzone.lastempire` | Noktalı; her kanal noktaya izin vermez |
| `playdeadzone` | Kısa, "oyna" çağrışımı |
| `deadzoneempire` | Yedek |

Kural: tüm kanalda **aynı** ad; biri alınmışsa tek tutarlı yedek seçilir, kanallar farklı adlarla dağılmaz. Marka ve alan adı taraması `THIRD_PARTY_LICENSES.md` L6 ve `10.2.1` ile birlikte yapılır ("DEADZONE" yaygın bir ad olduğundan ayırt edici ek şarttır).

## 4. Hesap sahipliği ve güvenlik (yapılacak)

| Başlık | Kural |
| --- | --- |
| Sahip | Proje sahibine ait kurumsal e-posta; kişisel e-posta kullanılmaz |
| Giriş | Her kanalda 2FA (uygulama tabanlı), kurtarma kodları parola yöneticisinde |
| Roller | Sahip + en çok 2 yönetici; moderatörler yalnızca Discord'da, en az yetkiyle |
| Erişim kaydı | Kim hangi kanalda hangi role sahip (tablo, parolasız) `10.1.2` sonrası burada tutulur |
| Üçüncü taraf araçlar | Zamanlayıcı/analitik uygulamalara yetki verilmez, verilecekse ayrıca onay |
| Olay planı | Hesap ele geçirilirse: parolayı değiştir, oturumları kapat, kurtarma yolu, kanal duyurusu |

## 5. İlk içerik (taslak, yayın onay gerektirir)

1. Tanıtım gönderisi: oyun adı, tek cümlelik açıklama, "yakında" mesajı (TR/EN).
2. 20–30 sn oynanış klibi: üs kurma + zombi dalgası. Kaynak: Windows test sürümü ekran kaydı (yer tutucu sanat notuyla; nihai sanat `09.x`).
3. Discord duyurusu: kurallar, beta ilgi formu, geri bildirim kanalları.
4. Haftalık içerik takvimi (öneri): Pzt geliştirme notu, Çar klip, Cum topluluk sorusu, Pazar bülten.

## 6. Ölçüm (kampanya, `10.2.4` ile)

Kanal başına takipçi, Discord katılım ve beta formu dönüşümü, klip izlenme ve tamamlama. Kişisel veri toplanmaz; yalnızca platformların toplulaştırılmış istatistikleri kullanılır.

## 7. Onay bekleyen kararlar

| Kod | Karar | Öneri |
| --- | --- | --- |
| S1 | Kanal önceliği ve dil | Tabloyla onayla |
| S2 | Ortak kullanıcı adı | Müsaitlik denetiminden sonra seç |
| S3 | Kurumsal e-posta ve hesap sahibi | Ürün sahibi |
| S4 | Yaş sınırı ve Discord kural metni | `DATA_INVENTORY.md` Q1 ile |

Obsidian: [[00_DASHBOARD]] · [[DATA_INVENTORY]] · [[ANALYTICS_PLAN]] · [[THIRD_PARTY_LICENSES]]
