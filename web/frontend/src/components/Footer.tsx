import { Link } from "react-router-dom";
import logo from "../assets/selcuk-logo.jpg";

export default function Footer() {
  const year = new Date().getFullYear();
  return (
    <footer className="footer">
      <div className="footer-inner">
        <div className="footer-brand">
          <img src={logo} alt="Selçuk Üniversitesi" />
          <div>
            <div className="n">Selçuk Üniversitesi e-İmza</div>
            <p className="small" style={{ margin: "6px 0 0", color: "#93a6bd", maxWidth: "34ch" }}>
              Kurum içi belge bütünlüğü ve kimlik doğrulama sistemi. İmzalama
              bilgisayarınızda yapılır; özel anahtarınız sunucuya gitmez.
            </p>
          </div>
        </div>

        <nav aria-label="Alt menü">
          <h4>Sistem</h4>
          <Link to="/dogrula">Belge Doğrula</Link>
          <Link to="/indir">Uygulamayı İndir</Link>
          <Link to="/nasil-kullanilir">Nasıl Kullanılır</Link>
        </nav>

        <nav aria-label="Kurum">
          <h4>Kurum</h4>
          <Link to="/hakkimizda">Hakkımızda</Link>
          <Link to="/iletisim">İletişim</Link>
          <a href="https://www.selcuk.edu.tr" target="_blank" rel="noreferrer">selcuk.edu.tr</a>
        </nav>
      </div>

      <div className="footer-bottom">
        <div>
          <span>© {year} Selçuk Üniversitesi — Konya</span>
          <span>Nitelikli elektronik imza değildir; kurum içi doğrulama sistemidir.</span>
        </div>
      </div>
    </footer>
  );
}
