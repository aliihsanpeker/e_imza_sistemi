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
- **Admin:** kullanıcı adı + parola (Argon2id ile saklanır). Oturum JWT/Bearer.
- **İmzacı:** flash (özel anahtar) + 8 haneli PIN. İmza kaydı backend'de açık
  anahtarla doğrulandığı için ayrıca kimlik ispatı imzanın kendisinden gelir.
- **Doğrulayıcı:** anonim.

## Özel anahtarın korunması (flash)
- Özel anahtar flash'te açık değildir: PIN → **Argon2id** (yavaş KDF) →
  **AES-256-GCM** ile şifreli saklanır.
- GCM, hem gizlilik hem bütünlük sağlar (yanlış PIN → çözme başarısız, sessizce
  yanlış veri dönmez).

## Loglama politikası
| Olay | Nereye |
|---|---|
| Admin girişi, kullanıcı/sertifika işlemleri | activity_log |
| İmzalama | activity_log + signatures |
| Doğrulama (her deneme) | verification_logs + activity_log |
| Uygulama sürüm yayını | activity_log |

Doğrulama logları özellikle önemli: **sahte belge deneyenleri tespit** etmek ve
"ben baktım, geçerliydi" gibi anlaşmazlıklarda kanıt sağlamak için.

## Tehdit modeli (özet)
| Tehdit | Önlem |
|---|---|
| DB sızması | Açık anahtar/imza sızar ama özel anahtar yok → sahte imza üretilemez |
| İmzadan sonra belge değiştirme | Hash tutmaz → doğrulama "geçersiz" |
| Sahte imza enjekte etme | Backend kayıttan önce imzayı doğrular |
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
