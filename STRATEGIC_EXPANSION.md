# STRATEGIC_EXPANSION — Stratejik Oynanış Genişlemesi V2 (kalıcı tasarım)

Kayıt tarihi: 2026-11-27. Bu belge kalıcıdır; kararlar burada tutulur, durum TASK_STATUS.md'de izlenir.
İlke: Warline benzeri strateji oyunlarının **mekanik türlerinden** ilham alınır; isimler, grafikler, karakterler ve ekonomik denge **özgündür**. Mevcut çalışan sistemler yeniden yazılmaz, hedefli genişletilir. Mobilde tüm indirilen içerik dahil kurulu toplam en çok 5 GB (4,5 GB plan, 0,5 GB rezerv, PERFORMANCE_BUDGET.md).

## Dürüstlük kuralı (multiplayer)
Gerçek sunucu otoritesi (hesap, doğrulama, eşzamanlı durum, anti-hile) hazır olmadan hiçbir çok oyunculu sistem "tamamlandı" gösterilmez.
PHASE 08, 08.5 ve 11 için yapılacak her şey **ÇEVRİMDIŞI TEST SİMÜLASYONU** olarak etiketlenir: veri modeli, kurallar ve yerel sahte sunucu (`IAllianceBackend` + bellek içi `LocalSimulatedBackend`) ile test edilir; gerçek sunucuya bağlanmaz. Durum etiketi: `SIMULATED` (TASK_STATUS.md'de COMPLETED yazılmaz).

## PHASE 05.5 — Gelişmiş İlerleme (bağımlılık: PHASE 05; ilk uygulanacak)
**Karargâh (HQ) seviye 35.** Bina yükseltme kuralı:
- Hedef HQ seviyesi 1–3: bina gereksinimi yok.
- 4–9: Çelik Fabrikası + dönüşümlü ikinci bina.
- 10–35: Araştırma Laboratuvarı + dönüşümlü ikinci bina.
- Gerekli bina seviyesi = hedef HQ seviyesi − 1.
- Dönüşümlü ikinci bina (hedef seviyeye göre döner): Kışla, Gıda Çiftliği, Depo, Hastane, Araştırma Lab./Çelik Fabrikası (ana gereksinimden farklı olan). Yalnızca **işlevsel** (Functional) binalar seçilir; erişilemeyen bina asla gereksinim olmaz.
- Kilitlenme yok: gereksinim binaları başlangıç kadrosunda vardır; kaynak sınırı (kapasite) hedefin maliyetinden küçükse Depo/kapasite yolu açıktır; doğrulama testi her HQ seviyesi için "ulaşılabilir mi" kontrol eder.
- Mevcut kayıtlar korunur: gereksinim yalnızca **yeni** yükseltme başlatmayı sınırlar; mevcut seviyeler düşmez.

**Birlik T1–T10 (veri tabanlı):** TroopCatalog (mevcut) genişler: açma (unlock) koşulları veri olarak (HQ seviyesi, Kışla seviyesi, araştırma). T1–T3 ilk sürümde aktif (mevcut); T4–T9 HQ/Kışla ile açılır; **T10: HQ 30+, Kışla seviyesi ve özel araştırma ("Elit Doktrin")**. Terfi mevcut `TroopService.Promote` ile; terfi hedefi açılmış olmalı.

**Araştırma (10 kategori, hedef 30 işlevsel araştırma):** Temel Gelişim, Ekonomi, Askerî Teknoloji, Biyolojik Savunma, Özel Operasyonlar, Taktik Üstünlük, Zırhlı Birlikler, Piyade, Hava ve Topçu, İttifak Rekabeti (ittifak etkileri PHASE 08'e kadar yalnız veri; "SIMULATED"). Etkiler mevcut sistemlere yansır: üretim hızı ve depo (ekonomi), toplama/taşıma/sefer hızı (harita), birlik saldırı/savunma/can ve branşa özel çarpanlar (savaş), tedavi hızı (hastane), inşaat/eğitim hızı, araştırma hızı.

## PHASE 06 — Etkinlikler (bağımlılık: PHASE 06 çekirdek, PHASE 05)
- **Günlük Arms Race:** günde 6 dilimli (4 saat) tema (inşaat, araştırma, eğitim, kahraman, toplama, savaş); dilimde puan kasılır, günlük kilometre taşı ödülleri. Veri: Events.json'a `kind: "armsrace"` + dilim şablonu.
- **Radar görevleri ve ödül tabloları:** mevcut RadarService; ödül tabloları veriye taşınır.
- **Zombi dalga savunması "Red Alert":** mevcut BattleService.DefendWave üzerine zamanlı etkinlik (alarm penceresi, dalga sayacı, puan, ödül).
- Görev/etkinlik/puan/ödül altyapısı veri tabanlı (JSON); yeni içerik kod gerektirmez.

## PHASE 07 — VIP/Mağaza/Bilet (devam eden; sahte IAP). Gerçek ödeme yok.

## PHASE 08 — İttifak Genişlemesi (SIMULATED; bağımlılık: PHASE 07)
R1–R5 yetki matrisi; ittifak yardımı (inşaat/araştırma süresi kısaltma), teknoloji ağacı, bağış, ittifak mağazası (İttifak Kredisi), Rally (ortak saldırı), garnizon ve takviye, **Titan Hunt** (ortak mutant boss), ittifak rekabeti, ittifak savaş raporları.

## PHASE 08.5 — Bölge Kontrolü (SIMULATED; bağımlılık: PHASE 08, 05)
İleri operasyon üsleri; ortak inşaat katkıları; bölge işgali/savunma/garnizon; bölge puanları ve haftalık ödüller.

## PHASE 11 — Sezonluk Fetih (SIMULATED; bağımlılık: PHASE 08.5, 07)
**Operation Black Cargo:** risk seviyeli (düşük/orta/yüksek) kaynak toplama etkinliği (risk arttıkça ödül ve kayıp artar). Sezonluk bölge savaşları; sunucular arası rekabet (sunucu gerektirir); sezon kaynakları, mutantlar ve karantina bölgeleri. **Sezon geçişleri kalıcı oyuncu ilerlemesini korur** (bina, kahraman, araştırma sıfırlanmaz; yalnız sezon puanı/bölge/ödül sıfırlanır).

## Uygulama sırası (bağımlılık)
07 (bitir) → 05.5 → 06-Etkinlikler (Arms Race, Red Alert, radar tabloları) → 08 → 08.5 → 11 → 09 grafik/ses → 10 optimizasyon/yayın.

## Kalıcı kurallar
5 GB sınır · mevcut sistemleri yeniden yazma · yalnız ilgili dosyaları incele · derleme+test ödünsüz · Obsidian panosu güncel · başarılı aşamada Windows Playtest build · yerel commit, izinsiz push yok.
