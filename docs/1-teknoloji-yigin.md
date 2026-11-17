# Teknoloji Yığını ve Repo Yapısı

## Bileşenler
| Katman | Teknoloji | Görevi |
|---|---|---|
| Masaüstü | WPF (.NET 8) | Anahtar üretimi, flash kurulumu, PDF imzalama, admin paneli |
| Web Frontend | React + Vite | Belge doğrulama + masaüstü uygulamasının indirileceği sayfa |
| Backend API | ASP.NET Core 8 Web API | Ortak sunucu: imza kaydı, doğrulama, yönetim, dağıtım, loglama |
| Ortak Kütüphane | .NET Class Library (EImza.Core) | Kriptografi: üretim, imzalama, doğrulama, PIN şifreleme, flash |
| Veritabanı | PostgreSQL 16 | Kullanıcılar, sertifikalar, imza kayıtları, loglar |
| ORM | Entity Framework Core 8 | Veritabanı erişimi ve migration |
| PDF | (masaüstü) PdfPig / QuestPDF / iText | PDF açma + görsel imza yerleştirme |

## Kriptografi Kararları
- İmza algoritması: **ECDSA P-256** (özet SHA-256 üzerinden)
- Özel anahtar flash'te: **Argon2id ile PIN'den türetilen anahtar + AES-256-GCM** şifreli
- Kimlik: Kendi **kök CA'mız** (root CA) her kullanıcının X.509 sertifikasını imzalar
- İmza kaydı: **detached** (imza DB'de durur, nihai PDF'in byte'ları üzerinden)

## Neden bu seçimler?
- **Tamamen .NET (backend + masaüstü):** İkisi de aynı `System.Security.Cryptography`
  kütüphanesini kullanır → imza formatı uyumsuzluğu yaşanmaz. Okulun mevcut
  backend'leri de ASP.NET Core olduğu için ileride entegrasyon kolay.
- **React web:** Yalnızca doğrulama ve dağıtım yaptığı için hafif, bağımsız, minimal.
- **PostgreSQL:** Linux ve Windows sunucuda sorunsuz çalışır (okul sunucusu belirsiz).
- **ECDSA P-256:** RSA-2048'den daha güçlü (≈128-bit), küçük anahtar, hızlı. .NET'te
  birinci sınıf destek. (B planı: RSA-3072.)

## Repo Yapısı
```
e_imza_sistemi/
├── docs/                     # Tüm tasarım ve işletim dokümanları
├── backend/
│   └── EImza.Api/            # ASP.NET Core Web API — ORTAK sunucu
├── desktop/
│   └── EImza.Desktop/        # WPF (.NET) — imzalama, anahtar üretimi, admin
├── web/
│   └── frontend/             # React — doğrulama + uygulama dağıtımı
├── shared/
│   └── EImza.Core/           # .NET kütüphanesi — ortak kriptografi
├── database/
│   ├── migrations/           # EF Core migration'ları
│   └── seed/                 # İlk admin + kök CA
├── .gitignore
└── README.md
```

## Bileşenler Arası İletişim
- Masaüstü ⇄ Backend: HTTPS REST API (JSON)
- Web ⇄ Backend: HTTPS REST API (JSON)
- Masaüstü ⇄ Flash: yerel dosya sistemi (USB sürücü yolu)
- Özel anahtar **hiçbir zaman** backend'e veya web'e gitmez.

## İleride Ayırma Stratejisi
- `backend/`, `web/`, `desktop/` kendi içinde bağımsız → her biri ayrı repoya taşınabilir.
- `shared/EImza.Core` backend ve masaüstü tarafından kullanılır → ayrılırken NuGet
  paketi veya git submodule.
- Ayırma anına kadar tek repoda (monorepo) geliştirme hızlı olur.
