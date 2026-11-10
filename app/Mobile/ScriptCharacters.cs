using CheatGuys.Script.Core;
using Character=CheatGuys.Script.Core.Character;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage {
 async Task CreateScriptCharacter(bool assign=false){if(!CanEdit||workspace.Document==null)return;var block=assign?Active:null;var full=await AskText("Nuevo personaje del guion","Nombre completo","Continuar","Cancelar",maxLength:150);if(string.IsNullOrWhiteSpace(full))return;var name=await AskText("Nombre en los diálogos","Nombre o indicación de personaje","Crear","Cancelar",initialValue:full.Trim().ToUpperInvariant(),maxLength:80);if(string.IsNullOrWhiteSpace(name))return;
 var existing=Doc.Characters.FirstOrDefault(c=>c.Name.Equals(name.Trim(),StringComparison.OrdinalIgnoreCase));var person=existing??new Character{Id="local:"+Guid.NewGuid().ToString("N"),FullName=full.Trim(),Name=name.Trim().ToUpperInvariant()};
 Changed(p=>{if(existing==null)p.Characters.Add(person);if(block!=null){DialoguePresentation.SetSpeaker(block,person.Id);}});Flush();RenderEditor();
 }
}
