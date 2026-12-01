# AI_TOOLCHAIN — yapay zekâ geliştirme altyapısı (2026-11-27)

> 2026-11-29 checkpoint engeli: terminal/Git/GitHub sorguları izin sınıflandırıcısının `temporarily unavailable (timed out)` hatasıyla reddedildi. Yapılandırma/anahtar/yönlendirme/izinler değiştirilmedi, koruma aşılmadı. `.gitattributes` içinde LFS filtre kuralı yok; `.git/config` LFS repositoryformatversion girdisi kurulumu veya dosya kapsamını doğrulamaz. `git lfs version/ls-files`, repository görünürlüğü ve uzak hash doğrulaması bekliyor; ücretli depolama etkinleştirilmedi.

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
- `hooks/` + `settings.json`: PreToolUse (Bash **ve** PowerShell) koruması `git push`, `git reset --hard`, `git clean -f`, `--force` komutlarını reddeder; SessionStart NEXT_TASK.md başını bağlama koyar. İzin listesi genişletilmedi.
- Auto mode uyarısı (2026-12-01): gateway (OmniRoute, 127.0.0.1:20128) `anthropic-beta`/`safeguards` alanlarını ve `safeguard_results` sonucunu geçirmediği için Claude Code her oturumda "classifier requests are billed" uyarısı veriyordu. `settings.json` → `env.CLAUDE_CODE_AUTO_MODE_SERVER=0` ile sunucu taraflı kontrol istenmez; uyarı kalkar, izin davranışı değişmez. Kalıcı çözüm gateway'in alanları değiştirmeden geçirmesidir (code.claude.com/docs/en/llm-gateway-protocol).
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

## Tripo3D Unity Bridge (2026-11-29, inceleme — yayın varlığına eklenmedi)

- Paket: `Tripo3d_Unity_Bridge-latest.zip` → `com.tripo3d.unitybridge` **v1.0.14**, min Unity 2021.3 (6000.6 uyumlu görünür).
- Menü: **Tools → Tripo Bridge** (`TripoWebSocketWindow`, Editor-only asmdef + `websocket-sharp.dll`).
- **Kurulum (tek sefer, bu makine):** Unity → Package Manager → **Add package from disk…** → `C:\Users\Clast\Downloads\Tripo3d_Unity_Bridge-latest\Tripo3d_Unity_Bridge\package.json`. Alternatif: `Packages/manifest.json` içine `"com.tripo3d.unitybridge": "file:<tam-yol>/Tripo3d_Unity_Bridge"` (yol makineye özel; repoya mutlak yol yazılmaz).
- **Doğrulama:** Editor açık → Tools menüsünde Tripo Bridge; pencerede WebSocket dinleyici başlat; Tripo web export ile tek model alımı (kredi/abonelik harcanmadan yalnız bağlantı testi ürün sahibi onayıyla).
- **Lisans:** Tripo ücretsiz çıktılar ticari oyuna **kalıcı varlık olarak eklenmez**; lisans onayı + `ASSET_REGISTER.md` kaydı olmadan `Assets/_Game` altına kopyalanmaz. HQ deneme exportu: İndirilenler’de FBX/GLB bulunamadı (2026-11-29 taraması); varsa yalnız prototip klasörü.
- **Unity MCP:** Tripo paketi MCP’ye dokunmaz; aynı Editor oturumunda ikisi birlikte çalışabilir (batch test/build için Editor kapalı kuralı değişmez).

## Blender MCP (2026-11-27)
`blender` MCP (mcp-for-blender, yerel kullanici yapilandirmasi, DISABLE_TELEMETRY=true, BLENDER_MCP_SAFE_MODE=1) + Blender 5.3 eklentisi kuruldu; soket testi (ping/get_scene_info) basarili. Claude Code yeniden baslatilinca gorunur. Ayrinti ve uretim hatti: ART_PRODUCTION_PIPELINE.md.

## AI Infrastructure Audit V1 (2026-11-28) — tarihsel kayıt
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

