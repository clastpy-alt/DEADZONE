# ENVIRONMENTS — ortamlar, sır yönetimi ve kalite kapısı (01.6 / 01.7)

Güncelleme: **2026-11-28** · Durum: tasarım ve araçlar hazır, gerçek ortam ve imzalama anahtarları YOK (sunucu kararı `08.01`, mağaza hesapları `10.3` bekliyor).

## 1. Üç ortam

| Ortam | Amaç | Veri | Sunucu | Mağaza | Sır |
| --- | --- | --- | --- | --- | --- |
| **dev** | Günlük geliştirme | Yerel, atılabilir | Yerel Docker (karar sonrası) veya sahte sağlayıcı | `mock` (sahte ödeme sağlayıcı) | Yalnız örnek anahtar, sır değil |
| **test** | Kabul testi, kapalı beta provası | Ayrı veri tabanı, tohumlu dünya, test hesapları | Küçük ayrı sunucu | `sandbox` (mağaza test ortamı) | Sır deposunda |
| **live** | Oyuncular | Canlı veri tabanı, yedekli | Ayrı sunucu ve anahtarlar | `live` | Yalnız sır deposunda, geliştirici dizüstünde varsayılan olarak yok |

Kurallar: Ortamlar veri tabanı, anahtar ve alan adı bakımından ayrıdır. Canlıya test verisi taşınmaz. İstemci hangi ortama bağlandığını derleme ayarından alır; canlı derlemede `mock` mağaza ve yerel sunucu adresi açılamaz. Ortam adı `Application` sürüm etiketinde görünür (VersionOverlay genişletilir, `08.02` ile).

Şablonlar: `env/dev.example.env`, `env/test.example.env`, `env/live.example.env` (yalnız örnek değerler). Gerçek dosyalar `env/<ortam>.local.env` adıyla tutulur ve `.gitignore` tarafından yok sayılır.

## 2. Sır yönetimi

1. **İstemci koduna ve repoya sır yazılmaz.** Sunucu anahtarı, mağaza makbuz anahtarı, imzalama parolası, servis hesabı JSON'u, analitik sırrı istemcide bulunmaz (CLAUDE.md kuralı).
2. Saklama yeri: geliştirme için işletim sistemi kimlik deposu veya parola yöneticisi; test/canlı için CI sır deposu veya sunucudaki ortam değişkenleri. Repo yalnız `*.example.env` taşır.
3. `.gitignore` şunları engeller: `*.keystore`, `*.jks`, `*.p12`, `*.pem`, `*.pfx`, `.env`, `.env.*`, `google-services.json`, `GoogleService-Info.plist`, `service-account*.json`, `Reports/`, `Builds/`, `Logs/`.
4. `RepoHygieneTests` her EditMode koşusunda izlenen metin dosyalarında yaygın anahtar kalıplarını (bulut anahtarı, özel anahtar başlığı, taşıyıcı jetonu) arar ve `.gitignore` kapsamını denetler. Bulunursa test kırmızıdır.
5. Sır sızarsa: anahtarı **hemen iptal et ve yenile**, geçmişi temizlemek yetmez. Olayı `BUG_TRACKER.md` içine yaz (anahtarın kendisini yazma).

## 3. Android/iOS imzalama (10.3.2 ön hazırlık)

- Android yükleme anahtarı (`keystore`) repodan **dışarıda**, şifreli yedeklenir; yolu `DEADZONE_KEYSTORE_PATH` ile verilir. Mağaza uygulama imzalama hizmeti kullanılırsa yükleme anahtarı kaybolursa sıfırlanabilir; yine de iki ayrı güvenli yedek tutulur.
- iOS sertifika ve sağlama profili yalnız macOS anahtar zincirinde durur; repoya girmez.
- İmzalı derleme yalnız CI veya yetkili makinede alınır; geliştirme derlemeleri ayrı bir yerel anahtarla imzalanır.
- Yazılım kurulumu (Android Build Support, SDK/NDK/JDK, Xcode) kullanıcı izni ister (`BUG_TRACKER.md` `TOOL-006`).

## 4. Kalite kapısı: `Tools/qa_all.ps1`

```powershell
pwsh -File Tools/qa_all.ps1 -Clean        # son commit'in temiz kopyası: derleme + EditMode + PlayMode
pwsh -File Tools/qa_all.ps1 -SkipPlayMode # yalnız EditMode
```

- `-Clean` son commit'i geçici klasöre klonlar. **Commit edilmemiş değişiklikler dahil değildir**, bu yüzden "bende çalışıyor" hatalarını (commit'e girmemiş dosyaya bağımlılık) yakalar.
- Her adım **PASS / FAIL / BLOCKED**. BLOCKED: Unity sürümü bulunamadı, Editor projeyi açık tutuyor, zaman aşımı, sonuç dosyası yok.
- Çıktı: `Reports/qa/<zaman>/summary.md`, `summary.json`, `editmode.xml`, `playmode.xml`, Unity günlükleri. `Reports/` repoya girmez; sürüm adayında bu klasör arşivlenir.
- Çıkış kodu 0 yalnızca her adım PASS ise.
- Merge öncesi kontrol listesi: (1) `qa_all.ps1 -Clean` PASS, (2) `RepoHygieneTests` yeşil, (3) ilgili belgeler güncel, (4) 5 GB bütçesi değişmedi.
- Uzak CI (game-ci, GitHub Actions) ayrı onay ister; script aynı komutları yerelde çalıştırır ve CI'ya taşınabilir.

## 5. Yedekten yeni ortam kurma provası

1. `git clone <depo> temiz-klasor` (veya `qa_all.ps1 -Clean` bunu yapar).
2. Unity `ProjectVersion.txt` sürümünü kur (Hub). Android/iOS modülleri yalnız mobil derlemede gerekir.
3. `env/dev.example.env` dosyasını `env/dev.local.env` olarak kopyala.
4. `qa_all.ps1 -Clean` ile derleme ve testleri doğrula.
5. Kayıt dosyaları yedeği: oyuncu kaydı `persistentDataPath/saves` altında; yeni makinede kopyalanır (sürümlü, göç testli).
Prova sonucu tarih ve süreyle `DEVELOPMENT_LOG.md` içine yazılır.

Obsidian: [[00_DASHBOARD]] · [[SERVER_DECISION]] · [[PERFORMANCE_BUDGET]] · [[AI_TOOLCHAIN]] · [[BUG_TRACKER]]
