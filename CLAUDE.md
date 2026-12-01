# DEADZONE: LAST EMPIRE — Proje Kuralları (kısa)

Unity 6 LTS · URP · C# · uGUI/TMP · yeni Input System · Portrait 1080x1920 · İzometrik 3D kamera.
Bu proje eski DEADZONE projesinden BAĞIMSIZDIR; eski dosyalar kullanılmaz/değiştirilmez.

## Her oturumda
1. Bu dosyayı, NEXT_TASK.md'yi (sıradaki görev), TASK_STATUS.md'yi ve DEVELOPMENT_LOG.md'nin son oturumunu oku. Projeyi baştan analiz etme.
2. Tam kapsam için MASTER_PROMPT.md (V3.0).

## Kurallar
- Kod/sınıf/değişken adları İngilizce; raporlar ve dokümanlar Türkçe.
- Tek GameManager yok. Küçük, bağımsız modüller; gereksiz soyutlama yok.
- Sabit oyun verisi (ScriptableObject) ile oyuncu verisi (PlayerData/JSON) ayrı tutulur.
- Kaynaklar yalnızca ResourceWallet üzerinden değişir (negatif bakiye ve geçersiz miktar engelli).
- Girdi yalnızca yeni Input System (UnityEngine.InputSystem). Eski `Input.*` kullanılmaz.
- Tüm UI metinleri Loc.T(key) ile (TR/EN). Sabit metin yazma.
- Çalışmayan özellik butonu KİLİTLİ görünür (FeatureRouter.IsAvailable).
- Placeholder geometri/ikonlar isimde "_PH" veya "[PLACEHOLDER]" ile işaretlenir.
- Editor araçları (Tools > DEADZONE) tekrar çalıştırılınca kopya üretmemeli; mevcut sahne/prefab korunur.
- Testler silinerek/devre dışı bırakılarak "geçirilmez". Test edilmemiş kod "başarılı" raporlanmaz.
- Gerçek ödeme, canlı sunucu, mağaza yayını: yalnızca kullanıcı onayıyla.
- Gizli anahtar istemci koduna yazılmaz. Proje dışı dosyalara erişilmez.
- **Dosya Bütünlüğü:** Dosya yazma işlemlerinde `1\t1\t1\t` gibi satır numarası önekleri EKLEME. Yalnızca temiz dosya içeriğini yaz.

## Klasörler
Assets/_Game/{Scripts,Scenes,Prefabs,Art,ScriptableObjects,Resources,Tests}
Namespace: Deadzone.Core, .Data, .SaveSystem, .Economy, .Buildings, .UI, .EditorTools

## Performans ve görsel kalite (KALICI — PERFORMANCE_BUDGET.md, ART_DIRECTION.md)
- Bütçe: toplam 5 GB (5.000 MB: doku/materyal 1350, 3D model 900, animasyon+sinematik 450, harita/sahne/ortam 500, müzik/efekt/seslendirme 450, arayüz+yazı tipi+görsel efekt 300, motor+kod+platform 250, cihazda tutulan oyun verisi/önbellek 300, gelecek güncellemeler 500 MB). Planlanan kullanım 4,5 GB, rezerv 0,5 GB. İlk indirme 300–500 MB hedefidir. Tavan 5.000.000.000 bayttır ve cihazda kurulu oyun ile tüm indirilen içeriği kapsar (karar: 00_DASHBOARD.md).
- Android öncelikli, min 4 GB RAM; hedef 30 FPS (düşük) / 60 FPS (yüksek). Sıkıştırma, LOD, instancing, batching, atlas, havuzlama; Addressables'a hazır yapı.
- Hedefler gerçek cihaz/Android build ölçümüyle doğrulanır. Ölçülmemiş sonuç ASLA başarılı raporlanmaz; editör ölçümü cihaz ölçümü değildir.
- Yazılım kurma / ücretli hizmet satın alma: yalnız kullanıcı izniyle. Harici varlıklar lisansıyla ASSET_REGISTER.md'ye işlenir.
- Yeni görsel işlerde bina kimliği, seviye, kayıt, collider ve seçim bozulmaz; mevcut çalışan sistem bozulmaz.

## Token ve kullanım verimliliği (KALICI)
- Yalnızca mevcut görevle ilgili dosyaları incele; bütün projeyi gereksiz yere tarama.
- Çalışan kodu yeniden yazma; mevcut kodda hedefli değişiklik yap (Edit/str_replace).
- Dosya içeriklerini sohbette tekrar gösterme. Uzun açıklama ve gereksiz planlamadan kaçın.
- Mümkün olduğunda terminal, Unity batch mode ve log dosyalarını kullan; bilgisayar kontrolü/ekran görüntüsünü yalnız görsel doğrulama için kullan.
- Gereksiz paralel ajan oluşturma.
- Testleri mantıksal görev gruplarından sonra çalıştır; testlerden ve kod kalitesinden ödün verme.
- DEVELOPMENT_LOG.md ve NEXT_TASK.md kısa ve güncel tutulur.
- Her görev sonunda en fazla 200 kelimelik sonuç raporu ver.
- 5 GB toplam oyun boyutu sınırı korunur.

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
- Kullanıcı yalnız `devamm` veya `/devamm` yazarsa yeni görev tarifi isteme: `devamm` becerisini (`.claude/skills/devamm/SKILL.md`) çalıştır. `devamm dry-run` yalnız seçim + güvenlik denetimi yapar.
- Görev kaynağı: `00_DASHBOARD.md` → "devamm görev kuyruğu" (`[ ] [/] [x] [!] [?]`, P0–P4, `onay: evet`). Yalnız onaylı işler geliştirilir; tasarım önerileri `[?]` olarak eklenir.
- Yardımcı: `Tools/devamm.ps1` (seçim, proje kilidi `.devamm/`, oturum sınırı 16 sa / 40 görev, kaynak kontrolü). Başlatıcı: `devamm.cmd`. Rapor: `AUTONOMOUS_SESSION_REPORT.md`.
- Görev bitince sormadan sıradakine geç; engelde `[!]` + BUG_TRACKER ve bağımsız işe geç. İzin sistemi, push koruması (Bash+PowerShell kancası) ve onay istemleri asla atlatılmaz.

## AI altyapısı (KALICI — ayrıntı: AI_TOOLCHAIN.md)
- C# kod arama/düzenleme için önce Serena (sembol tabanlı), güncel API için Context7, Unity yöntemleri için `/unity:using-unity`, sahne/prefab için Unity MCP (yalnız Editor açıkken; Editor açıkken batch test/build çalışmaz).
- `.claude/` altındaki beceriler/ajanlar yalnız gerektiğinde; paralel ajan açma. Hook koruması `git push`/force komutlarını reddeder.
- OmniRoute/deadzone model yönlendirmesine, güvenlik izinlerine ve API anahtarlarına dokunma. Harici repolar: EXTERNAL_REFERENCES.md (ilgili aşamada, onayla).
