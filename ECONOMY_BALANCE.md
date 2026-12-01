# ECONOMY_BALANCE — Faz 02 ekonomi ve denge (v0.2.0)

Tüm değerler `Assets/_Game/Resources/BuildingDatabase` + `ScriptableObjects/Buildings/Building_*.asset` içindedir; çalışma anında kod sabiti yoktur. Tohum değerleri yalnızca `Editor/BuildingDatabaseGenerator.cs` içindedir. Satır bazında düzeltme için asset'te `levels` listesi elle düzenlenebilir; formülden yeniden üretmek için Tools > DEADZONE > Generate Building Level Data.

## 0. Karargâh V1 (2026-11-29, çalışma zamanında etkin)
- Kaynak: `HeadquartersProgressionConfig.BuildDraft()` (30 satır), köprü `HeadquartersProgression`. HQ için maliyet/süre/güç bu tablodan gelir; asset satırları 1–30'da yalnız gereksinim listesi için okunur.
- Uç değerler (testli): HQ 1 → subay sınırı 5, saldırı 450, SP 2000, savunma 90, güç 1000 · HQ 30 → 150, 14250, 120000, 2920, 842300.
- Maliyet hedef seviyeye göre: Gıda 1200·1,3^(L−2), Odun 1000·1,3^(L−2), Çelik 650·1,3^(L−2), Yakıt L≥5 400·1,3^(L−5), Altın L≥10 200·1,3^(L−10); 50'ye yuvarlı. Süre 300 sn·1,3^(L−2) (HQ 30: ~5 gün 9 sa).
- Elmasla bitirme (HQ): başlamış 5 dakika başına 1 elmas (`InstantDiamonds`). Diğer binalar dakika başına eski kural.
- Hemen Tamamla: kaynak + elmas TEK `TrySpendAll` ödemesi; dolu kuyruk engellemez, aynı binada süren iş engeller. Başarısızlıkta hiçbir şey harcanmaz.
- Subay (kahraman) seviye sınırı HQ tablosundan (`HeroManager.LevelCap`). Subay saldırı/SP/savunma şu an yalnız gösterim verisidir; SP'nin oyun anlamı tanımlı olmadığından savaşa uygulanmaz.
- Ulaşılabilirlik: `ShippedData_HeadquartersPath1To30_IsNeverLocked` her seviyenin maliyetinin o anda sahip olunabilecek depo kapasitesine sığdığını ve gereksinim binalarının seviyesine ulaşılabildiğini doğrular.
- Eski kayıt: HQ 31–35 seviyesi korunur, yeni yükseltme yok, güç en az HQ 30 değeri (göç kimseyi zayıflatmaz).
- Süre (V4): tüm ekranlar ve zamanlayıcı aynı kuralı kullanır: gerçek süre = temel süre × bonus çarpanı (`BuildingUpgradeService.ScaleSeconds`, en az 1 sn). Önceki fark: eski bina sayfası temel, yeni sayfa bonuslu süre gösteriyordu; giderildi.
- Hızlandır (inşaat sürerken): envanterdeki inşaat hızlandırıcılarından bir tane, kalan süreyi aşmayan en büyüğü (yoksa en küçüğü). Elmasla bitirme yalnız cüzdanı kullanır; gerçek para satın alımı başlatmaz.
- Subay saldırı/SP/savunma: tablo ve sayfada gösterilir; kahraman statına EKLENMEZ. Saldırı/savunma yalnız askerlere en fazla +%10 ordu komuta bonusu olarak girer (DZ-012 = A + C, §0.0). SP tanımsız, yalnız gösterim. HQ yalnız subay seviye sınırını yükseltir; test bunu sabitler.

