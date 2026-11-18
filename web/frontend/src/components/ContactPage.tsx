import { useState } from "react";

const EMAIL = "eimza@selcuk.edu.tr";

export default function ContactPage() {
  const [subject, setSubject] = useState("");
  const [body, setBody] = useState("");

  const mailto = `mailto:${EMAIL}?subject=${encodeURIComponent(subject || "e-İmza — İletişim")}&body=${encodeURIComponent(body)}`;

  return (
    <div className="container page">
      <header className="page-head center">
        <h1 className="rule-gold center">İletişim</h1>
        <p>Soru, hata bildirimi veya birim talepleri için bize ulaşın.</p>
      </header>

      <div className="contact-unified">
        <div className="contact-side">
          <h3 style={{ marginTop: 0 }}>Selçuk Üniversitesi</h3>
          <p className="small" style={{ color: "#aebfd3" }}>Bilgi İşlem Daire Başkanlığı — e-İmza Birimi</p>
          <div className="contact-row">
            <span className="ci" aria-hidden>✉️</span>
            <a href={`mailto:${EMAIL}`}>{EMAIL}</a>
          </div>
          <div className="contact-row">
            <span className="ci" aria-hidden>📍</span>
            <span>Alâeddin Keykubat Yerleşkesi, Selçuklu / Konya</span>
          </div>
          <div className="contact-row">
            <span className="ci" aria-hidden>🌐</span>
            <a href="https://www.selcuk.edu.tr" target="_blank" rel="noreferrer">selcuk.edu.tr</a>
          </div>
        </div>

        <form className="contact-form" onSubmit={(e) => { e.preventDefault(); window.location.href = mailto; }}>
          <h3 style={{ marginTop: 0 }}>Mesaj gönderin</h3>
          <p className="muted small">
            Mesajınız e-posta uygulamanızda hazır olarak açılır; gönderimi siz onaylarsınız.
          </p>
          <label className="field">
            <span>Konu</span>
            <input className="input" value={subject} onChange={(e) => setSubject(e.target.value)} placeholder="Kısa bir konu" />
          </label>
          <label className="field">
            <span>Mesajınız</span>
            <textarea className="input" rows={5} value={body} onChange={(e) => setBody(e.target.value)} placeholder="Nasıl yardımcı olabiliriz?" />
          </label>
          <button className="btn btn-primary" type="submit">E-posta ile gönder</button>
        </form>
      </div>
    </div>
  );
}
