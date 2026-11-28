1	# ASSET_REGISTER
2	Tüm 3D modeller ve ikonlar PLACEHOLDER'dır: Unity primitiflerinden (Cube, Cylinder, Sphere, Capsule) Editor kodu ile üretilir; harici model, doku, ses, font veya ücretli varlık YOKTUR. Hepsi proje sahibine aittir (üretim kodu bu repodadır). Ticari yayın öncesi PHASE 09'da değiştirilecek.
3	
4	| Varlık | Durum | Kaynak / Lisans |
5	|---|---|---|
6	| 7 işlevsel bina (HQ, Kışla, Hastane, Lab, Çiftlik, Çelik Fab., Depo) + `Details_PH` (pencere, kapı çerçevesi, saçak, havalandırma, anten, HQ çanağı/direği) | Placeholder | Unity primitifleri, kendi içeriğimiz |
7	| "Military Base Props [PLACEHOLDER]": helikopter pisti, varil kümeleri, çit, jeneratör, radar çanağı, çalılar | Placeholder | Unity primitifleri, kendi içeriğimiz |
8	| Duvar, yol, kule, lamba, ağaç, kamyon, tank, konteyner, ev | Placeholder | Unity primitifleri, kendi içeriğimiz |
9	| PHASE 02.5: 7 bina için `Mil_Visual` (Core + Tier1..7), birleştirilmiş mesh asset'leri `Art/Models/Generated/` (bina başına yaklaşık 30–35; toplam boyut henüz ölçülmedi) | Geçici (Blender yok) | Unity primitifleri + Editor kodu, kendi içeriğimiz |
10	| PHASE 02.5: 25 `Mil_*` materyal (renk + metallic/smoothness, doku yok) | Geçici | Unity'nin yerleşik URP/Lit shader'ı, kendi içeriğimiz |
11	| Malzemeler (URP/Lit, düz renk) | Placeholder | Unity'nin yerleşik URP shader'ı, kendi içeriğimiz |
12	| UI ikonları (binalarda 2 harflik etiket, ör. "FD") | Placeholder (metin) | Kendi içeriğimiz |
13	| Yazı tipi | Unity'nin TMP varsayılanı (LiberationSans SDF) | SIL OFL (Unity paketiyle gelir; üçüncü taraf ekleme yok) |
14	| Ses / VFX | Yok | — |
15	
16	Mobil uyumluluk notları: URP, çoğu prop `BatchingStatic`, gölge ve ışık sayısı düşük; gerçek cihaz performansı ölçülmedi.
17	
18	PHASE 02.5–09: Blender 5.3.0 kurulu; bazı FBX prototipler `Art/` altında (kendi üretimimiz). Nihai zombi hedefi: **FREE Zombie Male AAB** stil referansı (Asset Store; henüz import yok, lisans PHASE 09’da). Harici ticari model satın alınmadı. Tüm harici varlıklar lisansıyla buraya işlenir.
19	
20	
21	PHASE 02.5 eklenenler (hepsi kendi üretimimiz, dış varlık yok): 34 prosedürel SDF ikon PNG'si (`Resources/Icons`, `UiIconGenerator`); 25 `Mil_*` materyal; 7 bina için `Mil_Visual` prosedürel modeller (Unity içinde); URP_Low/Medium/High varlıkları; `GraphicsProfiles`; LOD1 kutu vekilleri (`Mil_LOD1`). Dış lisanslı varlık: yok.
22	
23	- [PLACEHOLDER] Assets/_Game/Art/UI/AppIcon_PH.png: ureticilen Windows uygulama ikonu (DEADZONE logosu yok); kendi uretimimiz, lisans sorunu yok. Logo gelince degistirilir.
24	
25	- [PLACEHOLDER] Scripts/Core/ProceduralAudio.cs: sentezlenmis ses efektleri ve dongu muzikleri (dosya yok, kurulum boyutuna etki etmez); lisans sorunu yok. Yayin surumunde lisansli muzik/ses ile degistirilecek.
26	
27	## Blender uretimi (kendi icerigimiz, harici/lisansli dis varlik yok)
28	- Art/Models/BlenderBuildings/ (Barracks, FoodFarm, Headquarters, Hospital, ResearchLab, SteelFactory, Warehouse .fbx): ArtSource/Blender/build_base_buildings.py ile uretildi; sahibi proje. Durum: PROTOTIP (kalite dogrulama ART_PRODUCTION_PIPELINE.md).
29	- Art/Commanders/Models/ (marcus, mira, nyx, raven, viktor, engineer .fbx) ve Art/Commanders/Props/ (fictional_rocket.fbx, recon_drone.fbx): kendi uretimimiz, kurgusal tasarim; Generic rig (eski). Portreler Art/Commanders/Portraits/.
30	- Art/Characters/Marcus/Marcus_Proto.fbx: marcus.fbx'ten Tools/Blender/clean_character.py ile temizlenmis (serseri Icosphere silindi) Humanoid prototip; kendi icerigimiz.
31	
32	- [PLACEHOLDER] Art/Effects/SoftDot_PH.png, Fx_Additive_PH.mat ve Prefabs/Effects/Fx_*_PH.prefab: MobileEffectsTools ile uretilen mobil parcacik efektleri; kendi icerigimiz. Harici doku/model/animasyon (Mixamo, Poly Haven, ambientCG, Meshy) henuz EKLENMEDI.
33	- PHASE 09.5 kalite ornegi (kendi uretimimiz, harici varlik/lisansli doku YOK; Tools/Blender/build_*.py ile Blender 5.3'te uretilir, dokular Cycles ile pisirilir): Art/Showcase/HQ/Headquarters_Q.fbx (+ _BaseMap/_Emission.png), Art/Showcase/Tile/Tile_Q.fbx (+ dokular), Art/Characters/Marcus_Q/Marcus_Q.fbx (+ _BaseMap.png; mevcut Marcus iskeleti ve animasyonlari korunur). Durum: ONAY BEKLIYOR; oyundaki prefab/sahneler degistirilmedi.
34

- [PLACEHOLDER] Dünya haritası 3D (WorldMapView/Terrain/Markers): tüm geometri ve doku çalışma zamanında koddan üretilir (primitifler, prosedürel doku); harici varlık, lisans veya kurulum boyutu etkisi yok. Gerçek zombi/bina modelleri PHASE 09'da `WorldMapMarkers` içinde değiştirilir.

- [HARICI, KULLANILMIYOR] Assets/Mountain Terrain rocks and tree/ (Jermesa Studio, Unity Asset Store "Mountain Terrain, Rocks and Tree" 3.0, ücretsiz; kullanıcı hesabından 2026-11-28 alındı, yaklaşık 56 MB): 4 kaya seti, dağ arazisi, 1 ağaç, PBR dokular, örnek sahne ve kamera scriptleri. Standard/Built-in malzemeler (URP'de pembe olabilir). Henüz oyunda kullanılmıyor; kullanılacaksa URP malzeme dönüşümü ve doku küçültme gerekir. Lisans: Asset Store EULA, ticari kullanım için lisans metni onaylanmalı.
