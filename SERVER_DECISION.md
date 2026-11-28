# SERVER_DECISION — 08.01 sunucu karar belgesi (taslak, ÜRÜN SAHİBİ KARARI GEREKİR)

Güncelleme: **2026-11-28** · Görev: `00_DASHBOARD.md` **08.01** · Önceki plan: [[SERVER_ARCHITECTURE]] · Bağlı görevler: 08.02–08.09, 08.5.2–08.5.4, 07.4, 10.8

**Durum.** Bu belge bir karar *taslağıdır*. Hiçbir sunucu kurulmadı, hiçbir hizmet satın alınmadı, hiçbir canlı sisteme bağlanılmadı, hesap açılmadı. Maliyet rakamları **varsayımdır**; satıcı teklifi veya güncel fiyat sayfasıyla doğrulanmadı. Teknik iddialar Nakama ve Unity Gaming Services resmî belgeleriyle (Context7) kontrol edildi, satın alma öncesi yine güncel belgeden doğrulanmalı. İttifak, bölge ve sezon sistemleri bugün **çevrimdışı simülasyondur** (`IsSimulated = true`); gerçek sunucu gelene kadar "çok oyunculu tamamlandı" denmez.

## 1. Bugünkü durum ve neyin sunucuya taşınacağı

| Alan | Bugün (istemci) | Sunucu gerektiren neden |
| --- | --- | --- |
| Zaman | `IGameClock` (cihaz saati) | Saat ileri alma ve sezon/etkinlik adaleti |
| Ekonomi | `ResourceWallet`, yerel kayıt (Save V15) | Hile ve çoğaltma; ödül tek kez verilmeli |
| Savaş | `CombatEngine` (359 satır, deterministik) + `BattleService` | İstemciden sahte zafer gönderilemez |
| Dünya | `WorldMap` 32×32 sabit tohum, düğüm durumu yerel | Ortak düğüm tüketimi, ortak üs yerleşimi |
| İttifak | `AllianceService`, `AllianceOperations` (simüle üyeler) | Gerçek üyeler, roller, yardım, rally, Titan Hunt |
| Bölge | `TerritoryService` (12 bölge, simüle rakip) | Ortak sahiplik, eşzamanlı saldırı |
| Sezon | `SeasonalService` (simüle sıralama) | Gerçek sıralama ve ödül |
| Mağaza | `PurchaseService` + sahte sağlayıcı | Makbuz doğrulama, iade, yinelenen işlem |

İstemcide kalan: bina, kahraman, birlik, envanter, araştırma ve arayüz durumu. Tek oyunculu ilerleme çevrimdışı sürer; çok oyunculu özellikler çevrimiçi ister.

## 2. Karar girdileri (varsayımlar)

| Kademe | Amaç | Eşzamanlı oyuncu (CCU) | Günlük aktif (DAU) | Not |
| --- | --- | ---: | ---: | --- |
| S · Kapalı beta | 08.04 kabul, ilk geri bildirim | 20–200 | 100–1.000 | Tek ortak dünya |
| M · Soft lansman | Ölçüm ve ekonomi dengesi | 1.000–3.000 | 10.000–30.000 | Tek bölge, birkaç dünya |
| L · Genel lansman | Büyüme | 10.000–20.000 | 100.000–200.000 | Çok dünya, çok bölge |

- **Yük varsayımı.** Zamanlayıcılar istemcide işlendiği için çevrimiçi oyuncu başına ortalama **~0.1 istek/sn** (yardım, rally, sohbet, mağaza). 3.000 CCU ≈ 300 istek/sn tepe. Gerçek değer 08.08 yük testiyle ölçülür.
- **Veri varsayımı.** Sunucuda tutulan bölüm oyuncu başına **10–30 KB** (üyelik, defter, sezon, satın alma). 100.000 hesap ≈ 1–3 GB, sohbet geçmişi hariç.
- **Ağ varsayımı.** Oturum başına 40–80 küçük RPC, günde 3 oturum, ~1 KB/RPC → DAU başına ~200 KB/gün.
- Bu sayılar yalnızca kıyaslama içindir; 08.08 sonuçları belgeyi günceller.

