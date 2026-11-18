# API Sözleşmesi (Backend REST)

Taban URL (yerel): `http://<ip>:5080` · (sunucu): `https://eimza.okul.edu.tr`
Tüm gövdeler JSON. Yetki gerektiren uçlar admin oturumu (JWT/Bearer) ister.

---

## Sağlık
### `GET /health`
Veritabanı bağlantısını da test eder. İmzalama öncesi istemci bu uca bakar.
- DB erişilebilir: `200 OK` · `{ "status": "ok", "db": "ok", "service": "EImza.Api" }`
- DB çökük: `503 Service Unavailable` · `{ "status": "degraded", "db": "down", ... }`

> Masaüstü, imzadan **önce** bu ucu çağırır; `db != "ok"` ise imza atmaz (belge
> yerelde imzalanıp kaydı sunucuya düşmeyebilir, bkz. 9-guvenlik.md).

---

## Kimlik (Admin / Süper Admin)
### `POST /api/auth/login`
İstek: `{ "username": "admin", "password": "..." }`
Yanıt: `{ "token": "<jwt>", "mustChangePassword": false, "role": "super_admin" }`
> `role`: `"super_admin"` veya `"admin"`. Masaüstü, "Adminler" sekmesini yalnızca
> süper admine buna göre gösterir.
> **Kaba kuvvet koruması:** 5 ard arda hatalı denemeden sonra kullanıcı adı 15 dk
> kilitlenir → `429 Too Many Requests` (`Retry-After` başlığıyla).
> **İlk-giriş zorlaması:** `mustChangePassword=true` iken token verilir ama parola
> değiştirilene dek diğer tüm yetkili uçlar `403 password_change_required` döner.

### `POST /api/auth/change-password` 🔒admin/süper admin
İstek: `{ "currentPassword": "...", "newPassword": "..." }`
> `mustChangePassword` iken izin verilen tek yetkili uç budur.

---

## Yönetici Yönetimi 🔒süper admin
> Yalnızca `super_admin` rolü erişir; `admin` için `403`, token yoksa `401`.

### `POST /api/admins`
Yeni yönetici oluşturur (varsayılan rol: admin). `tempPassword` boşsa sunucu üretir.
İstek: `{ "fullName": "...", "username": "yonetici1", "email": "", "role": "admin", "tempPassword": null }`
Yanıt: `{ "id": "<uuid>", "username": "yonetici1", "role": "admin", "tempPassword": "<elden-verilecek>" }`
> `tempPassword` yanıtı bir kez döner; kişiye elden verilir, ilk girişte değiştirilir.

### `GET /api/admins`
Tüm yöneticileri (admin + süper admin) listeler.

### `PATCH /api/admins/{id}/role`
İstek: `{ "role": "admin" }` (`super_admin` | `admin` | `signer`).
> `signer` = yönetici yetkisini al. Son aktif süper admin düşürülemez (`400 last_super_admin`).
> Giriş bilgisi olmayan hesaba yönetici rolü verilemez (`400 no_credentials`).

### `POST /api/admins/{id}/reset-password`
İstek: `{ "tempPassword": null }` (boşsa sunucu üretir)
Yanıt: `{ "tempPassword": "<yeni-gecici>" }` · hedef ilk girişte değiştirir.

---

## Kullanıcılar 🔒admin
### `POST /api/users`
İstek: `{ "fullName": "...", "identifier": "...", "email": "...", "role": "signer" }`
Yanıt: `{ "id": "<uuid>" }`

### `GET /api/users`
Yanıt: kullanıcı listesi

### `PATCH /api/users/{id}`
İstek: `{ "status": "passive" }` vb.

---

## Sertifikalar 🔒admin
### `POST /api/certificates`
Anahtar üretimi sonrası açık anahtar + sertifikayı kaydeder.
İstek: `{ "userId": "<uuid>", "publicKeyPem": "...", "certificatePem": "...", "serialNumber": "...", "validFrom": "...", "validTo": "..." }`
Yanıt: `{ "id": "<uuid>" }`

### `POST /api/certificates/{id}/revoke`
İstek: `{ "reason": "..." }`

### `GET /api/certificates/{id}` (açık)
Doğrulama için açık anahtar/sertifika döndürür.

---

## İmza Kaydı
### `POST /api/signatures` 🔒imzacı (sertifika ile)
> Backend imzayı açık anahtarla **doğrular**, geçerliyse kaydeder. Geçersizse `400`.
İstek:
```json
{
  "documentHash": "<sha256-hex>",
  "signatureValue": "<base64>",
  "certificateId": "<uuid>",
  "documentName": "etik-kurul-basvuru.pdf",
  "signedAtClient": "2026-11-18T10:00:00Z"
}
```
Yanıt: `{ "id": "<uuid>", "status": "recorded" }`
> **Idempotency:** Aynı `documentHash` + sertifika daha önce kaydedildiyse yeni kayıt
> açılmaz; mevcut kayıt `200 OK` ile döner (ilk kayıt `201`). Yanıt kaybolup istemci
> tekrar denediğinde çift kayıt oluşmaz.

### `GET /api/signatures?userId=<uuid>` 🔒admin/süper admin
Bir kullanıcının imza geçmişi (gizlilik: yalnızca yöneticiler).

### `GET /api/signatures/mine?certificateId=<uuid>` (imzacı)
İmzacının kendi geçmişi. Kimlik, flash'teki `certificateId` ile (giriş gerektirmez;
yalnızca o sertifikanın kayıtları döner).

---

## Doğrulama (açık, herkese)
### `POST /api/verify`
İki yoldan biri:
- Dosya yükleme (multipart): `file=<pdf>` → backend hash'i kendi hesaplar.
  **Boyut limiti 20 MB;** aşılırsa `413 Payload Too Large`.
- veya `{ "documentHash": "<sha256-hex>" }`

Yanıt:
```json
{
  "result": "valid",            // valid | invalid | not_found
  "signerName": "Dr. ...",
  "signedAt": "2026-11-18T10:00:00Z",
  "certificateStatus": "valid", // valid | revoked
  "documentName": "..."
}
```

---

## Denetim Kayıtları 🔒admin/süper admin
### `GET /api/activity-logs`
Geriye dönük inceleme için denetim kayıtları (en yeni önce).
Sorgu (opsiyonel): `?action=sign&actorType=signer&from=<iso>&to=<iso>&limit=200`
Yanıt: kayıt listesi — `createdAt, actorType, actorId, actorName, action, target, detail, ipAddress, machineName, userAgent`.

---

## Uygulama Dağıtımı
### `GET /api/app/latest` (açık)
Yanıt: `{ "version": "1.0.0", "downloadUrl": "...", "notes": "...", "mandatory": false }`

### `GET /api/app/download/{version}` (açık)
İkili dosya indirir.

### `POST /api/app/versions` 🔒admin
Yeni sürüm yayınlar.

---

## Hata biçimi (standart)
```json
{ "error": { "code": "invalid_signature", "message": "İmza doğrulanamadı." } }
```
Durum kodları: `400` geçersiz istek, `401` yetkisiz, `403` yasak, `404` bulunamadı,
`409` çakışma, `500` sunucu hatası.
