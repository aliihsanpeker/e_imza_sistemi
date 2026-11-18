import { useRef, useState } from "react";
import { verifyDocument, MAX_FILE_BYTES, type VerifyResult } from "../api";

/** Seçilen dosyayı yüklemeden önce yerelde doğrular: tip + boyut. */
function validateFile(f: File): string | null {
  const isPdf = f.type === "application/pdf" || f.name.toLowerCase().endsWith(".pdf");
  if (!isPdf) return "Lütfen bir PDF dosyası seçin.";
  if (f.size === 0) return "Dosya boş görünüyor.";
  if (f.size > MAX_FILE_BYTES) return "Dosya çok büyük (en fazla 20 MB).";
  return null;
}

const STAMP: Record<string, { title: string; stamp: string; cls: string }> = {
  valid: { title: "Belge geçerli", stamp: "GEÇERLİ", cls: "result--valid" },
  invalid: { title: "Belge geçersiz", stamp: "GEÇERSİZ", cls: "result--invalid" },
  not_found: { title: "Kayıt bulunamadı", stamp: "YOK", cls: "result--notfound" },
};

export default function VerifyPage() {
  const [file, setFile] = useState<File | null>(null);
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<VerifyResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [drag, setDrag] = useState(false);
  const inputRef = useRef<HTMLInputElement>(null);

  function onSelect(f: File | null) {
    setResult(null);
    setError(null);
    if (f) {
      const problem = validateFile(f);
      if (problem) {
        setFile(null);
        setError(problem);
        return;
      }
    }
    setFile(f);
  }

  async function onVerify() {
    if (!file) return;
    const problem = validateFile(file);
    if (problem) return setError(problem);
    setLoading(true);
    setResult(null);
    setError(null);
    try {
      setResult(await verifyDocument(file));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Doğrulama başarısız.");
    } finally {
      setLoading(false);
    }
  }

  const label = result ? STAMP[result.result] : null;

  return (
    <div className="container page">
      <header className="page-head center">
        <h1 className="rule-gold center">Belge Doğrula</h1>
        <p>
          İmzalı bir PDF yükleyin; belgenin gerçekliğini ve imzadan sonra
          değiştirilmediğini kontrol edelim. Yüklediğiniz dosya yalnızca özeti
          hesaplanmak için kullanılır.
        </p>
      </header>

      <div className="card verify-card">
        <div
          className={drag ? "dropzone row drag" : "dropzone row"}
          onClick={() => inputRef.current?.click()}
          onDragOver={(e) => { e.preventDefault(); setDrag(true); }}
          onDragLeave={() => setDrag(false)}
          onDrop={(e) => {
            e.preventDefault();
            setDrag(false);
            onSelect(e.dataTransfer.files?.[0] ?? null);
          }}
          role="button"
          tabIndex={0}
          onKeyDown={(e) => (e.key === "Enter" || e.key === " ") && inputRef.current?.click()}
        >
          <span className="dz-icon" aria-hidden>📄</span>
          <div className="dz-text">
            {file ? (
              <span className="dz-file">{file.name}</span>
            ) : (
              <>
                <span>PDF’i buraya sürükleyin ya da seçmek için tıklayın</span>
                <span className="small">En fazla 20 MB · yalnızca .pdf</span>
              </>
            )}
          </div>
          <input ref={inputRef} type="file" accept="application/pdf" onChange={(e) => onSelect(e.target.files?.[0] ?? null)} />
        </div>

        <button className="btn btn-primary btn-lg" style={{ marginTop: 18, alignSelf: "center" }} onClick={onVerify} disabled={!file || loading}>
          {loading ? "Doğrulanıyor…" : "Belgeyi Doğrula"}
        </button>

        {error && <div className="alert">{error}</div>}

        {result && label && (
          <div className={`result ${label.cls}`}>
            <div className="stamp" aria-hidden>{label.stamp}</div>
            <div className="result__body">
              <p className="result__title">{label.title}</p>
              <p className="muted" style={{ margin: 0 }}>{result.message}</p>
              {result.result === "valid" && (
                <ul>
                  {result.signerName && <li>İmzalayan: <strong>{result.signerName}</strong></li>}
                  {result.signedAt && <li>Tarih: {new Date(result.signedAt).toLocaleString("tr-TR")}</li>}
                  {result.certificateStatus && <li>Sertifika durumu: {result.certificateStatus}</li>}
                </ul>
              )}
            </div>
          </div>
        )}
      </div>

      <div className="info-duo">
        <aside className="aside-info navy">
          <h3>Nasıl doğrulanır?</h3>
          <div className="info-step"><span className="n">1</span><p>İmzalı PDF belgenizi yukarı sürükleyin ya da tıklayıp seçin.</p></div>
          <div className="info-step"><span className="n">2</span><p>“Belgeyi Doğrula”ya basın; dosyanızın özeti hesaplanıp sistemdeki kayıtla karşılaştırılır.</p></div>
          <div className="info-step"><span className="n">3</span><p>Sonucu okuyun: imzalayan, tarih ve belgenin değişip değişmediği.</p></div>
        </aside>

        <aside className="aside-info navy">
          <h3>Sonuç ne anlama gelir?</h3>
          <div className="info-step"><span className="n" style={{ background: "#2fb875" }}>✓</span><p><strong style={{ color: "#fff" }}>Geçerli:</strong> belge orijinal, imzadan sonra değişmemiş.</p></div>
          <div className="info-step"><span className="n" style={{ background: "#e06a5e" }}>✕</span><p><strong style={{ color: "#fff" }}>Geçersiz:</strong> sertifika iptal edilmiş ya da imza tutmuyor.</p></div>
          <div className="info-step"><span className="n" style={{ background: "#e0a44a" }}>!</span><p><strong style={{ color: "#fff" }}>Bulunamadı:</strong> belge kayıtlı değil veya imzadan sonra değiştirilmiş.</p></div>
        </aside>
      </div>
    </div>
  );
}