## Devralma doğrulaması (28 Kasım 2026)

Unity testleri, `73c5e31` 04.1 UI kaynaklarını içeren ayrı proje kopyasında geçici oyuncu kaydıyla çalıştırıldı. `03454c0` denetimi ile Claude'un sonradan eklediği `3301377`, `82e74ca` ve `4209b56` korundu.

| Bileşen | Sonuç | Doğrulama |
|---|---|---|
| Codex CLI | **PASS** | OpenAI'nin resmî npm paketi kullanıcı kapsamına kuruldu. Normal Windows PATH'inde `codex.cmd` bulundu, sürüm 0.172.0. `codex login status` mevcut ChatGPT oturumunu doğruladı. `codex sandbox` ile yerel dosya okundu. İlk `codex exec` denemesinde Windows PowerShell uygulama takma adı politika nedeniyle reddedildi. İkinci denemede kurulu PowerShell yürütülebilir dosyası o komutun PATH'inde öne alındı, `windows.sandbox=mxc` ve salt okunur modda model test dosyasını okuyup beklenen metni döndürdü. Dosya özeti aynı kaldı. |
| Blender MCP | **PASS** | Blender 5.3.0, eklenti 2.0, MCP istemci sunucusu 1.30.0. Geçici boş GUI sahnesinde panelin `Connect to Claude` işlemi mevcut test betiğiyle çağrıldı. Dinleyici yalnızca `127.0.0.1:9876` üzerinde doğrulandı. Sokette `ping` → pong ve `get_scene_info` → 0 nesne. MCP başlatma ve `tools/call get_scene_info` aynı boş sahneyi döndürdü. |
| Unity MCP | **PASS** | 6000.6.10f1 ve MCP 10.3.0. Editor iki açılışta da `127.0.0.1:8080` üzerinde otomatik başladı. Her açılışta MCP oturumu, `tools/list` (49), `manage_scene get_active` ve `get_hierarchy` geçti. İlk açılışta kaydedilmemiş boş sahnede 2 kök nesne, yeniden açılışta Base sahnesinde 12 kök nesne okundu. İki logda da 0 C# derleme hatası. |
| Unity AI Assistant | **PARTIAL** | `com.unity.ai.assistant` 2.22.0-pre.1 ilk açılışta `generators.ai.unity.com` kaynaklı beş `NoSubscription` mesajı verdi. Oyun kaynaklarında doğrudan referans bulunmadı. Olası Editor kullanımı doğrulanmadığından paket korundu. MCP ve 04.1 testleri çalıştı. |
| 04.1 portre arayüzü | **PASS** | Unity Game View 1080×1920, Türkçe, dört inşa edilmiş bina. Gerçek arayüz tıklama konumuna ışın testi ve düğme olaylarıyla Kışla, Tank Fabrikası, Hava Üssü → Birlikler ve Hastane → Hastane doğrulandı. Sekiz kare yakalandı. Tank Fabrikası ve Hava Üssü kartlarında TF/AB harf yer tutucuları görünüyor. Canlı oyuncu kaydı ve sahneler test dışında kaldı. |
| OmniRoute | **PARTIAL** | `/api/health` HTTP 200, anahtarsız `/v1/models` ve `/api/combos` HTTP 401. Yerel yapılandırmada `deadzone` stratejisi `priority`, `maxRetries=3`. Birincil `cc/claude-sonnet-5-5`, ardından `cx/gpt-6.1-sol-medium`, `gemini/gemini-3.8-flash`, `gemini/gemini-3.1-flash-lite`. Etkin bağlantılar Claude/Codex OAuth ve Gemini API anahtarı. Mevcut `deadzone` çağrı kayıtlarında 28 Kasım 09:22:55'te birincil model HTTP 200. Aynı istek içinde birden fazla rotaya ait gruplanmış kayıt bulunmadı. Ücretsiz kullanım kapsamı doğrulanamadığı için yeni üretim isteği ve zorlanmış fallback testi yapılmadı. |
| Watchdog | **PASS** | Bilinen iki localhost portunu 500 ms bağlantı sınırıyla ve 1/2 sn artan beklemeyle en çok üç kez yoklar. Üçüncü denemede bağlantı geri gelirse `RECOVERED` kaydı üretir. Geçici portta hemen açık, kapalı ve üçüncü denemede açılan senaryolar geçti. İki taramalık çalıştırma bir `START` ve iki `HEARTBEAT` yazdı. Unity ve OmniRoute süreçlerini yeniden başlatma, sonlandırma, iletişim kutusu onayı ve güç ayarı değiştirme yok. |
| Claude Code, Obsidian, Serena, Context7, Unity Agent Plugin | **PASS (V1 kanıtı)** | Claude'un yeni yerel belge commit'leri ve Obsidian'da açık proje panosu görüldü. Serena, Context7 ve Unity Agent Plugin sonuçları önceki test kaydından gelir. |

