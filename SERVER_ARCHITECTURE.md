# SERVER_ARCHITECTURE — gerçek sunucu geçiş planı (taslak, KULLANICI KARARI GEREKİR)

> **08.01 karar belgesi:** [[SERVER_DECISION]] (seçenek karşılaştırması, öneri, maliyet varsayımları, `08.04` kabul akışı ve D1–D10 karar tablosu). Bu belge ilkeler ve modül taslağını tutar.

Durum: PHASE 08 (İttifak), 08.5 (Bölge) ve 11 (Sezon) şu an **çevrimdışı simülasyondur** (bkz. STRATEGIC_EXPANSION.md). Bu belge simülasyondan gerçek, yetkili (authoritative) sunucuya geçiş planıdır. Hiçbir sunucu kurulmadı, hiçbir hizmet satın alınmadı, hiçbir canlı sunucuya bağlanılmadı. Aday: heroiclabs/nakama (açık kaynak, kendi sunucunda çalışabilir) — EXTERNAL_REFERENCES.md.

## İlkeler
1. **İstemci karar vermez.** Kaynak, ödül, savaş sonucu, satın alma ve zaman sunucuda hesaplanır; istemci istek gönderir ve sonucu gösterir.
2. Aynı kurallar: bugünkü `AllianceService`, `TerritoryService`, `SeasonalService`, `PurchaseService` içindeki kurallar sunucuya birebir taşınır (tek doğruluk kaynağı kural dokümanı + test vektörleri).
3. Gizli anahtar istemciye yazılmaz; mağaza makbuzu yalnız sunucuda doğrulanır.
4. Çevrimdışı mod kalır: tek oyunculu ilerleme yerelde sürer; çok oyunculu sistemler çevrimiçi gerektirir.

## Sunucu modülleri (Nakama Go/TypeScript runtime önerisi)
| Modül | RPC / olay | Depolama |
|---|---|---|
| Hesap | cihaz kimliği + isteğe bağlı bağlama, oturum, yasaklama | users |
| Zaman | `server_time` (tek zaman kaynağı; `IGameClock` sunucu saatine bağlanır) | — |
| İttifak | create/join/leave, rütbe (R1–R5) matrisi, davet/at/terfi, duyuru | `alliances`, `alliance_members` |
| İttifak yardımı/teknoloji/bağış/mağaza | request_aid, help, donate, buy | `alliance_state` |
| Rally / garnizon / takviye | start_rally, join_rally, garrison, reinforce; savaş **sunucuda** CombatEngine ile | `rallies`, `garrisons` |
| Titan Hunt | start, attack (hasar sunucuda), claim | `titan_hunts` |
| Bölge | occupy, build_fob, contribute, raid çözümü (zaman damgalı iş kuyruğu), puan | `territory_zones`, `fobs` |
| Sezon | convoy, front, hunt, shop, ranking, sezon geçişi (kalıcı veri dokunulmaz) | `season_*` |
| Mağaza | `verify_receipt` (Google Play/App Store sunucu doğrulaması), iade/geri yükleme webhook | `purchases` (işlem kimliği benzersiz) |
| Yönetim (admin) | ayrı kimlik/yetki; etkinlik/ürün/ekonomi yapılandırma, duyuru, moderasyon, satın alma geçmişi, analitik | `config`, `audit_log` |

## Yetkili savaş
`CombatEngine` saf ve deterministiktir (aynı tohum = aynı sonuç). Sunucu aynı mantığı çalıştırır; istemci yalnız önizleme yapar. Sonuç, kayıp ve ödül sunucudan gelir. Aksi halde istemciden sahte "zafer" gönderilebilir.

## Veri taşıma
Kayıt (Save V14) bölümleri: yerelde kalan = bina, kahraman, araştırma, birlik, envanter; sunucuya taşınan = alliance/territory/season/shop ledger. İlk bağlanışta yerel ilerleme **doğrulanarak** (sürüm + sağlama + makul sınırlar) sunucuya yüklenir; çelişkide sunucu kazanır, yerel kayıt asla silinmez (yedeklenir).

## Anti-hile
Hız/zaman kontrolü (sunucu zamanı), kaynak üst sınırları, istek oranı sınırı, tekrar oynatma (idempotency anahtarı = işlem kimliği), makbuz tekrar kullanımı engeli, şüpheli hesap işaretleme, tüm yönetim işlemleri `audit_log`.

## Adımlar (onay sonrası)
1. Karar: Nakama (kendi barındırma) veya başka; barındırma maliyeti kullanıcı onayı.
2. Geliştirme ortamında yerel Docker ile Nakama + `IBackend` arayüzü (bugünkü servisler arkasına).
3. Uçtan uca test (game-ci/unity-test-runner ile CI) — çevrimiçi akışlar için entegrasyon testleri.
4. Küçük kapalı beta; ölçüm; ancak sonra "çok oyunculu tamamlandı" denir.

Gerçek ödeme, canlı sunucu ve mağaza yayını **yalnızca kullanıcı onayıyla**.
