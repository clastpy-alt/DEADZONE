# BUILDING_SCOPE — 23 bina ve oyun döngüsündeki amaçları (02.09)

Güncelleme 2026-11-27 · v0.13.x. Kural: bir bina ancak oyun döngüsünde **gerçek bir işi** varsa `Functional` olur (üretim, birlik/araç, savunma, uyarı, araştırma). Aksi hâlde **ertelenir** ve sebebi burada yazılır. Hiçbir bina kaldırılmadı (kayıt/kimlik uyumu).

| Bina | Durum | Amaç / karar |
|---|---|---|
| Karargâh | İşlevsel | HQ 1–35 ilerleme kapısı, bina ön koşulları |
| Kışla | İşlevsel | Piyade eğitimi |
| Hastane | İşlevsel | Yaralı iyileştirme, kapasite |
| Araştırma Lab. | İşlevsel | 30 teknoloji |
| Gıda Çiftliği, Çelik Fabrikası, Depo | İşlevsel | Gıda/çelik üretimi, depo kapasitesi |
| Odun Kesimhanesi, Petrol Rafinerisi, Altın Madeni | İşlevsel (v0.12.1) | Odun/yakıt/altın üretimi |
| Radar İstasyonu | İşlevsel (v0.12.1) | Radar görevleri + **yakıt deposu bulma** (05.08) + sefer riskini düşürür + tehdit uyarı süresi |
| Tank Fabrikası, Hava Üssü | İşlevsel (v0.12.1) | Zırhlı / hava birlikleri |
| Savunma Kulesi, Savunma Duvarı | İşlevsel (v0.12.1) | Üs savunma dalgalarında hasar / ön hat sağlığı |
| **Konvoy Garajı** | İşlevsel (v0.13.0) | Yakıt seferi araçları (Sv.1 hafif cip, Sv.2 ağır kamyon), hurda atölyesi ekranı |
| **Enerji Santrali** | İşlevsel (v0.13.1) | **Enerji üretir**: enerji savaş/radar maliyetidir ve başka yenilenme kaynağı yoktu (oynanış boşluğu); 30/saat, depo 150 |
| **Gözetleme Kulesi** | İşlevsel (v0.13.1) | Konvoy pusu uyarısını erken verir: her seviye +120 sn (04.3.4) |
| Eğitim Alanı | **Ertelendi** | Kışlayı tekrarlar; ileride yalnız "eğitim hızı + ikinci kuyruk" için açılır (06.x denge turu) |
| İstihbarat Merkezi | **Ertelendi** | Düşman/harita keşfi sistemi tasarlanmadı; 05.06 dünya içeriği ile birlikte |
| İttifak Merkezi | **Ertelendi (sunucu)** | İttifak şu an çevrimdışı SİMÜLASYON; gerçek sunucu kararı (08.01) beklenir |
| Toplama Merkezi (Recruitment) | **Ertelendi** | Kahraman alımı bilet sistemiyle çalışıyor; bina-seviye bağı 03.4.3 adalet turunda belirlenecek |
| Ticaret Merkezi | **Ertelendi** | Pazar/ticaret ekonomisi tasarlanmadı (07.3 gelir tasarımı sonrası) |

Ertelenen beş bina yerinde duran **Planned** veridir: yükseltilemez, sahnede yoktur, mevcut kayıtlar etkilenmez. Her biri için "açılış koşulu" yukarıda yazılıdır; koşul gerçekleşmeden işlevselleştirilmez (boş bina ile oyuncu yanıltılmaz).

Kapsam kuralları (test): `BuildingDataTests` işlevsel bina kümesini ve prefab/başlangıç üssü bağını doğrular; yeni bir bina işlevsel yapılırken prefab + başlangıç üssü + sahne yerleşimi (`Phase026Setup`) + bu tablo birlikte güncellenir.
