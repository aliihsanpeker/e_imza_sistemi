import { useEffect, useState } from "react";
import { getLatestApp } from "../api";

export default function DownloadPage() {
  const [url, setUrl] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    getLatestApp()
      .then((app) => setUrl(app?.downloadUrl ?? null))
      .catch(() => setUrl(null))
      .finally(() => setLoading(false));
  }, []);

  return (
    <div className="container page">
      <header className="page-head">
        <h1 className="rule-gold">Uygulamayı İndir</h1>
        <p>
          Belge imzalamak için masaüstü uygulamasını indirin. İmzalama bu uygulama
          ve size verilen flash (USB) ile yapılır.
        </p>
      </header>

      <div className="layout-dl">
        <div className="card dl-card">
          <h3 style={{ marginTop: 0 }}>Masaüstü İmza Uygulaması</h3>
          <p className="muted">
            Windows için masaüstü uygulaması. Kurulum sonrası harici diskiniz ve 8 haneli
            PIN’inizle belge imzalayabilirsiniz.
          </p>

          {loading ? (
            <button className="btn btn-primary btn-lg" disabled>Hazırlanıyor…</button>
          ) : url ? (
            <a className="btn btn-primary btn-lg" href={url}>Windows için indir</a>
          ) : (
            <div className="alert" style={{ background: "var(--warn-bg)", borderColor: "#efd6b4", color: "#7a3a05" }}>
              Şu anda indirilebilir bir sürüm yayınlanmamış. Lütfen birim yöneticinizle
              iletişime geçin.
            </div>
          )}

          <div className="badge-row" style={{ marginTop: 16 }}>
            <span className="badge">Windows</span>
            <span className="badge">Harici disk + PIN</span>
            <span className="badge">Çevrimdışı</span>
          </div>

          <ol className="muted" style={{ marginTop: 18, paddingLeft: 18, fontSize: "0.92rem", lineHeight: 1.8 }}>
            <li>Uygulamayı indirip açın.</li>
            <li>Yöneticinizin verdiği harici diski takın.</li>
            <li>PDF’i seçip 8 haneli PIN’inizle imzalayın.</li>
          </ol>
        </div>

        <div className="dl-info">
          <div className="dl-shot-wrap">
            <h3>Uygulama nasıl görünür?</h3>
            <div className="app-shot">
              <div className="bar"><i /><i /><i /></div>
              <div className="body">
                <div className="side" />
                <div className="main">
                  <div className="ln g" />
                  <div className="ln" />
                  <div className="ln s" />
                  <div className="ln" />
                  <div className="ln s" />
                </div>
              </div>
            </div>
            <p className="dl-shot-cap">
              Şematik önizleme. Gerçek uygulama ekran görüntüsü, izinli görsel sağlandığında buraya eklenecektir.
            </p>
          </div>

          <div className="dl-grid">
            <div className="about-item">
              <h3>Özel anahtar sizde</h3>
              <p>Anahtar üretimi ve imzalama tamamen bilgisayarınızda yapılır; özel anahtarınız sunucuya hiçbir zaman gönderilmez.</p>
            </div>
            <div className="about-item">
              <h3>Harici disk + PIN</h3>
              <p>Özel anahtarınız size verilen harici diskte şifreli durur; imzalamak için 8 haneli PIN’inizi girersiniz.</p>
            </div>
            <div className="about-item">
              <h3>Çevrimdışı imzalama</h3>
              <p>İmzalama işlemi internet bağlantısı olmadan, kendi cihazınızda çalışır. Yalnızca doğrulama kaydı sunucuya düşer.</p>
            </div>
            <div className="about-item">
              <h3>İlk kurulum</h3>
              <p>İlk kullanım için birim yöneticiniz size bir harici disk hazırlar ve PIN’inizi tanımlar.</p>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}
