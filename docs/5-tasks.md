# Görev Listesi — E-İmza Sistemi

Fazlar sırayla ilerler. Her görev tamamlandıkça işaretlenir.

---

## Faz 0 — Proje İskeleti ✅
- [x] Monorepo klasör yapısı
- [x] `.gitignore`, kök `README.md`
- [x] `docs/` dokümanları
- [x] .NET çözümü: `EImza.sln` (Api + Desktop + Core referansları bağlı)
- [x] React projesi: `web/frontend` (Vite, derleniyor)
- [x] `shared/EImza.Core` sınıf kütüphanesi iskeleti
- [x] Backend `/health` ucu + CORS

---

## Faz 1 — Ortak Kripto Kütüphanesi (EImza.Core) ✅
> Sistemin kalbi. TDD ile (önce test, sonra kod) yazıldı. 21 test geçiyor.
- [x] `Hasher` — SHA-256 özet
- [x] `KeyGenerator` — ECDSA P-256 anahtar çifti üretimi
- [x] `Signer` — imzala / doğrula (özet üzerinde)
- [x] `PinProtector` — PIN → Argon2id → AES-256-GCM (özel anahtar şifrele/çöz)
- [x] `CertificateAuthority` — kök CA üretimi + kullanıcı sertifikası imzalama (X.509)
- [x] `CertificateValidator` — sertifika zinciri + geçerlilik kontrolü (iptal = DB katmanı)
- [x] `FlashStore` — flash'e yazma/okuma (şifreli anahtar + sertifika + görsel imza)
- [x] **Birim + uçtan uca testler:** imzala→doğrula, yanlış PIN, bozulmuş belge,
      yabancı kök, süresi dolmuş sertifika, tam akış (üret→koru→flash→imzala→doğrula)

---

## Faz 2 — Backend API + Veritabanı ✅ (kod hazır; canlı test PostgreSQL bekliyor)
- [x] EF Core 8 + Npgsql + snake_case bağlantısı
- [x] Entity'ler + InitialCreate migration (bkz. 6-veritabani-tablolari.md)
- [x] `/health` endpoint
- [x] Seed: ilk admin (Argon2 parola). **Kök CA sunucuda ÜRETİLMEZ** — masaüstünde
      admin üretir, açık sertifikasını `POST /api/ca-certificates` ile kaydeder
- [x] Admin login (JWT) + parola değiştirme
- [x] Kullanıcı CRUD (admin yetkili)
- [x] Sertifika kaydı + iptal; kök CA kaydı (açık)
- [x] İmza kaydı endpoint'i (**önce imzayı doğrular, sonra kaydeder**)
- [x] Doğrulama endpoint'i (PDF/hash → valid/invalid/not_found) + zincir/iptal kontrolü
- [x] Uygulama sürüm/indirme endpoint'leri
- [x] Loglama (activity_log + verification_logs) her işlemde
- [x] API sözleşmesi ile uyum (bkz. 8-api-sozlesmesi.md)
- [x] PostgreSQL ile canlı smoke test: health, admin login, kullanıcı CRUD, yetki (401),
      ve tam akış (kök CA kaydı → sertifika → imzala → doğrula valid → değiştir not_found →
      iptal invalid) HTTP üzerinden doğrulandı ✅

---

## Faz 3 — Masaüstü: Admin & Anahtar Üretimi
- [ ] Admin giriş ekranı (backend'e login)
- [ ] Kullanıcı oluşturma formu + PIN alma
- [ ] Anahtar çifti üretimi (EImza.Core)
- [ ] Görsel imza dosyası ekleme
- [ ] Flash kurulumu (şifreli anahtar + sertifika + görsel imza yazma)
- [ ] Sertifikayı backend'e kaydetme
- [ ] Sertifika iptal ekranı
- [ ] Log/denetim görüntüleme

---

## Faz 4 — Masaüstü: İmzalama
- [ ] PDF açma + görüntüleme
- [ ] İmza alanı seçimi (fare ile konum)
- [ ] **Önce PIN iste** → özel anahtarı çöz
- [ ] Görsel imzayı yerleştir → nihai PDF üret
- [ ] Nihai PDF'i imzala (EImza.Core)
- [ ] Backend'e imza kaydı gönder
- [ ] İmzalı PDF'i kaydet
- [ ] İmza geçmişi ekranı

---

## Faz 5 — Web: Doğrulama
- [ ] PDF yükleme arayüzü
- [ ] Backend doğrulama çağrısı
- [ ] Sonuç ekranı (geçerli / geçersiz / bulunamadı) + imzalayan + tarih
- [ ] Hata/edge durumları (bozuk dosya, çok büyük dosya)

---

## Faz 6 — Web: Uygulama Dağıtımı
- [ ] İndirme sayfası (son sürüm + sürüm notları)
- [ ] Backend'den sürüm bilgisi çekme

---

## Faz 7 — Sunum Hazırlığı
- [ ] 3-sunum-pc-ayarlari.md adımlarını uygula
- [ ] Uçtan uca prova (imzala → doğrula → değiştir → doğrula → bulunamadı)
- [ ] Yedek plan (localhost fallback)

---

## Faz 8 — Sunucu Geçişi
- [ ] 4-sunucu-gecis.md adımlarını uygula
- [ ] HTTPS, CORS, yedekleme, izleme

---

## İleride (bu projede değil)
- [ ] QR ile doğrulama (belgeye otomatik doğrulama kodu)
- [ ] Selçuk Üniversitesi entegrasyonu
- [ ] Akıllı kart / donanım token
> Detay: [10-ileride-gelistirmeler.md](10-ileride-gelistirmeler.md)
