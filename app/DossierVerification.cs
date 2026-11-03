using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private void RunDossierChecks(string source,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        try
        {
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)));_project=DocxImporter.Import(source,_baseCharacters);_path=Path.Combine(folder,"CheatStart.cgs.json");AcquireInitialLock();_dirty=true;_selected=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Dialogue).Id;RenderAll();Check(SaveNow(),"copia del capítulo guardada antes de editar fichas");
            var akane=_characters.Single(c=>c.Id=="akane");var reference=akane.BibleProfile;var parsed=CharacterDossier.Parse(reference);
            Check(parsed["Personalidad"].StartsWith("Introvertida")&&parsed["Lenguaje corporal"].Contains("hombros"),"ficha obtiene personalidad y actuación de sus apartados literales");
            Check(CharacterDossier.Field(akane,"voice",1).Text==akane.VoiceT1,"voz T1 mantiene las reglas específicas de la fuente");
            Check(CharacterDossier.Field(akane,"voice",3).Origin.Contains("general"),"otra temporada no recibe automáticamente la regla T1");
            Check(CharacterDossier.Relations(akane,_characters).Any(r=>r.CharacterId=="reiko"),"relación documentada enlaza con la identidad de Reiko");
            Check(CharacterDossier.Scenes(_project,"akane").Sum(s=>s.Speeches)==303,"escenas de Akane contienen sus 303 parlamentos del capítulo");
            SetWorkspace("people");var panel=(CharacterPanel)PeopleHost.Content;panel.SelectPerson("akane");UpdateLayout();
            Check(panel.ActiveTab=="scene"&&!panel.IsEditing,"ficha abre en voz, personalidad y actuación sin formulario");CaptureWindow(Path.Combine(folder,"personajes-1440.png"));
            foreach(var width in new[]{960,1280}){Width=width;UpdateLayout();CaptureWindow(Path.Combine(folder,$"personajes-{width}.png"));Check(PeopleHost.ActualWidth<=ActualWidth,"ficha mantiene ancho disponible a "+width+" DIP");}
            Width=1440;UpdateLayout();panel.BeginSection("voice");var draft=panel.DraftInput!;Check(draft.Text==akane.VoiceT1,"edición de voz inicia con el texto que se consulta");draft.Text="Criterio de trabajo de ensayo: voz serena. No es canon.";panel.PendingDecision=()=>PendingChoice.Cancel;panel.SelectPerson("rika");Check(panel.ActiveId=="akane"&&panel.IsEditing,"cancelar navegación conserva ficha y borrador");CaptureWindow(Path.Combine(folder,"editar-voz.png"));
            Check(panel.SaveDraft(),"guardar apartado no requiere editar todos los datos");
            var saved=ProjectStore.Read(_path).Characters.Single(c=>c.Id=="akane");Check(saved.ProfileFields["voice"].Contains("voz serena")&&saved.BibleProfile==reference&&saved.VoiceT1==akane.VoiceT1,"voz de trabajo se guarda sin alterar Biblia ni regla incorporada");
            Check(!_library.Any(c=>c.Id=="akane"&&c.ProfileFields.ContainsKey("voice")),"guardar en este guion no modifica la biblioteca");
            panel.RestoreView("relationships",0);UpdateLayout();CaptureWindow(Path.Combine(folder,"relaciones.png"));SetWorkspace("script");SetWorkspace("people");panel=(CharacterPanel)PeopleHost.Content;Check(panel.ActiveId=="akane"&&panel.ActiveTab=="relationships","volver a personajes conserva la ficha y el apartado consultados");
            panel.RestoreView("scenes",0);UpdateLayout();CaptureWindow(Path.Combine(folder,"escenas-personaje.png"));panel.RestoreView("scene",0);
            panel.BeginSection("personality");panel.DraftInput!.Text="Ensayo que se descartará.";panel.PendingDecision=()=>PendingChoice.Discard;panel.SelectPerson("rika");Check(panel.ActiveId=="rika"&&!panel.IsEditing&&!ProjectStore.Read(_path).Characters.Single(c=>c.Id=="akane").ProfileFields.ContainsKey("personality"),"descartar un apartado no escribe datos en el proyecto");
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716,"editar fichas no cambia conteos ni texto del guion");
            var restored=System.Text.Json.JsonSerializer.Deserialize<Character>(System.Text.Json.JsonSerializer.Serialize(saved))!;restored.ProfileFields.Remove("voice");SaveCharacter(restored,false);Check(CharacterDossier.Field(_characters.Single(c=>c.Id=="akane"),"voice",1).Text==akane.VoiceT1,"quitar versión de trabajo recupera la voz de referencia");
            panel=CreateCharacterPanel();PeopleHost.Content=panel;panel.SelectPerson("akane");UpdateLayout();CaptureWindow(Path.Combine(folder,"personajes.png"));
            panel.BeginSection("visual");UpdateLayout();CaptureWindow(Path.Combine(folder,"imagen-color.png"));Check(panel.CanLeave(),"abrir imagen y color sin cambios no bloquea navegación");
            SetWorkspace("script");_contextOpen=true;ApplyPanelLayout();RenderAll();UpdateLayout();Check(ContextTraits.Text.Contains("Introvertida"),"contexto junto al guion muestra personalidad del personaje activo");CaptureWindow(Path.Combine(folder,"escritura-contexto.png"));
            Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)))==hash,"Word original idéntico tras consultar y editar fichas");
            checks.Add($"RESULT: {checks.Count} dossier checks passed. Canon source unchanged; no real cloud sync tested.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"dossier-checks.txt"),checks);foreach(var session in _sessions)session.Dirty=false;
    }
}
