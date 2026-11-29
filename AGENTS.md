# DEADZONE geliştirme kuralları

- Oturum başında CLAUDE.md, NEXT_TASK.md, TASK_STATUS.md ve DEVELOPMENT_LOG.md'nin son kaydını oku. İncelemeyi görev kapsamıyla sınırla.
- Unity 6000.6.10f1, URP, uGUI/TMP ve yeni Input System mimarisini koru. Kod ve kimlikler İngilizce, dokümanlar Türkçe, UI metinleri Loc üzerinden TR/EN.
- Statik veriyi ScriptableObject, oyuncu ilerlemesini sürümlü PlayerData içinde tut. Kaynak ödemelerinde ResourceWallet kullan. Kalıcı kimlikleri ve eski kayıtları koru.
- Mevcut sahne ve prefabları hedefli güncelle. Editor araçları yeniden çalıştırıldığında kopya üretmesin.
- Mobilde tüm indirilen içerik dahil kurulu toplam için 5 GB (5.000.000.000 bayt) tavanını koru. Plan 4,5 GB, rezerv 0,5 GB. İlk indirme hedefi 300–500 MB (00_DASHBOARD.md, PERFORMANCE_BUDGET.md). Testleri silme veya gevşetme. Derleme, Unity testleri ve cihaz ölçümlerini ayrı raporla.
- Git geçmişini koru. Push, gerçek ödeme ve harici yayın için kullanıcı onayı gerekir. Görev durumunu güncelle ve sonraki faza kullanıcı isteğiyle geç.

## Tam otonom geliştirme modu (KALICI)
- Kullanıcıya teknik soru sorma, numaralı seçenek sunma, rutin kararlarda onay bekleme; en uygun çözümü kendin uygula.
- Kod yaz, derle, test et, hataları kendin düzelt; yöntem çalışmazsa alternatif dene. Geri döndürülebilir kararları bağımsız al.
- Çözülemeyen engelleri BUG_TRACKER.md'ye yaz ve bağımsız görevlere devam et.
- Tamamlanan görevlerden sonra yerel Git commit; Obsidian/proje belgelerini güncel tut.
- NEXT_TASK.md ve ROADMAP.md sırasıyla sıradaki göreve otomatik geç; aşama sonunda devam komutu bekleme.
- Testleri silme/gevşetme; çalışan sistemi, kullanıcı dosyalarını ve Git geçmişini koru; 5 GB sınırı korunur.
- Ücretli satın alma, yayınlama, push, force push ve geri döndürülemez işlemleri kendiliğinden yapma; atla ve devam et.
- Kota veya zorunlu güvenlik izni engellemedikçe devam et. Gereksiz konuşma yok.

## Token optimizasyonu (KALICI)
- Yalnızca ilgili dosyaları oku; büyük dosyaları baştan sona okuma (offset/limit, grep kullan).
- Terminal çıktılarını sınırla (head/tail/grep); aynı dosyaları tekrar inceleme.
- Çalışan kodu yeniden yazma; görev başına minimum gerekli değişikliği yap.
- Gereksiz düşünme ve açıklamadan kaçın; kullanıcıya soru sormadan geliştirmeye devam et.
- Test kalitesinden ödün verme.

## Windows oynanabilir test sürümü (KALICI)
- Windows x64 development build: Builds/Windows/Playtest/DEADZONE.exe (Bootstrap sahnesinden başlar, 540x960 portre pencere). Araç: Tools > DEADZONE > Build Windows Playtest veya `build_windows.ps1` (Unity kapalıyken).
- Her başarılı ana geliştirme aşamasından sonra test build'i otomatik güncellenir; build önce _Staging'e alınır, başarısızsa önceki çalışan sürüm korunur.
- Masaüstünde `DEADZONE - PLAY` kısayolu bulunur (exe ikonu). Uygulama ikonu: Assets/_Game/Art/UI/AppIcon_PH.png (logo gelince değiştirilir).
- Kayıt dosyaları kullanıcı profilinde (persistentDataPath) durur; build güncellemesi ilerlemeyi silmez. Build klasörü GitHub'a yüklenmez (.gitignore: /Builds/).
- Güncel sürüm HUD/ekranda küçük etiketle gösterilir (VersionOverlay, Application.version = ProjectSettings bundleVersion). Aşama bitince bundleVersion güncellenir.
- 5 GB sınırı (PERFORMANCE_BUDGET.md) korunur; build boyutu raporlanır.


## devamm — kalıcı otonom komut (KALICI)
- `devamm` / `/devamm`: yeni görev istemeden `.claude/skills/devamm/SKILL.md` döngüsünü uygula. Görevler `00_DASHBOARD.md` "devamm görev kuyruğu"ndan (yalnız `onay: evet`), seçim/kilit/sınır `Tools/devamm.ps1`.
- Birden fazla ajan: başlamadan `Tools/devamm.ps1 -Mode Begin -Owner <ad>`; kilit başkasındaysa (çıkış 4) dosyaya dokunma ve dur.
- Rapor `AUTONOMOUS_SESSION_REPORT.md`; push, ücretli işlem, yayın ve onaysız tasarım yok.

## AI altyapısı (KALICI — ayrıntı: AI_TOOLCHAIN.md)
- Sembol tabanlı arama için Serena, güncel doküman için Context7, Unity becerileri için Unity Agent Plugin, sahne/prefab için Unity MCP (Editor açıkken). Aynı dosyayı tekrar okuma; kök neden araştır. OmniRoute ve güvenlik ayarlarına dokunma.
