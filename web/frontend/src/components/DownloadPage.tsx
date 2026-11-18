import { useEffect, useState } from "react";
import { getLatestApp, type AppVersion } from "../api";

export default function DownloadPage() {
  const [app, setApp] = useState<AppVersion | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    getLatestApp()
      .then(setApp)
      .catch((e) => setError(e instanceof Error ? e.message : "Yüklenemedi."))
      .finally(() => setLoading(false));
  }, []);

  return (
    <section className="card">
      <h2>Masaüstü Uygulamasını İndir</h2>
      <p className="muted">Belge imzalamak için masaüstü uygulamasını indirin. İmzalama bu uygulama ve flash ile yapılır.</p>

      {loading && <p>Yükleniyor…</p>}
      {error && <div className="result result--invalid">{error}</div>}
      {!loading && !error && !app && <p className="muted">Henüz yayınlanmış bir sürüm yok.</p>}

      {app && (
        <div className="result result--valid">
          <strong>Sürüm {app.version}</strong>
          {app.notes && <p>{app.notes}</p>}
          <a className="btn" href={app.downloadUrl}>İndir</a>
          {app.mandatory && <p className="muted">Bu güncelleme zorunludur.</p>}
        </div>
      )}
    </section>
  );
}
