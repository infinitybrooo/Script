import pathlib, shutil, json, zipfile, hashlib, subprocess, datetime, html, xml.etree.ElementTree as ET
from PIL import Image
work=pathlib.Path(r"C:/Users/Ramon/Documents/Codex/2026-11-09/new-chat/work/launch-polish-2026-11-13")
out=pathlib.Path(r"C:/Users/Ramon/Documents/Codex/2026-11-09/new-chat/outputs/infinity-script-1.6.0")
repo=pathlib.Path(r"C:/Users/Ramon/.codex/.chatgpt-projects/g-p-6a64038040c48191a3da63551ebe7fa4/work/cheatguys-script")
out.mkdir(parents=True,exist_ok=True)
installer=repo.parent.parent/"outputs/cheatguys-script/Installer/Infinity-Brothers-Script-Editor-1.6.0-Setup.exe"
binaries=[(installer,out/installer.name),(work/"android-release/studio.infinitybrothers.script-Signed.apk",out/"Infinity-Script-Android-0.4.0.apk")]
for source,target in binaries:shutil.copy2(source,target)
checks={}
for key,folder in [("startup","packaged-startup"),("library","ui"),("presentation","presentation"),("permissions","access")]:
    lines=(work/folder/"checks.txt").read_text(encoding="utf-8-sig")
    assert "FAILED" not in lines,(key,lines)
    checks[key]=[line for line in lines.splitlines() if line.startswith("PASS")]
for case in ("android-home","android-reduced-motion"):
    texts=[n.get("text","") for n in ET.parse(work/(case+".xml")).iter("node")]
    assert any("Tu estudio de historias" in s for s in texts)
    assert not any("Un espacio para tus historias" in s for s in texts)
checks["android"]=["PASS startup reaches the library and removes its layer","PASS system animator scale 0 reaches the library; emulator setting restored"]
receipt=json.loads((work/"installation-receipt.json").read_text(encoding="utf-8-sig"))
assert receipt["installedVersion"]=="1.6.0.0" and receipt["setupExitCode"]==0 and receipt["catalogUnchanged"] and receipt["assemblyMatchesPackage"]
media=[
("inicio-windows.png",work/"packaged-startup/inicio-windows.png","Inicio · Windows"),
("inicio-android.png",None,"Inicio · Android"),
("biblioteca-windows.png",work/"ui/01-inicio.png","Biblioteca · datos de ensayo"),
("episodios-windows.png",work/"ui/02-guiones.png","Episodios · datos de ensayo"),
("ficha-windows.png",work/"ui/04-ficha.png","Ficha · datos de ensayo"),
("compacto-windows.png",work/"ui/05-biblioteca-compacta.png","Ventana compacta · datos de ensayo"),
("editor-windows.png",work/"ui/06-editor.png","Editor · distribución conservada"),
("biblioteca-android.png",work/"android-home.png","Android · datos de ensayo"),
("windows-instalada.png",None,"Aplicación instalada · estado local sin sesión"),
]
for name,source,_ in media:
    if source:shutil.copy2(source,out/name)
subprocess.run(["ffmpeg","-hide_banner","-loglevel","error","-y","-i",str(work/"android-startup.mp4"),"-vf",r"fps=2,select=eq(n\,11)","-frames:v","1",str(out/"inicio-android.png")],check=True)
shutil.copy2(work/"android-startup.mp4",out/"inicio-android.mp4")
samples=json.loads((work/"packaged-startup/animation-samples.json").read_text())
frames=[];durations=[]
for i,sample in enumerate(samples):
    im=Image.open(work/"packaged-startup"/f"brand-{i:02}.png").convert("RGB")
    im.thumbnail((900,600));frames.append(im.convert("P",palette=Image.Palette.ADAPTIVE,colors=192))
    durations.append(max(40,min(180,(samples[i+1]["Milliseconds"]-sample["Milliseconds"]) if i+1<len(samples) else 1000)))
frames[0].save(out/"inicio-windows.gif",save_all=True,append_images=frames[1:],duration=durations,loop=0,optimize=True,disposal=2)
for name,_,_ in media:
    with Image.open(out/name) as im:im.verify()
binary_info=[dict(file=target.name,bytes=target.stat().st_size,sha256=hashlib.sha256(target.read_bytes()).hexdigest()) for _,target in binaries]
publication=json.loads((out/"ota-publicacion.json").read_text(encoding="utf-8")) if (out/"ota-publicacion.json").exists() else None
if publication:
    assert publication["published"]
    for platform,package in zip(("windows","android"),binary_info):
        release=publication["releases"][platform]
        assert release["published"] and release["fullAuthenticatedDownloadVerified"] and release["sha256"]==package["sha256"] and release["size"]==package["bytes"]
