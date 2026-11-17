# API Sözleşmesi (Backend REST)

Taban URL (yerel): `http://<ip>:5080` · (sunucu): `https://eimza.okul.edu.tr`
Tüm gövdeler JSON. Yetki gerektiren uçlar admin oturumu (JWT/Bearer) ister.

---

## Sağlık
### `GET /health`
Yanıt: `200 OK` · `{ "status": "ok" }`

---

## Kimlik (Admin)
### `POST /api/auth/login`
İstek: `{ "username": "admin", "password": "..." }`
Yanıt: `{ "token": "<jwt>", "mustChangePassword": false }`

### `POST /api/auth/change-password` 🔒admin
İstek: `{ "currentPassword": "...", "newPassword": "..." }`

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

### `GET /api/signatures/mine` 🔒imzacı
Kendi imza geçmişi.

---

## Doğrulama (açık, herkese)
### `POST /api/verify`
İki yoldan biri:
- Dosya yükleme (multipart): `file=<pdf>` → backend hash'i kendi hesaplar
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
