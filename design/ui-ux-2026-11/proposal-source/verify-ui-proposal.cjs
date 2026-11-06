const fs=require('fs');
const {chromium}=require('C:/Users/Ramon/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const path=require('path');
const root=__dirname;
const evidence='C:/Users/Ramon/.codex/.chatgpt-projects/g-p-6a64038040c48191a3da63551ebe7fa4/work/cheatguys-script/design/ui-ux-2026-11/proposal-evidence';
(async()=>{
 fs.mkdirSync(evidence,{recursive:true});
 const browser=await chromium.launch({channel:'msedge',headless:true});
 const page=await browser.newPage({viewport:{width:1080,height:1100},deviceScaleFactor:1});
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 await page.goto('file:///'+path.join(root,'infinity-script-ui-preview.html').replace(/\\/g,'/'));
 const frame=page.frames().find(f=>f.parentFrame());
 if(!frame)throw new Error('No sandboxed preview frame');
 await frame.setContent('<script>globalThis.__designGroups=[];globalThis.Tweak=class{constructor(options){this.options=options;__designGroups.push(this);}addSelect(object,property,config){this[property]={object,property,config};}};<\/script>'+fs.readFileSync(path.join(root,'infinity-script-ui-proposal.html'),'utf8'));
 await frame.waitForSelector('#ib-production .ib-main h1');
 await frame.waitForFunction(()=>globalThis.__designGroups?.length===3);
 await frame.waitForFunction(()=>[...document.querySelectorAll('#ib-ui-proposal img')].every(i=>i.complete&&i.naturalWidth>0));
 async function variant(name){await frame.locator('[data-variant]').evaluateAll((els,target)=>els.forEach(el=>el.hidden=el.dataset.variant!==target),name);}
 const checks=[];
 async function overflow(width,name){await page.setViewportSize({width,height:1250});await frame.waitForTimeout(80);const violations=await frame.evaluate(()=>{const screen=document.documentElement.clientWidth;return [...document.querySelectorAll('#ib-ui-proposal button,#ib-ui-proposal input,#ib-ui-proposal select,#ib-ui-proposal h1,#ib-ui-proposal h2,#ib-ui-proposal strong')].filter(e=>e.getClientRects().length).map(e=>({label:(e.textContent||e.getAttribute('aria-label')||'').trim().slice(0,60),x:e.getBoundingClientRect().x,right:e.getBoundingClientRect().right})).filter(e=>e.x<-.5||e.right>screen+.5);});if(violations.length)throw new Error(name+' clipping at '+width+': '+JSON.stringify(violations));checks.push({variant:name,width,noHorizontalClipping:true});}
 for(const [name,id] of [['Windows · Producción','ib-production'],['Windows · Archivo','ib-archive'],['Android · Biblioteca','ib-android']]){
  await variant(name);for(const width of [1024,736,390,320])await overflow(width,name);
  await page.setViewportSize({width:name.startsWith('Android')?440:1080,height:1200});
  await frame.locator('#'+id).screenshot({path:path.join(evidence,id+'-oscuro.png')});
  const app=frame.locator('#'+id);
  await app.locator('[data-route="project"]').first().click();
  await app.screenshot({path:path.join(evidence,id+'-proyecto.png')});
  await app.locator('[data-season="2"]').click();
  if(!await app.getByText('Esta temporada no contiene filas en la muestra.',{exact:false}).isVisible())throw Error('Season navigation failed');
  await app.locator('[data-season="1"]').click();
  await app.locator('.ib-local-query').fill('Garage');
  if(await app.locator('[data-searchable]:visible').count()!==1)throw Error('Search does not filter episodes');
  await app.locator('.ib-local-query').fill('');
  await app.locator('[data-tab="Personajes"]').click();
  await app.locator('.ib-person-filter').selectOption('Antagonistas');
  if(await app.locator('[data-character]:visible').count()!==1)throw Error('Character category filtering failed');
  await app.locator('.ib-person-filter').selectOption('Todos los tipos');
  await app.screenshot({path:path.join(evidence,id+'-personajes.png')});
  await app.locator('[data-action="dossier"]').first().click();
  if(!await app.locator('dialog').isVisible())throw Error('Protected-dossier handoff explanation absent');
  await page.keyboard.press('Escape');
  if(await app.locator('dialog').isVisible())throw Error('Dialog does not close with Escape');
  await app.locator('[data-route="account"]').first().click();
  await app.screenshot({path:path.join(evidence,id+'-cuenta.png')});
  await frame.evaluate((id)=>{const t=__designGroups.find(t=>t.options.container.id===id);t.theme.object.theme='Claro';t.options.onChange();},id);
  await app.screenshot({path:path.join(evidence,id+'-claro.png')});
  await frame.evaluate((id)=>{const t=__designGroups.find(t=>t.options.container.id===id);t.theme.object.theme='Oscuro';t.account.object.account='Sesión finalizada';t.options.onChange();},id);
  if(!await app.locator('[data-route="google"]').isVisible())throw Error('No visible re-login path');
  await app.locator('[data-route="home"]').first().click();
  if(!await app.getByText('Tu sesión terminó',{exact:true}).isVisible())throw Error('No expired-session feedback');
  await app.screenshot({path:path.join(evidence,id+'-sesion-finalizada.png')});
  await frame.evaluate((id)=>{const t=__designGroups.find(t=>t.options.container.id===id);t.account.object.account='Administrador';t.options.onChange();},id);
  if(!name.startsWith('Android')){await frame.evaluate((id)=>{const t=__designGroups.find(t=>t.options.container.id===id);t.volume.object.volume='Varias producciones';t.options.onChange();},id);await app.screenshot({path:path.join(evidence,id+'-varios-proyectos.png')});}
 }
 if(errors.length)throw Error(errors.join('\n'));
 fs.writeFileSync(path.join(evidence,'checks.json'),JSON.stringify({kind:'HTML proposal checks, not native application regression',checkedAt:new Date().toISOString(),browser:browser.version(),viewports:checks,interactions:['project navigation','season selection','episode search','character group filtering','protected editor and dossier handoffs','keyboard Escape closes dialog','account navigation','dark/light design tokens','expired-session re-entry','one/multiple-project examples'],pageErrors:errors},null,2));
 console.log(JSON.stringify({result:'OK',viewportChecks:checks.length,pageErrors:errors.length,evidence}));
 await browser.close();
})().catch(e=>{console.error(e);process.exit(1);});
