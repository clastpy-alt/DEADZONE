---
name: devamm
description: DEADZONE kalıcı otonom geliştirme döngüsü. Kullanıcı "devamm" veya "/devamm" yazdığında (yeni görev açıklaması istemeden) 00_DASHBOARD.md görev kuyruğundan en yüksek öncelikli onaylı görevi seçer, uygular, test eder, checkpoint alır ve sıradakine geçer. Argüman "dry-run" ise yalnız seçimi ve güvenlik denetimlerini gösterir.
---

# devamm — DEADZONE otonom geliştirme döngüsü

Kullanıcı bilgisayar başında olmayabilir. Yeni görev tarifi isteme, rutin işler için onay sorma, her görevden sonra "devam edeyim mi" deme. Güvenlik/izin sistemini asla atlatma; izin isteyen bir eylem reddedilirse onu engel olarak kaydet ve bağımsız işe geç.

## 0. Başlangıç (her çağrıda)
1. `CLAUDE.md`, `AGENTS.md`, `NEXT_TASK.md`, `TASK_STATUS.md` ilk bölümü, `DEVELOPMENT_LOG.md` son kaydı. Projeyi baştan tarama.
2. Argüman `dry-run` ise: `pwsh -NoProfile -File Tools/devamm.ps1` çalıştır, çıktıyı kısa Türkçe özetle ve DUR. Dosya değiştirme.
3. Oturum ve kilit: `pwsh -NoProfile -File Tools/devamm.ps1 -Mode Begin -Owner <oturum-adı>` (oturum adı: `devamm-YYYYMMDD-HHMM`, bir kez seç, tüm oturumda aynısını kullan). Çıkış 4 = başka ajan çalışıyor → hiçbir dosyaya dokunmadan dur ve bildir. Çıkış 5 = sınır doldu → §6.
4. `AUTONOMOUS_SESSION_REPORT.md` yoksa şablondan oluştur, varsa yeni oturum başlığı ekle (başlangıç zamanı, oturum adı).

## 1. Görev seçimi
- `pwsh -NoProfile -File Tools/devamm.ps1 -Mode Select` → JSON. Seçim kuralı betikte: `[/]` önce, sonra P0→P4, sonra dashboard sırası; `[x] [!] [?]`, `onay: evet` olmayanlar ve bağımlılığı `[x]` olmayanlar atlanır.
- Seçimi `NEXT_TASK.md` ile karşılaştır. Çelişki varsa kullanıcının son açık sırası (NEXT_TASK) geçerlidir; kuyruğu buna göre düzelt.
- Bağımlılık eksikse önce bağımlılık görevini yap (onaylıysa).
- P0 bulgusu (derleme hatası, veri kaybı, ekonomi açığı, kayıt hatası, açılış engeli) her şeyin önüne geçer: kuyruğa P0 satırı olarak ekle ve önce onu yap.
- YALNIZ onaylı işleri geliştir. Tasarım önerisi, yeni mekanik fikri veya ürün kararı gerektiren şey → kuyruğa `[?]` satırı ekle, geliştirme.
- Uygun görev yoksa → §6 güvenli dur.

## 2. Döngü: SELECT → ANALYZE → IMPLEMENT → COMPILE → TEST → FIX → VERIFY → CHECKPOINT → UPDATE → NEXT
- Başlarken satırı `[/]` yap: `-Mode SetStatus -Id DZ-xxx -Status /`.
- ANALYZE: yalnız ilgili dosyalar; C# için Serena sembol araması; büyük dosya/logda offset/grep; Context7 yalnız API belirsizse.
- IMPLEMENT: hedefli Edit; çalışan kodu yeniden yazma; kimlik/kayıt/collider/seçim/Marcus/Zombie Walker modellerini bozma; kalıcı veri değişirse save alanı + migration + Sanitize + sürüm testleri.
- COMPILE/TEST: Unity kapalıyken `pwsh -NoProfile -File Tools/_run_em_local.ps1 -Platform EditMode -Filter "<sınıflar>"` (hedefli); UI/sahne işi → `-Platform PlayMode -Filter ...`. Aşama sonunda tam EditMode + PlayMode; commit sonrası temiz klon `Tools/qa_quick.ps1`.
- FIX: başarısız testin kök nedenini bul. Testi silme/gevşetme/atlama. Test koşulmadıysa "başarılı" deme.
- VERIFY: UI işinde gerçek PlayMode ekran görüntüsü üret ve gözle incele.
- CHECKPOINT: yalnız görevin dosyalarıyla yerel commit (kullanıcının commit dışı işleri, editör ayarları, MCP paketi, lisansı belirsiz varlıklar hariç). Commit sonrası `Tools/qa_quick.ps1 -Platform EditMode` ile temiz klonda derlendiğini doğrula. **Push yok.**
- UPDATE: satırı `[x]` + commit hash (`-Mode SetStatus -Id DZ-xxx -Status x -Commit <hash>`), test sonucunu satıra yaz; §5 dosyalarını güncelle; `-Mode Tick -Owner <ad>` (çıkış 5 → §6).
- NEXT: kullanıcıya sormadan §1'e dön.

