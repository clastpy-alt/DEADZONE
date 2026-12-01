# /commit — DEADZONE akıllı commit

Kullanıcı `/commit` yazdığında bu adımları sırayla uygula. Soru sorma.

## 1. Staged dosya kontrolü (Bash)

```bash
git diff --cached --name-only
```

Staged dosya yoksa:
> "Staged dosya yok. Önce `git add <dosya>` yap."
diyerek dur.

## 2. Integrity kontrol (Bash)

```bash
python Tools/file_integrity.py --staged
```

Hata varsa: hata mesajını göster ve commit etme.

## 3. Staged değişikliklerin özeti (Bash)

```bash
git diff --cached --stat
git diff --cached --name-status
```

## 4. Commit mesajı oluştur

Değişikliklere bakarak kısa ve açıklayıcı bir commit mesajı oluştur:
- Birinci satır: `Alan: kısa özet` (50 karakter sınırı)
- Boş satır
- Gerekirse 1-2 satır detay

Sonuna şunu ekle:
```
Co-Authored-By: Claude Sonnet 4.6 <noreply@anthropic.com>
```

## 5. Commit (Bash — mesajı /tmp/cmt.txt dosyasına yaz, -F ile commit et)

Mesajı `/tmp/cmt.txt` dosyasına yaz, sonra:

```bash
git commit -F /tmp/cmt.txt
```

## 6. Sonuç

Commit hash ve mesajı tek satırda raporla.
