# Sistem Analizi — E-İmza Sistemi

## Amaç
Kurum içi belgelerin elektronik olarak imzalanması, imzanın kime ait olduğunun
ve belgenin imzadan sonra değiştirilip değiştirilmediğinin doğrulanması.

### Kapsam: şimdi ve ileride
- **Şu anki proje (bitirme):** Etik kurul belgelerinin imzalanması ve doğrulanması.
- **Genişletilebilir hedef (ileride Selçuk Üniversitesi entegrasyonu):** Sistem
  etik kurula özel değildir. **Masaüstü uygulamasına ve geçerli bir flash'e
  (+ PIN) sahip olan herkes** belge imzalayabilir. Dolayısıyla ileride üniversite
  genelinde farklı birimler/işler için de kullanılabilir. Tasarım baştan bu
  genişlemeye uygun kurulur (roller, sertifika yönetimi, loglama bunu destekler).

> Yasal "nitelikli e-imza" değildir; kurum içi **bütünlük ve kimlik doğrulama**
> sistemidir. Bkz. [9-guvenlik.md](9-guvenlik.md).

## Aktörler
- **Yönetici (Admin):** Masaüstünde çalışır. Kullanıcı tanımlar, anahtar çifti
  üretir, sertifika verir, flash'i kurar, sertifika iptal eder.
- **İmzacı (Signer):** Masaüstünde çalışır. Flash'i + 8 haneli PIN ile belge imzalar.
- **Doğrulayıcı (Verifier):** Web üzerinden, hesapsız. Bir PDF yükleyip gerçekliğini kontrol eder.

## Kriptografik Model (asimetrik imza)
- Her kullanıcının bir **özel anahtarı** (sadece flash'te) ve bir **açık anahtarı**
  (backend'de) vardır.
- Özel anahtarla imza atılır, açık anahtarla doğrulanır. Açık anahtardan özel
  anahtar üretilemez.
- Backend hiçbir sır tutmaz → DB sızsa bile sahte imza üretilemez.

## Akış 1: Kullanıcı + Anahtar Oluşturma (Masaüstü / Admin)
1. Admin yeni kullanıcı bilgilerini girer ve kullanıcıdan 8 haneli PIN alır.
2. Sistem ECDSA P-256 anahtar çifti üretir.
3. Özel anahtar, PIN'den Argon2id ile türetilen anahtarla AES-256-GCM ile şifrelenir.
4. Açık anahtar için kök CA tarafından imzalı X.509 sertifika üretilir.
5. Flash'e yazılır: şifreli özel anahtar + sertifika + kullanıcı meta + görsel imza
   dosyası (filigransız). Bu dosyalar flash'te açık metin görünmez.
6. Açık anahtar + sertifika backend'e kaydedilir (`certificates` tablosu).

## Akış 2: Belge İmzalama (Masaüstü / İmzacı)
1. Kullanıcı PDF'i açar, imza alanını seçer, görsel imzayı yerleştirir (önizleme).
2. Kullanıcı "İmzala" der → **önce PIN istenir** → flash'teki özel anahtar çözülür.
   > PIN nihai PDF üretilmeden **önce** istenir: kimlik doğrulanmadan "imzalanmış
   > gibi görünen" bir belge hiç üretilmez. (Yanlış PIN'de işlem iptal, dosya üretilmez.)
3. PIN doğruysa görsel imza gömülür → **nihai PDF** oluşur.
4. `imza = ECDSA_Sign(ozel_anahtar, SHA-256(nihai_pdf))`
5. Masaüstü backend'e gönderir: {belge özeti, imza, sertifika_id, belge adı, zaman}.
6. Backend imzayı açık anahtarla **doğrular**; geçerliyse `signatures` tablosuna yazar.
7. Kullanıcıya imzalı nihai PDF teslim edilir.

## Akış 3: Belge Doğrulama (Web / Doğrulayıcı)
1. Kullanıcı PDF yükler.
2. Backend `SHA-256(pdf)` hesaplar, `signatures` tablosunda arar.
3. Bulunursa: ilgili sertifikanın açık anahtarıyla imza doğrulanır, sertifikanın
   kök CA zinciri ve iptal durumu kontrol edilir.
4. Sonuç:
   - ✅ **Geçerli** — "X tarafından [tarih] imzalandı, belge değiştirilmemiş."
   - ❌ **Geçersiz** — kayıt var ama imza/özet tutmuyor → belgede oynanmış.
   - ⚠️ **Kayıt bulunamadı** — bu belge sistemde imzalanmamış.
5. Sonuç `verification_logs` tablosuna yazılır (sahte belge denemelerinin tespiti için).

## Loglama ilkesi
Yapılan **her önemli işlem** loglanır (imzalama, doğrulama, admin işlemleri).
Özellikle doğrulama denemeleri; sahte belge deneyen birini tespit etmek ve
"ben baktım, onayladım" türü anlaşmazlıkları önlemek için. Detay:
[9-guvenlik.md](9-guvenlik.md) ve [6-veritabani-tablolari.md](6-veritabani-tablolari.md).

## Sınırlamalar (dürüst beyan)
- Yasal "nitelikli elektronik imza" değildir (yetkili ESHS/CA olmadığı için).
- Düz USB kopyalanabilir; saldırgan belleği alıp 8 haneli PIN'i çevrimdışı kaba
  kuvvetle deneyebilir. Argon2id bunu ciddi yavaşlatır ama yok etmez. Gerçek
  donanım güvenliği için akıllı kart/token (sonraki sürüm) gerekir. Bkz.
  [10-ileride-gelistirmeler.md](10-ileride-gelistirmeler.md).
