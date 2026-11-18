const FEATURES = [
  { t: "Özel anahtar sizde kalır", d: "İmzalama ve anahtar üretimi tamamen imzalayanın bilgisayarında yapılır; özel anahtar harici diskte şifreli durur ve sunucuya hiçbir zaman gönderilmez." },
  { t: "Değişiklik hemen belli olur", d: "Belge imzadan sonra bir karakter bile değişirse doğrulama “geçersiz” döner. Sunucu yalnızca açık anahtarla doğrulama yapar." },
  { t: "Kurum içi güven zinciri", d: "Her imzacı kimliği, üniversitenin kök sertifikasıyla imzalanmış bir sertifikaya dayanır." },
  { t: "İptal edilebilir", d: "Bir kullanıcı ayrılır ya da diski kaybolursa sertifikası iptal edilir; iptalden sonra o kimlikle yapılan doğrulamalar “geçersiz” döner." },
];

export default function AboutPage() {
  return (
    <div className="container page">
      <header className="page-head">
        <h1 className="rule-gold">Hakkımızda</h1>
        <p className="lead">
          Selçuk Üniversitesi e-İmza, kurum içi belgelerin güvenilir biçimde
          imzalanması ve doğrulanması için geliştirilmiş bir bütünlük ve kimlik
          doğrulama sistemidir.
        </p>
      </header>

      <p style={{ maxWidth: "70ch", color: "#33475b" }}>
        e-İmza; bir belgenin <strong>kim tarafından</strong> imzalandığını ve imzadan
        sonra <strong>değiştirilip değiştirilmediğini</strong> kanıtlamayı sağlar.
        Amacımız, günlük kurumsal yazışma ve belgelerde pratik, hızlı ve denetlenebilir
        bir güven katmanı sunmaktır.
      </p>

      <div className="about-grid">
        {FEATURES.map((f) => (
          <div className="about-item" key={f.t}>
            <h3>{f.t}</h3>
            <p>{f.d}</p>
          </div>
        ))}
      </div>

      <div className="note-strip">
        5070 sayılı Kanun kapsamında “nitelikli elektronik imza” yerine geçmez; kurum
        içi bütünlük ve kimlik doğrulama amacıyla kullanılır.
      </div>
    </div>
  );
}
