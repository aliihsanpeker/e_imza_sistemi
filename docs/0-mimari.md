# Mimari

## "Backend" ile "shared" aynı şey değil

İki kavramı net ayıralım, çünkü karışması kolay:

- **Backend (sunucudaki çalışan API):** Bizim sunucumuzda **çalışan** bir
  program (ASP.NET Core Web API). Web ve masaüstü ona ağ üzerinden bağlanır.
  İşi: doğrulama, kayıt saklama, kullanıcı/sertifika yönetimi. Sır tutmaz.
- **shared / EImza.Core (kod kütüphanesi):** Çalışan bir servis değil; bir
  **kod paketidir**. Derlenip hem backend'in hem masaüstünün **içine** girer.
  İşi: kriptografi fonksiyonlarını tek yerde tutmak.

Yani "asıl backend ikisinde de ortak" sezgin doğru ama iki farklı anlamda:

| | Ortak olan şey | Nasıl ortak? |
|---|---|---|
| **Sunucu backend** | Web + masaüstü aynı API'yi çağırır | Ağ üzerinden (HTTP) |
| **shared kütüphane** | Backend + masaüstü aynı kripto kodunu kullanır | Derleme zamanı (kod) |

## Masaüstü "sadece UI" değildir

Web gerçekten sadece UI gibidir: hiç kripto yapmaz, sadece backend'e PDF yollar
ve sonucu gösterir. **Ama masaüstü farklıdır** — içinde yerel bir kripto motoru
vardır, çünkü:

1. **Özel anahtar PC'den çıkamaz.** İmzalama ve anahtar üretimi mutlaka
   kullanıcının bilgisayarında (masaüstünde) olmalı. Sunucuya gönderilirse
   sistemin tüm güvenliği çöker.
2. **Flash kurulumu** da masaüstünde yapılır (anahtar üret → PIN ile şifrele →
   flash'e yaz). Bu yüzden masaüstü `shared`'a ihtiyaç duyar.

Bu yüzden `shared` kütüphanesini **backend ve masaüstü** kullanır; **web
kullanmaz** (web zaten .NET değil ve hiç kripto yapmaz).

## Kim neyi yapar?

```
┌─────────────────────┐         ┌─────────────────────┐
│   MASAÜSTÜ (WPF)     │         │     WEB (React)     │
│  ────────────────   │         │  ────────────────   │
│  • Anahtar üretimi  │         │  • Belge doğrulama  │
│  • Flash kurulumu   │         │    (UI)             │
│  • PDF imzalama     │         │  • Uygulama indirme │
│  • Admin paneli     │         │                     │
│  [EImza.Core gömülü]│         │  (kripto YOK)       │
└──────────┬──────────┘         └──────────┬──────────┘
           │ HTTPS REST API                │ HTTPS REST API
           └───────────────┬───────────────┘
                           ▼
            ┌──────────────────────────────┐
            │   BACKEND (ASP.NET Core API)  │
            │  ─────────────────────────    │
            │  • İmza kaydı (önce doğrular) │
            │  • Belge doğrulama            │
            │  • Kullanıcı/sertifika yönet. │
            │  • Uygulama dağıtımı          │
            │  • Loglama                    │
            │  [EImza.Core gömülü]          │
            └───────────────┬──────────────┘
                           ▼
                 ┌────────────────────┐
                 │   PostgreSQL DB     │
                 └────────────────────┘

    FLASH (USB): şifreli özel anahtar + sertifika + görsel imza
    → yalnızca masaüstü okur, PIN ile çözülür. Sunucuya ASLA gitmez.
```

## Veri akışının altın kuralı
- **Özel anahtar** sadece flash'te ve (geçici olarak) masaüstü belleğinde bulunur.
- **Açık anahtar / sertifika / imza kaydı** backend'de bulunur.
- Backend hiçbir sır tutmadığı için herkese açık olması güvenlidir.

## İleride repo ayrımı
`backend/`, `web/`, `desktop/` kendi içinde bağımsızdır → her biri ayrı repoya
taşınabilir. Tek bağ `shared/EImza.Core`; ayrılırken NuGet paketi veya submodule
olur. Detay: [1-teknoloji-yigin.md](1-teknoloji-yigin.md).
