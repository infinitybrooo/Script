"""UI/recovery checks against the isolated DEBUG QA package on an emulator only."""
import json, os, re, subprocess, sys, time, hashlib, xml.etree.ElementTree as ET
from pathlib import Path
serial=sys.argv[1]; out=Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True)
if not re.fullmatch(r'emulator-\d+',serial):raise SystemExit('Emulator only')
adb=Path(os.environ['LOCALAPPDATA'])/'Android/Sdk/platform-tools/adb.exe';pkg='studio.infinitybrothers.script.qa';checks=[]
def run(*args):return subprocess.check_output([str(adb),'-s',serial,*args],timeout=30).decode('utf-8',errors='replace')
def dump(name):
 for attempt in range(5):
  run('shell','rm','-f','/sdcard/selective-ui.xml')
  result=run('shell','uiautomator','dump','/sdcard/selective-ui.xml')
  if 'dumped to' in result:
   raw=run('shell','cat','/sdcard/selective-ui.xml');(out/(name+'.xml')).write_text(raw,encoding='utf-8');return ET.fromstring(raw)
  time.sleep(.5)
 raise AssertionError('No fresh accessibility snapshot')
def tap(prefix):
 for attempt in range(5):
  root=dump('latest')
  for node in root.iter('node'):
   if node.get('text','').startswith(prefix):
    x,y,x2,y2=map(int,re.findall(r'\d+',node.get('bounds')))
    if y2>y and x2>x:run('shell','input','tap',str((x+x2)//2),str((y+y2)//2));time.sleep(.5);return
  run('shell','input','swipe','540','1600','540','600','400')
 raise AssertionError('Control missing: '+prefix)
def doc():
 names=run('shell',f"run-as {pkg} sh -c 'ls -t files/Documents/*.cgs.json'").splitlines();path=names[0]
 if not re.fullmatch(r'files/Documents/[a-f0-9-]+\.cgs\.json',path):raise AssertionError('Unexpected QA path')
 return json.loads(run('shell','run-as',pkg,'cat',path))
def check(ok,label):
 if not ok:raise AssertionError(label)
 checks.append('PASS '+label);print(checks[-1],flush=True)
def capture(name):run('shell','screencap','-p','/sdcard/selective.png');run('pull','/sdcard/selective.png',str(out/(name+'.png')))
root=dump('comparison')
for _ in range(20):
 if 'BASE ANTERIOR' in ET.tostring(root,encoding='unicode'):break
 time.sleep(.5);root=dump('comparison')
before=doc();capture('comparison')
check('BASE ANTERIOR' in ET.tostring(root,encoding='unicode'),'Base/local/shared comparison is accessible')
tap('Respaldar y aplicar');root=dump('incomplete');check('Elige una' in ET.tostring(root,encoding='unicode') and doc()==before,'Incomplete selection keeps the original document')
run('shell','input','swipe','540','600','540','1500','400');tap('Elegir versi');tap('Conservar compartida');tap('Respaldar y aplicar');after=doc()
for _ in range(40):
 if after['Id']==before['Id'] and after['Scenes'][0]['Blocks'][0]['Text']=='Propuesta compartida':break
 time.sleep(.25);after=doc()
check(after['Id']==before['Id'] and after['Scenes'][0]['Blocks'][0]['Text']=='Propuesta compartida','Explicit shared choice persists and preserves identity')
names=run('shell',f"run-as {pkg} sh -c 'ls files/Recovery/*.cgs.json'").splitlines();texts=[]
for name in names:
 if not re.fullmatch(r'files/Recovery/[\w.-]+\.cgs\.json',name):continue
 data=json.loads(run('shell','run-as',pkg,'cat',name))
 if data['Id']==before['Id']:texts.append(data['Scenes'][0]['Blocks'][0]['Text'])
check(set(texts)=={'Propuesta compartida','Propuesta local conservada'},'Both proposals have readable independent backups')
capture('resolved')
run('shell','am','force-stop',pkg);time.sleep(1);run('shell','am','start','-W','-n',pkg+'/crc64e08a06e44a41fcb7.MainActivity','--es','ibs-qa-scenario','conflict-review')
for _ in range(20):
 root=dump('cancel-comparison')
 if 'BASE ANTERIOR' in ET.tostring(root,encoding='unicode'):break
 time.sleep(.5)
unchanged=doc();tap('Cancelar');check(doc()==unchanged,'Cancel leaves the unresolved local proposal intact');capture('canceled')
(out/'checks.txt').write_text('\n'.join(checks)+'\n',encoding='utf-8')
