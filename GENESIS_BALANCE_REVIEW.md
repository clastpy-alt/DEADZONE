# GENESIS_BALANCE_REVIEW — DEADZONE: LAST EMPIRE

Tarih: 2026-12-02 · Kaynak: `ECONOMY_TABLES.md`, `ECONOMY_BALANCE.md`, oyun katalogları · **Onaylı ürün kararları değiştirilmedi.**

## 1. Ölçülen/hesaplanan tablolar

- Günlük ortalama gelir (altın eşdeğeri): ücretsiz **21.619**, VIP 8 ücretsiz **23.419**, ödeyen (aylık üyelik + bilet) **30.439**. Ücretsiz/ödeyen oranı **%71**; hedef alt sınır %35'in çok üzerinde.
- VIP eğrisi: VIP 5 ≈ 38 gün, VIP 10 ≈ 138 gün, VIP 20 ≈ 525 gün (günde 40 puan varsayımı).
- Araştırma tier 1 seviye 1–5: 60 → 960 sn; bina yükseltmeleri HQ ile ölçekleniyor.
- Mağaza fiyatları geliştirme test fiyatlarıdır; gerçek fiyat mağazadan gelecek.

## 2. Gözlenen riskler

| Risk | Kanıt | Öneri (uygulanmadı) |
| --- | --- | --- |
| Erken oyunda kaynak darboğazı | HQ yükseltme maliyetleri gelirle karşılaştırıldığında ilk saatlerde yavaş | İlk 3 HQ seviyesi maliyetini %10–15 düşürmek veya ilk zafer ödülünü artırmak |
| Uzun bekleme | Yüksek seviye araştırma/bina süreleri saatler mertebesinde | Hızlandırıcı damlama oranını (etkinlik + radar) gözden geçirmek |
| Etkinlik gelirinin baskınlığı | Günlük gelirin ~%44'ü etkinliklerden | Etkinlik ödüllerini seyreltmek yerine çeşitlendirmek |
| VIP 15–20 çok uzun | 300–525 gün | VIP puan kaynaklarını (giriş/görev) artırmak |
| Enflasyon riski | Çoklu kaynak paketi ve etkinlik ödülleri | Haftalık ekonomi simülasyon testini CI'ya eklemek |

## 3. Uygulanmayanlar ve sınır

- Denge değişiklikleri **ürün sahibi onayı** gerektirir; bu belge yalnız öneri listesidir.
- Gerçek oyuncu telemetrisi yok; tablolar katalogdan hesaplanır, cihaz verisi değildir.
- Ücretsiz/ödeyen oranı hedefin üzerinde olduğu için acil bir gelir düzeltmesi önerilmez.
