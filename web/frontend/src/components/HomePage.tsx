import { Link } from "react-router-dom";
import logo from "../assets/selcuk-logo.jpg";

export default function HomePage() {
  return (
    <>
      <section className="hero">
        <div className="hero-panel">
          <div className="hero-seal">
            <img src={logo} alt="Selçuk Üniversitesi" />
          </div>
          <p className="hero-eyebrow">Selçuk Üniversitesi e-İmza</p>
          <h1>Belgenin gerçek olduğunu saniyeler içinde doğrulayın.</h1>
          <p className="lead">
            Üniversitede imzalanan bir belgeyi yükleyin; imzalayanı, tarihini ve
            imzadan sonra değiştirilip değiştirilmediğini anında gösterelim. Bir
            hesap açmanıza gerek yok.
          </p>
        </div>

        <aside className="hero-actions">
          <Link to="/dogrula" className="action-card">
            <span className="ac-ico" aria-hidden>🔎</span>
            <h3>Belge Doğrula</h3>
            <p>İmzalı bir PDF yükleyin, gerçekliğini kontrol edin.</p>
            <span className="ac-go">Doğrulamaya git →</span>
          </Link>
          <Link to="/indir" className="action-card gold">
            <span className="ac-ico" aria-hidden>⬇️</span>
            <h3>Uygulamayı İndir</h3>
            <p>Belge imzalamak için masaüstü uygulamasını edinin.</p>
            <span className="ac-go">İndirme sayfası →</span>
          </Link>
        </aside>
      </section>

      <section className="trust">
        <div className="trust-item">
          <h3>Özel anahtar sizde kalır</h3>
          <p>İmzalama kendi bilgisayarınızda yapılır; anahtarınız sunucuya gönderilmez.</p>
        </div>
        <div className="trust-item">
          <h3>Değişiklik hemen belli olur</h3>
          <p>Belge imzadan sonra bir karakter bile değişse doğrulama “geçersiz” döner.</p>
        </div>
        <div className="trust-item">
          <h3>Kurum içi güven zinciri</h3>
          <p>Her imza, üniversitenin kök sertifikasıyla imzalanmış bir kimliğe dayanır.</p>
        </div>
      </section>
    </>
  );
}
