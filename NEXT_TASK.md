# NEXT_TASK — Sıradaki görev

Güncelleme 2026-11-28 · v0.13.x · EditMode 566/566, PlayMode 52/52 (+1 isteğe bağlı) · kalite turu: UI metinleri Loc üzerinden, sabit metin yalnız UIGallery örnek toast; açık hata yok. Kalan işler onay/cihaz/lisans/sunucu bekliyor.

Yeni oturumda CLAUDE.md, AGENTS.md, bu dosya ve TASK_STATUS.md'yi oku.

## Durum

- Altı kahraman veri tabanında. Marcus, Raven ve Viktor başlangıç kadrosunda, diğer üçü alımla veya parçayla açılır.
- Olasılıklar R %60, SR %30, SSR %9, UR %1. Ücretsiz alım 00.00 UTC’de yenilenir. Varsayılan ödül bir bilet ve kilitli kahraman başına açılma eşiğine kadar en fazla beş parçadır.
- Save V6, V5 ilerlemesini korur. 219 EditMode ve 34 PlayMode testi geçti. Bir isteğe bağlı ekran görüntüsü testi Explicit olarak bekliyor.
- Windows derlemesi 127,6 MB ve 0 hata.
- Android kurulu boyutu ve cihaz performansı ölçülmedi.

Animasyon testi düzeltildi (PlayMode 34/34). PHASE 04–07, 05.5, 06-Etkinlikler tamam; PHASE 08, 08.5 ve 11 çevrimdışı SİMÜLASYON olarak bitti (v0.10.0, gerçek sunucu YOK; tamamlandı sayılmaz). Sıradaki bağımsız işler: (1) PHASE 10 optimizasyon: Windows build üzerinde ölçüm ve statik rapor (Android/cihaz ölçümü için cihaz gerekir); (2) PHASE 09 grafik/ses: harici sanatçı varlığı/yazılım kurulumu gerekir, kullanıcı izniyle; (3) gerçek sunucu mimarisi (PHASE 08/08.5/11 için yetkili backend) — kullanıcı kararı. Yayın, push, harcama yapılmaz. Oynatmak için masaüstü `DEADZONE - PLAY`.

Sonraki faz için kullanıcı talimatını bekle. PHASE 04.1 onay olmadan başlatılmaz.


Obsidian: [[OBSIDIAN_TEST]] · [[TASK_STATUS]] · [[DEVELOPMENT_LOG]] · [[00_DASHBOARD]]

## ⏸ DURAKLATILDI — AI TOOLCHAIN UPGRADE V4 (öncelik)
Duraklatma noktası (kayıtlı, kod commit'li): v0.11.0 Windows build'i güncel; PlayMode 42/42 (+1 isteğe bağlı), EditMode 506/506.
Tamamlanan: PHASE 04–07, 05.5, 06-Etkinlikler, 08/08.5/11 (SIMULATED), PHASE 09/10'un onay gerektirmeyen kısımları (ses yer tutucusu, Ultra/FPS, ObjectPool, PerformanceProbe, yerelleştirme paketleri, LiveDataValidator, ekonomi tabloları, ASSET_LIST.md, sekme kırmızı noktaları, yeni oyuncu ilk oturum PlayMode testi).
Toolchain bitince dönülecek işler: (1) yeni oyuncu akışı hataları/dengesi için PlayMode ilk-oturum testini genişlet, (2) PHASE 10 kalan: Android ölçümü (cihaz yok), yönetim paneli (sunucu gerekir) — BUG_TRACKER'a işli, (3) PHASE 09 gerçek sanat/ses (harici araç/lisans), (4) sunucu mimarisi kararı (08/08.5/11), (5) kalite turu: boş durum metinleri, hata mesajları, performans.

## ▶ TOOLCHAIN TAMAMLANDI (2026-11-27): Serena, Context7, Unity Agent Plugin, Unity MCP bağlı (bkz. AI_TOOLCHAIN.md). Oyun geliştirmeye dönüldü; yukarıdaki "Toolchain bitince dönülecek işler" listesi geçerli.
