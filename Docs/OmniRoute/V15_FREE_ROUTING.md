# V15 — Ücretsiz rota denetimi (OmniRoute)

Güncelleme: 2026-11-29 · **CheaperInference ve Cerebras kapsam dışı** (V15 brief). Mevcut bağlı sağlayıcılar korunur.

## Bağlı sağlayıcılar (hedef)

| Sağlayıcı | OmniRoute öneki | Rol | Ücret notu |
| --- | --- | --- | --- |
| Google AI Studio | `gemini/` | Ücretsiz kota adayı (`gemini-3.1-flash-lite`) | AI Studio free tier; 429 = cooldown |
| DeepSeek | `ds/` | Bağlı; ücret ayrı doğrulanır | Geçmiş log: 402 bakiye yok = **ücretsiz değil** |
| OpenAI Codex | `cx/` | Abonelik | deadzone-subscription |
| Cursor | `cu/` | Abonelik | deadzone-subscription |
| Claude Code | `cc/` | Abonelik / kota | deadzone-subscription |

## Bekleyen (API anahtarı OmniRoute UI)

- Groq — `groq/` — `GROQ_API_KEY` panoda
- NVIDIA NIM — `nvidia/` veya `nim/` — build.nvidia.com anahtarı
- OpenRouter — `openrouter/` — yalnız `:free` model ID’leri

## Canlı benchmark

**PowerShell (önerilen):**

```powershell
cd C:\Users\Clast\OneDrive\Desktop\DEADZONE-LAST-EMPIRE\DEADZONE-LAST-EMPIRE
pwsh -NoProfile -File ".\Tools\V15_omniroute_provider_audit.ps1" -DevBenchmark
```

**Git-Bash / Claude `!` bash (PowerShell sözdizimi kullanma):**

```bash
cd "/c/Users/Clast/OneDrive/Desktop/DEADZONE-LAST-EMPIRE/DEADZONE-LAST-EMPIRE"
pwsh -NoProfile -File "./Tools/V15_omniroute_provider_audit.ps1" -DevBenchmark
```

Yanlış: `$env:V12_INCLUDE_NEMOTRON='1'` (bash bunu komut sanır). Nemotron/V12 için PowerShell içinde `$env:` kullanın veya bash’te `export VAR=1`.

Çıktı: `Logs/v15_omniroute_benchmark.json`

DeepSeek maliyet testi (beklenen 402):

```powershell
pwsh -NoProfile -File ".\Tools\V15_omniroute_provider_audit.ps1" -IncludeDeepSeek
```

## Combo aktivasyonu (OmniRoute UI)

Yalnız benchmark geçince ve **ücretli fallback kapalı**:

| Combo | Amaç | İlk adım (şablon) |
| --- | --- | --- |
| `deadzone-free-fast` | Loc, kısa sorular | `gemini/gemini-3.1-flash-lite` |
| `deadzone-free-code` | C#/test (tools OK şart) | aynı |
| `deadzone-free-analysis` | Uzun okuma | `gemini/gemini-3.1-flash-lite` (3.8 ücret/kota riski) |
| `deadzone-subscription` | Codex/Cursor/Claude | `deadzone-dev` ile aynı — **karıştırma** |

`deadzone` ve `deadzone-dev` **değiştirilmez**.

Şablon: `Docs/OmniRoute/deadzone_test_combos.json`

## TOOL-009

Ajan oturumunda shell sınıflandırıcı timeout → benchmark yalnız onaylı terminalde. Güvenlik atlama yok.