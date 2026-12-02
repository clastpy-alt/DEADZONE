# GENESIS_AUDIT — DEADZONE: LAST EMPIRE

Tarih: 2026-12-02 · Kapsam: 1.txt–8.txt, tüm Unity projesi, mevcut kayıt/test raporları · Unity 6000.6.10f1

> Bu denetim kod incelemesi + gerçek build + otomatik test kanıtlarına dayanır. Cihaz (Android) ölçümü yoktur; simülasyon ile gerçek çok oyunculu ayrımı açıkça yazılmıştır.

## 1. Kanıt özeti

| Kanıt | Sonuç |
| --- | --- |
| Windows Playtest v0.20.0 | **287 MB**, 2026-12-02 15:18; `-hqtour` + `-logintour` **RESULT: PASS** |
| Tam EditMode | **1252 test / 1250 geçti / 0 hata / 2 atlandı** |
| Tam PlayMode | **122 / 119 / 0 hata / 3 atlandı** |
| Temiz klon (son HEAD) | EM **1252 / 1235 / 0 / 17**, PM **122 / 114 / 0 / 8** |
| Grafik presetleri (PC) | LOW **30,0**, MEDIUM **45,0**, HIGH **60,0** FPS; p99 33,37/22,23/16,77 ms; ~225 MB |
| Statik varlık denetimi | 401 MB Assets; 0 çift GUID; 0 boş materyal; 0 oyun scripti kırık referansı; 94 placeholder; 10 MB üzeri dosya yok |
| Bilinen çözülemeyen referans | 21 kayıt (eski URP/TMP/şablon); oyun prefab'ı değil |

## 2. TXT durum tablosu

| TXT | Kod çekirdeği | Kalan iş | Durum |
| --- | --- | --- | --- |
| 1.txt | WM.01–WM.09 çekirdek, dünya mantığı, savaş, görev, kalkan/keşif/taşınma servisleri | Servislerin oyuna bağlanması; 1200×1200 dünyanın oynanabilir render'ı; ordu 3D modelleri; gerçek çok oyunculu | **Kısmi** |
| 2.txt | İttifak üyelik/rütbe/teknoloji/yardım/mağaza/rally/garnizon/titan/yarış, amblem (yeni) | Rally/boss animasyon-VFX, premium sanat, gerçek sunucu | **Kısmi** |
| 3.txt | Etkinlik takvimi, WS puanlama, çark, giriş ödülleri, paketler | WS savaş alanı görselleri/UI, çark UI/animasyon, premium ödül animasyonları, sunucu sıralaması | **Kısmi** |
| 4.txt | VIP ilerleme/avantajlar/mağaza/Battle Pass/ilk satın alma ödülü | VIP seviye atlama animasyonu, ilk satın alma sinematiği, mağaza VFX | **Kısmi** |
| 5.txt | Kimlik/ortam/zaman koruması/sunucu seçimi/sosyal grafik (yerel) | Sohbet/PM/arkadaş/profil/sıralama UI, push, bulut kayıt, sunucu, anti-cheat, yeniden bağlanma | **Kısmi** |
| 6.txt | — | Dosya 0 bayt | **Boş** |
| 7.txt | Gece/gündüz, hava, splash, sinematik prolog, giriş, sesler, VFX, proplar, dokümanlar | Profesyonel komutan/zombi/boss modelleri ve animasyonları, lisanslı ses, gerçek 3D sinematik | **Kısmi** |
| 8.txt | — | `ArtIncoming/DEADZONE_Pack_01` yok (B-034) | **Bloke** |

## 3. Bulgular (öncelik sıralı)

### P0 — Oyunu kıran
- **Yok.** Derleme 0 hata; iki tam kapı ve temiz klon PASS; iki gerçek build turu PASS.

### P1 — Kopuk / oyuncuya ulaşmayan sistemler
1. **Kalkan, keşif ve taşınma servisleri oyuna bağlı değil.** `WorldShieldService`, `WorldScoutService`, `WorldRelocationService` yalnız `World/WorldSupport.cs` içinde tanımlı; `Game` ve UI'da hiç referans yok (grep: 0 harici kullanım). Testleri var, oyuncu erişemiyor.
2. **Büyük dünya oynanmıyor.** `WorldGrid` 1200×1200 mantığı hazır; gerçek oynanış 32×32 ev haritasında. Render/streaming WM.08'e ertelenmiş.
3. **Sohbet, özel mesaj, arkadaş, profil istatistikleri ve sıralama UI'ı yok.** `SocialGraphService`/`AllianceSocialService` yerel mantık sağlıyor; ekran yok (grep: Leaderboard ekranı 0).
4. **VIP seviye atlama animasyonu ve ilk satın alma sinematiği yok** (`VipLevelUp`/`FirstPurchaseCinematic`: 0 dosya).
5. **WS savaş alanı görsel katmanı yok** (`WsBattlefield`: 0 dosya); puanlama çekirdeği var.
6. **Ordu/araç/zombi/boss animasyonları sınırlı:** zombi hattı temel Idle/Walk/Attack/Death; komutan zengin idle/zafer yok; boss görselleri yalnız Golem önizleme.
7. **Gerçek çok oyunculu yok:** tüm ittifak/bölge/sezon/WS yerel simülasyon; `SERVER_DECISION.md` karar bekliyor. Simülasyon gerçek sunucu gibi sunulmuyor (doğru).

