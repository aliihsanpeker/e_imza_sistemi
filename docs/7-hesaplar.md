# Hesaplar ve Yetki Düzeyleri

## Roller
### 1. Yönetici (Admin)
- **Nerede:** Sadece masaüstü uygulaması (admin paneli)
- **Giriş:** Kullanıcı adı + parola (Argon2 ile `users` tablosunda)
- **Sayı:** Birden fazla admin olabilir (her birinin ayrı kullanıcı adı). İstenirse
  tek ortak admin hesabı da kullanılabilir — ikisi de desteklenir.
- **Yetkiler:**
  - Kullanıcı (imzacı) oluşturma, pasifleştirme
  - Anahtar çifti üretme + flash kurulumu
  - Sertifika verme ve iptal etme
  - Kök CA anahtarını yönetme (ilk kurulumda üretir, güvenli saklar)
  - Logları/denetim kayıtlarını görüntüleme
  - Masaüstü uygulama sürümü yayınlama

### 2. İmzacı (Signer)
- **Nerede:** Masaüstü uygulaması
- **Giriş/Kimlik:** Flash (özel anahtar) + 8 haneli PIN. Ayrı parola yok;
  kimlik = flash sahipliği + PIN bilgisi.
- **Yetkiler:**
  - Belge imzalama
  - Kendi imza geçmişini görme
- **Yetkisi YOK:** Kullanıcı/anahtar oluşturma, iptal, başkasının kayıtları

### 3. Doğrulayıcı (Verifier)
- **Nerede:** Web sitesi
- **Giriş:** Yok (herkese açık)
- **Yetkiler:**
  - PDF yükleyip doğrulama
  - Masaüstü uygulamasını indirme

## Yetki Matrisi
| İşlem | Admin | İmzacı | Doğrulayıcı |
|---|:--:|:--:|:--:|
| Kullanıcı oluştur | ✅ | ❌ | ❌ |
| Anahtar üret / flash kur | ✅ | ❌ | ❌ |
| Sertifika iptal | ✅ | ❌ | ❌ |
| Belge imzala | ✅* | ✅ | ❌ |
| İmza geçmişi (kendi) | ✅ | ✅ | ❌ |
| Logları görüntüle | ✅ | ❌ | ❌ |
| Belge doğrula | ✅ | ✅ | ✅ |
| Uygulama indir | ✅ | ✅ | ✅ |

(*Admin de kendi flash'iyle imzacı olabilir; bu ayrı bir rol değil.)

## İlk Kurulum (bootstrap)
Sistem ilk çalıştığında seed ile:
- 1 adet **kök CA** üretilir (özel anahtarı admin'de güvenli saklanır, DB'de değil)
- 1 adet **başlangıç admin** hesabı (kullanıcı adı + geçici parola)
- İlk girişte admin parolasını değiştirir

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
