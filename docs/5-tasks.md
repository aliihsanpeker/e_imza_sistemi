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

## Faz 3 — Masaüstü: Admin & Anahtar Üretimi ✅ (çekirdek canlı doğrulandı)
> `EImza.Desktop.Core` (test edilebilir çekirdek) + `EImza.Desktop` (WPF arayüz).
> Tam akış canlı backend'e karşı geçti: login → kök CA → kullanıcı kaydı → flash → imza → doğrula.
- [x] `RootCaStore` — kök CA'yı PFX olarak sakla/yükle (TDD, 2 test)
- [x] `ApiClient` — backend HTTP istemcisi (login, user, cert, CA, revoke)
- [x] `EnrollmentService` — kök CA kurulumu + kullanıcı kayıt orkestrasyonu
- [x] Admin giriş ekranı (backend'e login)
- [x] Kök CA oluştur/kaydet (masaüstünde; açık sertifika sunucuya kaydedilir)
- [x] Kullanıcı oluşturma formu + 8 haneli PIN
- [x] Anahtar çifti üretimi (EImza.Core) + sertifika imzalama
- [x] Görsel imza dosyası ekleme (opsiyonel)
- [x] Flash kurulumu (şifreli anahtar + sertifika + görsel imza + user.json)
- [x] Sertifikayı backend'e kaydetme
- [x] Sertifika iptal ekranı
- [ ] Log/denetim görüntüleme ekranı (ileride)

---

## Faz 4 — Masaüstü: İmzalama ✅ (motor canlı doğrulandı)
> `PdfStamper` (PdfSharp + SkiaSharp) + `SigningService`; WPF "Belge İmzala" sekmesi.
> Tam akış canlı backend'e karşı geçti: imzala → nihai PDF üret → gönder → **nihai PDF'i yükleyerek doğrula valid**; yanlış PIN reddedildi.
- [x] Görsel imzayı yerleştir → nihai PDF üret (`PdfStamper`; şeffaf PNG beyaz zemine düzleştirilir)
- [x] PIN ile özel anahtarı çöz (yanlış PIN reddedilir)
- [x] Nihai PDF'i imzala (EImza.Core) + backend'e imza kaydı gönder
- [x] İmzalı PDF'i kaydet (WPF)
- [x] Admin panelde imza çizim alanı (InkCanvas) + dosyadan yükleme
- [x] PDF önizleme + fare ile konum seçimi (PDFtoImage; kutuyu sürükle, X/Y otomatik)
- [x] İmza geçmişi ekranı ("İmza Geçmişim"; flash'teki sertifika ile `/api/signatures/mine`)

---

## Faz 5 — Web: Doğrulama ✅ (canlı tarayıcıda doğrulandı)
> React + Vite (TypeScript), minimal. Backend'e karşı tarayıcıda test edildi.
- [x] PDF yükleme arayüzü
- [x] Backend doğrulama çağrısı (`/api/verify`, CORS ile)
- [x] Sonuç ekranı (geçerli / geçersiz / bulunamadı) + imzalayan + tarih
- [x] Hata/edge durumları: PDF tipi + boyut (20 MB) doğrulaması, backend hata mesajı, ağ hatası

---

## Faz 6 — Web: Uygulama Dağıtımı ✅
- [x] İndirme sayfası (son sürüm + sürüm notları)
- [x] Backend'den sürüm bilgisi çekme (`/api/app/latest`, canlı test edildi)

---

## Faz 6.5 — Süper Admin & Admin Rolleri ✅ (testlerle doğrulandı)
> `users.role` genişletildi: `super_admin` / `admin` / `signer`. Ayrı tablo yok.
> Backend entegrasyon testleri: 6 test geçiyor (EImza.Api.Tests).
- [x] Rol modeli: `super_admin` eklendi; `Roles` sabitleri (tek kaynak)
- [x] Seed: başlangıç hesabı **süper admin**; eski tek `admin` otomatik yükseltilir
- [x] Giriş süper admine açıldı + yanıta `role` eklendi (masaüstü sekme görünürlüğü)
- [x] Normal yönetim uçları `admin` + `super_admin`'e açıldı
- [x] `AdminsController` (yalnızca süper admin): admin oluştur / listele / yetki ver-al / parola sıfırla
- [x] Son süper admin koruması (düşürülemez)
- [x] Masaüstü "6. Adminler" sekmesi (yalnızca süper admine görünür)
- [x] Testler: süper admin admin açar, admin açamaz (403), yetkisiz (401), son süper admin korunur, regresyon
- [ ] E-posta davet + doğrulama akışı (bilinçli olarak kapsam dışı — giriş kullanıcı adı ile)

---

## Faz 6.6 — Denetim, Yedek & İmza Bütünlüğü ✅ (testlerle doğrulandı)
> Backend entegrasyon testleri: 10 test geçiyor (EImza.Api.Tests).
### Denetim kaydı (activity_log)
- [x] Zaten her işlem loglanıyordu; `actor_name` + `machine_name` (hangi PC) + `user_agent` sütunları eklendi (migration)
- [x] Logger HTTP bağlamından otomatik zenginleştirir (IP, makine adı, aktör adı, user-agent)
- [x] Masaüstü istekleri `X-Machine-Name` + `User-Agent` gönderir
- [x] `GET /api/activity-logs` (admin/süper admin, filtreli) + masaüstü "7. Loglar" sekmesi
### Günlük DB yedeği
- [x] `BackupService` (BackgroundService): her gün `pg_dump`, saklama süreli temizlik, `activity_log`'a kayıt
- [x] Ayarlar: `appsettings.json` → `Backup` (Enabled/Hour/RetentionDays/Directory/PgDumpPath)
### İmza öncesi bağlantı garantisi
- [x] `/health` artık DB'yi de test eder (çökükse `503`)
- [x] Masaüstü imzadan önce bağlantıyı doğrular; yoksa imza atmaz ("Belge İMZALANMADI")
- [x] İmza kaydında idempotency (çift gönderimde tek kayıt)
- [x] Testler: health+DB, log makine/aktör adı, yetki (401), idempotency

---

## Faz 6.7 — Güvenlik Sertleştirme ✅ (testlerle doğrulandı)
> Backend entegrasyon testleri: 15 test (EImza.Api.Tests). Üretime geçmeden önceki kod işleri.
- [x] İlk-giriş parola değişimi **sunucuda zorlanır** (token claim + global filter; değişene dek 403)
- [x] Masaüstü: zorunlu parola değiştirme paneli + sonrası otomatik yeniden giriş
- [x] Admin login kaba kuvvet koruması (5 hatalı deneme → 15 dk kilit, 429)
- [x] `GET /api/signatures` artık admin/süper admin yetkili (gizlilik); imzacı için `GET /api/signatures/mine`
- [x] `/api/verify` dosya boyutu limiti (20 MB, 413)
- [x] Testler: parola zorlama 403, change-password bloklanmaz, login kilidi 429, imza listeleme 401/200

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
- [ ] Selçuk Üniversitesi entegrasyonu
- [ ] Akıllı kart / donanım token
> Detay: [10-ileride-gelistirmeler.md](10-ileride-gelistirmeler.md)
