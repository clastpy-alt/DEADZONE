# ASSET_LIST — 3D varlık listesi ve üretim promptları (PHASE 09)

Durum etiketleri: **EXISTS** = projede var (çoğu primitif/yer tutucu, gerçek sanat değil), **PLANNED** = henüz üretilmedi.

**Dürüstlük notu:** Meshy ve Tripo bu listedeki varlıklar için çalıştırılmadı. Yerel Blender hattının durumu BLENDER_PIPELINE.md dosyasındadır. Aşağıdaki promptlar kullanıcı/sanatçı tarafından harici araçlarda çalıştırılmak üzere hazırlanmıştır; PLANNED varlıklar için model üretilmiş gibi davranılmaz. Her varlık yalnızca ticari kullanıma uygun lisansla ASSET_REGISTER.md'ye işlenip eklenir. Mobil kurulu toplam 5 GB tavanına tüm indirilen içerik dahildir. Plan 4,5 GB, rezerv 0,5 GB. Ayrıntı PERFORMANCE_BUDGET.md dosyasındadır.

Ortak stil eki (her prompta eklenir): `semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`

Ortak teknik kurallar: ölçek 1 Unity birimi = 1 metre; pivot tabanda; FBX, Y-up, -Z forward; doku 1024–2048 (karakterde 1024), ASTC sıkıştırma; tek materyal ailesi (URP/Lit); LOD'lar kendi dosyasında veya LODGroup; çarpışma kutuları Unity'de basit primitiflerle.


## Buildings (10)

| Asset ID | Ad | Durum | Poligon bütçesi | Collider | Rig | LOD |
|---|---|---|---|---|---|---|
| bld_headquarters | Headquarters | EXISTS | 18000 | Box (footprint) + Mesh for tower | None | LOD0 18k / LOD1 6k / LOD2 box |
| bld_hospital | Hospital | EXISTS | 14000 | Box | None | LOD0 14k / LOD1 5k / LOD2 box |
| bld_barracks | Barracks | EXISTS | 12000 | Box | None | LOD0 12k / LOD1 4k / LOD2 box |
| bld_tank_factory | Tank Factory | PLANNED | 16000 | Box | None | LOD0 16k / LOD1 5.5k / LOD2 box |
| bld_laboratory | Laboratory | EXISTS | 14000 | Box | None | LOD0 14k / LOD1 5k / LOD2 box |
| bld_radar_station | Radar Station | PLANNED | 9000 | Cylinder + Box | Optional dish rotation | LOD0 9k / LOD1 3k / LOD2 box |
| bld_warehouse | Warehouse | EXISTS | 11000 | Box | None | LOD0 11k / LOD1 4k / LOD2 box |
| bld_abandoned_house | Abandoned House | PLANNED | 8000 | Box | None | LOD0 8k / LOD1 2.5k / LOD2 box |
| bld_defense_tower | Defense Tower | PLANNED | 8000 | Cylinder | None | LOD0 8k / LOD1 3k / LOD2 box |
| bld_military_shelter | Military Shelter | PLANNED | 6000 | Box | None | LOD0 6k / LOD1 2k / LOD2 box |

### bld_headquarters — Headquarters
- **Açıklama:** Main command building of the base; grows through 7 visual tiers.
- **Üretim promptu (EN):** `fortified military command center with a radar dish, concrete bunker base, antenna tower, sandbag ring, flag mast, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_headquarters.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_headquarters_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 18000 üçgen (LOD0)
- **Collider:** Box (footprint) + Mesh for tower
- **Rig:** None
- **Animasyon:** Building Upgrade (tier swap)
- **LOD:** LOD0 18k / LOD1 6k / LOD2 box
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive composite, Phase 02.5; real art pending)

### bld_hospital — Hospital
- **Açıklama:** Military field hospital that heals injured troops.
- **Üretim promptu (EN):** `military field hospital with a red cross, helipad on the roof, ambulance, white and olive tents attached, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_hospital.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_hospital_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 14000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 14k / LOD1 5k / LOD2 box
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive composite)

