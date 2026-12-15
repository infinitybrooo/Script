using CheatGuys.Script.Core;
using Character=CheatGuys.Script.Core.Character;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage {
 async Task CreateScriptCharacter(bool assign=false)
 {
  if(workspace.Document==null)return;
  var production=Doc.Identity?.ProjectId!=null;
  if(!(assign||!production?CanEdit:BaseCanEdit))return;
  var document=Doc.Id;
  var block=assign?Active?.Id:null;
  var full=await AskText(production?"Nuevo personaje de producción":"Nuevo personaje del guion","Nombre completo","Continuar","Cancelar",maxLength:150);
  if(string.IsNullOrWhiteSpace(full))return;
  var name=await AskText("Nombre en los diálogos","Nombre o indicación de personaje","Crear","Cancelar",initialValue:full.Trim().ToUpperInvariant(),maxLength:80);
  if(string.IsNullOrWhiteSpace(name)||workspace.Document?.Id!=document)return;
  var person=new Character{Id="local:"+Guid.NewGuid().ToString("N"),FullName=full.Trim(),Name=name.Trim().ToUpperInvariant()};
  if(production)await SaveDocumentCastCharacter(person);
  if(workspace.Document?.Id!=document||production&&block==null)return;
  if(!production)person=Doc.Characters.FirstOrDefault(c=>c.Name.Equals(person.Name,StringComparison.OrdinalIgnoreCase))??person;
  Changed(p=>{
   if(!production&&p.Characters.All(c=>c.Id!=person.Id))p.Characters.Add(person);
   if(block!=null&&p.Scenes.SelectMany(scene=>scene.Blocks).FirstOrDefault(item=>item.Id==block) is {} target)
    DialoguePresentation.SetSpeaker(target,person.Id);
  });
  Flush();RenderEditor();
 }
}
