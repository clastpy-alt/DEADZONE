# AI_TOOLCHAIN — yapay zekâ geliştirme altyapısı (2026-11-27)

Kural: yalnız resmî kurulum yöntemleri kullanıldı; ücretli hizmet yok; API anahtarı yok; güvenlik izinleri genişletilmedi; OmniRoute/deadzone model yönlendirmesi, Obsidian, DEADZONE AI START ve Windows Playtest sistemi DEĞİŞTİRİLMEDİ.

| Araç | Sürüm | Durum | Kullanım amacı |
|---|---|---|---|
| uv (Astral) | 0.13.10 (winget `astral-sh.uv`) | kuruldu | Serena ve Unity MCP sunucusunun ön koşulu |
| PowerShell 7 | 7.7.0 (winget `Microsoft.PowerShell`) | kuruldu | Serena C# dil sunucusu Windows ön koşulu |
| Serena MCP | 2.1.0 (`uv tool install -p 3.13 serena-agent`) | **Bağlı** (`claude mcp list` ✔, `serena project health-check` geçti) | C# sembol arama (`find_symbol`, `find_referencing_symbols`), hedefli kod düzenleme. Proje: `.serena/project.yml` (dil: csharp, Roslyn), MCP kaydı yerel kapsamda: `serena start-mcp-server --context claude-code --project <proje>` |
| Context7 MCP | uzak HTTP `https://mcp.context7.com/mcp` | **Bağlı** (anahtarsız, düşük hız sınırı) | Güncel Unity/paket API dokümantasyonu. İsteğe bağlı ücretsiz anahtar kullanıcı hesabı gerektirir: yapılmadı |
| Unity Agent Plugin | 0.1.10-beta (`unity@unity-agent-plugin`, kullanıcı kapsamı) | kuruldu, etkin | Unity'nin resmî becerileri (`/unity:using-unity`); yalnız Markdown beceriler, hook/yürütülebilir yok (incelendi). Lisans: Unity Companion License |
| Unity MCP (CoplayDev) | paket 10.3.0 (projede yerleşik) | **Bağlı** (Editor açıkken `127.0.0.1:8080`, `claude mcp list` ✔) | Sahne/prefab/materyal/Editor doğrudan kontrolü. Lisans MIT |

## Unity MCP notları
- Sunucu yalnız Unity Editor açıkken çalışır ve yalnızca `127.0.0.1` dinler. Editor kapalıyken "Failed to connect" NORMALDİR.
- Editor açılışında otomatik başlatma etkin: `Tools > DEADZONE > AI > Enable Unity MCP Auto-Start` (kapatmak için `Disable ...`). Gizlilik/güvenlik: yerel süreçler Editor komutu gönderebilir; paylaşımlı bilgisayarda kapatın.
- ÖNEMLİ: Editor açıkken toplu (batch) Unity testleri/build çalışmaz (proje kilidi). Kod/test/build için Editor kapalı olmalı; MCP yalnız etkileşimli sahne işleri içindir.

## Claude Code yapılandırması (`.claude/`)
- `skills/`: unity-development, csharp-architecture, bug-fixing, game-design, qa-testing, build-management, mobile-optimization, project-memory.
- `agents/`: unity-engineer, qa-tester (salt okunur + Bash), build-manager, bug-hunter. Yalnızca gerektiğinde kullanılır; paralel ajan açılmaz.
- `hooks/` + `settings.json`: PreToolUse (Bash) koruması `git push`, `git reset --hard`, `git clean -f`, `--force` komutlarını reddeder; SessionStart NEXT_TASK.md başını bağlama koyar. İzin listesi genişletilmedi.
- MCP kayıtları: serena ve context7 yerel kapsamda (`~/.claude.json`), UnityMCP önceden vardı. Hostinger MCP sunucuları eskiden beri bağlanamıyor (bu görevin parçası değil, dokunulmadı).

## Verimlilik kuralları
Önce Serena sembol araması, sonra yalnız gereken dosya aralığı; güncel API için Context7; Unity uygulama yöntemleri için Unity plugin becerileri; aynı dosyayı tekrar okuma; kök neden analizi; başarısız yöntemi tekrarlama.

## Doğrulama (yapılan küçük testler)
- `serena project health-check .` → "Health check passed" (UTF-8 için `PYTHONUTF8=1` kullan; Türkçe konsolda emoji yazdırma hatası verir, sonuç geçerlidir).
- `claude mcp list` → UnityMCP ✔, serena ✔, context7 ✔.
- `claude plugin list` → unity@unity-agent-plugin ✔ enabled.
- Hook testleri: `git push` reddedildi, `git status` geçti, SessionStart çıktısı üretildi.

