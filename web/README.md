# web/ — React Frontend

Bilinçli olarak **minimal** tutulur. Sistem üzerinde yetkili/hassas işlem yapmaz;
sadece backend API'yi çağırır. Böylece web tarafının güvenlik yükü düşük kalır.

## İşlevler
- Belge doğrulama (PDF yükle → sonuç göster)
- Masaüstü uygulamasının indirileceği sayfa

## Yapmaz
- Anahtar üretimi, imzalama, kullanıcı yönetimi (bunlar masaüstünde)
- Hiçbir kriptografik sır tutmaz

## Yapı (planlanan)
```
frontend/
├── src/
│   ├── pages/        # Doğrulama, İndirme
│   ├── components/
│   └── api/          # Backend çağrıları
└── index.html
```
