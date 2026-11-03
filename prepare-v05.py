import json,unicodedata,hashlib
from pathlib import Path
p=Path('app/Characters.json');cast=json.loads(p.read_text(encoding='utf-8-sig'));profiles=json.loads(Path('app/BibleProfiles.json').read_text(encoding='utf-8'))
def norm(s):return ''.join(c for c in unicodedata.normalize('NFD',s.lower()) if unicodedata.category(c)!='Mn')
colors={'Violeta':'#C4A0FF','Naranja':'#FFB478','Rosa':'#F7A8D8','Azul':'#8ABEFF','Verde':'#9DDFB4','Rojo':'#FF929D','Amarillo':'#F3D889'}
for profile in profiles:
 c=next((c for c in cast if norm(c['FullName'].split()[0])==norm(profile['name'].split()[0])),None)
 if not c:
  c={'Id':'bible:'+hashlib.sha256(profile['name'].encode()).hexdigest()[:12],'Name':profile['name'].split()[0].upper(),'FullName':profile['name'],'VoiceT1':'','SourceUrl':''};cast.append(c)
 c['BibleProfile']=profile['text'];c['SourceUrl']='https://docs.google.com/document/d/1617UCS3aFnWKPaEblts8veJ-Na54NdQV/edit';c['AccentColor']=next((v for k,v in colors.items() if 'Color identificativo: '+k in profile['text']),'#BCA9DC')
p.write_text(json.dumps(cast,ensure_ascii=False,indent=2),encoding='utf-8');print('Catalog',len(cast),'Bible profiles',len(profiles))
p=Path('app/Core/ScriptModel.cs');s=p.read_text(encoding='utf-8-sig').replace('    public override string ToString() => Name;','''    public string BibleProfile {get;set;}="";
    public string WorkingProfile {get;set;}="";
    public string Notes {get;set;}="";
    public string AccentColor {get;set;}="#BCA9DC";
    public string? ReferenceImageBase64 {get;set;}
    public override string ToString() => Name;''',1).replace('SchemaVersion { get; set; } = 2','SchemaVersion { get; set; } = 3').replace('is not (1 or 2)','is not (1 or 2 or 3)').replace('p.SchemaVersion=2','p.SchemaVersion=3');s=s.replace('c.Name is null)','c.Name is null||c.AccentColor is null||!Regex.IsMatch(c.AccentColor,@"^#[0-9a-fA-F]{6}$")||c.ReferenceImageBase64?.Length>2000000)');p.write_text(s,encoding='utf-8')
p=Path('app/Tests/Program.cs');s=p.read_text(encoding='utf-8-sig').replace('copy.SchemaVersion=3','copy.SchemaVersion=4');p.write_text(s,encoding='utf-8')
p=Path('app/MainWindow.xaml.cs');s=p.read_text(encoding='utf-8-sig').replace('_baseCharacters.Concat(_project.Characters)','_project.Characters.Concat(_library).Concat(_baseCharacters)',1).replace('InitializeDesktopFeatures();BuildCommandMenu();','InitializeDesktopFeatures();LoadCharacterLibrary();BuildCommandMenu();',1).replace('Prueba técnica 0.4','Estudio 0.5');p.write_text(s,encoding='utf-8')
