# İlk Sunum — Kendi PC'mde Yapılacak Ayarlar (Yerel Ağ)

**Senaryo:** Herkes okulun aynı yerel ağına bağlı. Kendi PC'm sunucu olur,
arkadaşlar/jüri yerel IP'me bağlanır. (Dışarıya açmak gerekmez.)

---

## 1. Gerekli kurulumlar
| Yazılım | Nasıl kontrol edilir |
|---|---|
| .NET 8 SDK | `dotnet --version` |
| Node.js (LTS) + npm | `node -v` / `npm -v` |
| PostgreSQL 16 | Kurulumda `postgres` kullanıcısına şifre ver, **not al** |
| (opsiyonel) pgAdmin | DB'yi görsel yönetmek için |

---

## 2. Veritabanı kurulumu
```bash
# PostgreSQL'de veritabanı oluştur
createdb -U postgres eimza
```
- [ ] `backend/EImza.Api/appsettings.json` → connection string:
  `Host=localhost;Database=eimza;Username=postgres;Password=****`
- [ ] Tabloları oluştur:
  ```bash
  cd backend/EImza.Api
  dotnet ef database update
  ```
- [ ] Seed çalıştır (ilk admin + kök CA):
  ```bash
  dotnet run --seed
  ```
  > Çıkan geçici admin parolasını **not al**, ilk girişte değiştir.

---

## 3. Backend'i yerel ağa açma
- [ ] `appsettings.json` → Kestrel URL'i `http://0.0.0.0:5080`
      (sadece `localhost` olursa dışarıdan erişilemez)
- [ ] Yerel IP'yi öğren:
  ```bash
  ipconfig
  ```
  "IPv4 Address" satırı, ör. `192.168.1.42` → **not al**
- [ ] **Windows Güvenlik Duvarı kuralı** (yoksa dışarıdan bağlanılamaz):
  ```powershell
  New-NetFirewallRule -DisplayName "EImza Backend 5080" -Direction Inbound -Protocol TCP -LocalPort 5080 -Action Allow
  ```
- [ ] Backend'i başlat:
  ```bash
  cd backend/EImza.Api
  dotnet run
  ```
- [ ] Test (başka cihazdan tarayıcı): `http://192.168.1.42:5080/health` → `OK`

---

## 4. Web (doğrulama arayüzü)
- [ ] `web/frontend/.env` → `VITE_API_URL=http://192.168.1.42:5080`
- [ ] Derle ve servis et:
  ```bash
  cd web/frontend
  npm install
  npm run build
  npm run preview -- --host --port 5173
  ```
- [ ] Web portuna da güvenlik duvarı izni:
  ```powershell
  New-NetFirewallRule -DisplayName "EImza Web 5173" -Direction Inbound -Protocol TCP -LocalPort 5173 -Action Allow
  ```
- [ ] Test (başka cihazdan): `http://192.168.1.42:5173`

> Alternatif: web'i backend'den statik dosya olarak servis edip tek port kullan.

---

## 5. Masaüstü uygulaması
- [ ] `desktop/EImza.Desktop` config → API base URL = `http://192.168.1.42:5080`
- [ ] Release derleme:
  ```bash
  cd desktop/EImza.Desktop
  dotnet publish -c Release -r win-x64 --self-contained
  ```
- [ ] Çıkan `.exe`'yi kendi PC'ne ve test için ikinci bir cihaza kur
- [ ] Admin panelinden bir **test imzacısı** oluştur, PIN belirle, test flash'ini hazırla

---

## 6. Sunum provası (uçtan uca)
- [ ] Bir belgeyi masaüstünde imzala → DB'de `signatures` kaydı oluştu mu kontrol et
- [ ] Web'den aynı belgeyi doğrula → **"Geçerli"**
- [ ] Belgeyi kasıtlı değiştir (bir karakter ekle) → web'den doğrula → **"Geçersiz/değiştirilmiş"**
- [ ] Sistemde olmayan rastgele bir PDF doğrula → **"Kayıt bulunamadı"**
- [ ] `activity_log` ve `verification_logs` tablolarına kayıtların düştüğünü göster

---

## 7. Yedek plan (sunumda ağ sorununa karşı)
- [ ] Her şey tek PC'de `localhost` ile de çalışabilsin (ağ çökerse demo durmasın)
- [ ] Dışarıya açman gerekirse: modem port yönlendirme yerine **Cloudflare Tunnel**
      veya **ngrok** (tek komut, HTTPS, modem ayarı yok)

---

## Kontrol listesi — sunum öncesi son bakış
- [ ] PostgreSQL servisi çalışıyor
- [ ] Backend 0.0.0.0:5080'de ayakta, `/health` yanıt veriyor
- [ ] Güvenlik duvarı kuralları ekli
- [ ] Web API_URL doğru IP'ye bakıyor
- [ ] Masaüstü API URL doğru IP'ye bakıyor
- [ ] Test flash + PIN hazır
- [ ] Uçtan uca prova başarıyla geçildi
