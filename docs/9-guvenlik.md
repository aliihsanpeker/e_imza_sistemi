# Güvenlik Modeli ve Sınırlamalar

## Temel ilkeler
1. **Özel anahtar istemcide kalır.** İmzalama ve anahtar üretimi masaüstünde olur;
   özel anahtar flash'ten çıkıp sunucuya veya web'e **asla** gitmez.
2. **Backend sır tutmaz.** Yalnızca açık anahtarla doğrulama yapar. DB sızsa bile
   sahte imza üretilemez.
3. **Web minimaldir.** İnternete açık taraf yalnızca doğrulama ve indirme yapar;
   yetkili/hassas işlem yoktur → saldırı yüzeyi küçük.
4. **Her işlem loglanır.** İnkâr edilemezlik ve kötüye kullanım tespiti için.

## Kimlik doğrulama
- **Admin / süper admin:** kullanıcı adı + parola (Argon2id ile saklanır). Oturum JWT/Bearer.
  - **İlk-giriş parola değişimi zorunlu (sunucuda zorlanır):** başlangıç parolası
    değiştirilene dek diğer tüm yetkili uçlar `403 password_change_required` döner.
  - **Kaba kuvvet koruması:** 5 ard arda hatalı denemeden sonra 15 dk kilit (`429`).
- **İmzacı:** flash (özel anahtar) + 8 haneli PIN. İmza kaydı backend'de açık
  anahtarla doğrulandığı için ayrıca kimlik ispatı imzanın kendisinden gelir.
- **Doğrulayıcı:** anonim. `/verify` dosya boyutu 20 MB ile sınırlı (DoS'a karşı).

## Özel anahtarın korunması (flash)
- Özel anahtar flash'te açık değildir: PIN → **Argon2id** (yavaş KDF) →
  **AES-256-GCM** ile şifreli saklanır.
- GCM, hem gizlilik hem bütünlük sağlar (yanlış PIN → çözme başarısız, sessizce
  yanlış veri dönmez).

## Loglama politikası
| Olay | Nereye |
|---|---|
| Giriş (süper admin/admin), kullanıcı/admin/sertifika işlemleri | activity_log |
| İmzalama | activity_log + signatures |
| Doğrulama (her deneme) | verification_logs + activity_log |
| Uygulama sürüm yayını, DB yedeği | activity_log |

Her kayıt **tarih-saat, kim (actor_name), hangi PC (machine_name), hangi IP
(ip_address)** ve uygulama/sürüm (user_agent) bilgisini tutar; geriye dönük
inceleme bu sütunlarla yapılır. Denetim kayıtları `GET /api/activity-logs` ile
(admin/süper admin) ve masaüstü "Loglar" sekmesinden görüntülenir.

Doğrulama logları özellikle önemli: **sahte belge deneyenleri tespit** etmek ve
"ben baktım, geçerliydi" gibi anlaşmazlıklarda kanıt sağlamak için.

## İmza bütünlüğü: "kayıt düşmeden imza tamamlanmaz"
Risk: masaüstü belgeyi yerelde imzalar ama backend/DB çökükse kayıt sunucuya
düşmez; kullanıcı belgeyi "imzalandı" sanabilir, sonra doğrulamada `not_found` çıkar.
Önlemler:
1. **İmza öncesi bağlantı kontrolü:** masaüstü, kripto/damgalama yapmadan önce
   `GET /health` ile backend **ve DB** erişimini doğrular; `db != "ok"` ise imza
   atılmaz ve net "Belge İMZALANMADI" mesajı gösterilir.
2. **Onay-sonrası kabul:** imzalı PDF kullanıcıya ancak sunucu imza kaydını
   onayladıktan sonra verilir/kaydedilir.
3. **Idempotency:** yanıt kaybolup istemci tekrar denerse sunucu çift kayıt açmaz
   (aynı `documentHash` + sertifika → mevcut kayıt döner).
> Not: Ön-kontrol ile gönderim arasında kısa bir pencere kalır; asıl garanti (2) ve
> (3)'tedir — sunucu onayı gelmeden imza tamamlanmış sayılmaz.

## Veritabanı yedeği
Backend, her gün ayarlı saatte `pg_dump` ile yedek alır (özel/sıkıştırılmış biçim),
eski yedekleri saklama süresine göre siler ve işlemi `activity_log`'a `system` olarak
yazar (ayar: `appsettings.json` → `Backup`). DB çökse bile veri geri alınabilir.
Yedekte imza/özet/kullanıcı verisi bulunur ama **özel anahtar bulunmaz** (zaten
sunucuda yoktur); yine de yedek klasörü kısıtlı/erişimi sınırlı tutulmalıdır.

## Tehdit modeli (özet)
| Tehdit | Önlem |
|---|---|
| DB sızması | Açık anahtar/imza sızar ama özel anahtar yok → sahte imza üretilemez |
| İmzadan sonra belge değiştirme | Hash tutmaz → doğrulama "geçersiz" |
| Sahte imza enjekte etme | Backend kayıttan önce imzayı doğrular |
| İmza atıldı ama kayıt düşmedi | İmza öncesi health kontrolü + onay-sonrası kabul + idempotency |
| DB çökmesi / veri kaybı | Günlük otomatik pg_dump yedeği (saklama süreli) |
| Web üzerinden yetki yükseltme | Web'de yetkili işlem yok |
| Flash çalınması | PIN + Argon2id + AES koruması (ama bkz. sınırlama) |

## Sınırlamalar (dürüst beyan — rapora da yazılmalı)
- **Yasal statü:** Bu sistem 5070 sayılı Kanun kapsamında "nitelikli elektronik
  imza" **değildir** (yetkili ESHS/CA yok). Kurum içi bütünlük/kimlik doğrulama
  sistemidir.
- **Düz USB riski:** Flash fiziksel olarak kopyalanabilir. Kopyalayan, 8 haneli
  PIN'i **çevrimdışı** kaba kuvvetle deneyebilir (10^8 olasılık). Argon2id her
  denemeyi pahalılaştırıp bunu ciddi yavaşlatır ama imkânsız kılmaz. Gerçek
  donanım koruması için akıllı kart/token gerekir (sonraki sürüm).
- **Zaman damgası:** İmza zamanı istemci beyanı + sunucu kayıt zamanıdır; yetkili
  zaman damgası (TSA) yoktur.

## Üretim ortamı (sunucu) güvenliği
Bkz. [4-sunucu-gecis.md](4-sunucu-gecis.md): HTTPS, CORS, secret yönetimi, rate
limiting, kök CA özel anahtarının sunucuda tutulmaması.
