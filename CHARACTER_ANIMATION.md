# CHARACTER_ANIMATION — DEADZONE: LAST EMPIRE

Tarih: 2026-12-01 · Durum: prototip animasyon katmanı çalışıyor; sinematik kalite hedefi açık.

## 1. Mevcut varlıklar

| Varlık | İçerik | Durum |
| --- | --- | --- |
| `Art/Characters/Shared/Humanoid_Shared.controller` | Idle, Walk, Run, Attack, Hit, Death; `Speed` parametresi (blend), trigger'lar | Çalışıyor; Marcus ve Zombie_Walker arasında humanoid retarget doğrulandı |
| `Art/Commanders/Animations/{marcus,mira,nyx,raven,viktor,engineer}.controller` | Idle, Walk, Run, Attack, Hit, Death (+ Marcus: Aim, Reload, Motion) | Altı komutan için ayrı controller |
| `Art/Characters/Marcus/Marcus_Proto.fbx` | Humanoid iskelet + prototip klipler | Test/önizleme |
| `Art/Fab/Premium/Marcus_Renegade.prefab` | Fab Renegade modeli, 1024 px dokular, humanoid avatar | Premium önizleme modeli |
| `Art/Fab/Premium/Marcus_Renegade_Mobile.prefab` | Mobil LOD seti (`Marcus_Mobile_Meshes.asset`) | 132 K üçgenden düşürülmüş; DZ-006 |
| `Art/Fab/Premium/Zombie_Walker.prefab` | Fab zombi modeli | Dünya haritası/battle kalabalığı |
| `Art/Fab/StoneGolem/Titan/Titan_StoneGolem_Infected.prefab` | 60 kemikli Golem, animasyon yok | Önizleme; boss animasyonu üretilmedi |

## 2. Doğrulanmış davranış

- Savaş sunumu ANIM-001: `Attack` ve `Death` tetikleyicileri `BattlePresentationStage` zombi hattında bağlı; 7/7 hedefli test.
- Humanoid retarget: Marcus (Renegade) ve Zombie_Walker aynı `Humanoid_Shared` klipleriyle çalışır (önceki oturumda EditMode/PlayMode doğrulandı).
- Karakter önizleme: `HeroPreviewScreen` gerçek modeli döndürür, kılık/ışık sahnesi vardır; Icosphere kalıntısı B-016'da temizlendi.
- Uzak/çoklu zombi: `WorldMapZombies` gösterimi ve `WorldMapZombieCrowdTests`; her zombi için ayrı yüksek detay model yüklenmez. Yakın planda üç deterministik boyut varyantı (`VariantScale` 0.94/0.99/1.04) klon görünümünü kırar.

## 3. 7.txt hedefleriyle fark

| 7.txt hedefi | Gerçek durum |
| --- | --- |
| 6 komutan, 12–25 K üçgen, PBR 1024/2048 | Modeller prototip; premium Marcus Fab modeli hedefe yakın, diğer beşi düşük poligon |
| Idle/walk/run + oturma, selam, zafer, seviye atlama | Temel 6 durum var; selam/zafer/level-up klipleri yok |
| Yüz ifadesi, nefes alma, ağırlık kaydırma | Yok (statik idle) |
| Zombi ailesi (Walker/Runner/Armored/Brute/Toxic) | Tek premium Walker + prosedürel kalabalık; diğer arketipler kod/renk varyantı |
| Boss idle/roar/attack/phase | Golem görseli var, animasyon yok |
| Asker/araç animasyonları | Iskelet yok; seviye görselleri prosedürel |

## 4. Teknik kurallar (korunacak)

- Oynanış hareketi animasyondan bağımsızdır (root motion yok).
- Ölü karakter hareket etmez; `Death` sonrası state kilitlenir (controller parametreleri).
- Animasyon LOD'u mesafeye göre azaltılır; `Animation Culling` açık.
- Yeni klip eklenirse `Humanoid_Shared.controller` üzerinden retarget; her komutan için ayrı klip kopyası üretilmez.
- Animasyon testi: `BattlePresentationTests`, `WorldMapZombieCrowdTests`, `HeroPreview` PlayMode testleri.

## 5. Sonraki güvenli adım

1. Golem TITAN için idle/attack clip'i (Blender veya Unity prosedürel) — mevcut prefab'a eklenir, boss sahnesi değişmez.
2. Kalan beş komutan için Fab/Blender kalite yükseltmesi — lisans ve bütçe onayı gerekir.
3. Level-up/zafer klipleri: mevcut kliplerin kısaltılmış varyantı olarak üretilebilir.
