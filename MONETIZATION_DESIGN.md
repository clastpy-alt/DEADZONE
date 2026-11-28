# MONETIZATION_DESIGN — gelir tasarımı kuralları (07.3, taslak, ÜRÜN SAHİBİ KARARI GEREKİR)

Güncelleme: **2026-11-28** · Kaynak: `ShopCatalog` (22 ürün), `ECONOMY_TABLES.md`, `VipService`, `BattlePassService` · Gerçek ödeme (`07.4`) onay bekliyor; fiyatlar geliştirme **yer tutucusudur**, gerçek fiyatlar mağazadan gelir.

Amaç: oyuncuya adil, tahmin edilebilir ve kötüye kullanılmayan bir gelir modeli. Kurallar `MonetizationRulesTests` ile **gerçek katalogda** denetlenir; kural bozulursa test kırmızıdır.

## 1. İlkeler

1. **Ücretsiz yol gerçektir.** Ücretsiz oyuncu, ödeyen oyuncunun gelirinin en az %35'ini kazanır (bugün **%71**, `ECONOMY_TABLES.md`). Tüm kahramanlar yalnız günlük ücretsiz çekilişle en geç **20 günde** açılır (`RecruitmentFairnessTests`).
2. **Zaman satılır, güç doğrudan satılmaz.** Satılanlar: elmas, kaynak, inşaat/eğitim hızlandırma, alım bileti, üyelik, savaş bileti, kozmetik. Kahraman parçası, yıldız, ekipman gücü ve savaş istatistiği **satılmaz** (`SoldItems_AreOnTheAllowList_AndNoProductSellsHeroPowerDirectly`). İzin listesi şu an: `recruitment_ticket`.
3. **Olasılıklar gösterilir ve doğrudur** (`03.4.3`): kahraman alımında nadirlik oranları panelde yüzdeyle yazılır ve çekilişte kullanılan ağırlıklarla aynıdır.
4. **Kozmetik yalnız kozmetiktir.** Kozmetik ürün kaynak, eşya veya istatistik vermez (`Cosmetics_SellNoPower`).
5. **Sınırlar ve sıfırlama:** tek seferlik teklif, özel teklif, VIP mağaza, ücretsiz hediye ve kozmetik paketlerinin hepsinde satın alma sınırı vardır; sıfırlama takvimi olan ürünün sınırı da olmalıdır (`OneTimeAndLimitedOffers_AlwaysHaveALimit`).
6. **Her ödeme yolunun ücretsiz bir karşılığı vardır:** kaynak ve alım bileti elmasla da alınır, elmas oyunda kazanılır, günlük ücretsiz hediye vardır.

## 2. Mevcut katalog ve bulgular (yer tutucu fiyatlarla)

| Grup | Ürünler | Not |
| --- | --- | --- |
| Elmas paketleri | 80 / 400 / 800 / 1600 / 4000 / 8000 elmas (0,99–99,99 USD) | **Bulgu:** oran sabit ≈ 80 elmas/USD, büyük paketler fiyat noktası yuvarlaması yüzünden çok az **daha kötü** (80,8 → 80,0). Öneri: hacim bonusu (+%5/+10/+15/+20). Veri değişikliği ekonomi testlerini etkiler, kasıtlı yapılacak |
| Başlangıç ve gelişim | `starter_pack` (tek sefer), `development_pack` (ayda 3) | Sınırlı; kaynak, elmas ve bilet |
| Kaynak paketleri | 4 ürün, yalnız elmasla | Ücretsiz kazanılan elmasla alınabilir |
| Kahraman | `hero_ticket_1` (150), `hero_ticket_10` (1400, haftada 2) | 10'lu pakette %6,7 indirim |
| Üyelik / Geçiş | Aylık üyelik (30 gün), Premium Savaş Bileti | Her biri tek ürün (testle) |
| Kozmetik | `cosmetic_frames` (2 çerçeve) | Tek sefer, güç vermez |
| Teklifler | Günlük yakıt (altınla), haftalık çelik (elmasla) | Sıfırlı ve sınırlı |
| VIP mağaza | VIP 3 ve 5 şartlı iki ürün | Kademe şartı ≤ 20 |
| Ücretsiz | `free_gift` günlük | Her gün |