## Bilinen sınırlar
- Serena C# dil sunucusu Unity'ye özgü API bilgisi taşımaz (Unity DLL'leri çözümlenmemiş uyarısı normal); sembol arama proje kodu için çalışır.
- Context7 anahtarsız hız sınırlıdır.
- Serena GPL-3.0 (uygulama) / MIT (SolidLSP): yalnız geliştirme aracıdır, oyuna girmez.

## Blender MCP (2026-11-27)
`blender` MCP (mcp-for-blender, yerel kullanici yapilandirmasi, DISABLE_TELEMETRY=true, BLENDER_MCP_SAFE_MODE=1) + Blender 5.3 eklentisi kuruldu; soket testi (ping/get_scene_info) basarili. Claude Code yeniden baslatilinca gorunur. Ayrinti ve uretim hatti: ART_PRODUCTION_PIPELINE.md.

## AI Infrastructure Audit V1 (2026-11-28) — gerçek testlerle
| # | Araç | Sürüm / kurulum | Bağlantı | Sonuç | Kanıt / neden |
|---|---|---|---|---|---|
| 01 | Claude Code | 2.1.332 | model + araç çağrısı + dosya erişimi çalışıyor | **PASS** | Bu oturumda araçlar, proje dosyaları ve MCP çağrıları çalıştı |
| 02 | Codex | Codex Primary Runtime MSIX 26.1123 kurulu; `codex` CLI PATH'te YOK | doğrulanamadı | **BLOCKED** | Hesap girişi/model erişimi etkileşimli oturum ister; CLI kurulumu/giriş kullanıcı kararı |
| 03 | OmniRoute | npm global `omniroute`; `ANTHROPIC_BASE_URL` http://127.0.0.1:20128 | port açık, `/v1/models` anahtarsız 401 (yetki zorunlu) | **PASS (kısmi)** | Sunucu erişilebilir ve kimlik doğruluyor. deadzone kombinasyon içeriği, fallback ve kota yapılandırmasına DOKUNULMADI/okunmadı (kural: yönlendirme/anahtar değişmez); `DEADZONE_AI_START.bat` portu bekleyip başlatır |
| 04 | Obsidian | uygulama kurulu; vault = repo kökü (`.obsidian/`) | yerel dosya | **PASS** | `00_DASHBOARD.md`, `NEXT_TASK.md` okundu ve yazıldı; hafıza dosyaları tutarlı |
| 05 | Unity MCP | paket **10.3.0**; sunucu 127.0.0.1:8080 | Editor açılınca 18 sn'de bağlandı | **PASS** | `manage_scene` get_active/get_hierarchy, `find_gameobjects`, `read_console` çalıştı; derleme: Tundra başarılı, 0 `error CS`. Konsolda `NoSubscription` (generators.ai.unity.com): `com.unity.ai.assistant` ücretli abonelik uyarısı, projeyi etkilemez. Test sonunda Editor kapatıldı (batch testler için) |
| 06 | Serena MCP | 2.1.0 (uv tool), C# dil sunucusu aktif | bağlı | **PASS** | `find_symbol` ile `BuildingInfoPanel/MilitaryTabFor` ve `TroopService` bulundu |
| 07 | Context7 MCP | uzak HTTP, anahtarsız | bağlı | **PASS** | Unity 6000.6 `ScriptableObject.OnEnable` ve C# `Deconstruct/out` dokümanları döndü |
| 08 | Unity Agent Plugin | `unity@unity-agent-plugin` 0.1.10-beta, etkin | skills yüklü (`/unity:using-unity`) | **PASS** | Yalnız Markdown beceriler; araç çakışması yok (MCP araçları ayrı `mcp__UnityMCP__*`) |
| 09 | Blender MCP | Blender 5.3.0, `mcp-for-blender` (uvx) | `claude mcp list` ✔ ama localhost:9876 yanıtsız | **BLOCKED** | Blender açık değil / eklenti sunucusu başlatılmamış; sahne/materyal okuma testi yapılamadı. Oyun modelleri DEĞİŞTİRİLMEDİ |
| 10 | Watchdog | `Tools/ai_watchdog.ps1` (yeni) | — | **PASS (izleme)** | OmniRoute portu, Unity yanıt/donma, MCP portu, AC uyku modu kontrol edilir (3 deneme, 2 sn ara), `Logs/ai_watchdog.log`'a yazar. Otomatik yeniden başlatma/sonlandırma YOK (bilinçli). Uyku: AC standby = hiçbir zaman |

Notlar: Hostinger MCP sunucuları (8 adet) eskiden beri bağlanamıyor, bu projenin parçası değil, dokunulmadı. Oyun boyutu sınırı 5 GB (5.000.000.000 bayt) olarak kesinleşti (kullanıcı kararı 2026-11-28); CLAUDE.md ve PERFORMANCE_BUDGET.md ile uyumlu, belge değişikliği gerekmedi. Windows build ~128 MB.
