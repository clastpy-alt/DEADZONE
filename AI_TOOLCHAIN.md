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
