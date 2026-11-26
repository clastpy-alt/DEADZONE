# NEXT_TASK — Sıradaki görev

Güncelleme: 2026-11-26 · Faz: PHASE 03.3 TAMAMLANDI (v0.3.3, yerel commit; GitHub'a push YAPILMADI) · **PHASE 03.4'e kullanıcı komutu olmadan GEÇİLMEZ.**

Yeni oturumda sırayla oku: CLAUDE.md → bu dosya → TASK_STATUS.md. Projeyi baştan analiz etme.

## Durum (ölçüldü)
Derleme 0 hata; EditMode 208/208; PlayMode 29/29 (+1 açık QA ekran görüntüsü testi, Explicit/çalıştırılmadı). Save sürümü 5 (v4→v5 göçü testli). Validate Equipment: 12 parça temiz.

## PHASE 03.3 özeti
Ekipman (`Scripts/Equipment`): EquipmentDefinition/EquipmentDatabase (SO), merkezi EquipmentConfig (azami seviye 50, seviye başı %6 artış, nadirliğe göre maliyet çarpanı, geliştirme maliyeti), EquipmentInstanceData (benzersiz örnek kimliği, seviye, takan kahraman), EquipmentService (Equip/Unequip/değiştirme/TryUpgrade, `busy` korumalı, TrySpendAll). Takan kahraman parçanın üstünde saklanır: bir örnek aynı anda iki kahramanda olamaz. 6 yuva (Silah, Kask, Zırh, Eldiven, Bot, Aksesuar), 12 parça (yuva başına 2; R/SR/SSR/UR). Kahraman istatistik ve gücü `HeroManager.GetStats/GetPower` ile ekipmanı içerir (PlayerPower'a yansır). Hero detayında 6 yuva; yuvaya basınca ekipman görünümü: aday listesi, istatistik/güç karşılaştırması, Tak/Çıkar/Geliştir. Başlangıç parçaları `starterEquipmentReceived` ile bir kez verilir (boş DB bayrağı tüketmez).
XP kitabı düzeltmesi: en az israf için "tam sığan en büyük kitap", sığan yoksa en küçük; MaxUsable yalnız tam sığan kitap kadar (hiçbiri sığmazsa tek son kitap); azami seviye/dolu çubukta kitap harcanmaz.

## Açık / bilinen sınırlar
1. Ekipman ikonları geçici (nadirlik renkli harf, `_PH`). Ekipman başka kahramanda takılıysa önce o kahramanın ekranından çıkarılmalı. Ekipmanın savaş/yetenek etkisi yok (savaş fazı sonrası).
2. Ekipman kaynağı (ganimet/mağaza/üretim) yok; yalnız başlangıç parçaları ve `Grant`.
3. Envanterdeki "Ekipman" kategorisi hâlâ yalnız veri (`_PH`), ekipman sistemine bağlı değil.
4. Gerçek cihaz FPS/RAM ölçülmedi; EN dilde ekipman ekranı elle görülmedi; commit yerel, push kullanıcı komutuyla.

Kurallar: test silerek/gevşeterek geçirme; doğrulanmayanı "tamamlandı" yazma; eski DEADZONE projesine dokunma; gerçek ödeme/sunucu/mağaza yalnız onayla; 3 GB bütçe.
