"""Package native before/after captures. No network resources or account files."""
import argparse, base64, html, json, shutil, zipfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

parser=argparse.ArgumentParser()
parser.add_argument("review",type=Path)
parser.add_argument("output",type=Path)
args=parser.parse_args()
root,out=args.review,args.output
out.mkdir(parents=True,exist_ok=True)
screens=[
("windows","01-inicio","Inicio del estudio","Navegación con selección visible, resumen de la biblioteca y tarjetas de producción con acciones claras."),
("windows","02-guiones","Biblioteca de guiones","Pestañas, temporadas y acciones reunidas en una cabecera más compacta. Episodios con mejor separación y estado propio."),
("windows","03-personajes","Elenco de la producción","Lista por jerarquía, identidad visual y acceso a las fichas."),
("windows","04-ficha","Ficha de personaje","Tarjetas de voz y personalidad, superficies con profundidad y acciones con iconos coherentes."),
("windows","05-biblioteca-compacta","Ventana compacta · 960 × 600","La navegación se reduce a iconos y deja espacio para consultar los episodios."),
("windows","06-editor","Editor · disposición conservada","Se conserva la posición de barras, escenas, hoja y herramientas. Cambian el acabado, los bordes y el contraste."),
("windows","07-herramientas","Herramientas del editor","Mismos grupos y comandos con el nuevo acabado."),
("windows","08-cuenta","Mi cuenta · sin sesión","La pantalla mantiene el acceso con Google y mejora las superficies y los botones."),
("android","09-inicio","Android · inicio","Tarjeta para continuar, botones con presencia y navegación inferior más clara."),
("android","10-biblioteca","Android · biblioteca local","Filas más legibles, capítulos destacados y flechas vectoriales."),
("android","11-editor","Android · editor","Se conserva su distribución; se armonizan colores y superficies."),
("android","12-personajes","Android · personajes","Cabecera, controles y filas con el nuevo lenguaje visual."),
("android","13-tablet","Android · formato amplio","El inicio adapta la navegación a una barra lateral en una superficie de 1600 × 1000 px."),
]
checks={}
for name in ("windows-before-final","windows-after-final","access","presentation","android-before","android-after"):
    text=(root/name/"checks.txt").read_text(encoding="utf-8-sig")
    if "FAILED" in text: raise RuntimeError(name+": "+text)
    checks[name]=[s for s in text.splitlines() if s.startswith("PASS")]
    if name.startswith("android") and len(checks[name])!=6:raise RuntimeError("Incomplete Android review: "+name)
geometry=[json.loads((root/n/"editor-geometry.json").read_text()) for n in ("windows-before-final","windows-after-final")]
assert geometry[0]==geometry[1],"Editor geometry changed"
cards=[]
manifest=[]
for platform,key,title,description in screens:
    pair=[]
    for side,source in (("antes",platform+"-before"+("-final" if platform=="windows" else "")),("despues",platform+"-after"+("-final" if platform=="windows" else ""))):
        origin=root/source/(key+".png")
        if not origin.is_file():raise FileNotFoundError(origin)
        target=out/side/(key+".png");target.parent.mkdir(exist_ok=True);shutil.copy2(origin,target)
        with Image.open(target) as im:
            im.verify()
        with Image.open(target) as im:
            size=list(im.size)
        payload=base64.b64encode(target.read_bytes()).decode()
        pair.append(f'<figure class="{side}"><figcaption>{side.title().replace("Despues","Después")}</figcaption><a href="{side}/{key}.png" target="_blank"><img src="data:image/png;base64,{payload}" alt="{html.escape(title)} · {side}" loading="lazy"></a></figure>')
        manifest.append(dict(screen=key,platform=platform,side=side,pixels=size))
    cards.append(f'<section id="{key}" data-platform="{platform}"><div class="section-title"><span>{platform.upper()}</span><h2>{title}</h2><p>{description}</p></div><div class="pair">{"".join(pair)}</div></section>')
