import { useState } from "react";
import { NavLink, Link } from "react-router-dom";
import logo from "../assets/selcuk-logo.jpg";

const LINKS = [
  { to: "/", label: "Ana Sayfa", end: true },
  { to: "/dogrula", label: "Belge Doğrula" },
  { to: "/indir", label: "İndir" },
  { to: "/nasil-kullanilir", label: "Nasıl Kullanılır" },
  { to: "/iletisim", label: "İletişim" },
  { to: "/hakkimizda", label: "Hakkımızda" },
];

export default function Navbar() {
  const [open, setOpen] = useState(false);

  return (
    <header className="navbar">
      <nav className="navbar-inner" aria-label="Ana menü">
        <Link to="/" className="brand" onClick={() => setOpen(false)}>
          <img src={logo} alt="Selçuk Üniversitesi" />
          <span className="brand-text">
            <span className="u">Selçuk Üniversitesi</span>
            <span className="n">e-<b>İmza</b></span>
          </span>
        </Link>

        <button
          className="nav-toggle"
          aria-expanded={open}
          aria-label="Menüyü aç/kapat"
          onClick={() => setOpen((v) => !v)}
        >
          ☰
        </button>

        <div className={open ? "nav-links open" : "nav-links"}>
          {LINKS.map((l) => (
            <NavLink
              key={l.to}
              to={l.to}
              end={l.end}
              className={({ isActive }) => (isActive ? "nav-link active" : "nav-link")}
              onClick={() => setOpen(false)}
            >
              {l.label}
            </NavLink>
          ))}
        </div>
      </nav>
    </header>
  );
}
