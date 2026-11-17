# shared/ — EImza.Core (ortak kriptografi kütüphanesi)

Çalışan bir servis **değildir**; backend ve masaüstüne **derlenerek dahil edilen**
bir .NET sınıf kütüphanesidir. Her iki .NET bileşeni de aynı kripto kodunu
kullansın diye buradadır → imza formatı uyumsuzluğu yaşanmaz.

## Kullananlar
- `backend/` → doğrulama, sertifika zinciri/iptal kontrolü
- `desktop/` → anahtar üretimi, imzalama, PIN şifreleme, flash okuma/yazma
- `web/` → **kullanmaz** (web hiç kripto yapmaz, sadece API çağırır)

## İçerik (planlanan)
```
EImza.Core/
├── Crypto/
│   ├── KeyGenerator.cs      # ECDSA P-256 üretimi
│   ├── Signer.cs            # imzala / doğrula
│   ├── Hasher.cs            # SHA-256
│   └── PinProtector.cs      # Argon2id + AES-256-GCM
├── Pki/
│   ├── CertificateAuthority.cs  # kök CA, sertifika imzalama
│   └── CertificateValidator.cs  # zincir + iptal kontrolü
└── Flash/
    └── FlashStore.cs        # flash okuma/yazma
```

## İleride repo ayrımı
Repo bölünürse bu kütüphane NuGet paketi veya git submodule olarak yayınlanır,
backend ve desktop ona paket olarak referans verir.
