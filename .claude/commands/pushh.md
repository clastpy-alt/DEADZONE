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

## 6. Push — kullanıcı kendi terminalinde yapar (guard atlatılmaz)

`guard.py` kancası **hem Bash hem PowerShell** araçlarını izler (`settings.json`: `Bash|PowerShell`) ve `git push` komutunu reddeder. Bu koruma **bilerek** vardır; Claude Code üzerinden push denenmez, kanca devre dışı bırakılmaz, `--no-verify`/force/`--dangerously-skip-permissions` kullanılmaz.

Tüm kontroller geçtiyse kullanıcıya şunu söyle:

> Push hazır: `! git push origin HEAD`

`!` öneki komutu kullanıcının kendi oturumunda çalıştırır; bu, açık kullanıcı onayı sayılan kalıcı akıştır. Claude Code kendi araçlarıyla push yapmaz.

## 7. Sonuç raporu

Kullanıcı push'u çalıştırdıktan sonra `git log -1 --oneline origin/main` ile uzak ucu doğrula; push edilen commit sayısını ve remote URL'yi tek satırda bildir.
Hata varsa: hata mesajını aynen göster.
