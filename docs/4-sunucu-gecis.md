# Okul Sunucusuna Geçiş — Yapılacaklar

Sunum sonrası sistem okulun sunucusuna taşınır. localhost'tan farklı olarak
burada **internet/ağ güvenliği** ciddiye alınır.

---

## 1. Sunucu hazırlığı
- [ ] İşletim sistemi tespiti (Linux mı Windows mı) — sistem ikisinde de çalışır
- [ ] .NET 8 **Runtime** kurulumu (SDK gerekmez, publish edilmiş hali çalışır)
- [ ] PostgreSQL kurulumu + `eimza` veritabanı + ayrı DB kullanıcısı (en az yetki)
- [ ] Uygulama için ayrı servis/sistem hesabı (root/administrator ile çalıştırma)

---

## 2. Veritabanı
- [ ] Sunucuda `eimza` veritabanını oluştur
- [ ] DB kullanıcısına sadece gerekli yetkileri ver (tüm yetki değil)
- [ ] Connection string'i **environment variable** / secret ile ver (koda gömme)
- [ ] Migration'ları uygula: `dotnet ef database update`
- [ ] Seed ile kök CA ve ilk admin (eğer taşımıyorsan)

---

## 3. Backend dağıtımı
- [ ] `dotnet publish -c Release`
- [ ] **Linux:** systemd service dosyası
  ```ini
  [Unit]
  Description=EImza API
  After=network.target postgresql.service

  [Service]
  WorkingDirectory=/opt/eimza
  ExecStart=/usr/bin/dotnet /opt/eimza/EImza.Api.dll
  Restart=always
  Environment=ASPNETCORE_ENVIRONMENT=Production
  Environment=ConnectionStrings__Default=...

  [Install]
  WantedBy=multi-user.target
  ```
- [ ] **Windows:** IIS (ASP.NET Core Hosting Bundle) veya Windows Service

---

## 4. Güvenlik (localhost'tan farklı — en kritik bölüm)
- [ ] **HTTPS zorunlu:** nginx reverse proxy + Let's Encrypt (veya okulun SSL sertifikası)
  ```nginx
  server {
      listen 443 ssl;
      server_name eimza.okul.edu.tr;
      ssl_certificate     /etc/letsencrypt/live/.../fullchain.pem;
      ssl_certificate_key /etc/letsencrypt/live/.../privkey.pem;
      location / { proxy_pass http://127.0.0.1:5080; }
  }
  ```
- [ ] HTTP → HTTPS yönlendirme
- [ ] **CA kök özel anahtarı sunucuda DEĞİL** — çevrimdışı/güvenli saklanır
      (anahtar üretimi zaten admin masaüstünde olduğu için sunucu bunu tutmaz)
- [ ] CORS: yalnızca web domain'ine izin ver
- [ ] Gizli değerler (connection string, anahtarlar) environment/secret manager'da
- [ ] Güvenlik duvarı: yalnızca 80/443 açık; 5080 sadece localhost'tan erişilebilir
- [ ] Rate limiting (özellikle `/verify` ve admin login için)

---

## 5. Domain ve yönlendirme
- [ ] Alan adı / okul alt alan adı (ör. `eimza.okul.edu.tr`)
- [ ] nginx → backend reverse proxy
- [ ] Web frontend'i nginx'ten statik servis et

---

## 6. İstemci (masaüstü) güncellemesi
- [ ] Masaüstü uygulamasının API base URL'i yeni sunucu adresine çekilir (config)
- [ ] Yeni sürüm derlenip web'deki indirme sayfasına yüklenir (`app_versions`)
- [ ] Kullanıcılar güncel sürümü indirir

---

## 7. İşletim ve bakım
- [ ] Otomatik DB yedeği (günlük `pg_dump` + saklama)
- [ ] Log rotasyonu (uygulama + nginx)
- [ ] Health check / izleme (`/health` düzenli kontrol)
- [ ] Güncelleme prosedürü (publish → service restart)
- [ ] Felaket kurtarma: kök CA'nın güvenli yedeği (kaybolursa yeni sertifika üretilemez)

---

## Geçiş kontrol listesi
- [ ] HTTPS çalışıyor, sertifika geçerli
- [ ] DB bağlantısı environment'tan geliyor, kodda sır yok
- [ ] CORS sadece web domain'ine açık
- [ ] Kök CA özel anahtarı sunucuda yok, güvenli yedeği var
- [ ] Masaüstü ve web yeni adrese bakıyor
- [ ] Yedekleme ve izleme aktif