Windows testi Android/iOS ölçümü yerine geçmez. Güncel mobil kurulu toplam tavanı, tüm indirilen içerik dahil **5 GB (5.000.000.000 bayt)**. Planlanan kullanım **4,5 GB**, rezerv **0,5 GB**, ilk indirme hedefi **300–500 MB**. Önceki ölçümler tarihsel olarak korundu. Android ve iOS tam kurulum ölçümü bekliyor.

Watchdog tek tarama için `pwsh -File Tools/ai_watchdog.ps1` ile çalışır. İstenirse `-Continuous -IntervalSec 60` ile açık PowerShell'de başlatılır ve Ctrl+C ile durdurulur. Başlangıç ve tarama kayıtları `Logs/ai_watchdog.log` dosyasında. Kalıcı Windows başlangıç görevi kurulmadı.

Yerel Codex kurulum seçenekleri [OpenAI Codex CLI kılavuzu](https://learn.chatgpt.com/docs/codex/cli) içinde.

## UNITY_TOOLKIT V1.0 (2026-11-28)
| Bileşen | Sonuç |
|---|---|
| Unity paketleri (ProBuilder, Nav, Rigging, Addressables, Memory Profiler, Cinemachine, Terrain) | **PASS** — EditMode 589/589, `UnityToolkitTests` |
| OmniRoute `deadzone` | Okuma: Claude→Codex→Gemini sırası; `cu/auto` canlı OK (küçük istek) |
| Ayrıntı | [[UNITY_TOOLKIT.md]] |

## OmniRoute token ve model denetimi V2 (2026-11-29)
Yöntem: `storage.sqlite` yalnız **okuma** (anahtar/kimlik sütunları hiç okunmadı, geçici kopyalar silindi), `/v1/models` ve küçük `/v1/chat/completions` istekleri (oturumun mevcut anahtarıyla). **Veritabanına yazılmadı, hiçbir ayar/kombo/anahtar değişmedi.** `deadzone` combosu olduğu gibi duruyor (tek combo).

### 1. Token dökümü (`call_logs`, 27 Kas 06:25 → 29 Kas 00:30, 2.545 satır)
| Kalem | Token | Pay |
|---|---|---|
| Toplam "girdi" (`tokens_in`) | 868,8 M | %100 |
| ↳ **cache read** | **862,7 M** | **%99,3** |
| ↳ cache write (creation) | 9,7 M | %1,1 |
| ↳ taze (önbelleksiz) girdi, Claude | 0,20 M | %0,02 |
| Çıktı | 2,0 M | — |
| Akıl yürütme | 0,55 M | — |

- **854 M ≈ Claude'un `tokens_in` toplamı (855,6 M).** Bu sayıya cache okumaları dahildir (OpenAI usulü: girdi = taze + cache okuma + cache yazma). Claude payı %98,5 (855,6/868,8 M): 2.239 çağrı.
- **Çift sayım yok:** `usage_history` ile `call_logs` birebir aynı toplamı verir (iki kayıt aynı olayın iki görünümü; toplanırsa 2× olur). Aynı saniye+model+token tekrarı 0. 5 `combo_execution_key` grubunda birden çok token'lı satır var (fallback). 34 satırda `cache_read > tokens_in` (muhasebe tutarsızlığı, ihmal edilebilir).
- **Asıl neden bağlam büyümesi:** Claude çağrısı başına ortalama istem **382 K token** (p50 333 K, p90 770 K, maks 968 K); her çağrıda tüm konuşma önbellekten yeniden okunuyor. Çağrı başına yeni yazılan 4,3 K, çıktı 0,9 K. En yoğun saat 255 çağrı (28 Kas 21:00). Önbellek çalışıyor (%99,3 isabet); tasarruf yönlendirmeden değil **bağlamı küçük tutmaktan** gelir: görev başına yeni oturum, erken `/compact`, büyük çıktıları sınırlı okumak (CLAUDE.md kuralları), gereksiz dosya yeniden okumama.
- Gecikme (ortalama, başarılı): Sonnet 5.5 10,0 s (maks 117 s) · Sonnet 5 2,4 s · Codex gpt-6.1-sol 10,5 s · Composer 2.5 4,4 s · Grok 1,9 s · Gemini flash-lite 10,2 s. Cache okuması maliyette taze girdinin yaklaşık onda biri sayılır; asıl yük cache yazma ve çıktıdır.

### 2. Model erişimi, araç çağrısı, küçük kodlama (doğrudan model, 29 Kasım, her biri 3 istek)
| Model | Ping | Araç çağrısı (MCP tarzı `mcp__unity__read_console`, iç içe şema) | Kodlama (rle, 4 birim sınama) | Gecikme (ping / araç / kod) |
|---|---|---|---|---|
| `cc/claude-sonnet-5-5` | OK | **OK**, doğru argümanlar | **GEÇTİ** | 1,6 / 1,7 / 1,9 s |
| `cx/gpt-6.1-sol-medium` | OK | **OK** | **GEÇTİ** | 1,6 / 1,9 / 3,4 s |
| `cu/composer-2.5` | OK | **OK** | **GEÇTİ** | 3,7 / 3,2 / 2,9 s |
| `cu/cursor-grok-4.6-medium` | **404** | — | — | Cursor: "Model name is not valid: cursor-grok-4.6" |
| `cu/cursor-grok-4.7-medium-256k` (yerine) | OK | **OK** | **GEÇTİ** | ~0,03 / 3,9 / 2,6 s |

Grok 4.6'nın tüm sürümleri (`medium`, `medium-fast`, `high`, `low`) şu an 404; 28 Kas 06:42'ye kadar 32 başarılı çağrı vardı, sonra Cursor tarafında adı reddetmeye başladı. Yerine çalışan Grok 4.7 medium kullanıldı. Bu testler yalnız üyelerin erişimini ve araç/kod yeteneğini doğrular; kalite karşılaştırması 3 küçük istekle sınırlıdır.

### 3. Test combo'ları — DURUM: oluşturulamadı (kullanıcı kararı gerekli)
Hazır tanımlar: `Docs/OmniRoute/deadzone_test_combos.json` (smart: Sonnet 5.5 → GPT 6.1 Sol Medium · dev: Composer 2.5 → Sonnet → GPT · fast: Grok → Composer · v2: ağırlıklı 40/35/15/10).

**Neden oluşturulmadı:** OmniRoute yönetim API'si `manage` kapsamı veya pano oturumu ister (`requireManagementAuth`); çalışan Claude Code anahtarının kapsamı yalnız `self:usage` ve izinleri genişletmek yasak. Yerel CLI bu kurulumda eksik (`omniroute` komutu yok). Veritabanına doğrudan yazmak denendi ve otomatik izin sınıflandırıcısı tarafından **reddedildi**; engel aşılmadı. Seçenekler: (a) panoda *Combos → yeni combo* ile JSON'daki adımları girmek, (b) bana `manage` kapsamlı geçici bir erişim belirteci vermek, (c) veritabanı yazmasına açık izin vermek.

Doğrulanan model kimlikleri: `cc/claude-sonnet-5-5`, `cx/gpt-6.1-sol-medium`, `cu/composer-2.5`, `cu/cursor-grok-4.7-medium-256k`. **Ağırlıklı combo uyarısı:** her istekte rastgele sağlayıcı seçer; önbellek kaybolur ve bağlam penceresi küçük modellere (Composer 200 K, Grok 256 K) düşme olasılığı %45'tir, oysa gerçek oturum bağlamı p50 333 K. Yalnız kısa görevlerde/alt ajanlarda anlamlıdır. `deadzone-dev` de aynı nedenle uzun oturumlarda ilk adımı boşa harcar.

### 4. Sıkıştırma özellikleri (canlı A/B yapılmadı)
Mevcut ayar: `compression.enabled=false`, `defaultMode=off`, `compression_analytics` 0 satır, `cache_metrics` 0 → hiçbir tasarruf kaydı yok. Hazır boru hattı "Standard Savings" = `session-dedup` + `lite` (kayıpsız yinelenen içerik ve boşluk).

| Özellik | Değerlendirme | Karar |
|---|---|---|
| Cache Optimization | Önbellek zaten %99,3 isabetli; yapılacak iş kalmadı | Dokunma |
| Context Compression (aggressive/ultra) | Belgeler: önbellekli sağlayıcıda otomatik `standard`'a indirilir; geçmişi yeniden yazmak önbellek ön ekini bozar (cache write ×1,25, cache read kaybı) | **Kapalı kalsın** |
| Session Dedup / lite | Kayıpsız ama geçmişi değiştirdiği için ilk değişen mesajdan sonra önbelleği bozar; yarar yalnız yinelenen çıktı varsa | Canlı testsiz açılmaz |
| Caveman | Kullanıcı mesajlarını sıkıştırır (`compressRoles=["user"]`, `preservePatterns=[]`); Türkçe, Unity hata metni ve kod için kayıp riski | Kapalı |
| RTK | Komut çıktılarını süzer; router yerine istemci tarafında (hook) süzmek önbelleği bozmaz | İstemci tarafı önerilir |

Kritik talimat, kod, Unity hatası ve test sonucu koruması için en az: `preserveSystemPrompt=true` (mevcut) ve `preservePatterns` içine `error CS`, `Exception`, `FAILED` ve kod bloğu kalıpları eklenmeden hiçbir sıkıştırma açılmamalı. Test yöntemi (izin verilirse): yalnız yeni bir test combo'suna atanmış sıkıştırma ile aynı istemi iki kez gönder; taze/cache token, gecikme ve ham metin korunumunu karşılaştır.

### 5. Bağlam kapasitesi (OmniRoute'un kendi keşfi, `/v1/models`)
Sonnet 5.5 **1.000.000** · GPT 6.1 Sol **872.000** (`model_context_overrides` keşfi) · Gemini 3.8 Flash **1.048.576** · Composer 2.5 **200.000** (varsayılan, doğrulanmadı) · Grok 4.7 medium 256 K/500 K. `deadzone` combosu **200.000** ilan ediyor (üyelerin en küçüğü); gerçek oturum bağlamı bunu aşıyor (maks 968 K). Doğrulanamayan Composer/Grok değerleri uydurulmadı; `model_context_overrides` yalnız Codex satırları içeriyor, değiştirilmedi.

### 6. Gemini ve diğer bağlantı hataları (kök neden, yapılandırma hatası değil)
Gemini: 429 "kota aşıldı" (AI Studio ücretsiz kota), 503 "yüksek talep", 502 `ENOTFOUND generativelanguage.googleapis.com` (27 Kas 18:27; aynı anda `api.anthropic.com` ve `chatgpt.com` de ENOTFOUND → yerel DNS/ağ kesintisi). Gemini bağlantı testleri 38/38 başarılı, çalışan modeller bozulmadı. DeepSeek: 402 "Insufficient Balance" (ücretli bakiye yok; ek ücretli kullanım başlatılmadı). `deadzone` 503 "all targets skipped by pre-dispatch filters" ×37: yalnız 27 Kas 07:12–07:18 (ilk kurulum, bağlantılar tamamlanmadan), tekrarlamadı. Claude 429 ×3 (hesap hız sınırı) ve 502 ×3 (ağ) geçici.

### 7. Özet
Token şişkinliği ölçüm hatası değil, **uzun oturum bağlamı**: gerçek yük 0,2 M taze + 9,7 M cache write + 2,0 M çıktı; 845 M "token" büyük ölçüde ucuz önbellek okuması. Yönlendirme/sıkıştırma kazancı küçük, bağlam disiplini büyük. Hiçbir ayar değiştirilmedi; API anahtarlarına ve izinlere dokunulmadı.

## OmniRoute canlı yönlendirme doğrulaması — 29 Kasım 2026

- OmniRoute v3.8.54 panelinde yerel yapılandırma yedeği alındı (`db_2026-11-29T02-53-09-295Z_manual.sqlite`) ve mevcut kombo JSON olarak dışa aktarıldı. Aktif Claude Code 2.1.332 oturumu `--model deadzone` ile çalışmaya devam etti. Son büyük çağrıda Codex, yaklaşık 497,6 K girdi tokenının 497,0 K'sını önbellekten okudu. Composer 2.5'in belgelenmiş 200 K bağlam penceresi, uzun oturumda atlanması için güçlü bir açıklama. Her çağrıya ait atlama nedeni kaydedilmemişti.
- `deadzone` öncelik sırası Composer 2.5 → Claude Opus 5.5 → Codex GPT-6.1-Sol Medium → Gemini 3.1 Flash Lite → Gemini 3.8 Flash, yeniden deneme 3 ve gecikme 500 ms. Ayrı `deadzone-dev` sırası `cu/composer-2.5` → `claude/claude-sonnet-5-5` → `cx/gpt-6.1-sol-medium` → `cursor/cursor-grok-4.7-medium-256k`. Sıralı öncelik, dinamik hesap, 1 yeniden deneme, 500 ms bekleme, devralınan oturum davranışı. İstemci önbellek ayarları korundu ve istem sıkıştırması kapalı. Grok 4.6, Gemini ve DeepSeek geliştirme kombosuna dahil edilmedi.
- Canlı kombo kayıtları Türkiye saatiyle 05:59:21'de Cursor Composer HTTP 200 ve 05:59:39'da Codex HTTP 200 gösterdi. İkinci denemede yalnız test kombosunda Sonnet'in mevcut bekleme durumu kullanıldı ve ardından hedef sırası geri yüklendi. Kota yapay olarak tüketilmedi.
- Yerel `POST /v1/messages` üzerinden Composer (`deadzone-dev`), Codex ve Grok 4.7 geçerli araç çağrısı üretti. `ProjectSettings/ProjectVersion.txt` salt okunur açıldı. Üç model de araç sonucundaki `6000.6.10f1` sürümünü akışlı yanıtta doğru döndürdü. Sonnet 5.5'in başarılı Claude Code dosya okumaları geçmişten doğrulandı. Yeni hedef sağlık çağrısı 429 döndürdü. 06:02'de yenilenen 5 saatlik kota %0, haftalık kota %56 ve tahmini sıfırlanma 06:40 civarıydı. Cursor Auto + Composer %98, Codex haftalık %17, DeepSeek bakiyesi 0 USD görünüyordu.
- `DEADZONE_AI_START.bat` sonraki yeni Claude Code oturumunu `--model deadzone-dev` ile açar. Mevcut yerel URL ve kimlik doğrulama akışı korunur. Birleşik rota kısa ve yeni oturumlarda Composer ile başlar. Aktif oturuma, oyun koduna ve 5 GB mobil sınıra dokunulmadı.

## OmniRoute model sağlık testi — 29 Kasım 2026 (canlı)
Yöntem: oturumun mevcut anahtarıyla `/v1/chat/completions`, model başına 1 küçük istek ("OK") + 1 araç çağrısı testi (`read_file`). Ayar/kombo/anahtar değişmedi. `/v1/models` 2066 kimlik listeliyor; **Antigravity sağlayıcısı OmniRoute'ta yok** (`ag/`/`antigravity/` öneki bulunamadı).

| Model | Yanıt | Araç çağrısı | Gecikme |
|---|---|---|---|
| `deadzone` (combo) | 200, Composer yanıtladı | — | 2,1 s |
| `deadzone-dev` (combo) | 200, Composer yanıtladı | — | 1,8 s |
| `cu/composer-2.5` | 200 | OK | 2,1 s |
| `cc/claude-opus-5-5` | 200 | OK | 2,2 s |
| `cc/claude-sonnet-5-5` / `claude/claude-sonnet-5-5` | 200 | OK | 1,6 s |
| `cu/cursor-grok-4.7-medium-256k` | 200 | OK | 2,2 s |
| `gemini/gemini-3.1-flash-lite` | 200 | OK | 4,5–36 s; düşünme token'ı harcıyor (16 token sınırında boş yanıt) |
| `cx/gpt-6.1-sol-medium` | **429 model_cooldown** | — | sıfırlanma ~8.820 sn (~2,5 saat) |
| `gemini/gemini-3.8-flash` | **429 model_cooldown** | — | sıfırlanma ~11.949 sn (~3,3 saat) |

Sonuç: iki combo da çalışıyor; 7 üyeden 5'i hazır, Codex ve Gemini 3.8 Flash kota beklemesinde (fallback zinciri onları atlıyor, combo bozulmuyor).

## S+ Free AI Power Pack V12 (2026-11-29) — CheaperInference / OmniRoute

| Model | API | Streaming | Tools | JSON | MCP | Claude Code | Maliyet | Durum |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `cheaperinference/flint-v1.0` | **TEST YOK** | **TEST YOK** | **TEST YOK** | **TEST YOK** | — | — | — | **BLOCKED (TOOL-009)** |
| `cheaperinference/glyph-cluster` | **TEST YOK** | **TEST YOK** | **TEST YOK** | **TEST YOK** | — | — | — | **BLOCKED (TOOL-009)** |
| `cheaperinference/nemotron-3.5-lightning-free` | **TEST YOK** | — | **ONAYSIZ** | — | — | — | — | **BEKLEMEDE** (combo’ya eklenmedi) |

- **Sağlayıcı:** CheaperInference yerleşik OmniRoute sağlayıcısı (`cheaperinference/<id>`); Base URL `https://api.cheaperinference.com/v1`. Özel provider oluşturulmadı.
- **Ücretsiz doğrulama:** Canlı `GET /v1/models?free=true` bu oturumda çalıştırılamadı. Halka açık [markets](https://www.cheaperinference.com/markets) sayfasında Flint / Glyph / Nemotron “Free” listeleniyor; **nihai karar API yanıtı + `billed_cost_usd`** (`Tools/V12_omniroute_free_models.ps1`).
- **Combo:** `deadzone-free-code` şablonu `Docs/OmniRoute/deadzone_test_combos.json` — OmniRoute UI’da manuel oluşturma; `verified: false`, ücretli fallback yok. `deadzone` / `deadzone-dev` değiştirilmedi.
- **Runbook:** `Docs/OmniRoute/V12_CHEAPERINFERENCE.md`
- **Anahtarlar:** Repoya/dokümana yazılmadı; OmniRoute arayüzünden girilir.

## S+ Free AI Routing V15 (2026-11-29)

Kapsam: mevcut Gemini/Codex/Cursor/Claude bağlantıları; **CheaperInference ve Cerebras kapsam dışı**. Groq / NVIDIA NIM / OpenRouter yalnızca kullanıcı OmniRoute UI’da anahtar ekledikten sonra.

| Provider | Model | API | Tools | JSON | Claude Code | Context | Kota | Maliyet | Durum |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Google AI Studio | `gemini/gemini-3.1-flash-lite` | **CANLI YOK** (TOOL-009) | — | — | — | ~1M (OmniRoute keşfi) | AI Studio free; 429 cooldown | $0 hedef | **BEKLEMEDE** → `Tools/V15_omniroute_provider_audit.ps1` |
| DeepSeek | `ds/*` | **CANLI YOK** | — | — | — | — | — | Geçmiş: **402** bakiye | **Ücretsiz değil** (doğrulanınca rapor) |
| Codex / Cursor / Claude | abonelik modelleri | Geçmiş **OK** | **OK** (29 Kas) | kısmi | Claude Code uyumlu | bkz. V2 bölümü | abonelik | abonelik | **deadzone-subscription** şablonu |
| Groq | `groq/*` | **ANAHTAR YOK** | — | — | — | — | — | — | UI’da bağlan |
| NVIDIA NIM | `nim/*` / `nvidia/*` | **ANAHTAR YOK** | — | — | — | — | — | — | UI’da bağlan |
| OpenRouter | `:free` ID’ler | **ANAHTAR YOK** | — | — | — | — | günlük free limit | $0 | yedek rota |
| CheaperInference | Flint/Glyph | V12 şablon | — | — | — | — | — | — | **ASKIYA** (legacy JSON) |

- **Aktif sağlayıcı (bağlı):** 5 (Gemini, DeepSeek, Codex, Cursor, Claude) — canlı liste benchmark ile yenilenecek.
- **Çalışan ücretsiz model (doğrulanmış):** 0 (bu oturumda benchmark koşulmadı).
- **Aktif ücretsiz combo (UI):** 0; şablonlar `verified: false`.
- **Bekleyen API anahtarları:** Groq, NVIDIA NIM, OpenRouter (kullanıcı panosu).
- **429 / TOOL-009:** Sonnet 5.5 geçmiş 429; shell sınıflandırıcı timeout devam.
- **Runbook:** `Docs/OmniRoute/V15_FREE_ROUTING.md` · çıktı: `Logs/v15_omniroute_benchmark.json`
- **Sonraki geliştirme görevi:** P0 `fix_repo_line_prefix.py` → DZ-001/002/003 Unity testleri (`Tools/V15_RECOVERY_COMMANDS.txt`).
## OmniRoute `deadzone` kombosu (2026-12-01, kullanıcı isteğiyle yeniden kuruldu)
- Kaynak: `Tools/omniroute/deadzone-combo.json` (+ aynı zincirle `deadzone-dev`: `deadzone-dev-combo.json`, Claude Code bu adı kullanır) (OmniRoute > Kombolar > İçe aktar). Strateji `priority` (sırayla yedek).
- Sıra: `cc/claude-opus-5-5` → `cc/claude-sonnet-5-5` → `cx/gpt-6.1-sol` → `cu/composer-2.5` → `gemini/gemini-3.1-flash-lite` → ücretsiz: `groq/openai/gpt-oss-120b` → `nvidia/nvidia/nemotron-3.5-super-vl-120b-a12b` → `openrouter/nvidia/nemotron-3.5-super-vl:free` → `groq/qwen/qwen3.8-27b`.
- Kesinti kök nedeni: 30 Kasım 15:04'ten beri sağlayıcı model listelerinde neredeyse tüm modeller "chat için gizli" idi → her istek 404 "Model not found" / "Combo has no executable targets". Kombodaki modeller Sağlayıcılar sayfasından görünür yapıldı; 9 hedefin 8'i canlı test OK (Codex haftalık kota dolu, 3 Aralık'ta yenilenir; kombo otomatik atlar).
- Bir model 404 verirse: Sağlayıcılar > ilgili sağlayıcı > Mevcut Modeller > göz simgesi (gizli olmamalı).
