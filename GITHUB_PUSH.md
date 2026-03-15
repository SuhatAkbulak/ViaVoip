# ViaVoip'ı GitHub'a gönderme

Aşağıdaki komutları **Terminal**'de sırayla çalıştır. Proje klasörü: `ViaVoip`.

---

## 1. Klasöre gir

```bash
cd /Users/developer/Desktop/ViaVoip
```

---

## 2. Repo yoksa başlat (sadece ilk sefer)

```bash
git init
git branch -M main
```

---

## 3. Dosyaları ekle ve commit at

```bash
git add .
git status
```

`.env` ve `node_modules` listede **olmamalı** (.gitignore sayesinde). Sonra:

```bash
git commit -m "Initial commit: ViaVoip ViaGuard"
```

---

## 4. GitHub'da repo oluştur

1. https://github.com/new adresine git.
2. Repository name: **viavoip** (veya istediğin isim).
3. Public seç, **README / .gitignore ekleme** (zaten projede var).
4. Create repository’e tıkla.

---

## 5. Remote ekle ve push et

GitHub’da oluşturduğun reponun sayfasında **HTTPS** veya **SSH** linki var. Aşağıdakilerden birini kullan (KULLANICI_ADIN yerine kendi GitHub kullanıcı adını yaz):

**HTTPS ile:**
```bash
git remote add origin https://github.com/KULLANICI_ADIN/viavoip.git
git push -u origin main
```

**SSH ile:**
```bash
git remote add origin git@github.com:KULLANICI_ADIN/viavoip.git
git push -u origin main
```

İlk push’ta GitHub kullanıcı adı ve şifre (veya Personal Access Token) isteyebilir.

---

## Özet (tek seferde)

Repo zaten varsa ve sadece push edeceksen:

```bash
cd /Users/developer/Desktop/ViaVoip
git add .
git commit -m "Initial commit: ViaVoip ViaGuard"
git remote add origin https://github.com/KULLANICI_ADIN/viavoip.git
git push -u origin main
```

**KULLANICI_ADIN** → kendi GitHub kullanıcı adın.