## 0.0 KARAR 2026-12-01 — DZ-012 = A + C, DZ-022 = nadirliğe göre geç büyüme (uygulandı)
- **DZ-012 (A + C):** HQ subay seviye sınırını belirlemeye devam eder (A). Ek olarak askerlere ordu komuta bonusu verilir (C): `HeadquartersProgression.CommandAttackScale/CommandDefenseScale` = 1 + %10 × subay saldırısı (savunması) / HQ30 değeri. HQ30'da +%10/+%10, HQ1'de ≈ +%0,3. Kahraman statları ölçeklenmez. Uygulandığı yerler: `SquadService.BuildCombatGroups` (savaş/üs savunması) ve `MarchService` (dünya haritası yürüyüşü). SP yalnız gösterimde kalır. Araştırma bonuslarıyla çarpılarak toplanır; ileride ortak üst sınır gerekirse ayrı görev açılır.
- **DZ-022:** Sv.101–150 arasında büyüme, kahramanın `levelGrowth` değerinin nadirlik payı kadardır: R %0 (statlar Sv.100'de tavan yapar), SR %50, SSR %50, UR %100 (`HeroRules.LateGrowthFactor`). Sv.1–100 değişmedi. Ölçüm (`HeroCombatBalanceTests.SweepLateGrowthFactor`, `Logs/hero_late_growth_sweep.txt`): R payı yalnız 0,1 bile olsa Marcus bir hayatta kalma eşiğini aşıyor (270 → 391, tüm SR'lerin üstüne çıkıyor); SSR payı 0,5'in üstüne çıkarsa Viktor, Engineer'ı üçte birden fazla geçiyor.
- **Yeni Sv.150 denetimi:** `HeroCombatBalanceTests` "cap" kontrol noktası (Sv.150, 5★). Sonuç R/SR/SSR/UR = **270 / 295 / 451 / 621** (sıra doğru, her nadirlik içinde sapma ±%30'un içinde). Önceki değer: 526 / 308 / 524 / 621 (bozuktu).
- **HQ simülasyonu (karar sonrası):** A: HQ10–30 sıra doğru (HQ30 270/295/451/621). C: HQ15–30 doğru (HQ30 245/294/456/584, ordu +212). Bilinen sınırlar: HQ1–5 sapması yıldıza bağlı kilitli yeteneklerden geliyor (erken oyun, ayrı konu); C'de HQ10'da SR 195 ile SSR 192 neredeyse eşit (3 puan, ölçümün doyma sınırında).

## 0.1 DZ-012 — Subay istatistiklerinin savaşa etkisi: seçenekler ve simülasyon (2026-11-29, ölçüm; karar yukarıda §0.0)
Çalışma zamanı DEĞİŞMEDİ; aşağıdakiler yalnız ölçümdür. Araç: `HeadquartersCombatOptionsSimulationTests.CompareOfficerStatOptions` (Explicit; çıktı `Logs/hq_combat_sim.txt`). Düzen: HeroCombatBalanceTests ile aynı ordu (4 × 400 T1), aynı sürü (9 × 500 Sv.3 zombi), 5 sabit tohum. Kahraman seviyesi = o HQ'nın subay sınırı, yıldız = 1 + (HQ−1)/7. Katkı = (öldürülen zombi + korunan asker) kahramanlı − kahramansız. SP hiçbir seçenekte kullanılmadı (tanımsız; sağlık/mana/enerji olarak uygulanmadı).

**Seçenekler ve formüller**
- **A — Yalnız gelişim tavanı (bugünkü oyun):** subay seviye sınırı = tablo (`officerLevelCap`); saldırı/SP/savunma gösterim verisi.
- **B — Kahraman statına kontrollü pay:** `heroAttack += k × officerAttack`, `heroDefense += k × officerDefense` (k = %2 ve %5 denendi).
- **C — Ayrı ordu komuta bonusu:** askerlere `+%10 × officerAttack(HQ)/14250` saldırı ve `+%10 × officerDefense(HQ)/2920` savunma (HQ30'da en fazla +%10/+%10, HQ1'de ≈ +%0,3); kahraman statları değişmez.

**Simülasyon — nadirlik ortalamaları R / SR / SSR / UR (sıra doğru mu) · C için ordu kazancı**

| HQ | A | B2 (k=%2) | B5 (k=%5) | C | C ordu kazancı |
|---|---|---|---|---|---|
| 1 | 101/66/48/208 ✗ | 101/66/48/208 ✗ | 101/66/51/208 ✗ | 66/38/14/172 ✗ | +39 |
| 5 | 101/197/74/317 ✗ | 101/203/76/318 ✗ | 101/204/79/319 ✗ | 58/160/29/271 ✗ | +65 |
| 10 | 173/231/251/487 ✓ | 175/251/251/496 ✗ (eşit) | 175/259/258/502 ✗ | 156/195/192/453 ✗ | +92 |
| 15 | 188/259/284/514 ✓ | 188/262/288/520 ✓ | 237/273/301/525 ✓ | 188/211/244/481 ✓ | +119 |
| 20 | 259/267/331/528 ✓ | 258/275/355/542 ✓ | 273/296/372/566 ✓ | 246/251/306/530 ✓ | +139 |
| 25 | 422/286/410/573 ✗ | 471/305/443/573 ✗ | 512/320/473/605 ✗ | 365/277/411/556 ✗ | +178 |
| 30 | 526/308/524/621 ✗ | 574/322/537/630 ✗ | 637/344/574/646 ✗ | 552/316/495/584 ✗ | +212 |

**Bulgular**
1. **Bugünkü oyunda (A) bile** HQ 25–30'da (Sv.125–150) nadirlik sırası bozuluyor: Nadir Marcus SR ortalamasını geçiyor ve SSR'ye yetişiyor. Mevcut `HeroCombatBalanceTests` yalnız Sv.50 ve Sv.100'ü ölçtüğü için bunu görmüyor; `HeroRules.MaxLevel = 150` genişlemesiyle ortaya çıkan bir denge riski. HQ 1–5'teki sapma, yıldıza bağlı kilitli yeteneklerden kaynaklanıyor (erken oyun). Ayrı karar: **DZ-022**.
2. B düz ekleme yaptığı için ön saftaki dayanıklı kahramanları (Marcus, Viktor) daha çok büyütür; R > SR tersliğini **artırır** (B5, HQ30: Marcus 637).
3. C kahraman statlarına dokunmadığından nadirlik farklarına yeni bozulma eklemez; orduyu HQ ile tutarlı biçimde güçlendirir (+39 → +212). Kahramanın göreli katkısı biraz düşer (ordu işin daha fazlasını yapar).
4. Sınır: sürü her HQ seviyesinde aynıdır; yüksek seviyede sonuç tavana yaklaşır (ölçüm kabalaşır). Gerçek ilerleme eğrisinde düşman da güçlenir.

**Artı / eksi**
- A: + denge bozulmaz, kayıt/sunucu etkisi yok · − saldırı/savunma/SP oyuncu için yalnız sayıdır.
- B: + "subay güçlenir" hissi doğrudan · − nadirlik dengesini bozar, kahraman başına ek ayar gerektirir, araştırma ve ekipmanla katlanır.
- C: + nadirlik korunur, tek yerden sınırlanır (%10), HQ yükseltmeye somut savaş anlamı verir · − araştırma birlik bonuslarıyla toplanır (birlikte üst sınır gerekir), PvP'de HQ farkı büyür.

**Öneri (onay bekliyor):** A korunur + C (askerlere en fazla +%10 saldırı/+%10 savunma, araştırma bonuslarıyla birlikte toplam üst sınırla). SP gösterim verisi olarak kalır, anlamı ayrı tasarım kararı. Bu karar verilmeden savaş davranışı değiştirilmez.

## 1. Başlangıç ekonomisi (yalnızca YENİ kayıtlar)
| Kaynak | Miktar |
|---|---|
| Gıda / Odun / Çelik | 5000 / 5000 / 5000 |
| Yakıt | 2500 |
| Altın | 1000 |
| Elmas | 200 |
| Enerji | 100 |

`GameConfig.DefaultStartingResources()`; `PlayerData.CreateNew` kullanır. **Var olan kayıtlara dokunulmaz** (PHASE 01 kaydı Çelik 3K/Yakıt 2K/Altın 10K/Elmas 100 ile devam eder). Test: `EconomyTests.StartingEconomy_OfNewSaves_MatchesTheTestEconomy`.
Kapasite: kaynak başına 100.000 (Gıda/Odun/Çelik/Yakıt, Depo ile artar); Enerji 120; Altın/Elmas/İttifak Kredisi/VIP Puanı 999.999.999.

## 2. Seviye formülleri (`BuildingBalanceCurve.BuildLevels`)
- **Maliyet** (seviye N'e ulaşmak için, N ≥ 2): `baseCost × 1.4^(N−2)`, 10'a yuvarlanır.
- **Süre** (saniye): N=2..5 için 30 / 120 / 300 / 900 (yaklaşık 30 sn, 2 dk, 5 dk, 15 dk); N ≥ 6 için `900 × 1.25^(N−5)`.
- **Güç**: `powerBase × N^1.4`.
- **Üretim / saat**: `productionBase × 1.18^(N−1)`. **Depolama**: `storageBase × 1.2^(N−1)`.
- **HQ sınırı**: HQ dışındaki her bina için N. seviyeye çıkmak HQ ≥ `max(1, N−1)` ister (hqLevelOffset = 1). HQ'nun kendisi için sınır yoktur.
- Azami seviye 35 (`BuildingDefinition.AbsoluteMaxLevel`).

## 3. İşlevsel 6 bina — tohum değerleri
| Bina | Güç tabanı | Üretim/sa (L1) | Depolama (L1) | L2 maliyeti |
|---|---|---|---|---|
| Karargâh (HQ) | 120 | – | – | Çelik 400, Odun 300, Altın 80 |
| Kışla | 60 | – | – | Gıda 250, Odun 250, Çelik 150 |
| Hastane | 50 | – | – | Gıda 200, Odun 150, Çelik 150 |
| Araştırma Lab. | 60 | – | – | Çelik 250, Odun 150, Altın 100 |
| Gıda Çiftliği | 20 | 1200 Gıda | 4000 | Odun 250, Çelik 100 |
| Çelik Fabrikası | 25 | 900 Çelik | 3000 | Gıda 200, Odun 250, Altın 40 |

Diğer 16 bina veri olarak vardır (22 tür), `availability = Planned`: seviye tablosu üretilmiştir ama yükseltilemez (UI'da kilitli). Depo (`warehouse`) tamamlanınca `storageIsGlobal` ile cüzdan kapasitesini artırır (kod ve test hazır: `EconomyTests.Warehouse_*`).

## 4. Örnek değerler (HQ ve Çiftlik, formülden hesaplandı)
| Seviye | Süre | HQ Çelik | HQ Odun | Çiftlik Odun | Güç (taban 50) | Çiftlik üretim/sa |
|---|---|---|---|---|---|---|
| 2 | 30 sn | 400 | 300 | 250 | 132 | 1.416 |
| 3 | 2 dk | 560 | 420 | 350 | 233 | – |
| 4 | 5 dk | 780 | 590 | 490 | 348 | – |
| 5 | 15 dk | 1.100 | 820 | 690 | 476 | 2.327 |
| 10 | 45 dk 47 sn | 5.900 | 4.430 | 3.690 | 1.256 | 5.323 |
| 20 | 7 sa 6 dk | 170.750 | 128.060 | 106.720 | 3.314 | 27.857 |
| 35 | 8 g 9 sa 56 dk | 26.563.490 | 19.922.620 | 16.602.180 | 7.255 | 333.557 |

Tüm seviyelerin (L1→L35) toplam süresi ≈ 42 gün (tek yuva, tek bina).

## 5. Üretim, toplama, çevrimdışı
- Üretim saniye hassasiyetli; yarım birim biriktirilir, aynı saniye iki kez sayılmaz (çıpa ilerler).
- Bina kendi çıktı deposunda biriktirir; **Topla** cüzdana taşır. Cüzdan doluysa kalan bina içinde kalır (kayıp yok). Bina deposu doluysa üretim boşa gider (biriktirilmez).
- Çevrimdışı üretim üst sınırı: `GameConfig.maxOfflineHours` = **8 saat**.
- Yükseltme sırasında üretim eski seviyeyle bitiş anına kadar, sonrası yeni seviyeyle hesaplanır (`EconomyTests.Production_UsesOldLevelUntilUpgradeFinishes_ThenNewLevel`).

## 6. Yükseltme kuralları
- Kuyruk: **1 yuva** (`constructionQueueSlots`); VIP kancası `BuildingUpgradeService.ExtraQueueSlots`.
- İptal: ödenen maliyetin **%80'i** iade (`cancelRefundPercent`); iade cüzdan kapasitesiyle sınırlıdır. Aynı iş iki kez iptal/iade edilemez.
- Anında bitirme: kalan sürenin her **başlanmış dakikası = 1 Elmas** (`instantFinishDiamondsPerMinute`); elmas yoksa hiçbir şey olmaz.
- Hızlandırma öğeleri için `ApplySpeedup(buildingId, saniye)` hazır (öğe sistemi henüz yok; elmas harcama yolu `TryInstantFinish`).
- Çift yükseltme/tamamlama/iade engelleri testlidir (bkz. TEST_PLAN.md).

## 7. Zaman güvenliği — yerel saat sınırları (dürüst not)
- Tüm zamanlar UTC unix saniyesidir ve tek kaynak `IGameClock`'tur (`SystemGameClock` = cihaz saati).
- `BuildingManager.Now()` tarihte gördüğü en yüksek değerin (`lastSeenUtc`) altına inmez: **saati geri almak** inşaatı uzatmaz/kısaltmaz, üretim kazandırmaz (testli: `ClockRollback_*`, `Accrue_ClockRollback_*`).
- **Saati ileri almak** çevrimdışı oyunda inşaatı hızlandırır ve üretimi (en fazla 8 saat/oturum) artırır. Cihaz saatine güvenen tek oyunculu prototipte bu engellenemez; bu bir hile koruması DEĞİLDİR. Kayıt checksum'ı da yalnız kazara bozulmayı yakalar.
- PHASE 02.5 kararı: offline prototipte cihaz saati manipülasyonu tamamen engellenemez; sunucu zamanı entegrasyonu multiplayer aşamasına bırakıldı. Oyuncuya görünür hile korumasıymış gibi sunulmaz.
- Çözüm yolu (Faz 08): `IGameClock`'a sunucu zamanı uygulaması takmak ve inşaat/üretimi sunucuda doğrulamak; oyun kodu değişmeden kalır.

## 8. Bilinen denge sorunları (Faz 02 sınırı)
- (ÇÖZÜLDÜ, 02.5) Depo işlevsel: depolama `20.000 × 1.42^(L−1)` (cüzdan kapasitesine eklenir). Bir maliyet toplam kapasiteyi aşarsa yükseltme `StorageTooSmall` nedeniyle engellenir ve arayüz "Depoyu geliştir" uyarısı verir. Validate Economy her kaynak için maliyetin ulaşılabilirliğini denetler.
- Süre eğrisi (×1.25) çok uzundur (L35 ≈ 8,4 gün); hızlandırma öğeleri ve VIP yuvaları eklenince yeniden dengelenmeli.
- Elmas hızlandırma oranı (1 elmas/dk) yer tutucudur; gerçek ekonomi ve satın alma Faz 06+.


## 12. Araştırma ekonomisi (2026-12-01 spec)
- 72 teknoloji: Ekonomi 15, Askerî 20, İnşaat 12, Savunma 15, Sezon 10. Seviye tavanı 10–20.
- Maliyet/süre mevcut formülle ölçeklenir: `Cost(level,tier)` altın+çelik, `Seconds(level,tier)` 60 sn × 2^(level-1) × (1+0.5×(tier-1)); Araştırma Hızı bonusu böler.
- Teknoloji gücü: seviye başına 100 × 1,5^(n-1) (100/150/225/337/506); dal gücü ve toplam güç tamamlanmış seviyelerden hesaplanır.
- Sezon 1 penceresi 2026-12-15 – 2027-03-15 (UTC); pencere dışında sezon teknolojileri `SeasonLocked` ile reddedilir. Sezon ilerlemesi kalıcı kayıtta tutulur, bonuslar sezon kapanınca da geçerli kalır (spec gereği).
- Hızlandırıcı: yalnız Genel + Araştırma hızlandırıcıları (`InventoryService`), inşaat/eğitim hızlandırıcıları araştırmada reddedilir.