### bld_barracks — Barracks
- **Açıklama:** Trains infantry and support troops.
- **Üretim promptu (EN):** `long low military barracks with a stepped roof, bunk-house windows, equipment crates, training obstacle at the side, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_barracks.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_barracks_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 12k / LOD1 4k / LOD2 box
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive composite)

### bld_tank_factory — Tank Factory
- **Açıklama:** Builds armored vehicles.
- **Üretim promptu (EN):** `heavy industrial vehicle workshop with a wide hangar door, overhead crane, tank turret on a pedestal, fuel drums, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_tank_factory.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_tank_factory_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 16000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 16k / LOD1 5.5k / LOD2 box
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### bld_laboratory — Laboratory
- **Açıklama:** Research laboratory.
- **Üretim promptu (EN):** `sealed biohazard research laboratory with a glass dome, reactor tank, hazard stripes, antenna and air filters, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_laboratory.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_laboratory_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 14000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 14k / LOD1 5k / LOD2 box
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive composite)

### bld_radar_station — Radar Station
- **Açıklama:** Radar and mission building.
- **Üretim promptu (EN):** `military radar station with a large rotating dish on a steel tower, control container, cables and solar panel, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_radar_station.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_radar_station_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 9000 üçgen (LOD0)
- **Collider:** Cylinder + Box
- **Rig:** Optional dish rotation
- **Animasyon:** Dish rotation loop
- **LOD:** LOD0 9k / LOD1 3k / LOD2 box
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### bld_warehouse — Warehouse
- **Açıklama:** Global resource storage.
- **Üretim promptu (EN):** `gabled metal warehouse hangar with a loading ramp, stacked shipping containers and pallets, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_warehouse.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_warehouse_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 11000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 11k / LOD1 4k / LOD2 box
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive composite)

### bld_abandoned_house — Abandoned House
- **Açıklama:** World-map ruin / exploration site.
- **Üretim promptu (EN):** `ruined two-story suburban house, broken windows, collapsed roof corner, overgrown vines, boarded door, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_abandoned_house.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_abandoned_house_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 8000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** None
- **LOD:** LOD0 8k / LOD1 2.5k / LOD2 box
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### bld_defense_tower — Defense Tower
- **Açıklama:** Base defense structure that adds firepower in base-defense waves.
- **Üretim promptu (EN):** `armored guard tower with a machine-gun nest on top, reinforced concrete legs, searchlight, sandbags, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_defense_tower.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_defense_tower_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 8000 üçgen (LOD0)
- **Collider:** Cylinder
- **Rig:** None
- **Animasyon:** Turret recoil (optional)
- **LOD:** LOD0 8k / LOD1 3k / LOD2 box
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### bld_military_shelter — Military Shelter
- **Açıklama:** Small shelter / fob building for territory control.
- **Üretim promptu (EN):** `compact prefab military shelter with corrugated roof, camouflage net, ammo crates and a flag, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Buildings/bld_military_shelter.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Buildings/bld_military_shelter_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 6000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Building Upgrade
- **LOD:** LOD0 6k / LOD1 2k / LOD2 box
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED


## Characters (7)

| Asset ID | Ad | Durum | Poligon bütçesi | Collider | Rig | LOD |
|---|---|---|---|---|---|---|
| chr_commander | Military Commander | EXISTS | 12000 | Capsule | Generic humanoid (18 bones) | LOD0 12k / LOD1 5k |
| chr_sniper | Female Sniper | EXISTS | 12000 | Capsule | Generic humanoid (18 bones) | LOD0 12k / LOD1 5k |
| chr_medic | Combat Medic | EXISTS | 12000 | Capsule | Generic humanoid (18 bones) | LOD0 12k / LOD1 5k |
| chr_engineer | Engineer | EXISTS | 12000 | Capsule | Generic humanoid (18 bones) | LOD0 12k / LOD1 5k |
| chr_infantry | Infantry Soldier | PLANNED | 6000 | Capsule | Generic humanoid (18 bones) | LOD0 6k / LOD1 2.5k / LOD2 imposter |
| chr_heavy_infantry | Heavy Infantry | PLANNED | 7000 | Capsule | Generic humanoid (18 bones) | LOD0 7k / LOD1 3k / LOD2 imposter |
| chr_special_forces | Special Forces | PLANNED | 7000 | Capsule | Generic humanoid (18 bones) | LOD0 7k / LOD1 3k / LOD2 imposter |

