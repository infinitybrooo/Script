// Hoja y marco HTML comunes de las páginas que sirve el Worker sin sesión:
// información pública, consentimiento OAuth y retornos de Google y Drive.
// Estas páginas no conocen la preferencia del usuario: siguen el tema del sistema
// (prefers-color-scheme) con el énfasis Lavanda. Los valores deben coincidir con
// app/Core/StudioTheme.cs (lo comprueba tests/web-theme.test.ts).
export const darkTokens={bg:'#111317',surface:'#1B1D23',raised:'#24252E',bar:'#16171C',ink:'#EEEAF2',muted:'#B9B5C3',line:'#3C3B45',control:'#75727F',hover:'#2C2D36',veil:'rgba(0,0,0,.62)',accent:'#C9ACFA','on-accent':'#211333',selected:'#30283E',info:'#8EC5FF',pendiente:'#F2C07A',exito:'#7FD6A4',error:'#FF9C9C'};
export const lightTokens={bg:'#F6F5F9',surface:'#FFFFFF',raised:'#EFEDF4',bar:'#FBFAFD',ink:'#1B1A22',muted:'#57536A',line:'#DEDBE6',control:'#86829A',hover:'#E8E6EF',veil:'rgba(27,26,34,.40)',accent:'#6C45C4','on-accent':'#FFFFFF',selected:'#ECE4FB',info:'#1D5FB4',pendiente:'#8A5300',exito:'#1B7348',error:'#B42318'};
const vars=(t:Record<string,string>)=>Object.entries(t).map(([k,v])=>`--${k}:${v}`).join(';');
const ease='cubic-bezier(.2,0,0,1)',out='cubic-bezier(.33,1,.68,1)';
// Instrument Sans ya la sirve el Worker desde el mismo origen (assets/admin-ui); por eso font-src 'self'.
export const webCss=
 `@font-face{font-family:'Instrument Sans';src:url('/admin-ui/InstrumentSans-Regular.ttf') format('truetype');font-weight:400 500;font-display:swap}`+
 `@font-face{font-family:'Instrument Sans';src:url('/admin-ui/InstrumentSans-SemiBold.ttf') format('truetype');font-weight:600 800;font-display:swap}`+
 `:root{color-scheme:dark light;${vars(darkTokens)}}`+
 `@media (prefers-color-scheme:light){:root{${vars(lightTokens)}}}`+
 `*{box-sizing:border-box}body{margin:0;min-height:100vh;display:flex;flex-direction:column;background:var(--bg);color:var(--ink);transition:background-color 240ms,color 240ms,border-color 240ms;font:15px/1.35 'Instrument Sans',system-ui,-apple-system,'Segoe UI',sans-serif}`+
 `a{color:var(--accent);text-underline-offset:.2em}a:hover{color:var(--ink)}a:focus-visible,button:focus-visible{outline:2px solid var(--accent);outline-offset:2px}`+
 `svg,.ico,.chip{flex:none}.ico{display:inline-flex}`+
 `.top{display:flex;align-items:center;justify-content:space-between;gap:16px;flex-wrap:wrap;min-height:72px;padding:8px 48px;background:var(--bar);border-bottom:1px solid var(--line)}`+
 `.brand{display:flex;align-items:center;gap:14px;font-weight:600;font-size:17px;color:var(--ink);text-decoration:none}`+
 `.brand .mark{display:flex;align-items:center;padding:6px 12px;border:1px solid var(--line);border-radius:8px;background:var(--surface)}.brand img{display:block;width:54px;height:30px;margin:-1px -2px;object-fit:cover}`+
 `.top nav{display:flex;gap:8px;flex-wrap:wrap}.top nav a{display:flex;align-items:center;gap:8px;min-height:44px;padding:0 16px;border:1px solid transparent;border-radius:8px;color:var(--ink);text-decoration:none;transition:background-color 120ms ${ease},border-color 120ms ${ease}}`+
 `.top nav a:hover{background:var(--hover);color:var(--ink)}.top nav a[aria-current=page]{border-color:var(--accent);background:var(--selected);font-weight:600;box-shadow:inset 0 -3px 0 var(--accent)}`+
 `main.doc{flex:1;overflow-wrap:anywhere}.content{max-width:1128px;margin:0 auto;padding:28px 24px 24px;animation:mv-in 180ms ${out} both}`+
 `.eyebrow{margin:0;font-size:13px;font-weight:600;letter-spacing:.12em;color:var(--accent)}`+
 `h1{font-size:clamp(32px,5vw,48px);line-height:1.1;font-weight:600;letter-spacing:-.03em;margin:14px 0 8px}.home h1{font-size:clamp(32px,5vw,46px);margin:8px 0 14px;line-height:1.08;letter-spacing:-.035em}h2{font-size:22px;line-height:1.35;font-weight:600;margin:0 0 8px}`+
 `main.doc section p,li{line-height:1.7}p{margin:0 0 14px}.lead{margin-bottom:22px;font-size:17px;line-height:1.55;max-width:850px;color:var(--muted)}.muted{margin-bottom:32px;color:var(--muted)}`+
 `main.doc section{margin:0 0 28px}section p:last-child{margin-bottom:0}main.doc section p,main.doc section li{color:var(--muted);max-width:820px}`+
 `.cards{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:18px;margin-bottom:24px}main.doc .cards section,main.doc .notice{background:var(--surface);border:1px solid var(--line);border-radius:10px;padding:18px 20px;margin:0}`+
 `main.doc .google{margin:0}.google h2{font-size:20px;margin-bottom:6px}main.doc .google p{line-height:1.55;max-width:900px}.cards h2{font-size:18px;margin-bottom:6px}main.doc .cards p,main.doc .notice p{font-size:14px;line-height:1.5}.chip{display:flex;align-items:center;justify-content:center;width:36px;height:36px;margin-bottom:10px;border-radius:8px;background:var(--selected);color:var(--accent)}`+
 `main.doc .notice{display:flex;gap:14px;margin:20px 0;padding:16px 20px;box-shadow:inset 4px 0 0 var(--accent)}.notice .ico{color:var(--accent);padding-top:2px}.notice h2{font-size:18px;margin-bottom:4px}main.doc .notice p{max-width:none}`+
 `ul{padding-left:24px}li{margin-bottom:10px}code{background:var(--raised);padding:2px 5px;border-radius:4px;overflow-wrap:anywhere}`+
 `.foot{display:flex;justify-content:space-between;gap:24px;flex-wrap:wrap;padding:16px 48px;background:var(--bar);border-top:1px solid var(--line);font-size:13px;color:var(--muted)}.foot p{margin:0}.foot p:last-child{margin-left:auto;text-align:right}.foot a{overflow-wrap:anywhere}`+
 `.stage{flex:1;display:flex;align-items:center;justify-content:center;padding:24px}`+
 `.card{min-width:0;overflow-wrap:anywhere;width:100%;max-width:600px;padding:36px;border:1px solid var(--line);border-radius:10px;background:var(--surface);box-shadow:0 12px 40px var(--veil);animation:mv-dlg 240ms ${out} both}`+
 `.card.center{max-width:560px;padding:40px;text-align:center}.card .kicker{line-height:1.35;margin:0 0 10px;font-size:13px;font-weight:600;letter-spacing:.1em;color:var(--muted)}`+
 `.card h1{font-size:30px;line-height:1.15;letter-spacing:-.02em;margin:0 0 14px}.card p{font-size:16px;line-height:1.55}.card .soft{line-height:1.6;color:var(--muted);font-size:15px}`+
 `.card .dest{display:flex;align-items:center;gap:8px;margin:0 0 20px;padding:10px 12px;border:1px solid var(--line);border-radius:8px;background:var(--raised);font-size:14px;color:var(--muted);line-height:1.35}.dest strong{color:var(--ink)}`+
 `.card h2{font-size:16px;margin:0 0 10px}.scopes{list-style:none;margin:0 0 20px;padding:0;display:grid;gap:10px}.scopes li{display:flex;align-items:flex-start;gap:12px;margin:0;line-height:1.35}.scopes .chip{margin:0}.scopes .t{padding-top:7px}`+
 `.card .note{display:flex;align-items:flex-start;gap:10px;margin:0 0 24px;color:var(--muted);font-size:14px}.note .ico{color:var(--info);padding-top:1px}`+
 `.actions{display:flex;flex-wrap:wrap;gap:12px}.actions form{flex:1;display:flex;min-width:240px;margin:0}.btn{display:flex;align-items:center;justify-content:center;gap:8px;min-height:48px;padding:0 20px;border-radius:8px;font:inherit;font-weight:600;cursor:pointer;text-decoration:none;transition:background-color 120ms ${ease},border-color 120ms ${ease}}`+
 `.btn.primary{flex:1;border:1px solid var(--accent);background:var(--accent);color:var(--on-accent)}.btn.primary:hover{background:color-mix(in srgb,var(--accent) 84%,var(--ink));color:var(--on-accent)}`+
 `.btn.ghost{border:1px solid var(--control);background:var(--raised);color:var(--ink);font-weight:400}.btn.ghost:hover{background:var(--hover);color:var(--ink)}`+
 `.card .back{line-height:1.35;margin:14px 0 0;font-size:13px;color:var(--muted)}`+
 `.badge{box-sizing:content-box;display:flex;align-items:center;justify-content:center;width:72px;height:72px;margin:0 auto 20px;border-radius:999px;border:1px solid var(--tone);background:color-mix(in srgb,var(--tone) 14%,var(--surface));color:var(--tone)}`+
 `.tone-ok{--tone:var(--exito)}.tone-bad{--tone:var(--error)}.tone-wait{--tone:var(--pendiente);width:56px;height:56px;margin:0 0 16px}.card[role=alert] h1+p{margin-bottom:10px}.card p:last-child{margin-bottom:0}`+
 `.center .kicker{margin-bottom:6px}.center h1{margin-bottom:12px}.center h1+p{margin-bottom:8px}.card .close{line-height:1.35;display:flex;align-items:center;justify-content:center;gap:8px;margin:26px 0 0;padding-top:18px;border-top:1px solid var(--line);font-size:14px;color:var(--muted)}`+
 `.center .actions{justify-content:center;margin:26px 0 24px}.center .btn.primary{flex:none}.card .actions+.close{margin-top:0}`+
 `@keyframes mv-dlg{from{opacity:.3;transform:scale(.98)}}@keyframes mv-in{from{opacity:.3;transform:translateY(6px)}}`+
 `@media(min-width:721px){.card .back{margin-top:24px;padding-top:15px;border-top:1px solid var(--line)}}`+
 `@media(min-width:721px) and (min-height:480px){body:has(.doc){height:100dvh}.top,.foot{flex:none}main.doc{min-height:0;overflow:auto}}`+
 `@media(max-width:720px){.top{padding:8px 16px}.foot{padding:16px}.cards{grid-template-columns:1fr}.top nav{width:100%;gap:4px}.top nav a{flex:auto;justify-content:center;padding:0 6px;gap:5px;font-size:14px}.top{gap:8px}.foot{gap:12px}.card{padding:20px}.card h1{font-size:26px}.scopes .t{padding-top:4px}.scopes{gap:8px;margin-bottom:16px}.card .note{margin-bottom:16px}.card.center{padding:28px 20px}.stage{align-items:flex-start;padding:16px}.actions form{min-width:100%}.btn{width:100%;min-width:0;padding:0 8px}}`+
 `@media (prefers-reduced-motion:reduce){*,*::before,*::after{animation:none!important;transition:none!important}}`;
