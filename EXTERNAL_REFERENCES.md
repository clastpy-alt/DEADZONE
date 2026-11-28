# EXTERNAL_REFERENCES — gelecekte değerlendirilecek harici repolar

Bunlar HENÜZ Unity projesine EKLENMEDİ. İlgili aşamada, lisans/güvenlik/sürüm kontrolüyle ve (gerekirse) kullanıcı onayıyla değerlendirilir. Eklenen her şey ASSET_REGISTER.md'ye ve PERFORMANCE_BUDGET.md'deki 5 GB mobil kurulum bütçesine işlenir.

| Repo | Kullanım amacı | Ne zaman değerlendirilecek |
|---|---|---|
| heroiclabs/nakama | Açık kaynak oyun sunucusu: hesap, ittifak, sıralama, depolama. PHASE 08/08.5/11'in gerçek sunucu otoritesi için aday | Sunucu mimarisi kararı (kullanıcı onayı) |
| Unity-Technologies/EntityComponentSystemSamples | DOTS/ECS örnekleri: çok sayıda birimli savaş ve harita simülasyonu için | Savaş/harita ölçek sorunu ölçüldüğünde (PHASE 10 cihaz ölçümü) |
| game-ci/unity-test-runner | CI'da Unity test çalıştırma (GitHub Actions) | Uzak repo/CI kurulumu onaylandığında |
| game-ci/unity-builder | CI'da Windows/Android build | Uzak repo/CI kurulumu onaylandığında |
| Cysharp/UniTask | Düşük ayrılımlı async/await: asenkron yükleme, UI akışları | Sahne akışı/asenkron yükleme optimizasyonu (PHASE 10) |
| Unity-Technologies/com.unity.cloud.gltfast | glTF/GLB içe aktarma: Meshy/Tripo çıktılarını çalışma zamanında ve editörde yüklemek | PHASE 09 gerçek 3D varlıklar geldiğinde |
| ciro-unity/AnimationRigging-AdvancedSetups | Animation Rigging kurulumları: el IK, bakış/nişan, silah tutuşu | PHASE 09 karakter/animasyon cilası |

Değerlendirme listesi: lisans (ticari kullanım), Unity 6 uyumu, boyut etkisi, bakım durumu, güvenlik (ağ erişimi/kod yürütme), gereksiz tekrar (mevcut sistemlerle çakışma).
