import { useState } from "react";
import { verifyDocument, MAX_FILE_BYTES, type VerifyResult } from "../api";

/** Seçilen dosyayı yüklemeden önce yerelde doğrular: tip + boyut. */
function validateFile(f: File): string | null {
  const isPdf = f.type === "application/pdf" || f.name.toLowerCase().endsWith(".pdf");
  if (!isPdf) return "Lütfen bir PDF dosyası seçin.";
  if (f.size === 0) return "Dosya boş görünüyor.";
  if (f.size > MAX_FILE_BYTES) return "Dosya çok büyük (en fazla 20 MB).";
  return null;
}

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
    if (problem) {
      setError(problem);
      return;
    }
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
          onChange={(e) => onSelect(e.target.files?.[0] ?? null)}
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
