import test from 'node:test';import assert from 'node:assert/strict';import {readFileSync} from 'node:fs';import {URL as NodeURL} from 'node:url';
import {webCss} from '../src/web-frame';
// La hoja común de las páginas del Worker debe usar los mismos colores que la app (Lavanda, oscuro y claro).
const source=readFileSync(new NodeURL('../../app/Core/StudioTheme.cs',import.meta.url),'utf8');
const fields=['bg','surface','raised','bar','ink','muted','line','control','hover','veil','accent','on-accent','selected','borrador','preliminar','revision','final','error','exito','pendiente','info'];
function palette(dark:boolean){
 const found=[...source.matchAll(/new\(("#[^)]*), (true|false)\)/g)].find(m=>m[2]===String(dark));assert.ok(found,'paleta '+(dark?'oscura':'clara')+' en StudioTheme.cs');
 const args=found![1]!.split(',').map(a=>a.trim());const lavender=new RegExp(dark?'\\(_, true\\) => \\("(#[0-9A-F]{6})", "(#[0-9A-F]{6})", "(#[0-9A-F]{6})"\\)':'_ => \\("(#[0-9A-F]{6})", "(#[0-9A-F]{6})", "(#[0-9A-F]{6})"\\)').exec(source);assert.ok(lavender,'énfasis Lavanda');
 const out:Record<string,string>={};fields.forEach((name,i)=>{const raw=args[i]!;out[name]=raw.startsWith('"')?raw.slice(1,-1):raw;});
 [out['accent'],out['on-accent'],out['selected']]=[lavender![1]!,lavender![2]!,lavender![3]!];
 const veil=/^#([0-9A-F]{2})([0-9A-F]{2})([0-9A-F]{2})([0-9A-F]{2})$/.exec(out['veil']!)!;
 out['veil']='rgba('+[2,3,4].map(i=>parseInt(veil[i]!,16)).join(',')+','+(Math.round(parseInt(veil[1]!,16)/255*100)/100).toString().replace(/^0/,'')+')';
 return out;
}
function declared(block:string){return Object.fromEntries([...block.matchAll(/--([a-z-]+):([^;}]+)/g)].map(m=>[m[1]!,m[2]!.trim()]));}
test('los colores de la hoja común coinciden con StudioTheme.cs (Lavanda, oscuro y claro)',()=>{
 const dark=/:root\{color-scheme:dark light;([^}]*)\}/.exec(webCss)![1]!,light=/@media \(prefers-color-scheme:light\)\{:root\{([^}]*)\}/.exec(webCss)![1]!;
 for(const [name,css,dk] of [['oscuro',declared(dark),true],['claro',declared(light),false]] as const){
  const app=palette(dk);
  for(const key of Object.keys(css)){
   assert.ok(key in app,'variable '+key+' sin equivalente en la app');
   const norm=(v:string)=>v.toUpperCase().replace(/\.(\d)0\b/,'.$1');assert.equal(norm(css[key]!),norm(app[key]!),`${name}: --${key}`);
  }
  assert.deepEqual(Object.keys(css).sort(),['accent','bar','bg','control','error','exito','hover','info','ink','line','muted','on-accent','pendiente','raised','selected','surface','veil']);
  assert.equal(css['accent']!.toUpperCase(),dk?'#C9ACFA':'#6C45C4');
 }
});
test('la hoja común no pide recursos externos y sirve la fuente desde el mismo origen',()=>{
 assert.doesNotMatch(webCss,/https?:\/\//);assert.doesNotMatch(webCss,/@import/);
 assert.match(webCss,/url\('\/admin-ui\/InstrumentSans-Regular\.ttf'\)/);assert.match(webCss,/prefers-reduced-motion:reduce/);
});
