# backend/ — ASP.NET Core Web API (ortak sunucu)

Hem web hem masaüstünün konuştuğu **tek ortak backend**. Özel anahtar veya
imzalama burada **bulunmaz**; sadece açık anahtarla doğrulama ve kayıt yapar.

## Sorumluluklar
- Kullanıcı ve sertifika yönetimi (admin)
- İmza kaydı alma (önce imzayı doğrular, sonra saklar)
- Belge doğrulama (açık anahtarla)
- Masaüstü uygulama sürümlerini dağıtma
- Tüm işlemleri loglama

## Yapı (planlanan)
```
EImza.Api/
├── Controllers/      # API uç noktaları
├── Services/         # İş mantığı
├── Data/             # EF Core DbContext + Entity'ler
├── Dtos/             # İstek/yanıt modelleri
├── Migrations/       # EF Core migration'ları
└── appsettings.json
```

`shared/EImza.Core` kütüphanesine referans verir (doğrulama ve sertifika zinciri için).
