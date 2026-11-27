# DEADZONE geliştirme kuralları

- Oturum başında CLAUDE.md, NEXT_TASK.md, TASK_STATUS.md ve DEVELOPMENT_LOG.md'nin son kaydını oku. İncelemeyi görev kapsamıyla sınırla.
- Unity 6000.6.10f1, URP, uGUI/TMP ve yeni Input System mimarisini koru. Kod ve kimlikler İngilizce, dokümanlar Türkçe, UI metinleri Loc üzerinden TR/EN.
- Statik veriyi ScriptableObject, oyuncu ilerlemesini sürümlü PlayerData içinde tut. Kaynak ödemelerinde ResourceWallet kullan. Kalıcı kimlikleri ve eski kayıtları koru.
- Mevcut sahne ve prefabları hedefli güncelle. Editor araçları yeniden çalıştırıldığında kopya üretmesin.
- 3 GB toplam oyun bütçesini koru. Testleri silme veya gevşetme. Derleme, Unity testleri ve cihaz ölçümlerini ayrı raporla.
- Git geçmişini koru. Push, gerçek ödeme ve harici yayın için kullanıcı onayı gerekir. Görev durumunu güncelle ve sonraki faza kullanıcı isteğiyle geç.
