# UI_DESIGN_SYSTEM
Referans çözünürlük 1080x1920 (Canvas Scaler, match 0.5) + SafeAreaFitter.
Renkler (UIColors): Arka plan #101419 · Panel #1C232B · Askerî yeşil #465744 · Altın #D4AF63 · Gümüş #ADB8C4 · Tehlike #D94B4B · Başarı #4CAF72 · Bilgi #4C9FE8 · Metin #F2F4F6 / #8C97A3.
Nadirlik renkleri ve kodları: RarityStyle (Common gri, Uncommon yeşil, Rare mavi=R, Epic mor=SR, Legendary altın=SSR, Mythic kırmızı=UR).

## Premium bina geliştirme sayfası (2026-11-29, Karargâh V4)
Ortak, yeniden kullanılabilir: `BuildingUpgradePanel` (tam sayfa, sıralama 540, opak, kendi kaydırması) + bölümler `BuildingStatComparison`, `BuildingRequirementsPanel`, `ResourceCostPanel`, `ConstructionTimer`, `BuildingActionButton`, `InstantCompletionButton`, `BuildingLevelInformationTable`; önizleme `BuildingPreview` (stüdyo ışığı, kare doku, kırpılmayı önleyen pay). Binaya özel veri `IBuildingUpgradeStats` (şimdilik yalnız `HeadquartersUpgradeStats`; diğer binaların istatistikleri kullanıcı kararı). Ekonomi/süre/gereksinim her zaman `BuildingUpgradeService`.
- Palet (`BuildingUpgradeKit`): antrasit #131517 / #1D2023 · askerî yeşil #4A5C2B (koyu #334020) · metalik gri #5C6369 (koyu #383D42) · altın #DBB35C · artış yeşili #73D966 · eksik kırmızı #EB544D · premium mavi #246BBD · devre dışı #333536.
- Düzen: başlık 150 (Kapat · ad altın + "Seviye N → N+1" · Bilgi) → hangar önizleme 490 → kaydırılan gövde → sabit alt çubuk 240 (sol Hemen Tamamla/Elmasla Bitir, sağ Yükselt/Hızlandır; ikisi 490×150).
- Karşılaştırma: mevcut beyaz, sonraki ve artış yeşil, sütunlar hizalı. Gereksinim: bina ikonu, ad, sahip/gereken (eksik kırmızı), tamamsa yeşil onay, eksikse Git (kamera odaklanır, o binanın sayfası açılır). Kaynak: mevcut ikon + ad + var/gereken, canlı.
- Modal katmanlar (bilgi tablosu, onay) opak ve tıklamayı yutar; ortak `UIOverlay` (100) bu sayfanın altında kaldığı için sayfa kendi onay katmanını kullanır.
- Bilgi tablosu: sabit sütun başlığı, dikey kaydırma, mevcut seviye yeşil, sonraki altın, K/M hücre + dokununca tam değerler (`LocaleFormat.Number`), satır 68, yazı ≥ 28 (otomatik küçülme alt sınırı 20).
- Süre gösterimi tek kural: `BuildingUpgradeService.ScaleSeconds` (bonus varsa temel süre parantezde).

## Kurallar
- Tüm metin `Loc.T(key)` / `LocalizedText`; sabit metin yok (marka adı ve [DEV]/[PLACEHOLDER] etiketleri hariç).
- Kilitli özellik = soluk + "Kilitli" kaplaması + dokununca toast (`FeatureRouter.IsAvailable`).
- Her buton `ButtonPressAnimator` ile basılınca %94 ölçeğe iner (unscaled time).
- Pencereler `UIPanel` ile 0.18 sn fade + ölçek; kapanınca nesne devre dışı.
- Pencere çerçevesi: koyu panel + altın dış çizgi + üstte ince gümüş "bevel" şeridi (`UIFactory.Window`). Gerçek metalik doku PHASE 09.
- İkon kutusu 44 px (sayaç), 110–180 px (kartlar); ikonlar şimdilik 2 harfli kod placeholder'ıdır.

## Prefablar (Assets/_Game/Prefabs/UI)
PrimaryButton, SecondaryButton, IconButton, ResourceCounter, PopupPanel, ConfirmationDialog, RewardPopup, Tooltip, LoadingScreen, ProgressBar, NotificationBadge, TabNavigation, ScrollablePanel, SafeAreaController, HeroCard, ItemCard, EventCard, ShopCard, UIOverlay.
Önizleme: Tools > DEADZONE > Open UI Gallery.


## PHASE 02.5 güncellemesi
- İkonlar artık prosedürel SDF PNG'ler (`Resources/Icons`, `UiIcons.Get`): kaynaklar, HUD, gezinme, yan menü, seviye rozeti.
- HUD: avatar+rozet, VIP, sağ üstte dişli (Ayarlar), ikonlu sayaçlar, kilitli özellikte kilit ikonu, inşaat zamanlayıcı hapı + sayaç balonu.
- Bina bilgisi (layout v3): 220 px canlı önizleme, mevcut/sonraki karşılaştırma, maliyet/süre, gereksinimler, ilerleme; inşaatta Hızlandır.
- Dünya üstü seviye göstergesi: küçük askeri rozet (kademe rengi 1–7); yalnız yükseltmede ince çubuk + süre.
- Ayarlar: grafik kalitesi, dil, Şimdi Kaydet.

## İlk okunurluk turu

- Oyuncu değerlendirmesinde hedef okunurluk **8/10**, görsel kalite **5/10**. Üs HUD’u ve envanter ilk kapsam.
- Üsün yan kısayolları ve alt gezinme koyu yüzeyler kullanır. Seçili Üs göstergesi kehribar kalır. Tüm mevcut gezinme girişleri kullanılabilir.
- Envanter başlığı solda, kapatma sağ üstte. Kategori genişliği TR/EN etikete göre büyür. Kaynak paketi kartında eşya adı, sağladığı miktar ve eldeki adet ayırt edilir. Mevcut detay ve kullanım akışı geçerli.
- Telefon kabulü için ilk kez oynayan kullanıcıların radar hedefi, yakıt paketi ve üs savunmasına yardım almadan erişmesini gözle. Okunurluk ile görsel kaliteyi ayrı puanlat.
