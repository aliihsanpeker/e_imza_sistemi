const API_BASE = (import.meta.env.VITE_API_URL as string | undefined) ?? "http://localhost:5080";

export type VerifyOutcome = "valid" | "invalid" | "not_found";

export interface VerifyResult {
  result: VerifyOutcome;
  message: string;
  signerName?: string | null;
  signedAt?: string | null;
  certificateStatus?: string | null;
  documentName?: string | null;
}

export const MAX_FILE_BYTES = 20 * 1024 * 1024; // backend ile aynı (20 MiB)

/** Backend hata gövdesinden ({ error: { code, message } }) okunabilir mesaj çıkarır. */
async function readError(res: Response): Promise<string> {
  try {
    const body = await res.json();
    if (body?.error?.message) return body.error.message as string;
  } catch {
    /* JSON değilse aşağıdaki varsayılana düş */
  }
  if (res.status === 413) return "Dosya çok büyük (en fazla 20 MB).";
  if (res.status >= 500) return "Sunucuya ulaşılamadı veya sunucu hatası. Lütfen sonra tekrar deneyin.";
  return `Doğrulama başarısız (${res.status}).`;
}

export async function verifyDocument(file: File): Promise<VerifyResult> {
  const form = new FormData();
  form.append("file", file);

  let res: Response;
  try {
    res = await fetch(`${API_BASE}/api/verify`, { method: "POST", body: form });
  } catch {
    // Ağ hatası / sunucu kapalı
    throw new Error("Sunucuya bağlanılamadı. İnternet veya sunucu bağlantısını kontrol edin.");
  }
  if (!res.ok) throw new Error(await readError(res));
  return res.json();
}

export interface AppVersion {
  version: string;
  downloadUrl: string;
  notes?: string | null;
  mandatory: boolean;
}

export async function getLatestApp(): Promise<AppVersion | null> {
  const res = await fetch(`${API_BASE}/api/app/latest`);
  if (res.status === 404) return null;
  if (!res.ok) throw new Error(`Sunucu hatası (${res.status})`);
  return res.json();
}

export { API_BASE };
