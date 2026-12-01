# /devlog — DEVELOPMENT_LOG.md'e oturum özeti ekle

Kullanıcı `/devlog` yazdığında bu oturumda yapılan işleri DEVELOPMENT_LOG.md'e ekle.

## 1. Son log girişini oku (Bash)

```bash
head -30 DEVELOPMENT_LOG.md
```

## 2. Bu oturumda yapılanları topla (Bash)

```bash
git log --oneline --since="8 hours ago"
```

## 3. Log girişi yaz

DEVELOPMENT_LOG.md dosyasının **en üstüne** (ilk satır olarak) şu formatı ekle:

```markdown
## <YYYY-MM-DD> — <Oturum başlığı: en önemli iş>

**Yapılanlar:**
- <commit/değişiklik 1>
- <commit/değişiklik 2>
- ...

**Durum:** <Tamamlandı / Devam ediyor / Engel var>
**Sıradaki:** <NEXT_TASK.md'den bir sonraki görev>

---
```

## 4. Dosyayı güncelle

Yeni girişi mevcut içeriğin üstüne ekle (eski girişleri silme).

## 5. Bildir

"DEVELOPMENT_LOG.md güncellendi — <tarih> girişi eklendi." diyerek bitir.