### chr_commander — Military Commander
- **Açıklama:** Marcus: infantry commander hero.
- **Üretim promptu (EN):** `male military commander in a combat uniform, plate carrier, cap, confident A-pose, humanoid proportions, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_commander.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_commander_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death, Hero Preview
- **LOD:** LOD0 12k / LOD1 5k
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (Commander Pack, marcus.fbx)

### chr_sniper — Female Sniper
- **Açıklama:** Raven: sniper hero.
- **Üretim promptu (EN):** `female sniper in a ghillie-style tactical suit, long rifle on the back, hooded, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_sniper.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_sniper_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death, Hero Preview
- **LOD:** LOD0 12k / LOD1 5k
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (Commander Pack, raven.fbx)

### chr_medic — Combat Medic
- **Açıklama:** Mira: medic hero.
- **Üretim promptu (EN):** `combat medic with a red cross armband, medical backpack, helmet, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_medic.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_medic_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death, Hero Preview
- **LOD:** LOD0 12k / LOD1 5k
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (Commander Pack, mira.fbx)

### chr_engineer — Engineer
- **Açıklama:** Engineer hero.
- **Üretim promptu (EN):** `military engineer with a toolbelt, welding goggles on the forehead, work gloves, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_engineer.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_engineer_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death, Hero Preview
- **LOD:** LOD0 12k / LOD1 5k
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (Commander Pack, engineer.fbx)