export function esc(value:string){return value.replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]!));}
const svg=(d:string,size:number)=>`<span class="ico"><svg xmlns="http://www.w3.org/2000/svg" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${d}</svg></span>`;
// Iconos de trazo (estilo Lucide) compartidos por las cuatro páginas.
export const icon={
 home:(s=18)=>svg('<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V21h14V9.5"/><path d="M10 21v-6h4v6"/>',s),
 lock:(s=18)=>svg('<rect x="4" y="11" width="16" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',s),
 file:(s=18)=>svg('<path d="M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z"/><path d="M14 3v6h6"/><path d="M8 13h8"/><path d="M8 17h5"/>',s),
 pen:(s=18)=>svg('<path d="M12 20h9"/><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4z"/>',s),
 chat:(s=18)=>svg('<path d="M21 12a8 8 0 0 1-11.6 7.1L4 20l1-4.6A8 8 0 1 1 21 12z"/><path d="M9 11h6"/><path d="M9 14h3"/>',s),
 shield:(s=18)=>svg('<path d="M12 3 4 6v6c0 4.5 3.2 7.8 8 9 4.8-1.2 8-4.5 8-9V6z"/><path d="m9 12 2 2 4-4"/>',s),
 eye:(s=18)=>svg('<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',s),
 globe:(s=18)=>svg('<circle cx="12" cy="12" r="9"/><path d="M3 12h18"/><path d="M12 3a14 14 0 0 1 0 18"/><path d="M12 3a14 14 0 0 0 0 18"/>',s),
 back:(s=18)=>svg('<path d="M19 12H5"/><path d="m11 6-6 6 6 6"/>',s),
 retry:(s=18)=>svg('<path d="M20 11a8 8 0 0 0-14-4L4 9"/><path d="M4 4v5h5"/><path d="M4 13a8 8 0 0 0 14 4l2-2"/><path d="M20 20v-5h-5"/>',s),
 check:(s=18)=>svg('<path d="m5 12.5 4.5 4.5L19 7"/>',s),
 x:(s=18)=>svg('<path d="M6 6l12 12"/><path d="M18 6 6 18"/>',s),
 clock:(s=18)=>svg('<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',s),
 info:(s=18)=>svg('<circle cx="12" cy="12" r="9"/><path d="M12 11v5"/><path d="M12 7.8v.01"/>',s),
 userOk:(s=18)=>svg('<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="m16 11 2 2 4-4"/>',s),
 userBad:(s=18)=>svg('<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="m17 8 5 5"/><path d="m22 8-5 5"/>',s),
 cloudOk:(s=18)=>svg('<path d="M17.5 19H9a7 7 0 1 1 6.7-9h1.8a4.5 4.5 0 0 1 0 9z"/><path d="m9 13 2 2 4-4"/>',s),
 cloudBad:(s=18)=>svg('<path d="M17.5 19H9a7 7 0 1 1 6.7-9h1.8a4.5 4.5 0 0 1 0 9z"/><path d="m10 11 4 4"/><path d="m14 11-4 4"/>',s)
};
const brand=`<a class="brand" href="/"><span class="mark"><img src="/admin-ui/infinity-mark.png" alt="" width="50" height="28"></span>Infinity Script</a>`;
// Política común: sin scripts, estilo en línea y tipografía y marca del mismo origen.
export function policy(extra:string){return `default-src 'none'; style-src 'unsafe-inline'; font-src 'self'; img-src 'self'; ${extra}`;}
export function frame(o:{title:string;body:string;head?:string;description?:string;nav?:string;footer?:string}){
 return `<!doctype html><html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta name="color-scheme" content="dark light"><title>${esc(o.title)}</title>${o.description?`<meta name="description" content="${esc(o.description)}">`:''}${o.head??''}<style>${webCss}</style></head><body>`+
  `<header class="top">${brand}${o.nav??''}</header>${o.body}${o.footer??''}</body></html>`;
}
// Tarjeta centrada (consentimiento y retornos). `center` alinea el contenido al centro.
export function card(inner:string,center=false,role?:string){return `<div class="stage"><main class="card${center?' center':''}"${role?` role="${role}"`:''}>${inner}</main></div>`;}
// Resultado compartido de retornos (acceso móvil, Drive): insignia con color, icono y palabra.
export function resultPage(o:{origin:string;title:string;lead:string;after:string;tone:'ok'|'bad';glyph:string;head?:string;action?:{href:string;label:string;glyph:string}}){
 const actions=o.action?`<div class="actions"><a class="btn primary" rel="noreferrer" href="${esc(o.action.href)}">${o.action.glyph}${esc(o.action.label)}</a></div>`:'';
 return frame({title:o.title,head:o.head,body:card(`<div class="badge tone-${o.tone}">${o.glyph}</div><p class="kicker">${esc(o.origin)}</p><h1>${esc(o.title)}</h1><p>${esc(o.lead)}</p><p class="soft">${esc(o.after)}</p>${actions}<p class="close">${icon.info(16)}Puedes cerrar esta pestaña.</p>`,true,'status')});
}
