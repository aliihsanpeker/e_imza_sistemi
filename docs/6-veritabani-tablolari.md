# Veritabanı Tabloları (PostgreSQL)

Tüm `id`'ler `uuid`, tüm zamanlar `timestamptz`.

## users — Kullanıcılar
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | Benzersiz kimlik |
| full_name | text | Ad soyad |
| identifier | text | Ünvan/kurum içi kimlik no (TC değil) |
| email | text | İletişim |
| role | text | 'super_admin', 'admin' veya 'signer' |
| username | text (null) | Sadece admin/süper admin için giriş adı (benzersiz) |
| password_hash | text (null) | Sadece admin/süper admin için Argon2 parola özeti |
| status | text | 'active' / 'passive' |
| created_at | timestamptz | Oluşturma zamanı |
| created_by | uuid (null, FK users.id) | Oluşturan admin/süper admin |

> Birden fazla admin desteklenir (her birinin ayrı `username`'i olur). **Süper admin**
> yeni admin/süper admin oluşturabilir, yetki verebilir/alabilir ve parola sıfırlayabilir;
> **admin** eskisi gibi imzacı/flash işlerini yapar. Roller ayrı tablo değil, `role`
> değeri ile ayrılır (ilişkiler tek `users` tablosunda kalır).

## ca_certificates — Kök CA Sertifikaları
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| name | text | CA adı |
| certificate_pem | text | Kök sertifika (AÇIK). Özel anahtar DB'de TUTULMAZ |
| created_at | timestamptz | |
| status | text | 'active' / 'retired' |

## certificates — Kullanıcı Sertifikaları
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| user_id | uuid (FK users.id) | Sahibi |
| public_key_pem | text | Açık anahtar |
| certificate_pem | text | Kök CA ile imzalı X.509 sertifika |
| serial_number | text | Seri no |
| valid_from | timestamptz | Geçerlilik başlangıcı |
| valid_to | timestamptz | Geçerlilik bitişi |
| status | text | 'valid' / 'revoked' |
| revoked_at | timestamptz (null) | İptal tarihi |
| revoke_reason | text (null) | İptal sebebi |

## signatures — İmza Kayıtları (çekirdek tablo)
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| document_hash | text (indexli) | Nihai PDF'in SHA-256 özeti |
| signature_value | text | ECDSA imza (base64) |
| user_id | uuid (FK users.id) | İmzalayan |
| certificate_id | uuid (FK certificates.id) | Kullanılan sertifika |
| document_name | text | Belge adı |
| algorithm | text | 'ECDSA-P256-SHA256' |
| signed_at_client | timestamptz | İstemcinin beyan ettiği imza zamanı |
| recorded_at | timestamptz | Sunucuya kayıt zamanı |
| ip_address | text | Kaydı gönderen IP |

## verification_logs — Doğrulama Kayıtları
Sahte belge denemelerini ve "kim ne zaman doğruladı" izini tutar.
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| document_hash | text | Doğrulanan belgenin özeti |
| document_name | text (null) | Yüklenen dosya adı |
| result | text | 'valid' / 'invalid' / 'not_found' |
| matched_signature_id | uuid (null, FK signatures.id) | Eşleşen imza |
| verified_at | timestamptz | |
| ip_address | text | |

## activity_log — Genel İşlem Kaydı (denetim izi)
Sistemde yapılan **her önemli işlemi** tutar. Geriye dönük inceleme için: ne zaman,
kim, hangi bilgisayardan, hangi IP'den.
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| actor_type | text | 'super_admin' / 'admin' / 'signer' / 'anonymous' / 'system' |
| actor_id | uuid (null, FK users.id) | Varsa ilgili kullanıcı |
| actor_name | text (null) | Okunabilir aktör (kullanıcı adı/ad soyad) |
| action | text | 'login', 'create_user', 'create_admin', 'sign', 'verify', 'revoke_cert', 'backup' ... |
| target | text (null) | Etkilenen kayıt (ör. user_id, signature_id) |
| detail | jsonb (null) | Ek bilgi |
| ip_address | text (null) | İsteği gönderen IP |
| machine_name | text (null) | İşlemin yapıldığı bilgisayar (istemci `X-Machine-Name` başlığı) |
| user_agent | text (null) | İstemci uygulama + sürüm |
| created_at | timestamptz | Tarih-saat |

> `actor_name`, `machine_name`, `user_agent`: istek bağlamından otomatik doldurulur
> (masaüstü `X-Machine-Name` ve `User-Agent` gönderir; aktör adı JWT'den gelir).

> `verification_logs` doğrulamaya özel detaylı kayıt; `activity_log` ise tüm
> işlemlerin genel izi. Doğrulama her iki yere de düşer (biri detaylı, biri genel akış).

## app_versions — Masaüstü Uygulama Sürümleri (web dağıtımı için)
| Sütun | Tip | Açıklama |
|---|---|---|
| id | uuid (PK) | |
| version | text | Sürüm no (ör. 1.0.0) |
| file_path | text | İndirme dosyasının yolu/URL'si |
| notes | text | Sürüm notları |
| is_mandatory | bool | Zorunlu güncelleme mi |
| published_at | timestamptz | |

## İlişkiler (özet)
- users 1─N certificates
- users 1─N signatures
- certificates 1─N signatures
- signatures 1─N verification_logs (eşleşme üzerinden)
- users 1─N activity_log (actor üzerinden)