nav="".join(f'<a href="#{key}">{title}</a>' for _,key,title,_ in screens)
document="""<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Infinity Script · comparación nativa</title>
<style>
*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:180px}body{margin:0;background:#11151e;color:#f4f1fa;font:15px/1.6 system-ui,sans-serif}header,main,footer{max-width:1680px;margin:auto;padding:32px}header h1{font-size:clamp(28px,4vw,48px);line-height:1.15;margin:12px 0}p{color:#b6c0d4;max-width:950px}.eyebrow,.section-title>span{color:#d1baff;letter-spacing:.12em;font-size:11px;font-weight:750}aside{position:sticky;top:0;z-index:3;background:#151b26f5;border-block:1px solid #354056;padding:14px 32px;backdrop-filter:blur(12px)}.controls{max-width:1616px;margin:auto;display:flex;flex-wrap:wrap;gap:8px;align-items:center}button,select{border:1px solid #485064;border-radius:10px;background:#252b38;color:#f4f1fa;padding:11px 16px;font:600 13px system-ui;cursor:pointer}button[aria-pressed=true]{background:#d1baff;color:#21182d;border-color:#d1baff}button:focus-visible,select:focus-visible,a:focus-visible{outline:3px solid #d1baff;outline-offset:3px}.divider{width:16px}nav{display:flex;gap:8px;flex-wrap:wrap;margin-top:24px}nav a{color:#d1baff;border:1px solid #354056;text-decoration:none;border-radius:8px;padding:6px 12px;font-size:12px}section{margin-bottom:56px;border-top:1px solid #354056;padding-top:28px}h2{font-size:25px;margin:4px 0}section p{margin-top:4px}.pair{display:grid;grid-template-columns:1fr 1fr;gap:18px;align-items:start}figure{margin:0;border:1px solid #354056;background:#1a202c;border-radius:14px;overflow:hidden}figcaption{padding:10px 15px;font-size:12px;font-weight:700;letter-spacing:.07em;color:#b6c0d4}figure.despues figcaption{color:#d1baff}img{display:block;width:100%;height:auto}section[data-platform=android] .pair{max-width:880px;margin:auto}section#13-tablet .pair{max-width:none}[data-mode=antes] .despues,[data-mode=despues] .antes{display:none}[data-mode=antes] .pair,[data-mode=despues] .pair{grid-template-columns:1fr;max-width:1200px;margin:auto}[data-mode=antes] section[data-platform=android] .pair,[data-mode=despues] section[data-platform=android] .pair{max-width:440px}[data-mode=antes] section#13-tablet .pair,[data-mode=despues] section#13-tablet .pair{max-width:1200px}footer{border-top:1px solid #354056;color:#b6c0d4}section[hidden]{display:none}@media(max-width:760px){header,main,footer{padding:22px}aside{padding:12px 22px}.pair{grid-template-columns:1fr}.divider{display:none}button,select{padding:10px 12px}h2{font-size:22px}}
</style><body data-mode="pair"><header><div class="eyebrow">INFINITY BROTHERS STUDIOS · REVISIÓN NATIVA</div><h1>Un nuevo acabado para tu estudio.</h1><p>Comparación de la aplicación anterior y la implementación local nueva. Las dos versiones usan los mismos datos de ensayo y tamaños. El editor conserva su distribución.</p><p>13 vistas · 26 capturas · Windows y Android · 13 de noviembre de 2026</p><nav>__NAV__</nav></header><aside><div class="controls"><button data-mode="pair" aria-pressed="true">Lado a lado</button><button data-mode="antes" aria-pressed="false">Antes</button><button data-mode="despues" aria-pressed="false">Después</button><span class="divider"></span><label>Mostrar <select id="platform"><option value="all">Todas las pantallas</option value="windows">Windows</option><option value="android">Android</option></select></label></div></aside><main>__CARDS__</main><footer>Capturas WPF del área de contenido y capturas del emulador Android QA. La línea base es dbb3a25, anterior al cambio nativo. Los datos de ensayo no forman parte del canon. El paquete no contiene sesiones, credenciales ni instaladores.<br>Comprobados: búsqueda, temporadas, conservación de contexto, biblioteca de 1.000 guiones, reciclado de filas, permisos, inicio de sesión visible y geometría del editor.</footer><script>
document.querySelectorAll('button[data-mode]').forEach(button=>button.addEventListener('click',()=>{document.body.dataset.mode=button.dataset.mode;document.querySelectorAll('button[data-mode]').forEach(b=>b.setAttribute('aria-pressed',String(b===button)))}));
document.querySelector('#platform').addEventListener('change',event=>document.querySelectorAll('section[data-platform]').forEach(section=>{section.hidden=event.target.value!=='all'&&section.dataset.platform!==event.target.value;document.querySelector('nav a[href="#'+section.id+'"]').hidden=section.hidden}));
</script></body></html>""".replace("__NAV__",nav).replace("__CARDS__","".join(cards))
(out/"comparacion.html").write_text(document,encoding="utf-8")
(out/"verificacion.json").write_text(json.dumps(dict(editorGeometry=geometry[1],geometryUnchanged=True,checks=checks,captures=manifest),ensure_ascii=False,indent=2),encoding="utf-8")
readme="""Infinity Script · revisión nativa · 13/11/2026

Abre comparacion.html en tu navegador. Funciona sin conexión y contiene las imágenes integradas.
Puedes alternar Antes, Después o Lado a lado y filtrar Windows / Android.
Las carpetas antes/ y despues/ incluyen las 26 capturas PNG a tamaño original.

Implementado en el código nativo:
- Botones con jerarquía, bordes y estados; iconos Fluent y Lucide.
- Biblioteca con resumen, tarjetas de producción y acciones destacadas.
- Cabecera de producción más compacta, temporadas y filas de guiones legibles.
- Barra de navegación que se contrae en ventanas estrechas.
- Fichas con mejor tipografía, superficies y acciones con iconos.
- Android con nuevos botones, tarjetas, cabeceras y navegación adaptada al ancho.
- Editor con nuevo acabado de controles y hoja; conserva su disposición.

Comparación reproducible:
La versión anterior se reconstruyó desde dbb3a25 con el mismo fixture de ensayo.
Windows: contenido nativo WPF capturado a 96 DPI lógicos; ventana de 1440 × 920 y 960 × 600.
Android: emulador QA, teléfono 1080 × 1920 / 420 dpi y formato amplio 1600 × 1000 / 200 dpi.
El reloj del emulador puede diferir entre capturas.
Los nombres, diálogos y personajes son datos neutros de ensayo.

Validación:
Compilación Windows Release y Android Debug QA sin errores ni advertencias.
Revisión nativa: 12 comprobaciones; presentación: 16; permisos: 9.
La navegación del editor permanece en 224 px; barra lateral 72 px; hoja máxima 840 px; herramientas 135 px.
Las medidas del editor coinciden entre ambas versiones.
verificacion.json conserva los resultados y dimensiones.

Estado: implementación local para revisión. La actualización todavía no se ha publicado en los canales de instalación.
"""
(out/"LEEME.txt").write_text(readme,encoding="utf-8")

