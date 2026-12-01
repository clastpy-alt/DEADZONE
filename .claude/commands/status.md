# /status — DEADZONE proje sağlık raporu

Kullanıcı `/status` yazdığında aşağıdaki bilgileri topla ve Türkçe özet sun.

## 1. Git durumu (Bash)

```bash
git status --short
git rev-list --count origin/main..HEAD
git log --oneline -5
```

## 2. Açık görevler (Bash)

```bash
grep -c "^\- \[ \]" 00_DASHBOARD.md
grep -c "^\- \[/\]" 00_DASHBOARD.md
grep -c "^\- \[!\]" 00_DASHBOARD.md
grep "^\- \[!\]" 00_DASHBOARD.md | head -3
```

## 3. Son test durumu (Bash)

```bash
grep -m 3 "GEÇTİ\|BAŞARISIZ\|EditMode\|PlayMode" TASK_STATUS.md | head -5
```

## 4. Aktif bug (Bash)

```bash
grep -c "AÇIK\|ENGEL" BUG_TRACKER.md
```

## 5. Çıktı formatı

Şu formatta tek bir özet blok yaz:

```
📊 DEADZONE Proje Durumu — <tarih>

Git      : <push edilmemiş commit sayısı> commit bekliyor | <uncommitted dosya sayısı> uncommitted
Görevler : <[ ] sayısı> bekliyor · <[/] sayısı> devam · <[!] sayısı> engel
Son 5    : <git log --oneline -5 çıktısı>
Testler  : <son test özeti>
Buglar   : <açık bug sayısı> açık

⚠ Dikkat: <varsa [!] görevler>
```
