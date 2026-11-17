# desktop/ — WPF (.NET) Masaüstü Uygulaması

Sadece UI değildir: özel anahtarın PC'den çıkmaması için **yerel kripto motorunu**
barındırır. İki ana işlevi vardır.

## İşlevler
- **Admin paneli:** kullanıcı oluşturma, ECDSA anahtar çifti üretme, flash kurulumu,
  sertifika verme/iptal.
- **İmzalama:** PDF açma, görsel imza yerleştirme, PIN ile özel anahtarı çözme,
  nihai PDF'i imzalama, backend'e kayıt.

## Yapı (planlanan)
```
EImza.Desktop/
├── Views/            # XAML ekranlar
├── ViewModels/       # MVVM mantığı
├── Services/         # API istemcisi, flash servisi, PDF servisi
└── App.xaml
```

`shared/EImza.Core` kütüphanesine referans verir (anahtar üretimi, imzalama,
PIN şifreleme, flash okuma/yazma için).
