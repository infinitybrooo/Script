export type Role = "administrator" | "editor" | "commenter" | "reader";
export function validRole(value: unknown): value is Role {
  return ["administrator", "editor", "commenter", "reader"].includes(String(value));
}
export function canEdit(role: Role): boolean { return role === "administrator" || role === "editor"; }
export function canComment(role: Role): boolean { return role !== "reader"; }
export function normalizedEmail(value: unknown): string {
  if(typeof value!=="string"||value.trim().length>254||!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim()))throw new ApiError(400,"invalid_email");
  return value.trim().toLowerCase();
}
export function projectRole(global: Role, assigned: Role | null): Role | null {
  if(global==="administrator")return global;
  if(!assigned)return null;
  const rank:Record<Role,number>={reader:0,commenter:1,editor:2,administrator:3};
  return rank[global]<rank[assigned]?global:assigned;
}
export function foundersReady(founders: Array<{ verified_sub: string | null; active: number; role: string }>): boolean {
  return founders.length === 2 && founders.every(f => f.active === 1 && f.role === "administrator" && !!f.verified_sub)
    && new Set(founders.map(f => f.verified_sub)).size === 2;
}
export async function hash(value: string): Promise<string> {
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(value));
  return [...new Uint8Array(digest)].map(b => b.toString(16).padStart(2, "0")).join("");
}
export function randomToken(): string { return Array.from(crypto.getRandomValues(new Uint8Array(32)), b => b.toString(16).padStart(2, "0")).join(""); }
export class ApiError extends Error { constructor(public status: number, public code: string, public details?: {
  speakers?:{characterId:string|null;blockIds:string[];count?:number}[];
  errors?:{code:string;count:number}[];errorCount?:number;
  legacy?:{code:string;count:number}[];legacyCount?:number;
 }) { super(code); } }
// RPC preserves Error.message but not custom subclass fields. Only decode our tagged
// server-side failures; never derive an HTTP status from arbitrary request text.
export function rpcError(status:number,code:string){const error=new ApiError(status,code);error.message=`infinity-api:${status}:${code}`;return error;}
export function asApiError(error:unknown):ApiError|null{
 if(error instanceof ApiError)return error;
 const parsed=error instanceof Error?/^infinity-api:(400|403|404|409|422|503):([a-z_]{1,80})$/.exec(error.message):null;
 return parsed?new ApiError(Number(parsed[1]),parsed[2]!):null;
}
export async function jsonBody(request: Request,maximum=32768): Promise<Record<string, unknown>> {
  const reader = request.body?.getReader(); if (!reader) throw new ApiError(400, "missing_body");
  const chunks: Uint8Array[] = []; let length = 0;
  try { while (true) { const {value, done} = await reader.read(); if (done) break; length += value.length; if (length > maximum) { await reader.cancel(); throw new ApiError(413, "body_too_large"); } chunks.push(value); } }
  finally { reader.releaseLock(); }
  const bytes = new Uint8Array(length); let offset = 0; for (const c of chunks) { bytes.set(c, offset); offset += c.length; }
  try { const value = JSON.parse(new TextDecoder().decode(bytes)); if (value === null || Array.isArray(value) || typeof value !== "object") throw new Error(); return value; }
  catch { throw new ApiError(400, "invalid_json"); }
}

export function safeGooglePicture(value:unknown):string {
 if(typeof value!=='string'||value.length>2048)return '';
 try{const u=new URL(value);return u.protocol==='https:'&&!u.username&&!u.password&&(!u.port||u.port==='443')&&(u.hostname==='googleusercontent.com'||u.hostname.endsWith('.googleusercontent.com'))?value:'';}catch{return '';}
}