### P2 — Görsel / kullanılabilirlik
1. 94 placeholder dosya (`_PH`); ikonlar, ortam, portreler prototip.
2. 21 eski URP/TMP/şablon referansı (oyun prefab'ı değil).
3. İki ayrı ses ön ucu: `AudioDirector` (Sfx/müzik) ve `Audio/SoundService` (isimli yer tutucu tonlar); birleştirme adayı.
4. Android cihaz FPS/RAM/dokunma ölçümü yok (TOOL-006).
5. 60 dk soak/uzun oturum testi yok.

### P3 — Küçük
1. `InitTestScene*.unity` geçici test sahneleri Assets kökünde (build'e girmiyor).
2. Bazı ekranlarda bilgi yoğunluğu yüksek.

## 4. Öncelikli görev planı

| # | Görev | Kabul ölçütü |
| --- | --- | --- |
| G-01 | Kalkan/keşif/taşınma servislerini `Game`e bağla + dünya haritasında operasyon paneli | Oyuncu kalkan durumunu görür; keşif gönderebilir; taşınma çalışır; testler geçer |
| G-02 | Sosyal ekran (sohbet/arkadaş/PM/profil/sıralama yerel) | Gerçek ekran, TR/EN, kayıt, testler |
| G-03 | VIP seviye atlama + ilk satın alma sunumu | Animasyon/sunum gerçek ekranda, atlanabilir |
| G-04 | WS savaş alanı görsel katmanı | Savaş alanı sahnesi/UI, puanlama ile bağlantılı |
| G-05 | Komutan/zombi/boss model ve animasyon üretimi | Blender/Fab, LOD, gerçek build'de görünür |
| G-06 | 1200×1200 dünya render/streaming | Chunk streaming görünür, performans bütçesi içinde |
| G-07 | Gerçek backend (Nakama) | Sunucu kararı + yetkili doğrulama; aksi halde simülasyon etiketi |
| G-08 | Cihaz ölçümü, soak testi | Android cihazda FPS/RAM/ısı raporu |

## 5. Dürüst sınırlar

- Yukarıdaki P0 yokluğu yalnız mevcut otomatik test + Windows build kanıtı içindir; gerçek Android cihaz ve gerçek çok oyunculu doğrulaması yapılmadı.
- 8.txt paketi gelmeden ikon atlası/arka plan entegrasyonu yapılmaz.
- Bu denetimde yeni sistem eklemek yerine kopuk sistemleri bağlamak esastır; önce G-01 ele alınır.

## 6. Phase 02 ilerlemesi (2026-12-02)

- **G-01 kısmi:** `WorldShieldService`, `WorldScoutService`, `WorldRelocationService` artık `Game.Shield/Scouts/Relocation` olarak bağlı. Dünya haritasında operasyon satırı kalkan/keşif/üs durumunu gösteriyor (`world.ops.*`), PlayMode harita testleri 5/5. Eylem arayüzü (kalkan verme, keşif gönderme, taşınma) büyük dünya oynanışı gelmeden açılmıyor; sahte buton yok.

## 7. Phase 03 gerçek oyuncu gözlemi (build 15:57)

Kanıt: `Docs/Screenshots/genesis/01_base.png`, `02_world_map.png`; `Docs/Screenshots/hq_v7`, `login/build`, `intro/01_intro.png`.

- **Üs ilk bakış:** kaynak sayaçları, bina seviye rozetleri ve yan sekmeler okunaklı; üs propları görünür. Geliştirme build'i filigranı ("Development Build") alt navigasyonun sağ köşesini örtüyor; bu yalnız development build'e özgüdür, yayın build'inde görünmez.
- **Dünya haritası:** koordinat/bölge çipi, 32×32 minimap ve operasyon satırı görünür. **Gerçek hata bulundu ve düzeltildi:** ev haritası koordinatı (16:16) büyük dünya bölgesi sanılıp "Çöl Çoraklığı" yazıyordu; artık "Hayatta Kalanların Bölgesi".
- **HQ turu:** 8 durum PASS; yükseltme, gereksinim, maliyet, inşaat ve seviye 30 akışı gerçek exe'de çalışıyor.
- **Giriş/sinematik:** Sinematik ve giriş ekranı gerçek build'de açılıyor; sunucu seçimi kaydediliyor.
- **Oyuncu açısından eksik:** dünya haritasında büyük dünya (1200×1200) görünmüyor; sosyal/sohbet/sıralama ekranları yok; VIP/WS sunumları yok. Bunlar G-02…G-04 kapsamında.

### Phase 07 ilk düzeltme
- Envanterdeki "HIZLANDIRMA" hızlı eylem düğmesi alt navigasyonun etiketlerini örtüyordu; navigasyonun üstüne taşındı (y=190). İçerik kaydırılabilir olduğu için son satırın bir kısmını örtebilir; kalıcı çözüm için envanter içerik alt boşluğu ileride eklenecek.

## 8. Phase 08–09 çıktıları
- `GENESIS_BALANCE_REVIEW.md`: gelir oranı %71 (hedef ≥%35), VIP/etkinlik/araştırma süre riskleri ve **onay bekleyen** öneriler. Onaylı denge değiştirilmedi.
- `GENESIS_MULTIPLAYER_READINESS.md`: Nakama 3.42 compose dosyası var fakat **sunucu çalışmıyor** (7350 kapalı); istemci ve tüm sosyal/ittifak/WS yerel simülasyon. Gerçek çok oyunculu doğrulama yok; altyapı başlatma kullanıcı onayına bağlı.

### Phase 04/06 ilk sunum: VIP seviye atlama (G-03 kısmi)
- `VipLevelUpPresenter`: VIP seviyesi gerçekten artınca altın banner, açılan avantajlar, dokunuşla/2,6 sn sonra kapanır; reduced-motion'da pulsuz. İlk kayıt yüklemesi sessiz.
- Kanıt: `Docs/Screenshots/vip/01_vip_levelup.png`; `VipLevelUpPlayModeTests` 1/1. İlk satın alma sinematiği ve emblem geçişi hâlâ yok.
