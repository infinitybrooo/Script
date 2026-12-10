using System.Text.Json;
using CheatGuys.Script.Core;

int checks=0;
void Check(bool value,string name){if(!value)throw new Exception("FAILED: "+name);checks++;Console.WriteLine("PASS: "+name);}
var cast=new[]{new Character {Id="akane",Name="AKANE"},new Character {Id="momo",Name="MOMO"}};
var p=new ScriptProject {Title="Ensayo ñ 日本語 💜",Scenes=[new Scene {Blocks=[
    new() {Kind=BlockKind.Dialogue,CharacterId="akane",Text="Uno.\nDos.\nTres.",Parenthetical="pausa"},
    new() {Kind=BlockKind.Hud,Text="No es un parlamento"},
    new() {Kind=BlockKind.Screen,Text="Mensaje visible"},
    new() {Kind=BlockKind.Note,Text="Nota privada"},
    new() {Kind=BlockKind.Dialogue,CharacterId="momo",Mode=VoiceMode.Singing,Text="Prueba canto"},
    new() {Kind=BlockKind.Dialogue,CharacterId="momo",Mode=VoiceMode.AudibleThought,Text="Prueba pensamiento"},
    new() {Kind=BlockKind.Dialogue,CharacterId="momo",Mode=VoiceMode.Written,Text="Prueba escrita"},
    new() {Kind=BlockKind.Dialogue,CharacterId="akane",Mode=VoiceMode.VoiceOver,Text="Prueba voz"},
    new() {Kind=BlockKind.Dialogue,Text="Sin atribución"},
    new() {Kind=BlockKind.Dialogue,CharacterId="akane",Text="   "}
]}]};
var stats=ScriptStatistics.Calculate(p,cast);
Check(stats.Single(x=>x.Id=="akane").Spoken==2,"multilinea y acotación cuentan como un parlamento, V.O. conserva identidad");
Check(stats.Single(x=>x.Id=="akane").Words==5,"palabras excluyen acotaciones y encabezados");
Check(stats.Single(x=>x.Id=="akane").Scenes==1,"escenas únicas con voz");
Check(stats.Single(x=>x.Id=="momo") is {Spoken:0,Thoughts:1,Songs:1,Written:1},"desglose de modalidades sin inflar voz");
Check(stats.Single(x=>x.Id=="").Spoken==1,"sin asignar se conserva separado");
Check(stats.Sum(x=>x.Spoken)==3,"HUD, pantallas, notas y vacío excluidos de voz");
var copy=ProjectCodec.Clone(p);
Check(copy.Title==p.Title&&copy.Scenes[0].Blocks[0].Text==p.Scenes[0].Blocks[0].Text,"Unicode y saltos sobreviven JSON");
Check(copy.Id==p.Id&&copy.Scenes[0].Blocks[0].Id==p.Scenes[0].Blocks[0].Id,"IDs estables al reabrir");
var printed=ScriptText.Lines(p,cast);
Check(!printed.Any(x=>x.Text.Contains("Nota privada")),"notas excluidas de entrega limpia");
Check(printed.Any(x=>x.Text=="FIN DEL HUD")&&printed.Any(x=>x.Text=="FIN DEL INSERTO"),"recursos compuestos con cierres");
copy.Season=3;
Check(ScriptText.Lines(copy,cast).Any(x=>x.Text=="HUD DE AKANE - SOBREIMPRESIÓN SUBJETIVA"),"etiqueta HUD T3");
copy=ProjectCodec.Clone(p);copy.Scenes[0].Blocks[0].Mode=VoiceMode.Singing;
Check(ScriptStatistics.Calculate(copy,cast).Single(x=>x.Id=="akane").Spoken==1,"cambiar modalidad recalcula sin duplicar");
bool rejects(Action action){try{action();return false;}catch(InvalidDataException){return true;}}
copy=ProjectCodec.Clone(p);copy.SchemaVersion=99;
Check(rejects(()=>ProjectCodec.Decode(ProjectCodec.Encode(copy))),"rechazo de esquema futuro");
copy=ProjectCodec.Clone(p);copy.Scenes[0].Blocks[1].Id=copy.Scenes[0].Blocks[0].Id;
Check(rejects(()=>ProjectCodec.Decode(ProjectCodec.Encode(copy))),"rechazo de IDs duplicados");
copy=ProjectCodec.Clone(p);copy.Scenes.Clear();
Check(rejects(()=>ProjectCodec.Decode(ProjectCodec.Encode(copy))),"rechazo de proyecto sin escenas");
var location=Path.Combine(Path.GetTempPath(),"CheatGuysScript-Tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(location);
var path=Path.Combine(location,"sample.cgs.json");
ProjectStore.Save(path,p);p.Title="Segunda revisión";ProjectStore.Save(path,p);
Check(ProjectStore.Read(path).Title=="Segunda revisión","guardado y relectura");
Check(ProjectStore.Read(path+".bak").Title=="Ensayo ñ 日本語 💜","respaldo recupera revisión anterior");
var before=File.ReadAllText(path);
copy=ProjectCodec.Clone(p);copy.SchemaVersion=99;
Check(rejects(()=>ProjectStore.Save(path,copy))&&File.ReadAllText(path)==before,"fallo de validación no modifica el archivo existente");
Check(!Directory.EnumerateFiles(location,"*.tmp").Any(),"no quedan archivos temporales tras guardar");
var longProject=new ScriptProject();longProject.Scenes[0].Blocks=Enumerable.Range(0,2000).Select(i=>new ScriptBlock {Kind=BlockKind.Dialogue,CharacterId="akane",Text="Ensayo "+i}).ToList();
Check(ScriptStatistics.Calculate(longProject,cast).Single().Spoken==2000,"conteo de 2000 intervenciones");
await DriveChecks.Run(Check);
EditingChecks.Run(Check);
ImportChecks.Run(Check);
CharacterChecks.Run(Check);
CheatGuys.Script.Tests.StudioChecks.Run(Check);
var equivalent=ProjectCodec.Clone(p);equivalent.Revision+=10;equivalent.UpdatedAt=equivalent.UpdatedAt.AddHours(1);Check(ProjectEquivalence.SameContent(p,equivalent),"metadatos de guardado distintos no crean un conflicto de contenido");equivalent.Scenes[0].Blocks[0].Text+=" cambio real";Check(!ProjectEquivalence.SameContent(p,equivalent),"una diferencia real de diálogo conserva el conflicto");
Console.WriteLine($"RESULT: {checks} checks passed. Temporary evidence: {location}");

var pendingProject=new ScriptProject{Characters=cast.ToList(),Scenes=[new(){Blocks=[new(){Kind=BlockKind.Imported,Text="Texto ambiguo"}]}]};
var pendingBlock=pendingProject.Scenes[0].Blocks[0];var pendingId=pendingBlock.Id;var unresolved=BlockPresentation.Pending(pendingProject,cast);Check(unresolved.Questions.Count==1,"Apertura detecta texto sin funcion sin convertirlo en accion");
pendingBlock.SourceLines=[new("Action","Texto ambiguo")];ImportReview.Resolve(pendingProject,unresolved.Questions[0],ImportRole.Subjective,"momo");Check(pendingBlock.Id==pendingId&&pendingBlock.Text=="Texto ambiguo"&&BlockPresentation.Pending(pendingProject,cast).Questions.Count==0,"Resolver subjetiva conserva identidad y texto y retira el pendiente");
var resourceLines=ScriptText.Lines(pendingProject,cast);Check(resourceLines.Any(l=>l.Text=="SUBJETIVA DE MOMO")&&resourceLines.Any(l=>l.Text=="REGRESO A LA ESCENA")&&!resourceLines.Any(l=>l.Text=="Etiqueta heredada"),"Exportacion genera delimitadores del recurso desde su funcion");Check(BlockPresentation.Label(pendingBlock,cast)=="SUBJETIVA · MOMO","Etiqueta visual del recurso pertenece a interfaz");
Console.WriteLine($"RESULT: {checks} checks passed including resources");

var phoneBlock=new ScriptBlock{Kind=BlockKind.Dialogue,CharacterId="akane",Text="Texto de prueba",SpeakerCue="AKANE (O.S)",SourceLines=[new("Character","AKANE (O.S)"),new("Dialogue","Texto de prueba")]};
Check(DialoguePresentation.Label(phoneBlock,"AKANE")=="AKANE (O.S.)","Android reconoce O.S sin punto final en indicacion importada");
DialoguePresentation.SetMode(phoneBlock,VoiceMode.Phone);Check(DialoguePresentation.Label(phoneBlock,"AKANE")=="AKANE (TELÉFONO)"&&phoneBlock.SpeakerCue==null&&phoneBlock.SourceLines==null,"Cambiar modalidad elimina etiquetas heredadas para evitar exportar una voz anterior");
foreach(var voiceMode in Enum.GetValues<VoiceMode>()){DialoguePresentation.SetMode(phoneBlock,voiceMode);var label=DialoguePresentation.Label(phoneBlock,"AKANE");Check(voiceMode==VoiceMode.Spoken?label=="AKANE":label.Contains(ScriptText.ModeLabel(voiceMode)),"Modalidad visible: "+voiceMode);}
Console.WriteLine($"RESULT: {checks} checks passed including dialogue modes");

var inheritedVoice=new ScriptBlock{Kind=BlockKind.Dialogue,Mode=VoiceMode.Spoken,SpeakerCue="AKANE (V.O)",Text="Ensayo"};DialoguePresentation.SetSpeaker(inheritedVoice,"momo");Check(inheritedVoice.Mode==VoiceMode.VoiceOver&&inheritedVoice.CharacterId=="momo"&&inheritedVoice.SpeakerCue==null,"Cambiar personaje conserva modalidad importada y evita nombre anterior");Console.WriteLine($"RESULT: {checks} checks passed with speaker reassignment");

var incidentalProject=new ScriptProject();
var guard=new ScriptBlock{Kind=BlockKind.Dialogue,CharacterId="incidental:guardia-1",SpeakerCue="GUARDIA 1 (O.S.)",
    Mode=VoiceMode.OffScreen,Text="Adelante.",SourceLines=[new("Character","INDICACIÓN ANTERIOR"),new("Dialogue","Adelante.")]};
incidentalProject.Scenes[0].Blocks=[guard];
var restoredIncidental=ProjectCodec.Clone(incidentalProject);
Check(restoredIncidental.Characters.Count==0&&restoredIncidental.Scenes[0].Blocks[0].CharacterId==guard.CharacterId,
    "El incidental conserva su identidad en CGS sin ficha");
Check(ScriptText.Lines(restoredIncidental,[]).Single(l=>l.Style=="Character").Text=="GUARDIA 1 (O.S.)",
    "Word usa el rótulo del incidental e incluye una sola modalidad");
Check(BlockPresentation.Pending(incidentalProject,[]).Questions.Count==0,"Un incidental identificado no queda pendiente de ficha");
Check(ScriptStatistics.Calculate(incidentalProject,[]).Single().Name=="GUARDIA 1","Las estadísticas conservan el rótulo incidental");
DialoguePresentation.SetMode(guard,VoiceMode.Phone);
Check(guard.SpeakerCue=="GUARDIA 1"&&guard.SourceLines==null&&DialoguePresentation.DisplayCue(guard,"SIN ASIGNAR")=="GUARDIA 1 (TELÉFONO)",
    "Cambiar de modalidad conserva el rótulo incidental");
