# E-İmza Sistemi

Kurum içi (başlangıçta etik kurul, ileride üniversite geneli) belgelerin
elektronik olarak imzalanması ve doğrulanması için geliştirilen açık/özel
anahtar (asimetrik) tabanlı e-imza sistemi.

> **Not:** Bu sistem yasal "nitelikli elektronik imza" değildir; kurum içi
> **belge bütünlüğü ve kimlik doğrulama** sistemidir. Ayrıntı için
> [docs/9-guvenlik.md](docs/9-guvenlik.md).

## Bileşenler

| Bileşen | Klasör | Teknoloji | Görev |
|---|---|---|---|
| Backend API | `backend/` | ASP.NET Core 8 | Ortak sunucu (doğrulama, kayıt, yönetim) |
| Masaüstü | `desktop/` | WPF (.NET 8) | Anahtar üretimi, flash kurulumu, imzalama |
| Web | `web/` | React + Vite | Belge doğrulama + uygulama indirme |
| Ortak Kütüphane | `shared/` | .NET Class Library | Kriptografi (üret/imzala/doğrula/PIN/flash) |
| Veritabanı | `database/` | PostgreSQL 16 | Şema ve migration'lar |

## Nasıl çalışır (özet)

1. **Masaüstü (admin)** kullanıcı için ECDSA P-256 anahtar çifti üretir, özel
   anahtarı 8 haneli PIN ile şifreleyip flash'e yazar; açık anahtar + sertifikayı
   backend'e kaydeder.
2. **Masaüstü (imzacı)** belgeyi flash + PIN ile imzalar; imza kaydı backend'e gider.
3. **Web (herkes)** bir PDF yükleyip belgenin gerçekliğini ve değiştirilmediğini
   doğrular.

Özel anahtar **asla** sunucuya veya web'e gitmez.

## Dokümantasyon

Tüm tasarım ve işletim dokümanları [`docs/`](docs/) altındadır. Başlangıç için
[docs/README.md](docs/README.md) (doküman indeksi) ve
[docs/0-mimari.md](docs/0-mimari.md).

## Geliştirme durumu

Görev listesi ve fazlar: [docs/5-tasks.md](docs/5-tasks.md).