### chr_infantry — Infantry Soldier
- **Açıklama:** Standard infantry troop model (shared across tiers with material swaps).
- **Üretim promptu (EN):** `standard infantry soldier with helmet, rifle, light plate carrier, A-pose, plain material zones for tier recolor, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_infantry.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_infantry_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 6000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death
- **LOD:** LOD0 6k / LOD1 2.5k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### chr_heavy_infantry — Heavy Infantry
- **Açıklama:** Armored heavy infantry troop.
- **Üretim promptu (EN):** `heavily armored infantry with a full helmet, shield or heavy machine gun, bulky plates, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_heavy_infantry.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_heavy_infantry_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 7000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death
- **LOD:** LOD0 7k / LOD1 3k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### chr_special_forces — Special Forces
- **Açıklama:** Elite troop and commander variant.
- **Üretim promptu (EN):** `special forces operator with night-vision goggles, balaclava, compact carbine, tactical vest, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Characters/chr_special_forces.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Characters/chr_special_forces_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 7000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death
- **LOD:** LOD0 7k / LOD1 3k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED


## Zombies (5)

| Asset ID | Ad | Durum | Poligon bütçesi | Collider | Rig | LOD |
|---|---|---|---|---|---|---|
| zmb_walker | Walker | PLANNED | 5000 | Capsule | Generic humanoid (18 bones) | LOD0 5k / LOD1 2k / LOD2 imposter |
| zmb_runner | Runner | PLANNED | 5000 | Capsule | Generic humanoid (18 bones) | LOD0 5k / LOD1 2k / LOD2 imposter |
| zmb_armored | Armored Zombie | PLANNED | 6500 | Capsule | Generic humanoid (18 bones) | LOD0 6.5k / LOD1 2.5k / LOD2 imposter |
| zmb_toxic | Toxic Zombie | PLANNED | 6000 | Capsule | Generic humanoid (18 bones) | LOD0 6k / LOD1 2.5k / LOD2 imposter |
| zmb_mutant_boss | Mutant Boss | PLANNED | 25000 | Capsule (large) | Generic or custom (24 bones) | LOD0 25k / LOD1 9k / LOD2 imposter |

### zmb_walker — Walker
- **Açıklama:** Slow basic zombie.
- **Üretim promptu (EN):** `slow shambling zombie in torn civilian clothes, grey skin, hunched posture, A-pose, no gore excess, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Zombies/zmb_walker.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Zombies/zmb_walker_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 5000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Attack, Hit, Death, Spawn
- **LOD:** LOD0 5k / LOD1 2k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### zmb_runner — Runner
- **Açıklama:** Fast zombie.
- **Üretim promptu (EN):** `lean aggressive sprinting zombie, emaciated, bent forward, torn tracksuit, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Zombies/zmb_runner.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Zombies/zmb_runner_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 5000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Run, Attack, Hit, Death, Spawn
- **LOD:** LOD0 5k / LOD1 2k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### zmb_armored — Armored Zombie
- **Açıklama:** Tough zombie that resists infantry.
- **Üretim promptu (EN):** `zombie wearing scavenged riot armor and a helmet, bulky, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Zombies/zmb_armored.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Zombies/zmb_armored_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 6500 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Attack, Hit, Death, Spawn
- **LOD:** LOD0 6.5k / LOD1 2.5k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### zmb_toxic — Toxic Zombie
- **Açıklama:** Zombie that weakens attackers.
- **Üretim promptu (EN):** `zombie with glowing green toxic pustules and a leaking chemical tank on its back, A-pose, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Zombies/zmb_toxic.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Zombies/zmb_toxic_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 6000 üçgen (LOD0)
- **Collider:** Capsule
- **Rig:** Generic humanoid (18 bones)
- **Animasyon:** Idle, Walk, Attack, Hit, Death, Spawn
- **LOD:** LOD0 6k / LOD1 2.5k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### zmb_mutant_boss — Mutant Boss
- **Açıklama:** Titan / Alpha mutant boss.
- **Üretim promptu (EN):** `giant mutated brute with oversized arms, exposed armor plates grown into the flesh, glowing cracks, intimidating A-pose, 3x human height, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Zombies/zmb_mutant_boss.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Zombies/zmb_mutant_boss_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 25000 üçgen (LOD0)
- **Collider:** Capsule (large)
- **Rig:** Generic or custom (24 bones)
- **Animasyon:** Idle, Walk, Attack, Roar, Hit, Death, Spawn
- **LOD:** LOD0 25k / LOD1 9k / LOD2 imposter
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED


## Vehicles (5)

| Asset ID | Ad | Durum | Poligon bütçesi | Collider | Rig | LOD |
|---|---|---|---|---|---|---|
| veh_truck | Military Truck | PLANNED | 9000 | Box | Wheel rotation (separate meshes) | LOD0 9k / LOD1 3k |
| veh_tank | Tank | PLANNED | 14000 | Box | Turret and barrel as separate transforms | LOD0 14k / LOD1 5k |
| veh_helicopter | Helicopter | PLANNED | 12000 | Box | Rotors as separate transforms | LOD0 12k / LOD1 4k |
| veh_drone | Drone | EXISTS | 4000 | Sphere | Rotors as separate transforms | LOD0 4k / LOD1 1.5k |
| veh_armored | Armored Vehicle | PLANNED | 11000 | Box | Wheel rotation (separate meshes) | LOD0 11k / LOD1 4k |

