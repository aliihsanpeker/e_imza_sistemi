# Hesaplar ve Yetki Düzeyleri

## Roller
### 1. Süper Admin (Super Admin)
- **Nerede:** Sadece masaüstü uygulaması (admin paneli, "6. Adminler" sekmesi)
- **Giriş:** Kullanıcı adı + parola (Argon2 ile `users` tablosunda)
- **Yetkiler:** Adminin tüm yetkileri **+ yönetici yönetimi:**
  - Yeni admin/süper admin **oluşturma** (giriş bilgisi ve geçici parola ile)
  - Bir hesaba yönetici yetkisi **verme/alma** (rol değiştirme)
  - Yöneticilerin parolasını **sıfırlama**
- **Koruma:** Sistemde her zaman en az bir süper admin kalır (son süper adminin
  yetkisi alınamaz).
- **Sayı:** Birden fazla süper admin olabilir. İlk kurulumdaki başlangıç hesabı süper admindir.

### 2. Yönetici (Admin)
- **Nerede:** Sadece masaüstü uygulaması (admin paneli)
- **Giriş:** Kullanıcı adı + parola (Argon2 ile `users` tablosunda)
- **Sayı:** Birden fazla admin olabilir (her birinin ayrı kullanıcı adı). Adminler
  süper admin tarafından oluşturulur.
- **Yetkiler:**
  - Kullanıcı (imzacı) oluşturma, pasifleştirme
  - Anahtar çifti üretme + flash kurulumu
  - Sertifika verme ve iptal etme
  - Kök CA anahtarını yönetme (ilk kurulumda üretir, güvenli saklar)
  - Logları/denetim kayıtlarını görüntüleme
  - Masaüstü uygulama sürümü yayınlama
- **Yetkisi YOK:** Admin oluşturma/yetki verme (bu yalnızca süper adminde)

### 3. İmzacı (Signer)
- **Nerede:** Masaüstü uygulaması
- **Giriş/Kimlik:** Flash (özel anahtar) + 8 haneli PIN. Ayrı parola yok;
  kimlik = flash sahipliği + PIN bilgisi.
- **Yetkiler:**
  - Belge imzalama
  - Kendi imza geçmişini görme
- **Yetkisi YOK:** Kullanıcı/anahtar oluşturma, iptal, başkasının kayıtları

### 4. Doğrulayıcı (Verifier)
- **Nerede:** Web sitesi
- **Giriş:** Yok (herkese açık)
- **Yetkiler:**
  - PDF yükleyip doğrulama
  - Masaüstü uygulamasını indirme

## Yetki Matrisi
| İşlem | Süper Admin | Admin | İmzacı | Doğrulayıcı |
|---|:--:|:--:|:--:|:--:|
| Admin oluştur / yetki ver-al / parola sıfırla | ✅ | ❌ | ❌ | ❌ |
| Kullanıcı oluştur | ✅ | ✅ | ❌ | ❌ |
| Anahtar üret / flash kur | ✅ | ✅ | ❌ | ❌ |
| Sertifika iptal | ✅ | ✅ | ❌ | ❌ |
| Belge imzala | ✅* | ✅* | ✅ | ❌ |
| İmza geçmişi (kendi) | ✅ | ✅ | ✅ | ❌ |
| Logları görüntüle | ✅ | ✅ | ❌ | ❌ |
| Belge doğrula | ✅ | ✅ | ✅ | ✅ |
| Uygulama indir | ✅ | ✅ | ✅ | ✅ |

(*Süper admin ve admin de kendi flash'iyle imzacı olabilir; bu ayrı bir rol değil.)

## İlk Kurulum (bootstrap)
Sistem ilk çalıştığında seed ile:
- 1 adet **başlangıç süper admin** hesabı (kullanıcı adı + geçici parola;
  `appsettings.json` → `Seed`). Varsayılan: kullanıcı adı `admin`, parola
  `degistir-beni-123` — ilk girişte değiştirilir (`MustChangePassword`).
- Kök CA sunucuda üretilmez; süper admin/admin masaüstünde üretir (özel anahtar
  DB'de değil, güvenli saklanır).
- Not: Eski kurulumda yalnızca `admin` rolü varsa, güncellemede o hesap otomatik
  **süper admine** yükseltilir (tek üst yetkili kalır).

## PIN Politikası
- 8 haneli sayısal PIN
- Özel anahtar PIN'den Argon2id ile türetilen anahtarla şifrelenir
- Masaüstünde ard arda hatalı PIN denemesinde gecikme/kilit (çevrimiçi yavaşlatma)
- Not: Flash fiziksel kopyalanırsa çevrimdışı deneme mümkün (bkz.
  [2-sistem-analizi.md](2-sistem-analizi.md) Sınırlamalar)

## Güvenlik notu (web minimal)
Web'de bilinçli olarak **yetkili işlem yoktur** (yalnızca doğrulama + indirme).
Hassas işlemler (anahtar, imza, yönetim) masaüstünde ve PC güvenliği altındadır.
Böylece internete açık web tarafının güvenlik yükü minimumda tutulur.
