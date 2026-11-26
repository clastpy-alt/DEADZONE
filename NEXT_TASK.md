# NEXT_TASK — Sıradaki görev

Güncelleme: 2026-11-26 · Faz: PHASE 03.1 TAMAMLANDI (v0.3.1, yerel commit; GitHub'a push YAPILMADI) · **PHASE 03.2'ye kullanıcı komutu olmadan GEÇİLMEZ.**

Yeni oturumda sırayla oku: CLAUDE.md → bu dosya → TASK_STATUS.md. Projeyi baştan analiz etme.

## Durum (ölçüldü)
Derleme 0 hata; EditMode 162/162; PlayMode 19/19 (+1 açık QA ekran görüntüsü testi, Explicit); Validate Heroes: 3 kahraman temiz. Save sürümü 3 (v2→v3 göçü testli).

## PHASE 03.1 özeti
Kahraman altyapısı (`Scripts/Heroes`): HeroDefinition/HeroDatabase (SO), HeroInstanceData, HeroRules (formüller), HeroManager (IPowerSource, Eğit/Seviye Yükselt, çift işlem korumalı). Marcus (R), Raven (SR), Viktor (SSR). Kahramanlar butonu açık; liste + detay + XP çubuğu (HeroesPanel).

## Açık / bilinen sınırlar
1. "Eğit" GEÇİCİ XP kaynağıdır (savaş/görev XP'si gelince değişecek). Yıldız yükseltme ve yeteneklerin savaşta kullanımı yok; yalnızca veri altyapısı var.
2. Portreler geçici (renk bloğu + baş harf). Detay ekranında yetenek/maliyet arası kozmetik boşluk.
3. Gerçek cihaz FPS/RAM ölçülmedi; ışık bake yapılmadı; EN dilde kahraman ekranı elle görülmedi.
4. Commit yerel; push kullanıcı komutuyla.

Kurallar: test silerek/gevşeterek geçirme; doğrulanmayanı "tamamlandı" yazma; eski DEADZONE projesine dokunma; gerçek ödeme/sunucu/mağaza yalnız onayla; 3 GB bütçe.