# A compact overview, composed only from the unaltered native captures.
font_path=Path("C:/Windows/Fonts/segoeui.ttf")
font=ImageFont.truetype(str(font_path),25)
small=ImageFont.truetype(str(font_path),19)
canvas=Image.new("RGB",(1600,1800),"#11151e");draw=ImageDraw.Draw(canvas)
draw.text((32,20),"INFINITY SCRIPT · COMPARACIÓN NATIVA",font=font,fill="#f4f1fa")
draw.text((32,62),"ANTES",font=small,fill="#b6c0d4");draw.text((816,62),"DESPUÉS",font=small,fill="#d1baff")
y=105
for key,label in (("01-inicio","Biblioteca y producciones"),("04-ficha","Ficha de personaje"),("06-editor","Editor · misma distribución")):
    draw.text((32,y),label,font=small,fill="#d1baff");y+=34
    height=0
    for x,side in ((32,"antes"),(816,"despues")):
        im=Image.open(out/side/(key+".png")).convert("RGB");im.thumbnail((752,490))
        canvas.paste(im,(x,y));height=max(height,im.height)
    y+=height+30
canvas=canvas.crop((0,0,1600,y))
canvas.save(out/"vista-general.jpg",quality=92)
zip_path=out.parent/"Infinity-Script-comparacion-nativa.zip"
with zipfile.ZipFile(zip_path,"w",zipfile.ZIP_DEFLATED) as archive:
    generated=[out/side/(key+".png") for _,key,_,_ in screens for side in ("antes","despues")]
    generated.extend(out/name for name in ("comparacion.html","LEEME.txt","verificacion.json","vista-general.jpg"))
    for file in sorted(generated):archive.write(file,file.relative_to(out))
with zipfile.ZipFile(zip_path) as archive:
    assert archive.testzip() is None
    assert len(archive.namelist())==30 and sum(n.endswith(".png") for n in archive.namelist())==26
print(json.dumps(dict(zip=str(zip_path),screens=len(screens),pngs=len(manifest),bytes=zip_path.stat().st_size,checks=sum(map(len,checks.values()))),ensure_ascii=False))