## 3. Kaynak kuralları (Ryzen 5 5600X, RX 580 4 GB, 16 GB RAM, Windows 11)
- Ağır işten önce `pwsh -NoProfile -File Tools/devamm.ps1 -Mode Resources`. `UnityBatchAllowed` false → yalnız kod/belge işleri.
- Aynı anda tek Unity (Editor veya batch). Unity/Blender/Unreal ağır işleri eşzamanlı değil. Açık bir Editor'ü veya kullanıcı programını kapatma.
- Windows build yalnız `BuildAllowed` true iken ve büyük aşama sonunda: `powershell -ExecutionPolicy Bypass -File build_windows.ps1` (heavy_operation_guard + staging; başarısızsa önceki build korunur). Build doğrulaması `-deadzone-smoke` (oyuncu kaydına dokunmaz) veya salt-okur `-perfprobe`.
- Güç/uyku ayarlarını değiştirme. 5 GB kurulu oyun tavanını koru.

## 4. Hata kurtarma
Bilinen: `claude-sonnet-5 temporarily unavailable`, `Permission classifier timed out`, `Auto mode's check had no usable answer`, `Context limit reached`, `UnityMCP ECONNREFUSED`, 429/kota.
1. Nedeni belirle. 2. En fazla 2 güvenli yeniden deneme (aynı komutu döngüde tekrarlama). 3. Alternatif: Bash↔PowerShell, Serena↔Grep/Read, UnityMCP yerine batch (`_run_em_local.ps1`/`qa_quick.ps1`). 4. Çözülmezse `BUG_TRACKER.md`'ye yaz, satırı `[!]` yap (tamamlandı DEME) ve bağımsız göreve geç. 5. 429/kota bitti → checkpoint al, raporu yaz, §6. Model yönlendirmesi OmniRoute `deadzone-dev` yapılandırmasındadır; ona, izinlere ve API anahtarlarına dokunma.
- Bağlam dolmadan: görevi `NEXT_TASK.md` + rapora eksiksiz yaz, sonra sıkıştırmaya izin ver; devam ederken önce bu dosyaları oku.

## 5. Proje hafızası (her görev sonunda, kısa)
`00_DASHBOARD.md` (kuyruk satırı), `NEXT_TASK.md`, `TASK_STATUS.md`, `DEVELOPMENT_LOG.md`, `BUG_TRACKER.md`; ilgiliyse `ROADMAP.md`, `TEST_PLAN.md`, `ECONOMY_BALANCE.md`, `ASSET_REGISTER.md`, `PERFORMANCE_REPORT.md`. Belgeleri Edit ile yaz (satır numarası öneki yapıştırma — RepoHygieneTests yakalar). `AUTONOMOUS_SESSION_REPORT.md`: tamamlanan görevler, özellikler, düzeltilen hatalar, önemli dosyalar, testler (geçen/başarısız, gerçek sayılar), build durumu, commitler, engeller, sıradaki görev, durma nedeni.

## 6. Güvenli dur
Koşullar: uygun görev yok · oturum sınırı (16 saat / 40 görev, `devamm.ps1`) · tüm görevler engelli · kota bitti · kilit başka ajanda.
Yap: çalışan işi commit'le (yarım ise satır `[/]` kalır ve NEXT_TASK'a nerede kalındığı yazılır), raporu tamamla, `-Mode End -Owner <ad> -Reason "<neden>"`, kullanıcıya ≤200 kelime Türkçe özet.

## Asla
GitHub push (yalnız açık kullanıcı izniyle) · ücretli işlem/satın alma · yayın/canlı dağıtım · lisanssız varlık · API anahtarı paylaşımı · izin sistemini/korumaları kapatma · otomatik "Yes"/onay tıklama · `--dangerously-skip-permissions` · `git reset --hard`, `git clean -f`, force · kullanıcı kaydını/son çalışan build'i silme · onaylanmamış tasarımı geliştirme.
