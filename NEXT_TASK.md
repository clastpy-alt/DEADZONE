# NEXT_TASK — Sıradaki görev

Güncelleme: 2026-11-26 · Faz: PHASE 03.2 TAMAMLANDI (v0.3.2, yerel commit; GitHub'a push YAPILMADI) · **PHASE 03.3'e kullanıcı komutu olmadan GEÇİLMEZ.**

Yeni oturumda sırayla oku: CLAUDE.md → bu dosya → TASK_STATUS.md. Projeyi baştan analiz etme.

## Durum (ölçüldü)
Derleme 0 hata; EditMode 185/185; PlayMode 25/25 (+1 açık QA ekran görüntüsü testi, Explicit/çalıştırılmadı). Save sürümü 4 (v3→v4 göçü testli).

## PHASE 03.2 özeti
Envanter (`Scripts/Inventory`): ItemDefinition/ItemDatabase (SO), InventoryItemData, InventoryService (Add/TryRemove/CanUse/TryUse, `busy` korumalı, işlem başarısızsa eşya iade). 22 eşya verisi; kullanılabilir olanlar: 1.000/5.000 kaynak paketleri (ResourceWallet), 100/500/1.000 XP kitapları (kahraman XP), 1/5/15/60 dk inşaat hızlandırma (mevcut inşaat kuyruğu). Heroes "Eğit" butonu artık gerçek XP kitabı kullanır. Envanter butonu açık: kategori filtresi, kart ızgarası, detay, hedef seçici, çoklu kullanım (-/+/MAKS), nadirlik renkleri. Başlangıç eşyaları `starterItemsReceived` bayrağıyla yalnız bir kez verilir (boş veritabanı bayrağı tüketmez).

## Açık / bilinen sınırlar
1. Araştırma/asker eğitimi hızlandırma, ekipman, kahraman parçaları ve özel eşyalar yalnız veri (`_PH`); kullanılamaz görünür. İlgili sistemler gelince etkinleştirilecek.
2. XP kitabında son kitap fazla XP'yi boşa harcayabilir (kaynak paketi ve hızlandırmada israf yok).
3. Eşya ikonları geçici; tost mesajları ve yer tutucu eşyanın detay ekranı elle görülmedi (testle kapsanıyor). EN dilde envanter elle görülmedi.
4. Gerçek cihaz FPS/RAM ölçülmedi; commit yerel; push kullanıcı komutuyla.

Kurallar: test silerek/gevşeterek geçirme; doğrulanmayanı "tamamlandı" yazma; eski DEADZONE projesine dokunma; gerçek ödeme/sunucu/mağaza yalnız onayla; 3 GB bütçe.
