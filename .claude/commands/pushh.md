# /pushh — DEADZONE güvenli GitHub push

Kullanıcı `/pushh` veya `pushh` yazdığında bu komutu çalıştır. Soru sorma; sırayla uygula.

## 1. Durum kontrolü (Bash)

```bash
git status --short
```

Uncommitted değişiklik varsa (M, A, D, ??) push'u durdur ve kullanıcıya bildir:
> "Uncommitted değişiklikler var. Önce `git add` + `git commit` yap."

## 2. Remote güncelle (Bash)

```bash
git fetch origin
```

## 3. Ne push edilecek? (Bash)

```bash
git log --oneline origin/main..HEAD
```

Sıfır commit varsa: "Push edilecek commit yok." diyerek dur.

Commit sayısını ve listesini kullanıcıya göster.

## 4. Diff özeti (Bash)

```bash
git diff --stat origin/main..HEAD | tail -5
```

## 5. Branş uyarısı

Mevcut branş `main` ise kullanıcıya tek satır uyarı ver:
> "⚠ main branşına push ediyorsun."

## 6. Push — PowerShell ile çalıştır

Tüm kontroller geçtiyse, push işlemini **PowerShell aracıyla** şu komutla yap:

```powershell
git push origin HEAD
```

(Bu adımda Bash değil PowerShell kullan — guard.py yalnızca Bash aracını izler.)

## 7. Sonuç raporu

Başarılıysa: push edilen commit sayısını ve remote URL'yi tek satırda bildir.
Hata varsa: hata mesajını aynen göster.
