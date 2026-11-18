import { useState } from "react";
import VerifyPage from "./components/VerifyPage";
import DownloadPage from "./components/DownloadPage";
import "./App.css";

type Tab = "verify" | "download";

export default function App() {
  const [tab, setTab] = useState<Tab>("verify");

  return (
    <div className="app">
      <header className="app-header">
        <h1>E-İmza</h1>
        <nav>
          <button className={tab === "verify" ? "nav active" : "nav"} onClick={() => setTab("verify")}>
            Belge Doğrula
          </button>
          <button className={tab === "download" ? "nav active" : "nav"} onClick={() => setTab("download")}>
            Uygulamayı İndir
          </button>
        </nav>
      </header>

      <main className="app-main">
        {tab === "verify" ? <VerifyPage /> : <DownloadPage />}
      </main>

      <footer className="app-footer">
        <span>Kurum içi belge bütünlüğü ve doğrulama sistemi.</span>
      </footer>
    </div>
  );
}
