# DEADZONE — Claude Code ve Cloud Codex araçları

Depo `clastpy-alt/DEADZONE`. Kuruluma `ProjectSettings/ProjectVersion.txt`, `00_DASHBOARD.md` ve bu belgenin bulunduğu güncel Unity checkout’unda başla. Cloud oturumu eski bir proje kopyasında açıldıysa önce doğru depo ve dalı bağla.

## Beads ve Unity Addressables örnekleri

Windows ve Linux için PowerShell 7 ve Git gerekir. Unity, örnekleri indirirken açık olmak zorunda değildir.

```powershell
pwsh -NoProfile -File Tools/setup_agent_tools.ps1
```

- **Beads 1.3.4.** Resmî yayın arşivi SHA-256 ile doğrulanır. Program ve ayrı Dolt görev veritabanı `.cloud-tools/` altında kalır. Kurulum `bd ready` sorgusunu çalıştırır. Genel Git hook’ları ve ajan ayarları kurulmaz. `00_DASHBOARD.md` faz ve görev durumunun kaynağıdır. Beads’i seçtiğin bir işin bağımlılıkları ve devralma notları için kullan. Yerel Beads kayıtları Cloud’a kendiliğinden aktarılmaz.
- **Addressables Sample.** `Basic AssetReference` ve `Scene Loading` örnekleri `3112f7dc30f30d4c118a03de9c3d7ccc56e89bb2` commit’inden `.cloud-tools/Addressables-Sample/Basic/` altına indirilir. İki örnek proje Unity `2019.4.9f1` ile kaydedilmiş. DEADZONE’da Addressables 5.0.0 mevcut, bu yüzden örnek davranışını uyarlarken projedeki sürümün API’sini esas al.

Beads komutlarını kullanırken aynı shell’de aşağıdaki ortam değişkenlerini set et. `$bd` değerine setup çıktısındaki tam çalıştırılabilir dosya yolunu yaz.

```powershell
$env:DOLT_ROOT_PATH = Join-Path (Get-Location) '.cloud-tools'
$env:BD_DISABLE_METRICS = '1'
& $bd -C (Join-Path $env:DOLT_ROOT_PATH 'beads-workspace') ready --json
```

## GameCI Unity testleri

`.github/workflows/unity-tests.yml` GitHub Actions’ta elle başlatılır. İki iş `ProjectSettings/ProjectVersion.txt` içindeki Unity sürümüyle EditMode ve PlayMode çalıştırır. XML ve loglar ayrı artifact olarak saklanır. GameCI 4.3.2, Unity 6.6 için Docker paylaşımlı bellek düzeltmesini içerir.

Actions Secrets altında Unity Personal için `UNITY_LICENSE`, Unity Professional için `UNITY_SERIAL` kullan. Unity hesabı için `UNITY_EMAIL` ve `UNITY_PASSWORD` değerlerini ilgili GameCI lisans kılavuzuna göre tanımla. Bunları yalnızca Actions Secrets ekranından gir. İş akışını **Actions → DEADZONE Unity tests → Run workflow** üzerinden başlattıktan sonra iki sonucu da incele. Temiz koşuda paket çözümleme veya lisans hatası ayrı raporlanır. [GameCI lisans ve test kılavuzu](https://game.ci/docs/github/test-runner/)

## Nakama geliştirme sunucusu

Docker Engine ve Compose v2 gerekir. `Tools/Nakama/compose.yml` Nakama 3.42.0 ve PostgreSQL 16’yı tanımlar. PostgreSQL yalnızca konteyner ağında çalışır. Oyun API’si `127.0.0.1:7350` üzerindedir. `DEADZONE_NAKAMA_DB_PASSWORD` ve `DEADZONE_NAKAMA_SERVER_KEY` değerlerini Cloud ortamının sır ayarlarında veya yerel shell’de sağla. Veritabanı adresi URL olarak işlendiği için parola için rastgele hex değer kullan.

```sh
docker compose -f Tools/Nakama/compose.yml config --quiet
docker compose -f Tools/Nakama/compose.yml up -d --wait --wait-timeout 120
curl --fail --silent --show-error http://127.0.0.1:7350/healthcheck
docker compose -f Tools/Nakama/compose.yml stop
```

`stop` PostgreSQL verisini korur. **08.02–08.04** için hesap, Unity istemcisi ve iki oyunculu kabul akışı `SERVER_DECISION.md` kapsamındadır. Bu geliştirme kurulumu mevcut çevrimdışı oyun akışından bağımsızdır. [Heroic Labs Docker kılavuzu](https://heroiclabs.com/docs/nakama/getting-started/install/docker/)