### veh_truck — Military Truck
- **Açıklama:** Logistics and gathering convoy vehicle.
- **Üretim promptu (EN):** `six-wheel military cargo truck with a canvas cover, olive drab, mud splatter, separated wheels, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Vehicles/veh_truck.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Vehicles/veh_truck_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 9000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** Wheel rotation (separate meshes)
- **Animasyon:** Vehicle Movement (wheels), Resource Collection
- **LOD:** LOD0 9k / LOD1 3k
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### veh_tank — Tank
- **Açıklama:** Main battle tank troop model.
- **Üretim promptu (EN):** `modern main battle tank with a separated turret and barrel, tracks, reactive armor tiles, olive drab, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Vehicles/veh_tank.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Vehicles/veh_tank_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 14000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** Turret and barrel as separate transforms
- **Animasyon:** Vehicle Movement, Fire recoil
- **LOD:** LOD0 14k / LOD1 5k
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### veh_helicopter — Helicopter
- **Açıklama:** Scout and attack helicopter.
- **Üretim promptu (EN):** `military attack helicopter with a separated main rotor and tail rotor, stub wings with rocket pods, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Vehicles/veh_helicopter.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Vehicles/veh_helicopter_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 12000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** Rotors as separate transforms
- **Animasyon:** Rotor spin, Hover bob
- **LOD:** LOD0 12k / LOD1 4k
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### veh_drone — Drone
- **Açıklama:** Recon / combat drone.
- **Üretim promptu (EN):** `quadcopter combat drone with four separated rotors, camera gimbal, small payload rail, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Vehicles/veh_drone.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Vehicles/veh_drone_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 4000 üçgen (LOD0)
- **Collider:** Sphere
- **Rig:** Rotors as separate transforms
- **Animasyon:** Rotor spin, Hover bob
- **LOD:** LOD0 4k / LOD1 1.5k
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (recon_drone.fbx, Commander Pack props)

### veh_armored — Armored Vehicle
- **Açıklama:** Armored personnel carrier.
- **Üretim promptu (EN):** `eight-wheel armored personnel carrier with a remote weapon station on the roof, olive drab, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Vehicles/veh_armored.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Vehicles/veh_armored_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 11000 üçgen (LOD0)
- **Collider:** Box
- **Rig:** Wheel rotation (separate meshes)
- **Animasyon:** Vehicle Movement (wheels)
- **LOD:** LOD0 11k / LOD1 4k
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED


## Environment (8)

| Asset ID | Ad | Durum | Poligon bütçesi | Collider | Rig | LOD |
|---|---|---|---|---|---|---|
| env_trees | Trees | PLANNED | 2500 | None (decor) | None | LOD0 2.5k / LOD1 800 / billboard |
| env_roads | Roads | PLANNED | 800 | Plane | None | Single LOD |
| env_barricades | Barricades | PLANNED | 1200 | Box | None | LOD0 1.2k / LOD1 400 |
| env_containers | Containers | PLANNED | 1500 | Box | None | LOD0 1.5k / LOD1 300 |
| env_sandbags | Sandbags | EXISTS | 900 | Box | None | LOD0 900 / LOD1 300 |
| env_ruins | Ruins | PLANNED | 6000 | Mesh (simplified) | None | LOD0 6k / LOD1 2k |
| env_street_lights | Street Lights | PLANNED | 900 | Cylinder | None | LOD0 900 / LOD1 300 |
| env_crates | Military Crates | EXISTS | 700 | Box | None | LOD0 700 / LOD1 250 |

### env_trees — Trees
- **Açıklama:** Dead and pine trees for the map border.
- **Üretim promptu (EN):** `set of three low-poly dead trees and one pine, sparse leaves, game-ready, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_trees.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_trees_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 2500 üçgen (LOD0)
- **Collider:** None (decor)
- **Rig:** None
- **Animasyon:** Wind sway (shader)
- **LOD:** LOD0 2.5k / LOD1 800 / billboard
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_roads — Roads
- **Açıklama:** Modular road tiles.
- **Üretim promptu (EN):** `modular cracked asphalt road tile set (straight, corner, T-junction) with worn lane markings, tileable, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_roads.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_roads_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 800 üçgen (LOD0)
- **Collider:** Plane
- **Rig:** None
- **Animasyon:** None
- **LOD:** Single LOD
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_barricades — Barricades
- **Açıklama:** Defensive barricades.
- **Üretim promptu (EN):** `set of concrete jersey barriers and welded steel hedgehog barricades, weathered, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_barricades.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_barricades_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 1200 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** None
- **LOD:** LOD0 1.2k / LOD1 400
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_containers — Containers
- **Açıklama:** Shipping containers.
- **Üretim promptu (EN):** `set of rusty shipping containers in three colors, stackable, door detail, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_containers.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_containers_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 1500 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** None
- **LOD:** LOD0 1.5k / LOD1 300
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_sandbags — Sandbags
- **Açıklama:** Sandbag walls.
- **Üretim promptu (EN):** `modular sandbag wall pieces (straight, corner, bunker nest), tileable burlap material, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_sandbags.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_sandbags_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 900 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** None
- **LOD:** LOD0 900 / LOD1 300
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive props in the base environment)

