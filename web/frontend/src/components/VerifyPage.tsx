import { useState } from "react";
import { verifyDocument, type VerifyResult } from "../api";

const LABELS: Record<string, { title: string; cls: string }> = {
  valid: { title: "✓ Belge geçerli", cls: "result result--valid" },
  invalid: { title: "✗ Belge geçersiz", cls: "result result--invalid" },
  not_found: { title: "⚠ Kayıt bulunamadı", cls: "result result--notfound" },
};

export default function VerifyPage() {
  const [file, setFile] = useState<File | null>(null);
  const [loading, setLoading] = useState(false);
  const [result, setResult] = useState<VerifyResult | null>(null);
  const [error, setError] = useState<string | null>(null);

  async function onVerify() {
    if (!file) return;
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

  const label = result ? LABELS[result.result] : null;

  return (
    <section className="card">
      <h2>Belge Doğrula</h2>
      <p className="muted">İmzalı bir PDF yükleyin; belgenin gerçekliğini ve imzadan sonra değiştirilmediğini kontrol edelim.</p>

      <label className="file-field">
        <input
          type="file"
          accept="application/pdf"
          onChange={(e) => {
            setFile(e.target.files?.[0] ?? null);
            setResult(null);
            setError(null);
          }}
        />
        <span>{file ? file.name : "PDF seçin…"}</span>
      </label>

      <button className="btn" onClick={onVerify} disabled={!file || loading}>
        {loading ? "Doğrulanıyor…" : "Doğrula"}
      </button>

      {error && <div className="result result--invalid">{error}</div>}

      {result && label && (
        <div className={label.cls}>
          <strong>{label.title}</strong>
          <p>{result.message}</p>
          {result.result === "valid" && (
            <ul>
              {result.signerName && <li>İmzalayan: {result.signerName}</li>}
              {result.signedAt && <li>Tarih: {new Date(result.signedAt).toLocaleString("tr-TR")}</li>}
              {result.certificateStatus && <li>Sertifika durumu: {result.certificateStatus}</li>}
            </ul>
          )}
        </div>
      )}
    </section>
  );
}
