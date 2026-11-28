1	# AI_TOOLCHAIN — yapay zekâ geliştirme altyapısı (2026-11-27)
2	
3	Kural: yalnız resmî kurulum yöntemleri kullanıldı; ücretli hizmet yok; API anahtarı yok; güvenlik izinleri genişletilmedi; OmniRoute/deadzone model yönlendirmesi, Obsidian, DEADZONE AI START ve Windows Playtest sistemi DEĞİŞTİRİLMEDİ.
4	
5	| Araç | Sürüm | Durum | Kullanım amacı |
6	|---|---|---|---|
7	| uv (Astral) | 0.13.10 (winget `astral-sh.uv`) | kuruldu | Serena ve Unity MCP sunucusunun ön koşulu |
8	| PowerShell 7 | 7.7.0 (winget `Microsoft.PowerShell`) | kuruldu | Serena C# dil sunucusu Windows ön koşulu |
9	| Serena MCP | 2.1.0 (`uv tool install -p 3.13 serena-agent`) | **Bağlı** (`claude mcp list` ✔, `serena project health-check` geçti) | C# sembol arama (`find_symbol`, `find_referencing_symbols`), hedefli kod düzenleme. Proje: `.serena/project.yml` (dil: csharp, Roslyn), MCP kaydı yerel kapsamda: `serena start-mcp-server --context claude-code --project <proje>` |
10	| Context7 MCP | uzak HTTP `https://mcp.context7.com/mcp` | **Bağlı** (anahtarsız, düşük hız sınırı) | Güncel Unity/paket API dokümantasyonu. İsteğe bağlı ücretsiz anahtar kullanıcı hesabı gerektirir: yapılmadı |
11	| Unity Agent Plugin | 0.1.10-beta (`unity@unity-agent-plugin`, kullanıcı kapsamı) | kuruldu, etkin | Unity'nin resmî becerileri (`/unity:using-unity`); yalnız Markdown beceriler, hook/yürütülebilir yok (incelendi). Lisans: Unity Companion License |
12	| Unity MCP (CoplayDev) | paket 10.3.0 (projede yerleşik) | **Bağlı** (Editor açıkken `127.0.0.1:8080`, `claude mcp list` ✔) | Sahne/prefab/materyal/Editor doğrudan kontrolü. Lisans MIT |
13	
14	## Unity MCP notları
15	- Sunucu yalnız Unity Editor açıkken çalışır ve yalnızca `127.0.0.1` dinler. Editor kapalıyken "Failed to connect" NORMALDİR.
16	- Editor açılışında otomatik başlatma etkin: `Tools > DEADZONE > AI > Enable Unity MCP Auto-Start` (kapatmak için `Disable ...`). Gizlilik/güvenlik: yerel süreçler Editor komutu gönderebilir; paylaşımlı bilgisayarda kapatın.
17	- ÖNEMLİ: Editor açıkken toplu (batch) Unity testleri/build çalışmaz (proje kilidi). Kod/test/build için Editor kapalı olmalı; MCP yalnız etkileşimli sahne işleri içindir.
18	
19	## Claude Code yapılandırması (`.claude/`)
20	- `skills/`: unity-development, csharp-architecture, bug-fixing, game-design, qa-testing, build-management, mobile-optimization, project-memory.
21	- `agents/`: unity-engineer, qa-tester (salt okunur + Bash), build-manager, bug-hunter. Yalnızca gerektiğinde kullanılır; paralel ajan açılmaz.
22	- `hooks/` + `settings.json`: PreToolUse (Bash) koruması `git push`, `git reset --hard`, `git clean -f`, `--force` komutlarını reddeder; SessionStart NEXT_TASK.md başını bağlama koyar. İzin listesi genişletilmedi.
23	- MCP kayıtları: serena ve context7 yerel kapsamda (`~/.claude.json`), UnityMCP önceden vardı. Hostinger MCP sunucuları eskiden beri bağlanamıyor (bu görevin parçası değil, dokunulmadı).
24	
25	## Verimlilik kuralları
26	Önce Serena sembol araması, sonra yalnız gereken dosya aralığı; güncel API için Context7; Unity uygulama yöntemleri için Unity plugin becerileri; aynı dosyayı tekrar okuma; kök neden analizi; başarısız yöntemi tekrarlama.
27	
28	## Doğrulama (yapılan küçük testler)
29	- `serena project health-check .` → "Health check passed" (UTF-8 için `PYTHONUTF8=1` kullan; Türkçe konsolda emoji yazdırma hatası verir, sonuç geçerlidir).
30	- `claude mcp list` → UnityMCP ✔, serena ✔, context7 ✔.
31	- `claude plugin list` → unity@unity-agent-plugin ✔ enabled.
32	- Hook testleri: `git push` reddedildi, `git status` geçti, SessionStart çıktısı üretildi.
33	
34	## Bilinen sınırlar
35	- Serena C# dil sunucusu Unity'ye özgü API bilgisi taşımaz (Unity DLL'leri çözümlenmemiş uyarısı normal); sembol arama proje kodu için çalışır.
36	- Context7 anahtarsız hız sınırlıdır.
37	- Serena GPL-3.0 (uygulama) / MIT (SolidLSP): yalnız geliştirme aracıdır, oyuna girmez.
38	
39	## Blender MCP (2026-11-27)
40	`blender` MCP (mcp-for-blender, yerel kullanici yapilandirmasi, DISABLE_TELEMETRY=true, BLENDER_MCP_SAFE_MODE=1) + Blender 5.3 eklentisi kuruldu; soket testi (ping/get_scene_info) basarili. Claude Code yeniden baslatilinca gorunur. Ayrinti ve uretim hatti: ART_PRODUCTION_PIPELINE.md.
41	
42	## AI Infrastructure Audit V1 (2026-11-28) — tarihsel kayıt
43	| # | Araç | Sürüm / kurulum | Bağlantı | Sonuç | Kanıt / neden |
44	|---|---|---|---|---|---|
45	| 01 | Claude Code | 2.1.332 | model + araç çağrısı + dosya erişimi çalışıyor | **PASS** | Bu oturumda araçlar, proje dosyaları ve MCP çağrıları çalıştı |
46	| 02 | Codex | Codex Primary Runtime MSIX 26.1123 kurulu; `codex` CLI PATH'te YOK | doğrulanamadı | **BLOCKED** | Hesap girişi/model erişimi etkileşimli oturum ister; CLI kurulumu/giriş kullanıcı kararı |
47	| 03 | OmniRoute | npm global `omniroute`; `ANTHROPIC_BASE_URL` http://127.0.0.1:20128 | port açık, `/v1/models` anahtarsız 401 (yetki zorunlu) | **PASS (kısmi)** | Sunucu erişilebilir ve kimlik doğruluyor. deadzone kombinasyon içeriği, fallback ve kota yapılandırmasına DOKUNULMADI/okunmadı (kural: yönlendirme/anahtar değişmez); `DEADZONE_AI_START.bat` portu bekleyip başlatır |
48	| 04 | Obsidian | uygulama kurulu; vault = repo kökü (`.obsidian/`) | yerel dosya | **PASS** | `00_DASHBOARD.md`, `NEXT_TASK.md` okundu ve yazıldı; hafıza dosyaları tutarlı |
49	| 05 | Unity MCP | paket **10.3.0**; sunucu 127.0.0.1:8080 | Editor açılınca 18 sn'de bağlandı | **PASS** | `manage_scene` get_active/get_hierarchy, `find_gameobjects`, `read_console` çalıştı; derleme: Tundra başarılı, 0 `error CS`. Konsolda `NoSubscription` (generators.ai.unity.com): `com.unity.ai.assistant` ücretli abonelik uyarısı, projeyi etkilemez. Test sonunda Editor kapatıldı (batch testler için) |
50	| 06 | Serena MCP | 2.1.0 (uv tool), C# dil sunucusu aktif | bağlı | **PASS** | `find_symbol` ile `BuildingInfoPanel/MilitaryTabFor` ve `TroopService` bulundu |
51	| 07 | Context7 MCP | uzak HTTP, anahtarsız | bağlı | **PASS** | Unity 6000.6 `ScriptableObject.OnEnable` ve C# `Deconstruct/out` dokümanları döndü |
52	| 08 | Unity Agent Plugin | `unity@unity-agent-plugin` 0.1.10-beta, etkin | skills yüklü (`/unity:using-unity`) | **PASS** | Yalnız Markdown beceriler; araç çakışması yok (MCP araçları ayrı `mcp__UnityMCP__*`) |
53	| 09 | Blender MCP | Blender 5.3.0, `mcp-for-blender` (uvx) | `claude mcp list` ✔ ama localhost:9876 yanıtsız | **BLOCKED** | Blender açık değil / eklenti sunucusu başlatılmamış; sahne/materyal okuma testi yapılamadı. Oyun modelleri DEĞİŞTİRİLMEDİ |
54	| 10 | Watchdog | `Tools/ai_watchdog.ps1` (yeni) | — | **PASS (izleme)** | OmniRoute portu, Unity yanıt/donma, MCP portu, AC uyku modu kontrol edilir (3 deneme, 2 sn ara), `Logs/ai_watchdog.log`'a yazar. Otomatik yeniden başlatma/sonlandırma YOK (bilinçli). Uyku: AC standby = hiçbir zaman |
55	
56	Notlar: Hostinger MCP sunucuları (8 adet) eskiden beri bağlanamıyor, bu projenin parçası değil, dokunulmadı. Oyun boyutu sınırı 5 GB (5.000.000.000 bayt) olarak kesinleşti (kullanıcı kararı 2026-11-28); CLAUDE.md ve PERFORMANCE_BUDGET.md ile uyumlu, belge değişikliği gerekmedi. Windows build ~128 MB.
57	
58	## Devralma doğrulaması (28 Kasım 2026)
59	
60	Unity testleri, `73c5e31` 04.1 UI kaynaklarını içeren ayrı proje kopyasında geçici oyuncu kaydıyla çalıştırıldı. `03454c0` denetimi ile Claude'un sonradan eklediği `3301377`, `82e74ca` ve `4209b56` korundu.
61	
62	| Bileşen | Sonuç | Doğrulama |
63	|---|---|---|
64	| Codex CLI | **PASS** | OpenAI'nin resmî npm paketi kullanıcı kapsamına kuruldu. Normal Windows PATH'inde `codex.cmd` bulundu, sürüm 0.172.0. `codex login status` mevcut ChatGPT oturumunu doğruladı. `codex sandbox` ile yerel dosya okundu. İlk `codex exec` denemesinde Windows PowerShell uygulama takma adı politika nedeniyle reddedildi. İkinci denemede kurulu PowerShell yürütülebilir dosyası o komutun PATH'inde öne alındı, `windows.sandbox=mxc` ve salt okunur modda model test dosyasını okuyup beklenen metni döndürdü. Dosya özeti aynı kaldı. |
65	| Blender MCP | **PASS** | Blender 5.3.0, eklenti 2.0, MCP istemci sunucusu 1.30.0. Geçici boş GUI sahnesinde panelin `Connect to Claude` işlemi mevcut test betiğiyle çağrıldı. Dinleyici yalnızca `127.0.0.1:9876` üzerinde doğrulandı. Sokette `ping` → pong ve `get_scene_info` → 0 nesne. MCP başlatma ve `tools/call get_scene_info` aynı boş sahneyi döndürdü. |
66	| Unity MCP | **PASS** | 6000.6.10f1 ve MCP 10.3.0. Editor iki açılışta da `127.0.0.1:8080` üzerinde otomatik başladı. Her açılışta MCP oturumu, `tools/list` (49), `manage_scene get_active` ve `get_hierarchy` geçti. İlk açılışta kaydedilmemiş boş sahnede 2 kök nesne, yeniden açılışta Base sahnesinde 12 kök nesne okundu. İki logda da 0 C# derleme hatası. |
67	| Unity AI Assistant | **PARTIAL** | `com.unity.ai.assistant` 2.22.0-pre.1 ilk açılışta `generators.ai.unity.com` kaynaklı beş `NoSubscription` mesajı verdi. Oyun kaynaklarında doğrudan referans bulunmadı. Olası Editor kullanımı doğrulanmadığından paket korundu. MCP ve 04.1 testleri çalıştı. |
68	| 04.1 portre arayüzü | **PASS** | Unity Game View 1080×1920, Türkçe, dört inşa edilmiş bina. Gerçek arayüz tıklama konumuna ışın testi ve düğme olaylarıyla Kışla, Tank Fabrikası, Hava Üssü → Birlikler ve Hastane → Hastane doğrulandı. Sekiz kare yakalandı. Tank Fabrikası ve Hava Üssü kartlarında TF/AB harf yer tutucuları görünüyor. Canlı oyuncu kaydı ve sahneler test dışında kaldı. |
69	| OmniRoute | **PARTIAL** | `/api/health` HTTP 200, anahtarsız `/v1/models` ve `/api/combos` HTTP 401. Yerel yapılandırmada `deadzone` stratejisi `priority`, `maxRetries=3`. Birincil `cc/claude-sonnet-5-5`, ardından `cx/gpt-6.1-sol-medium`, `gemini/gemini-3.8-flash`, `gemini/gemini-3.1-flash-lite`. Etkin bağlantılar Claude/Codex OAuth ve Gemini API anahtarı. Mevcut `deadzone` çağrı kayıtlarında 28 Kasım 09:22:55'te birincil model HTTP 200. Aynı istek içinde birden fazla rotaya ait gruplanmış kayıt bulunmadı. Ücretsiz kullanım kapsamı doğrulanamadığı için yeni üretim isteği ve zorlanmış fallback testi yapılmadı. |
70	| Watchdog | **PASS** | Bilinen iki localhost portunu 500 ms bağlantı sınırıyla ve 1/2 sn artan beklemeyle en çok üç kez yoklar. Üçüncü denemede bağlantı geri gelirse `RECOVERED` kaydı üretir. Geçici portta hemen açık, kapalı ve üçüncü denemede açılan senaryolar geçti. İki taramalık çalıştırma bir `START` ve iki `HEARTBEAT` yazdı. Unity ve OmniRoute süreçlerini yeniden başlatma, sonlandırma, iletişim kutusu onayı ve güç ayarı değiştirme yok. |
71	| Claude Code, Obsidian, Serena, Context7, Unity Agent Plugin | **PASS (V1 kanıtı)** | Claude'un yeni yerel belge commit'leri ve Obsidian'da açık proje panosu görüldü. Serena, Context7 ve Unity Agent Plugin sonuçları önceki test kaydından gelir. |
72	
73	Windows testi Android/iOS ölçümü yerine geçmez. Güncel mobil kurulu toplam tavanı, tüm indirilen içerik dahil **5 GB (5.000.000.000 bayt)**. Planlanan kullanım **4,5 GB**, rezerv **0,5 GB**, ilk indirme hedefi **300–500 MB**. Önceki ölçümler tarihsel olarak korundu. Android ve iOS tam kurulum ölçümü bekliyor.
74	
75	Watchdog tek tarama için `pwsh -File Tools/ai_watchdog.ps1` ile çalışır. İstenirse `-Continuous -IntervalSec 60` ile açık PowerShell'de başlatılır ve Ctrl+C ile durdurulur. Başlangıç ve tarama kayıtları `Logs/ai_watchdog.log` dosyasında. Kalıcı Windows başlangıç görevi kurulmadı.
76	
77	Yerel Codex kurulum seçenekleri [OpenAI Codex CLI kılavuzu](https://learn.chatgpt.com/docs/codex/cli) içinde.
78	
79	## UNITY_TOOLKIT V1.0 (2026-11-28)
80	| Bileşen | Sonuç |
81	|---|---|
82	| Unity paketleri (ProBuilder, Nav, Rigging, Addressables, Memory Profiler, Cinemachine, Terrain) | **PASS** — EditMode 589/589, `UnityToolkitTests` |
83	| OmniRoute `deadzone` | Okuma: Claude→Codex→Gemini sırası; `cu/auto` canlı OK (küçük istek) |
84	| Ayrıntı | [[UNITY_TOOLKIT.md]] |
85	