### env_ruins — Ruins
- **Açıklama:** Collapsed building ruins for exploration sites.
- **Üretim promptu (EN):** `collapsed concrete building ruins with exposed rebar, rubble piles and broken walls, modular pieces, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_ruins.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_ruins_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 6000 üçgen (LOD0)
- **Collider:** Mesh (simplified)
- **Rig:** None
- **Animasyon:** None
- **LOD:** LOD0 6k / LOD1 2k
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_street_lights — Street Lights
- **Açıklama:** Street lamp posts.
- **Üretim promptu (EN):** `bent and intact street light posts, weathered, one with a flickering lamp head as a separate mesh, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_street_lights.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_street_lights_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 900 üçgen (LOD0)
- **Collider:** Cylinder
- **Rig:** None
- **Animasyon:** Flicker (emission)
- **LOD:** LOD0 900 / LOD1 300
- **Lisans durumu:** YOK (üretilmedi); harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** PLANNED

### env_crates — Military Crates
- **Açıklama:** Supply and ammo crates.
- **Üretim promptu (EN):** `set of olive-green military supply crates, ammo boxes and fuel barrels with stencil-free markings, semi-realistic PBR, modern military zombie apocalypse, worn olive-drab and steel palette, game-ready mobile asset, clean quad topology, single mesh with separated material slots, isometric-camera-friendly silhouette, no text or logos, no copyrighted designs`
- **Model yolu:** `Assets/_Game/Art/Models/Environment/env_crates.fbx`
- **Doku yolu:** `Assets/_Game/Art/Textures/Environment/env_crates_*.png` (BaseColor, Normal, ORM)
- **Ölçek:** gerçek dünya metre (insan ~1,8 m; araç/bina gerçek oranlı)
- **Hedef poligon:** 700 üçgen (LOD0)
- **Collider:** Box
- **Rig:** None
- **Animasyon:** Resource Collection (open lid)
- **LOD:** LOD0 700 / LOD1 250
- **Lisans durumu:** proje içi üretim, lisans sorunu yok; harici üretimde lisans ASSET_REGISTER.md'ye işlenecek
- **Durum:** EXISTS (primitive props)


## Animasyon, efekt ve ses ihtiyaçları

- **Animasyon:** Idle, Walk, Run, Attack, Hit, Death, Hero Preview, Building Upgrade, Resource Collection, Vehicle Movement. Komutan paketinde 6 kahraman için 8 klip (Idle/Walk/Run/Aim/Attack/Reload/Hit/Death) VAR; diğer karakter ve zombiler PLANNED.
- **Görsel efekt (VFX):** Combat, Explosion, Resource Collection, Upgrade, Hero Unlock, Legendary Reward, Zombie Spawn, UI Transition. Hepsi PLANNED; mevcut: yalnız UI geçiş animasyonları (UIPanel) ve inşaat sayaç efektleri.
- **Ses:** Base Ambience, Zombie Ambience, Military Sounds, Combat Music, Main Menu Music, Button Sounds, Reward Sounds. Ses dosyası YOK; yayın sürümünde yalnız ticari lisanslı içerik kullanılır.

## Özet
- Toplam planlanan 3D varlık: 35, projede (yer tutucu dahil) mevcut: 12, üretilmesi gereken: 23.
