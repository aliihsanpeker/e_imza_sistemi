# Sözlük (temel kavramlar)

Sistemin dokümanlarında geçen terimlerin kısa açıklaması.

| Terim | Açıklama |
|---|---|
| **Asimetrik kriptografi** | İki anahtarlı sistem: özel anahtarla imzalanır, açık anahtarla doğrulanır. Biri diğerinden üretilemez. |
| **Özel anahtar (private key)** | Gizli anahtar. Sadece sahibinde (flash'te). İmza *atmak* için. |
| **Açık anahtar (public key)** | Herkese açık anahtar. İmza *doğrulamak* için. |
| **Hash / özet (SHA-256)** | Bir dosyanın değişmez parmak izi. Tek byte değişse tamamen değişir. |
| **İmza (signature)** | Özel anahtarla, belgenin özeti üzerinde üretilen kriptografik değer. |
| **Doğrulama (verify)** | Açık anahtarla imzanın ve özetin tutarlılığını kontrol etmek. |
| **ECDSA P-256** | Eliptik eğri tabanlı imza algoritması. Güçlü, küçük anahtarlı, hızlı. |
| **Sertifika (X.509)** | Bir açık anahtarı bir kimliğe bağlayan, CA tarafından imzalı belge. |
| **CA (Certificate Authority)** | Sertifika veren güvenilir otorite. Burada kendi kök CA'mız. |
| **Kök CA (root CA)** | Zincirin en üstündeki, kendi kendini imzalayan CA. Diğer sertifikaları imzalar. |
| **İptal (revocation)** | Bir sertifikayı geçersiz ilan etmek (çalınma, ayrılma vb.). |
| **PIN** | 8 haneli sayısal parola; flash'teki özel anahtarı çözmek için. |
| **KDF (Argon2id)** | PIN gibi zayıf sırlardan güçlü anahtar türeten, kasıtlı yavaş fonksiyon. |
| **AES-256-GCM** | Simetrik şifreleme; hem gizlilik hem bütünlük sağlar. Özel anahtarı flash'te şifreler. |
| **Detached imza** | İmzanın belgenin içine gömülmeyip ayrı (DB'de) saklanması. |
| **PAdES** | PDF'e gömülü gelişmiş e-imza standardı (ileride). |
| **Nitelikli e-imza** | Yasal olarak ıslak imzaya eşdeğer, yetkili ESHS'nin verdiği imza. Bu sistem bu değildir. |
| **ESHS** | Elektronik Sertifika Hizmet Sağlayıcısı (TÜBİTAK Kamu SM gibi). |
