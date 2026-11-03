const fs = require('fs');
const { chromium } = require('C:/Users/Ramon/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const dir = 'C:/Users/Ramon/.codex/visualizations/2026/11/02/01a19d86-4e3b-7cb2-9a6c-f0dae2400c63';
(async () => {
 const browser = await chromium.launch({headless:true,channel:'msedge'});
 const page = await browser.newPage({viewport:{width:1024,height:1000},deviceScaleFactor:1});
 const errors=[]; page.on('pageerror', e=>errors.push(e.message));
 await page.setContent('<!doctype html><html><head><style>body{margin:0;padding:8px;color-scheme:light}</style></head><body>'+fs.readFileSync(dir+'/cheatguys-script.html','utf8')+'</body></html>');
 await page.locator('[data-template="hud"]').click();
 if(!await page.locator('#cg-hud-sample').isVisible()) throw Error('HUD template did not change');
 await page.locator('#cg-format-btn').click();
 if(!await page.locator('#cg-format').isVisible()) throw Error('Format panel did not open');
 await page.locator('#cg-focus-btn').click();
 if(await page.locator('.cg-inspector').isVisible()) throw Error('Focus mode did not hide inspector');
 await page.locator('#cg-focus-btn').click();
 await page.locator('#cg-review-btn').click();
 await page.screenshot({path:dir+'/preview-desktop.png',fullPage:true});
 for(const width of [1024,736,390,320]) {
  await page.setViewportSize({width,height:1200});
  const overflow = await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth);
  if(overflow) throw Error('Horizontal overflow at '+width);
 }
 await page.screenshot({path:dir+'/preview-narrow.png',fullPage:true});
 if(errors.length) throw Error(errors.join('; '));
 console.log('OK: template switching, format panel, focus mode and widths 1024/736/390/320; no runtime errors');
 await browser.close();
})().catch(e=>{console.error(e);process.exit(1)});
