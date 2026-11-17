# İleride Geliştirmeler (bu projede değil)

Bu projede **yapılmayacak** ama mimari bunları destekleyecek şekilde kuruldu.
İşi uzatmamak için şimdi atlanıyor; üniversite entegrasyonu gelirse eklenir.

## 1. QR ile doğrulama
- İmzalanan belge sunucuya gidince, belgenin bir köşesine otomatik bir **QR kod**
  eklenir. QR, doğrulama sayfasına belgenin kimliğiyle gider.
- Avantaj: belgeyi doğrudan okutup onaylamak; PDF yükleme derdi kalmaz.
- Neden şimdi değil: PDF'e sunucu tarafında müdahale + doğrulama akışının
  genişlemesi gerekir; mevcut kapsam için gereksiz iş.

## 2. Selçuk Üniversitesi entegrasyonu
- Sistem etik kurula özel değil; **flash + masaüstü uygulamasına sahip herkes**
  belge imzalayabilir. Üniversite genelinde farklı birimlere açılabilir.
- Gerekebilecekler: kurumsal kimlik (SSO/LDAP) ile admin girişi, birim/departman
  bazlı yetki, kurumsal CA politikası.

## 3. Akıllı kart / donanım token
- Düz USB yerine özel anahtarın **hiç dışarı çıkmadığı** güvenli donanım.
- Flash'in kopyalanma/çevrimdışı PIN kırma riskini ortadan kaldırır.
- Maliyet ve entegrasyon araştırması gerektirir.

## 4. PAdES (gömülü PDF imzası)
- İmzayı DB'de ayrı (detached) tutmak yerine PDF'in **içine** gömmek; Adobe gibi
  okuyucuların "imzalayan: X" diye göstermesi.
- Standart uyumu artar; mevcut detached model v1 için yeterli.

## 5. Yetkili zaman damgası (TSA)
- İmza zamanını bağımsız, güvenilir bir zaman damgası otoritesiyle kanıtlamak.

## 6. Sertifika yenileme ve CRL/OCSP
- Sertifika süresi dolunca otomatik yenileme; iptal listesinin standart yayını.
