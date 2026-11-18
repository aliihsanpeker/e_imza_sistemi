# İleride Geliştirmeler (bu projede değil)

Bu projede **yapılmayacak** ama mimari bunları destekleyecek şekilde kuruldu.
İşi uzatmamak için şimdi atlanıyor; üniversite entegrasyonu gelirse eklenir.

> Not: QR ile doğrulama bilinçli olarak kapsam dışıdır ve ileride de
> planlanmıyor. Gerekçe: QR kriptografik güvenlik eklemez; gerçek doğrulama
> belgenin baytları üzerinden hash + imza karşılaştırmasıyla yapılır. QR yalnızca
> bir kolaylıktır ve "geçerli belge rozeti" gibi algılanıp yanlış güven
> oluşturma riski taşır (bkz. 9-guvenlik.md). Bu yüzden eklenmeyecek.

## 1. Selçuk Üniversitesi entegrasyonu
- Sistem etik kurula özel değil; **flash + masaüstü uygulamasına sahip herkes**
  belge imzalayabilir. Üniversite genelinde farklı birimlere açılabilir.
- Gerekebilecekler: kurumsal kimlik (SSO/LDAP) ile admin girişi, birim/departman
  bazlı yetki, kurumsal CA politikası.

## 2. Akıllı kart / donanım token
- Düz USB yerine özel anahtarın **hiç dışarı çıkmadığı** güvenli donanım.
- Flash'in kopyalanma/çevrimdışı PIN kırma riskini ortadan kaldırır.
- Maliyet ve entegrasyon araştırması gerektirir.

## 3. PAdES (gömülü PDF imzası)
- İmzayı DB'de ayrı (detached) tutmak yerine PDF'in **içine** gömmek; Adobe gibi
  okuyucuların "imzalayan: X" diye göstermesi.
- Standart uyumu artar; mevcut detached model v1 için yeterli.

## 4. Yetkili zaman damgası (TSA)
- İmza zamanını bağımsız, güvenilir bir zaman damgası otoritesiyle kanıtlamak.

## 5. Sertifika yenileme ve CRL/OCSP
- Sertifika süresi dolunca otomatik yenileme; iptal listesinin standart yayını.
