# EXTERNAL_REFERENCES — harici repo referansları

Geliştirme araçlarının kurulumu [[CLOUD_TOOL_SETUP]] içinde. Oyuna giren varlıklar `ASSET_REGISTER.md` ve `PERFORMANCE_BUDGET.md` üzerinden takip edilir.

| Repo | Kullanım amacı | Ne zaman değerlendirilecek |
|---|---|---|
| heroiclabs/nakama | Açık kaynak oyun sunucusu: hesap, ittifak, sıralama, depolama | 3.42.0 geliştirme Compose dosyası hazır. Sunucu çalıştırma ve oyun entegrasyonu ayrıca doğrulanacak. |
| gastownhall/beads | Ajan görev bağımlılıkları ve devralma notları | 1.3.4 çalışma alanına kurulur. `00_DASHBOARD.md` ana görev kaynağıdır. |
| Unity-Technologies/Addressables-Sample | AssetReference ve asenkron sahne örnekleri | Sabit commit ile `.cloud-tools/` altında ayrı referans projesi. |
| Unity-Technologies/EntityComponentSystemSamples | DOTS/ECS örnekleri: çok sayıda birimli savaş ve harita simülasyonu için | Savaş/harita ölçek sorunu ölçüldüğünde (PHASE 10 cihaz ölçümü) |
| game-ci/unity-test-runner | CI'da Unity test çalıştırma (GitHub Actions) | 4.3.2 iş akışı hazır. GitHub dalı ve lisans sırları ile ilk koşu bekliyor. |
| game-ci/unity-builder | CI'da Windows/Android build | Uzak repo/CI kurulumu onaylandığında |
| Cysharp/UniTask | Düşük ayrılımlı async/await: asenkron yükleme, UI akışları | Sahne akışı/asenkron yükleme optimizasyonu (PHASE 10) |
| Unity-Technologies/com.unity.cloud.gltfast | glTF/GLB içe aktarma: Meshy/Tripo çıktılarını çalışma zamanında ve editörde yüklemek | PHASE 09 gerçek 3D varlıklar geldiğinde |
| ciro-unity/AnimationRigging-AdvancedSetups | Animation Rigging kurulumları: el IK, bakış/nişan, silah tutuşu | PHASE 09 karakter/animasyon cilası |

Değerlendirme listesi: lisans (ticari kullanım), Unity 6 uyumu, boyut etkisi, bakım durumu, güvenlik (ağ erişimi/kod yürütme), gereksiz tekrar (mevcut sistemlerle çakışma).
