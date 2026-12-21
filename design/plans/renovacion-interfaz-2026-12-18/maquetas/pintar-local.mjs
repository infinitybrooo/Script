// uso: node pintar.mjs archivo.dc.html ancho alto salida.png — vista estática aproximada
import { readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
const require = createRequire('D:/InfinityScript-ui-admin/backend/package.json');
const { chromium } = require('playwright-core');
const [file, w, h, out, stateJson] = process.argv.slice(2);
const MINI = `(() => {
 class DCLogic { constructor(){ this.props={}; this.state={}; } setState(o){ Object.assign(this.state, typeof o==='function'?o(this.state):o); } forceUpdate(){} }
 const src = document.getElementById('dclogic').textContent;
 const C = new Function('DCLogic', src + '; return Component;')(DCLogic);
 const c = new C(); c.props = ${JSON.stringify(Object.fromEntries(Object.entries({tema:process.env.TEMA,enfasis:process.env.ENFASIS}).filter(([,v])=>v)))}; c.state = c.state || {}; Object.assign(c.state, ${stateJson||'{}'});
 if (c.componentDidMount) try { c.componentDidMount(); } catch(e) {}
 const vals = c.renderVals();
 const get = (sc, p) => p.trim().split('.').reduce((o, k) => o == null ? undefined : o[k], sc);
 const sub = (t, sc) => t.replace(/{{([^}]+)}}/g, (_, p) => { const v = get(sc, p); return v == null || typeof v === 'function' ? '' : v; });
 const walk = (n, sc) => { for (const ch of [...n.childNodes]) {
   if (ch.nodeType === 3) { ch.textContent = sub(ch.textContent, sc); continue; }
   if (ch.nodeType !== 1) continue; const tag = ch.tagName.toLowerCase();
   if (tag === 'sc-if') { const m = ch.getAttribute('value').match(/{{([^}]+)}}/); const ok = m ? get(sc, m[1]) : false;
     if (ok) { walk(ch, sc); ch.replaceWith(...ch.childNodes); } else ch.remove(); continue; }
   if (tag === 'sc-for') { const m = ch.getAttribute('list').match(/{{([^}]+)}}/); const list = get(sc, m[1]) || []; const as = ch.getAttribute('as') || 'item'; const frag = [];
     list.forEach((it, i) => { for (const k of ch.childNodes) { const cl = k.cloneNode(true); const box = document.createElement('div'); box.appendChild(cl); walk(box, { ...sc, [as]: it, $index: i }); frag.push(...box.childNodes); } }); ch.replaceWith(...frag); continue; }
   for (const a of [...ch.attributes]) if (a.value.includes('{{')) { if (/^on/i.test(a.name)) ch.removeAttribute(a.name); else ch.setAttribute(a.name, sub(a.value, sc)); }
   walk(ch, sc); } };
 walk(document.body, vals);
})()`;
const A = 'file:///D:/InfinityScript/';
const map = {
 '28c4ccf976543554ff0b818822016d6f':'app/Assets/Fonts/InstrumentSans-Regular.ttf','c6d8deda0dd2b105c7658e5f73f5b7bc':'app/Assets/Fonts/InstrumentSans-Medium.ttf',
 '525633d3cca254f25e6f0386765a84e5':'app/Assets/Fonts/InstrumentSans-SemiBold.ttf','4ac2ca61c4c255d8b69ec682c3829534':'app/Assets/Fonts/InstrumentSans-Bold.ttf',
 '790e577b6fcc7ffcea2f24902af41837':'app/Assets/infinity-logo.png','76560a3569cf30199bcfec459af35e34':'app/Assets/infinity-mark.png',
 '1256ba250fd4fbaf5fdeeff1343e8a7b':'artifacts/ui-renovacion/antes/windows/ui-refresh/01-inicio.png','9c0493a058509d86be5d2a872d2c6fcf':'artifacts/ui-renovacion/antes/windows/ui-refresh/24-hitos-2-normal.png',
 '7b7f9f7d954c82e88efd73929b489fea':'artifacts/ui-renovacion/antes/windows/ui-refresh/25-impacto-normal.png','d5fa3c9bdbb887c177eee2368a9932eb':'artifacts/ui-renovacion/antes/windows/ui-refresh/28-tablero-normal.png',
 'f38439fa2a1a2a1e35387b18e916c66b':'artifacts/ui-renovacion/antes/windows/ui-refresh/30-detalle-normal.png','2ba89728403a40f380094418972d92e3':'artifacts/ui-renovacion/antes/windows/ui-refresh/13-texto-normal.png',
 '5044c7413dfcd25a359e0f524bfd0430':'artifacts/ui-renovacion/antes/admin/1440x900-datos-production.png','0ed53d8952df9b0b1d56f4c48a8e0be2':'artifacts/ui-renovacion/antes/admin/1440x900-datos-solicitud.png',
 '6e50c121a0dcebfb2792422bad8b1b64':'artifacts/ui-renovacion/antes/admin/390x844-datos-production.png','dade82046e5a6999f584853b52f5a2c2':'artifacts/admin-drive-fix-2026-12-13/android/tablero.png'};
const web = {"0ad1794f0769e195aa51f9cc1a3bb4fe": "01-publica.png", "34c8f7da5a214af69a8068af7e75609d": "02-consentimiento.png", "df9494b60cdf3f89f4429b1a9c905e78": "03-consentimiento-caducado.png", "b3cb35edf9f0c1e23e14743b434eed30": "04-retorno-movil.png", "e5cbe70b32e036b9d15d2c47b68617a8": "05-retorno-drive.png"};
let html = readFileSync(file, 'utf8').replace(/<script src="\.\/support\.js"><\/script>/, '')
  .replace(/\/_blob\/([0-9a-f]{32})/g, (_, id) => web[id] ? 'file:///C:/Users/Ramon/AppData/Local/Temp/claude/s/031105312196/scratchpad/web-hoy/' + web[id] : A + map[id])
  .replace(/<\/?(x-dc|helmet)>/g, '').replace(/<script type="text\/x-dc"[^>]*>([\s\S]*?)<\/script>/, (_, js) => '<script type="text/plain" id="dclogic">' + js.replace(/<\//g,'<\\/') + '</script>');
writeFileSync(out + '.html', html);
const b = await chromium.launch({ channel: 'msedge', args: ['--allow-file-access-from-files'] });
const p = await b.newPage({ viewport: { width: +w, height: +h }, reducedMotion: process.env.MOV === 'reduce' ? 'reduce' : 'no-preference' });
const errs = []; p.on('console', m => m.type() === 'error' && errs.push(m.text()));
await p.goto('file:///' + out.replace(/\\/g, '/') + '.html'); await p.evaluate(MINI); await p.evaluate(() => document.fonts.ready); await p.waitForTimeout(+(process.env.ESPERA||3000));
const over = await p.evaluate(([W,H]) => [...document.querySelectorAll('body *')].filter(e => { const r = e.getBoundingClientRect(); return r.width && (r.right > W + 1 || r.bottom > H + 1); }).slice(0, 8).map(e => e.tagName + ' ' + (e.textContent||'').trim().slice(0, 40)), [+w, +h]);
const fuente = await p.evaluate(() => document.fonts.check('600 16px "Instrument Sans"'));
await p.screenshot({ path: out, animations: 'allow' }); await b.close();
console.log(JSON.stringify({ fuente, desbordes: over, errores: errs.slice(0, 5) }));
