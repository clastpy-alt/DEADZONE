# DEADZONE geliştirme kuralları

- Oturum başında CLAUDE.md, NEXT_TASK.md, TASK_STATUS.md ve DEVELOPMENT_LOG.md'nin son kaydını oku. İncelemeyi görev kapsamıyla sınırla.
- Unity 6000.6.10f1, URP, uGUI/TMP ve yeni Input System mimarisini koru. Kod ve kimlikler İngilizce, dokümanlar Türkçe, UI metinleri Loc üzerinden TR/EN.
- Statik veriyi ScriptableObject, oyuncu ilerlemesini sürümlü PlayerData içinde tut. Kaynak ödemelerinde ResourceWallet kullan. Kalıcı kimlikleri ve eski kayıtları koru.
- Mevcut sahne ve prefabları hedefli güncelle. Editor araçları yeniden çalıştırıldığında kopya üretmesin.
- 3 GB toplam oyun bütçesini koru. Testleri silme veya gevşetme. Derleme, Unity testleri ve cihaz ölçümlerini ayrı raporla.
- Git geçmişini koru. Push, gerçek ödeme ve harici yayın için kullanıcı onayı gerekir. Görev durumunu güncelle ve sonraki faza kullanıcı isteğiyle geç.

## Tam otonom geliştirme modu (KALICI)
- Kullanıcıya teknik soru sorma, numaralı seçenek sunma, rutin kararlarda onay bekleme; en uygun çözümü kendin uygula.
- Kod yaz, derle, test et, hataları kendin düzelt; yöntem çalışmazsa alternatif dene. Geri döndürülebilir kararları bağımsız al.
- Çözülemeyen engelleri BUG_TRACKER.md'ye yaz ve bağımsız görevlere devam et.
- Tamamlanan görevlerden sonra yerel Git commit; Obsidian/proje belgelerini güncel tut.
- NEXT_TASK.md ve ROADMAP.md sırasıyla sıradaki göreve otomatik geç; aşama sonunda devam komutu bekleme.
- Testleri silme/gevşetme; çalışan sistemi, kullanıcı dosyalarını ve Git geçmişini koru; 3 GB sınırı korunur.
- Ücretli satın alma, yayınlama, push, force push ve geri döndürülemez işlemleri kendiliğinden yapma; atla ve devam et.
- Kota veya zorunlu güvenlik izni engellemedikçe devam et. Gereksiz konuşma yok.

## Token optimizasyonu (KALICI)
- Yalnızca ilgili dosyaları oku; büyük dosyaları baştan sona okuma (offset/limit, grep kullan).
- Terminal çıktılarını sınırla (head/tail/grep); aynı dosyaları tekrar inceleme.
- Çalışan kodu yeniden yazma; görev başına minimum gerekli değişikliği yap.
- Gereksiz düşünme ve açıklamadan kaçın; kullanıcıya soru sormadan geliştirmeye devam et.
- Test kalitesinden ödün verme.