## 3. Seçenekler

| | **A · Nakama (kendi barındırma)** | **B · Unity Gaming Services (Cloud Code C#)** | **C · Özel ASP.NET Core + PostgreSQL** | **D · PlayFab / Firebase** |
| --- | --- | --- | --- | --- |
| Ne | Açık kaynak oyun sunucusu: kimlik, grup, sıralama, sohbet, depolama, bildirim | Yönetilen: Cloud Code C# modülleri, Cloud Save, Economy, Friends, Leaderboards | Kendi API'miz, kendi veri tabanımız | Yönetilen bulut oyun arka ucu |
| Kural kodu dili | Go, TypeScript/JavaScript, Lua (C# yok) | **C#** (`CombatEngine` paylaşılabilir) | **C#** (paylaşımlı kural kütüphanesi) | Playfab: C# (Azure Functions); Firebase: JS/Python |
| Hazır sosyal özellik | **Çok** (grup=ittifak, sıralama, sohbet, bildirim) | Orta (sohbet ayrı çözüm) | **Yok** (08.05/08.06 elle yazılır) | Orta |
| Kural çoğaltma riski | Var (savaş motoru TS/Go'ya taşınır; test vektörüyle azaltılır) | Yok | Yok | PlayFab: yok; Firebase: var |
| Maliyet modeli | Sunucu/veri tabanı barındırma + işletme emeği (lisans bedeli yok, açık kaynak) | Kullanıma dayalı (CCU/istek/depolama), tahmin zor | Barındırma + en çok geliştirme emeği | Kullanıma dayalı |
| Kilitlenme | Düşük (veri bizde, kod açık) | Yüksek (Unity'ye özgü) | Yok | Yüksek |
| Veri sahipliği / KVKK | Tam kontrol, bölge seçilebilir | Sağlayıcı bölgeleri | Tam kontrol | Sağlayıcı bölgeleri |
| İşletme yükü | Orta (yedek, güncelleme, izleme sizde) | Düşük | Yüksek | Düşük |
| Çıkış kolaylığı | Yüksek | Düşük | Yüksek | Düşük |

**Kural çoğaltma riski neden önemli.** `CombatEngine` ve ekonomi kuralları bugün C# içinde. Nakama'da bu kurallar TypeScript/Go'ya yeniden yazılır. İki ayrı uygulama zamanla ayrışabilir. Önlem: C# tarafından altın test vektörleri üret (tohum → savaş sonucu, ekonomi hesapları), sunucu uygulaması CI'da aynı vektörlerle sınansın. `CombatEngine` yaklaşık 360 satırdır; taşıma küçük kalır. Sosyal özelliklerin (08.05–08.06) elle yazılması ise çok daha büyük bir iştir.

### Öneri ve alternatif

- **Önerilen: A · Nakama, kendi barındırma.** Gerekçe: ittifak, sıralama, sohbet ve bildirim hazır geliyor (08.05–08.07 süresini keser); veri bizde kalır (KVKK/GDPR kontrolü kolay); lisans bedeli yok; kilitlenme düşük; yerel Docker ile geliştirme ve test ortamı birebir; `EXTERNAL_REFERENCES.md` ve `SERVER_ARCHITECTURE.md` ile uyumlu. Savaş ve ekonomi kuralları TypeScript modüllerinde, altın test vektörleriyle.
- **Alternatif: C · ASP.NET Core + PostgreSQL**, kuralları paylaşılan C# kütüphanesinden kullanır. Tek dil ve sıfır kural çoğaltma ister, ancak sosyal özellikleri sıfırdan yazmayı kabul ederseniz seçin.
- **B (UGS)** yalnızca en az işletme yükü ve hızlı prototip istenirse; maliyet ve kilitlenme riski yüksek. **D** önerilmez.
- **Karma yol (A + sunucu tarafı C#)** karmaşıklığı artırır. 08.02–08.04 için önerilmez.

## 4. Mimari taslağı (A seçilirse)

- **İstemci**: `IBackend` arayüzü (bugünkü servislerin arkasında). Gruplar: `IAccountBackend`, `IAllianceBackend`, `IRallyBackend`, `ITerritoryBackend`, `ISeasonBackend`, `IStoreBackend`, `ITimeSource`. `IGameClock` sunucu saatini taşıyan bir uygulamayla değişir. Bağlantı yoksa mevcut çevrimdışı mod çalışır, çok oyunculu ekranlar "çevrimiçi gerekli" gösterir.
- **Sunucu (Nakama + TypeScript modülleri)**: RPC'ler bugünkü yöntemlerle birebir eşlenir (tablo aşağıda). Savaş sonucu sunucuda `CombatEngine` eşdeğeriyle üretilir. Her yazma isteğinde **idempotency anahtarı** (işlem kimliği) zorunlu; sunucu aynı anahtarı ikinci kez işlemez.
- **Veri tabanı**: Nakama'nın desteklediği SQL veri tabanı (PostgreSQL/CockroachDB; sürümü satın alma öncesi doğrula). Oyun verisi Nakama depolama koleksiyonlarında, ekonomi hareketleri ayrı tabloda (denetlenebilir defter).
- **Yönetim**: ayrı kimlik ve yetki; her işlem `audit_log`.

| Bugünkü yöntem | Sunucu RPC | Notlar |
| --- | --- | --- |
| `AllianceService.Create/Join/Leave/Disband` | `alliance_create/join/leave/disband` | Nakama grubu + roller |
| `Promote/Demote/Kick/TransferLeadership/SetNotice` | `alliance_promote/demote/kick/transfer/notice` | R1–R5 matrisi sunucuda (`AllianceService.Can`) |
| `StartRally/JoinRally` | `rally_start/join` | Bitiş zamanı sunucu saatiyle; savaş sunucuda |
| `Garrison/Reinforce/RecallGarrison` | `garrison_set/reinforce/recall` | Birlik düşümü atomik |
| `StartTitanHunt/AttackTitan/ClaimTitan` | `titan_start/attack/claim` | Hasar sunucuda |
| `TerritoryService.Occupy/BuildFob/Contribute/Station` | `territory_occupy/fob/contribute/station` | Zaman damgalı iş kuyruğu |
| `SeasonalService.StartConvoy/AttackFront/HuntMutants/Buy/Claim*` | `season_*` | Sezon geçişi kalıcı veriye dokunmaz |
| `PurchaseService.Buy/CompletePending/Refund/Restore` | `store_verify/refund/restore` | Makbuz yalnız sunucuda doğrulanır |
| `MarchService.Dispatch/Recall` | `march_dispatch/recall` | Ortak dünya düğümü tüketimi (bkz. §6) |

## 5. Veri sahipliği, ortamlar, yedek

**Sahiplik.**

| Veri | Sahibi | Çatışma kuralı |
| --- | --- | --- |
| Bina, kahraman, birlik, envanter, araştırma, arayüz | İstemci (yerel kayıt) | Sunucuya yalnız doğrulama için özet gider (08.07) |
| Kaynak ve ödül defteri (çok oyunculu kaynaklı) | **Sunucu** | Sunucu kazanır; yerel kayıt silinmez, yedeklenir |
| İttifak, bölge, sezon, sıralama, sohbet | **Sunucu** | Sunucu tek doğruluk kaynağı |
| Satın alma ve makbuz | **Sunucu** | İşlem kimliği benzersiz |
| Hesap ve cihaz bağlama | **Sunucu** | Cihaz değişiminde kurtarma (08.02) |

**Ortamlar.** (1) **Geliştirme**: yerel Docker (Nakama + veri tabanı), her geliştiricide. (2) **Test**: tek küçük sunucu, sabit tohumlu dünya, iki test hesabı, deterministik saat. (3) **Canlı**: ayrı sunucu ve anahtarlar. Gizli anahtar istemciye yazılmaz; sunucu anahtarları ortam değişkeni/sır deposunda. Her ortamın veri tabanı ayrıdır; canlıya test verisi taşınmaz. CI (game-ci) ve uzak depo ayrı onay ister.

**Yedek ve geri yükleme (öneri hedefler).** RPO ≤ 15 dakika (sürekli arşivleme), RTO ≤ 2 saat. Günlük tam yedek 14 gün, haftalık 8 hafta saklanır, yedekler ayrı hesapta/bölgede. Her çeyrekte geri yükleme tatbikatı yapılır ve süresi kaydedilir. Oyuncuya görünür geri alma politikası (örn. yinelenen ödül düzeltmesi) 10.8 provasında yazılır.

**Gizlilik (hukuki danışman onaylamalı).** Toplanan: oyuncu kimliği, görünen ad, dil, cihaz kimliği, satın alma, ittifak/sohbet. Hesap silme 08.02'de uygulanır. Barındırma bölgesi (AB mi, yurt içi mi) KVKK/GDPR açısından karar konusudur. Saklama süreleri 10.4'te yazılır. Ölçüm onayı ve olay listesi `ANALYTICS_PLAN.md` ile uyumlu kalır.

## 6. Dünya modeli (08.04'ü doğrudan etkiler)

Bugünkü `WorldMap` **32×32 hücre, yaklaşık 100 düğüm**. Bu, ortak dünyada yalnızca **çok küçük bir kapalı beta** (onlarca oyuncu) için yeter. Gerçek lansmanda oyuncu üssü yerleşimi ve kaynak çekişmesi için **dünya parçalama** gerekir. Bu nedenle 08.04 kapsamı "tek ortak dünya, birkaç test hesabı" ile sınırlıdır ve `05.04 · Ölçeklenebilir harita` ile birlikte planlanmalıdır. Kararlar: **D4**.

## 7. 08.04 kabul akışı: iki hesap, aynı dünya

Ön koşul: test sunucusu, sabit tohumlu dünya `W1`, iki cihaz (veya iki istemci) ve hesaplar **A** (lider) ile **B**. Temiz durum. Başarısızlık durumları da kabul şartıdır.

```mermaid
sequenceDiagram
    participant A as Hesap A (lider)
    participant S as Sunucu (yetkili)
    participant B as Hesap B
    A->>S: alliance_create (idempotency=k1)
    B->>S: alliance_join
    S-->>A: üye listesi = {A,B}
    S-->>B: üye listesi = {A,B}
    B->>S: aid_request (yükseltme)
    A->>S: aid_help
    S-->>B: süre bir kez kısaldı
    A->>S: rally_start(n12)
    B->>S: rally_join(birlik)
    Note over B: bağlantı kesilir (uçak modu)
    S->>S: bitiş zamanı: CombatEngine ile çöz
    S-->>A: rapor R, ödül bir kez
    Note over B: bağlantı geri gelir
    B->>S: durum_senkron
    S-->>B: aynı rapor R, aynı ödül (bir kez)
    A->>S: state_digest
    B->>S: state_digest
```

| # | Adım | Beklenen (kabul) |
| --- | --- | --- |
| 1 | A ittifak kurar, B katılır | İki istemci aynı üye listesini ve rolleri görür |
| 2 | B yardım ister, A yardım eder | B'nin süresi **bir kez** kısalır; aynı isteği tekrar gönderme (aynı anahtar) ek kısaltma yapmaz |
| 3 | A rally başlatır, B birlik gönderir | Sunucu bitiş zamanını sunucu saatiyle kurar; birlikler stoktan bir kez düşer |
| 4 | B bağlantısı kesilir, rally biter | A rapor ve ödülü bir kez alır; B'nin yerel kuyruğundaki komutlar aynı anahtarla tekrar gönderilse de çoğalmaz |
| 5 | B geri bağlanır | B aynı rapor kimliğini, aynı kayıp ve ödülü görür; ödül bir kez talep edilebilir |
| 6 | İki istemci `state_digest` karşılaştırır | Ortak alanların özeti **eşit** |

**Değişmezler (her adımda).** Negatif bakiye yok; aynı işlem kimliği iki kez uygulanmaz; sunucu zamanı geri gitmez; yerel kayıt silinmez (ilk bağlanışta yedek alınır); yetkisiz işlem (örn. R1'in at komutu) reddedilir ve günlüğe yazılır.

**Başarısızlık senaryoları.** (a) Sunucu yanıtı kaybolur, istemci yeniden dener → tek etki. (b) İki istemci aynı anda aynı düğüme sefer gönderir → biri kabul, diğeri `AlreadyTargeted`. (c) Sunucu kapalı → çok oyunculu ekranlar "çevrimiçi gerekli", çevrimdışı oyun sürer. (d) Cihaz saati ileri → sunucu zamanı kullanılır, fark yok sayılır.

## 8. Onay gerektiren kararlar

| Kod | Karar | Öneri | Etki |
| --- | --- | --- | --- |
| **D1** | Hedef oyuncu kademesi ve ilk lansman bölgesi | Beta S, soft M; bölge: AB (Türkiye ve Avrupa gecikmesi iyi) | Boyutlandırma, maliyet |
| **D2** | Teknoloji seçimi | **A · Nakama** (alternatif C) | Tüm 08.x kapsamı |
| **D3** | Barındırma sağlayıcı ve aylık harcama tavanı | Küçük tek sunucu ile başla; tavanı siz belirleyin | **Harcama onayı** gerekir |
| **D4** | Dünya modeli | Beta: tek ortak dünya, 32×32; sonra dünya parçalama (05.04 ile) | 08.04, 08.5 |
| **D5** | Sunucuya taşınacak veri (§5 tablosu) | Tabloyla onaylayın | Kayıt ve geçiş işi |
| **D6** | Hesap yöntemi | Misafir + cihaz değişimi için bağlama (hangi sağlayıcılar?) | 08.02, mağaza politikaları |
| **D7** | Yedek hedefleri (RPO/RTO) | RPO ≤ 15 dk, RTO ≤ 2 sa | Maliyet, işletme |
| **D8** | Ortamlar ve CI | 3 ortam; CI için uzak depo ve push onayı | Kalite kapısı |
| **D9** | Veri sorumlusu ve saklama süreleri | Hukuki danışmanla netleştir | Mağaza beyanları (10.4) |
| **D10** | Kapalı beta kapsamı ve başarı ölçütü | §7 akışının tamamı geçer | 08.04 kapanışı |

**Karar kaydı:** D1–D10 durumu **BEKLİYOR**. Onaylanınca bu tabloya tarih ve karar yazılır, `00_DASHBOARD.md` **08.01** `+` yapılır.

## 9. Riskler

- **Kural sapması** (TS ve C# ayrışır) → altın test vektörleri + CI.
- **Küçük harita** ortak dünyada yetmez → D4 ve 05.04 birlikte.
- **İşletme yükü** (yedek, güncelleme, izleme) → küçük başla, 08.08 yük ve işletim testi; yönetilen hizmete geçiş yolu açık kalsın.
- **Maliyet belirsizliği** → varsayımlar tekliflerle doğrulanana kadar harcama yok.
- **Mağaza ve hukuk** → makbuz doğrulama yalnız sunucuda; 07.4 ve 10.4 ile birlikte.

## 10. Sonraki adımlar (onaydan sonra)

1. D1–D10 kararlarını bu belgeye işle.
2. Yerel Docker'da Nakama + `IBackend` arayüzü; `IGameClock` sunucu zamanına bağlanır (08.02 hesap akışıyla).
3. Altın test vektörlerini C#'tan üret; sunucu modülleriyle CI'da karşılaştır.
4. 08.03 yetki modeli, ardından 08.04 kabul akışı iki gerçek hesapla.
5. Ancak bundan sonra "çok oyunculu tamamlandı" denir; gerçek ödeme, canlı sunucu ve harcama her zaman ayrı onayla.

Obsidian: [[00_DASHBOARD]] · [[SERVER_ARCHITECTURE]] · [[EXTERNAL_REFERENCES]] · [[ANALYTICS_PLAN]] · [[PERFORMANCE_BUDGET]] · [[NEXT_TASK]]