## 3. Fiyatlandırma ve bölgesel fiyat

- **İstemci fiyat hesaplamaz.** Fiyatı ve para birimini mağaza (Google Play / App Store) verir; istemci yalnız mağazanın yerelleştirilmiş fiyat metnini gösterir. Katalogdaki USD tutarı yalnızca **fiyat noktası** önerisidir.
- Fiyat noktaları `.99` ile biter ve mağaza üst sınırının altındadır (`RealMoneyPrices_UseStorePricePoints`). Bölgesel eşleme platformun fiyat kademeleriyle yapılır; ülke başına ayrı fiyat gerekirse mağaza konsolunda ayarlanır.
- **Vergi gösterimi** platform kuralına uyar (KDV/vergi dahil/hariç mağazanın gösterdiği gibi). Tarih/saat/para biçimi `LocaleFormat` ile TR/EN doğrulandı (`06.7`).
- Karar gerektirir: hedef bölgeler ve ilk fiyat noktaları (**M1**), fiyat testi (A/B) yapılıp yapılmayacağı (**M2**).

## 4. Teklif sıklığı ve baskı yok kuralı (öneri)

| Kural | Değer |
| --- | --- |
| Açılışta zorla gösterilen satış penceresi | **Yok** |
| Oturum başına en çok kendiliğinden çıkan teklif | **1** |
| Günde en çok kendiliğinden çıkan teklif | **3** |
| Eğitim sırasında ve bir savaş yenilgisinden hemen sonra teklif | **Yok** |
| Süre baskısı olan teklif ("son 10 dakika") | Yalnız gerçek, uzatılmayan süre; sahte geri sayım yok |
| Teklifin kapatma düğmesi | Her zaman görünür, tek dokunuş |
| Bildirim ile satış | Yalnız kullanıcı izin vermişse ve günlük 5 bildirim sınırı içinde (`06.4`) |

Uygulama: teklif zamanlayıcısı `07.3` sonrası ayrı bir görev (kod yok); `NotificationPlanner` sınırları şimdiden vardır.

## 5. Harcama koruması

- Yaş kararı (`DATA_INVENTORY.md` Q1) sonrası: çocuk hesaplarında harcama kapalı veya ebeveyn onaylı.
- Büyük pakette (≥ 49,99 USD) ek onay penceresi; aylık harcama özeti Ayarlar'da (öneri, **M3**).
- İade ve şikâyet: `07.5` (makbuz doğrulama, iade, cihaz değişimi). İade edilen satın almanın verdiği elmas geri alınır; bakiye yetmezse eksik kısım borç olarak izlenir, bakiye negatife düşmez (`PurchaseService.Refund`).

## 6. Kozmetik yol haritası (öneri)

Komutan çerçeveleri (mevcut), üs rengi/örtüsü, birlik silüet boyası, kahraman görünüm paketleri. Hepsi **istatistiksiz**, önizlemeli, rastgele kutu yok (kutu satışı çocuk ve bölge yasaları nedeniyle ayrıca incelenir, **M4**).

## 7. Onay gerektiren kararlar

| Kod | Karar | Öneri |
| --- | --- | --- |
| M1 | Hedef bölgeler ve ilk fiyat noktaları | TR + AB + ABD ile başla, mağaza kademeleri |
| M2 | Fiyat testi | Beta sonrası, tek değişkenli |
| M3 | Harcama özeti ve büyük paket onayı | Evet |
| M4 | Rastgele kozmetik kutu | Hayır (ilk sürümde) |
| M5 | Elmas paket hacim bonusu | Evet (+%5/+10/+15/+20), ekonomi tabloları yeniden üretilir |
| M6 | Teklif sıklığı sınırları (§4) | Onay |

Obsidian: [[00_DASHBOARD]] · [[ECONOMY_TABLES]] · [[DATA_INVENTORY]] · [[SERVER_DECISION]] · [[ANALYTICS_PLAN]]