verification=dict(createdLocal=datetime.datetime.now().astimezone().isoformat(),installation=receipt,checks=checks,packages=binary_info,android=dict(version="0.4.0",versionCode=25,architectures=["arm64-v8a","x86_64"],certificateSha256="5d9424b2da05cf51f12c4ad050b74524e72d0236fc5697fa7e86b0a572c4c218"),remoteOtaPublished=bool(publication),physicalAndroidTested=False)
if publication:verification["otaPublication"]=publication
(out/"verificacion.json").write_text(json.dumps(verification,ensure_ascii=False,indent=2),encoding="utf-8")
(out/"SHA256SUMS.txt").write_text("".join(i["sha256"]+"  "+i["file"]+"\n" for i in binary_info),encoding="utf-8")
readme="""Infinity Script · Windows 1.6.0 / Android 0.4.0 (25)

Windows ya está actualizado y abierto en esta PC. El instalador se incluye para otras instalaciones o reinstalación.
Android: instala la APK sobre la versión anterior, sin desinstalar. Conserva el paquete y la firma original.
Los paquetes nuevos todavía no se publicaron en los canales OTA ni en GitHub.

Abre galeria.html para ver las capturas y la animación. Funciona sin conexión.
inicio-windows.gif repite la entrada para revisarla; la aplicación la reproduce una vez por arranque.
inicio-android.mp4 es una grabación del emulador QA desde la apertura hasta la biblioteca.
Las capturas con personajes y guiones usan datos neutros de ensayo.
windows-instalada.png muestra la aplicación real instalada, en su estado local sin sesión.

El editor conserva su distribución. El catálogo local conservó su huella durante la instalación.
El arranque respeta movimiento reducido y retira sus capas/animaciones al terminar.
La APK Release tiene la firma original y arquitecturas ARM64 y x86_64. No se probó en teléfono físico.
verificacion.json contiene los resultados y SHA256SUMS.txt permite comprobar los paquetes.
"""
if publication:readme=readme.replace("Los paquetes nuevos todavía no se publicaron en los canales OTA ni en GitHub.","Los paquetes nuevos se publicaron y verificaron en los canales OTA estables. Los enlaces base de GitHub conservan sus archivos anteriores.")
(out/"LEEME.txt").write_text(readme,encoding="utf-8")
cards="".join(f'<figure><figcaption>{html.escape(title)}</figcaption><a href="{name}" target="_blank"><img src="{name}" loading="lazy" alt="{html.escape(title)}"></a></figure>' for name,_,title in media)
gallery="""<!doctype html><html lang="es"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Infinity Script · interfaz y arranque</title><style>*{box-sizing:border-box}body{margin:0;background:#11151e;color:#f4f1fa;font:15px/1.6 system-ui,sans-serif}main{max-width:1500px;margin:auto;padding:36px}h1{font-size:clamp(30px,5vw,48px);margin:6px 0}p{color:#b6c0d4;max-width:900px}.tag{font-size:11px;color:#d1baff;letter-spacing:.12em}figure{margin:0 0 24px;border:1px solid #354056;border-radius:16px;overflow:hidden;background:#1a202c}figcaption{padding:12px 18px;font-size:13px;color:#d1baff}img{display:block;width:100%;height:auto}video{width:100%;max-height:650px;background:#0e1420}.preview,.grid{display:grid;grid-template-columns:1fr 1fr;gap:22px;align-items:start}.phone{max-width:390px;margin-inline:auto}@media(max-width:850px){main{padding:22px}.preview,.grid{grid-template-columns:1fr}}</style><main><div class="tag">INFINITY BROTHERS STUDIOS</div><h1>Infinity Script, renovado.</h1><p>Windows 1.6.0 está instalado en esta PC. Android 0.4.0 (25) está listo como APK con la firma original. El editor conserva su distribución.</p><div class="preview"><figure><figcaption>Entrada nativa Windows · vista previa repetida</figcaption><img src="inicio-windows.gif" alt="Logo y entrada de Infinity Script"></figure><figure class="phone"><figcaption>Android · grabación del emulador QA</figcaption><video controls preload="metadata" poster="inicio-android.png" src="inicio-android.mp4"></video></figure></div><h2>Interfaz aplicada</h2><p>Las capturas de biblioteca, personajes y guion contienen datos de ensayo. La captura de la instalación real muestra su estado local sin sesión.</p><div class="grid">__CARDS__</div><p>La distribución por OTA sigue en la versión publicada anterior. Las verificaciones y los hashes de estos paquetes se incluyen en esta entrega.</p></main></html>""".replace("__CARDS__",cards)
if publication:gallery=gallery.replace("La distribución por OTA sigue en la versión publicada anterior.","Los canales OTA estables Windows 1.6.0 y Android 0.4.0 se publicaron y verificaron.")
(out/"galeria.html").write_text(gallery,encoding="utf-8")
visual_files=[out/n for n,_,_ in media]+[out/n for n in ("inicio-windows.gif","inicio-android.mp4","galeria.html","LEEME.txt","verificacion.json")]
if publication:visual_files.append(out/"ota-publicacion.json")
archive=out.parent/"Infinity-Script-1.6.0-capturas-y-animacion.zip"
with zipfile.ZipFile(archive,"w",zipfile.ZIP_DEFLATED) as z:
    for p in visual_files:z.write(p,p.name)
with zipfile.ZipFile(archive) as z:assert z.testzip() is None
# Recoverable source checkpoint, kept in work rather than mixed with the user-facing media.
def git(*args):return subprocess.check_output(["git",*args],cwd=repo)
paths=sorted(set(x for x in (git("diff","--name-only","-z","HEAD")+git("ls-files","--others","--exclude-standard","-z")).decode().split("\0") if x))
manifest={"baseCommit":git("rev-parse","HEAD").decode().strip(),"files":[]}
checkpoint=work/"respaldo-fuentes-1.6.0.zip"
with zipfile.ZipFile(checkpoint,"w",zipfile.ZIP_DEFLATED) as z:
    for p in paths:
        data=(repo/p).read_bytes();z.writestr("fuentes/"+p,data);manifest["files"].append({"path":p,"sha256":hashlib.sha256(data).hexdigest()})
    z.writestr("cambios.patch",git("diff","--binary","--full-index","HEAD"))
    z.writestr("manifest.json",json.dumps(manifest,ensure_ascii=False,indent=2))
with zipfile.ZipFile(checkpoint) as z:assert z.testzip() is None
print(json.dumps({"output":str(out),"visualZip":str(archive),"visualBytes":archive.stat().st_size,"packages":binary_info,"checks":{k:len(v) for k,v in checks.items()},"checkpointFiles":len(paths)},ensure_ascii=True))

