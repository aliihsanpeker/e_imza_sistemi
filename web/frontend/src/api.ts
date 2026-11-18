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

export async function verifyDocument(file: File): Promise<VerifyResult> {
  const form = new FormData();
  form.append("file", file);
  const res = await fetch(`${API_BASE}/api/verify`, { method: "POST", body: form });
  if (!res.ok) throw new Error(`Sunucu hatası (${res.status})`);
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
