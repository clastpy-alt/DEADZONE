# GENESIS_MULTIPLAYER_READINESS — DEADZONE: LAST EMPIRE

Tarih: 2026-12-02 · Kaynak: `Tools/Nakama/compose.yml`, `SERVER_DECISION.md`, `Net/*`, testler

## 1. Gerçek durum (doğrulandı)

| Öğe | Durum | Kanıt |
| --- | --- | --- |
| Nakama geliştirme compose dosyası | Var | `Tools/Nakama/compose.yml` — Nakama **3.42.0**, PostgreSQL, port **127.0.0.1:7350** |
| Nakama sunucusu çalışıyor mu? | **Hayır** | `Test-NetConnection 127.0.0.1:7350` → False (bağlantı yok) |
| Docker/konteyner başlatma | Yapılmadı | Altyapı dağıtımı kullanıcı onayı gerektirir |
| İstemci kimlik/ortam/zaman | Yerel | `SessionIdentity`, `NetEnvironment`, `ServerTimeGuard` testli |
| Sunucu seçimi | Yerel kayıt | `GameServerSelection`; sunucuya katılma yok |
| Sosyal grafik | Yerel | `SocialGraphService` (arkadaş/engel/PM), AllianceSocial |
| Sohbet/sıralama UI | **Yok** | Grep: Leaderboard ekranı 0 |
| Sunucu yetkili ekonomi | **Yok** | Tüm ekonomi istemcide; `SERVER_DECISION.md` D1–D10 karar bekliyor |
| Anti-cheat / yeniden bağlanma | **Yok** | İstemci tarafı doğrulama yalnız yerel kurallar |
| Gerçek çok oyunculu doğrulama | **Yok** | İttifak/bölge/sezon/WS simülasyon; gerçek sunucu testi yapılmadı |

## 2. Dürüst sınır

Bu proje **çevrimdışı alfa**dır. Yerel simülasyon gerçek çok oyunculu gibi sunulmaz; sunucu yokken çok oyunculu özellikler "simülasyon" etiketiyle görünür. Mağaza/Canlı ortam iddiası yoktur.

## 3. Gerçek çok oyunculu için gerekenler (sıralı)

1. Ürün sahibi sunucu kararı (D1–D10) ve bütçe onayı.
2. Nakama dev ortamını kullanıcı onayıyla başlatmak; istemci transport katmanı (`Client`/socket), oturum yenileme.
3. Sunucu yetkili işlemler: kimlik, bina yükseltme, kaynak harcama, kuyruk, savaş sonucu, ödül, ittifak üyeliği.
4. Sohbet/PM/arkadaş/sıralama UI + moderasyon.
5. Anti-cheat kuralları, işlem defteri, yeniden bağlanma ve uzlaştırma.
6. İki hesap kabul testi (08.04) ve yük testi.

## 4. Şu an yapılabilir güvenli işler (sunucu olmadan)

- Sosyal ekran UI'ını yerel `SocialGraphService` ile hazırlamak (gerçek teslimat yok etiketiyle).
- Sunucu sözleşmesi (DTO/olay) taslağı ve istemci arayüzü.
- Bağlantı durumu göstergesi ve yeniden bağlanma iskeleti (sahte başarı yok).

Bu maddeler gerçek çok oyunculu doğrulama sayılmaz.
