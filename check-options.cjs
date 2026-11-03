const fs = require('fs');
const {chromium}=require('C:/Users/Ramon/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const dir='C:/Users/Ramon/.codex/visualizations/2026/11/02/01a19d86-4e3b-7cb2-9a6c-f0dae2400c63';
(async()=>{
 const browser=await chromium.launch({headless:true,channel:'msedge'});
 const page=await browser.newPage({viewport:{width:1024,height:1000}});
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 const source=fs.readFileSync(dir+'/opciones-cheatguys-script.html','utf8');
 if(source.includes('\\"')||source.includes('\\n')) throw Error('Escaped literal markup');
 await page.setContent('<!doctype html><html><head><style>body{margin:0;padding:8px;color-scheme:light}</style></head><body>'+source+'</body></html>');
 for(const name of ['Estudio','Folio','Producción']){
  await page.evaluate(name=>document.querySelectorAll('[data-variant]').forEach(el=>el.hidden=el.dataset.variant!==name),name);
  const section=page.locator('[data-variant="'+name+'"]');
  await section.screenshot({path:dir+'/opcion-'+name.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toLowerCase()+'.png'});
  await section.locator('.cg-character').selectOption('MOMO');
  if(await section.locator('.cg-speaker').textContent()!=='MOMO')throw Error('Character selection failed');
  await section.locator('.cg-type').selectOption('hud');
  if(!await section.locator('[data-fragment="hud"]').isVisible())throw Error('HUD template failed');
  await section.locator('[data-panel="export"]').click();
  await section.locator('.cg-format').selectOption('csv');
  await section.locator('.cg-preview').click();
  if(!(await section.locator('[data-section="export"] .cg-output').textContent()).includes('CSV'))throw Error('Export preview failed');
  await section.locator('[data-panel="drive"]').click();
  await section.locator('.cg-sync').selectOption('automatic');
  await section.locator('.cg-connect').click();
  if(!(await section.locator('.cg-drive-output').textContent()).includes('no inicia sesión'))throw Error('Drive demo failed');
  for(const width of [1024,736,390,320]){
   await page.setViewportSize({width,height:1100});
   if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth))throw Error(name+' overflow at '+width);
  }
  await page.setViewportSize({width:1024,height:1000});
 }
 if(errors.length)throw Error(errors.join('; '));
 console.log('OK: 3 variants; character selector, HUD, export preview and Drive demo; widths 1024/736/390/320; no runtime errors');
 await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
