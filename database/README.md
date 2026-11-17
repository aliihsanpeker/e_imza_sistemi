# database/ — PostgreSQL Şema ve Migration'lar

Veritabanı şeması ve migration dosyaları. Şemanın insan-okunur tanımı
[../docs/6-veritabani-tablolari.md](../docs/6-veritabani-tablolari.md) içindedir.

## Yapı (planlanan)
```
database/
├── migrations/       # EF Core tarafından üretilen migration'lar
└── seed/             # İlk admin + kök CA seed script'leri
```

Migration'lar backend'deki EF Core ile yönetilir:
`dotnet ef migrations add <ad>` ve `dotnet ef database update`.
