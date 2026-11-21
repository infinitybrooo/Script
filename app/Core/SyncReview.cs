using System.Text.Json;
namespace CheatGuys.Script.Core;

// These are server operation outcomes, not transport failures. Only an explicit
// concurrency rejection is a conflict that the author must resolve.
public static class SyncOutcome
{
 public static bool IsConflict(string? status)=>status is "conflict";
 public static string Rejection(string? status)=>status=="forbidden"?"Tu permiso no permite enviar estos cambios. La copia local se conserva.":"El servidor rechazó la operación. Revisa el formato o actualiza la aplicación; tu copia local se conserva.";
}
public sealed record SavedCheckpoint(string Content,DriveSaveReceipt Receipt);
public static class DriveCheckpointStore
{
 public static bool Restore(string path,ScriptProject doc,DriveSaveState state)
 {
  var saved=LocalStateFile.Read<SavedCheckpoint>(path);
  if(saved==null||saved.Content!=DriveSaveState.Content(doc)||!Valid(saved.Receipt))return false;
  state.Confirm(state.Current,DateTimeOffset.FromUnixTimeSeconds(saved.Receipt.At));return true;
 }
 public static void Confirm(string path,ScriptProject snapshot,DriveSaveState state,string signature,DriveSaveReceipt receipt)
 {
  if(!Valid(receipt))throw new InvalidDataException("El servidor no devolvió un recibo válido de guardado.");
  LocalStateFile.Write(path,new SavedCheckpoint(DriveSaveState.Content(snapshot),receipt));
  state.Confirm(signature,DateTimeOffset.FromUnixTimeSeconds(receipt.At));
 }
 static bool Valid(DriveSaveReceipt? receipt)=>receipt!=null&&receipt.At>0&&receipt.At<=253402300799&&Hex(receipt.Hash)&&Hex(receipt.Fingerprint);
 static bool Hex(string? value)=>value?.Length==64&&value.All(c=>c is >= '0' and <= '9' or >= 'a' and <= 'f');
}
public sealed record SyncDifference(string Key,string Label,string Local,string Shared,string? Base=null);
public sealed record SyncReview(string LocalFingerprint,string RemoteFingerprint,IReadOnlyList<SyncDifference> Differences)
{
 public static SyncReview Create(ScriptProject local,Dictionary<string,string> remote,Dictionary<string,string>? baseline=null)
 {
  var current=SharedScript.Elements(local,remote.ContainsKey("characters"));var active=SharedScript.Elements(SharedScript.Apply(local,remote),remote.ContainsKey("characters"));
  var rows=current.Keys.Union(active.Keys).Where(k=>!Equal(current.GetValueOrDefault(k),active.GetValueOrDefault(k)))
   .Select(k=>new SyncDifference(k,k=="layout"?"Orden y estructura de escenas":k=="metadata"?"Título y datos del capítulo":k=="characters"?"Catálogo de personajes":Label(local,k),Display(current.GetValueOrDefault(k),local,current),Display(active.GetValueOrDefault(k),local,active),baseline!=null&&baseline.TryGetValue(k,out var original)?Display(original,local,current):null)).ToArray();
  return new(SharedScript.Fingerprint(current),SharedScript.Fingerprint(remote),rows);
 }
 public bool IsCurrent(ScriptProject local,Dictionary<string,string> remote)=>LocalFingerprint==SharedScript.Fingerprint(SharedScript.Elements(local,remote.ContainsKey("characters")))&&RemoteFingerprint==SharedScript.Fingerprint(remote);
 public static bool Equal(string? a,string? b){if(a==b)return true;if(a==null||b==null)return false;try{using var x=JsonDocument.Parse(a);using var y=JsonDocument.Parse(b);return JsonElement.DeepEquals(x.RootElement,y.RootElement);}catch(JsonException){return false;}}
 static string Label(ScriptProject doc,string key){for(var i=0;i<doc.Scenes.Count;i++){var scene=doc.Scenes[i];if(key=="scene:"+scene.Id)return $"Escena {i+1:00} · encabezado";var block=scene.Blocks.FindIndex(b=>key=="block:"+b.Id);if(block>=0)return $"Escena {i+1:00} · bloque {block+1:00}";}return "Elemento añadido en la versión compartida";}
 static string Display(string? raw,ScriptProject doc,Dictionary<string,string> values){
  if(raw==null)return "No está en esta versión";
  try{using var json=JsonDocument.Parse(raw);var root=json.RootElement;
   if(root.ValueKind==JsonValueKind.Array&&root.EnumerateArray().All(x=>x.TryGetProperty("Name",out _)))
    return string.Join("\n",root.EnumerateArray().Select(c=>$"{c.GetProperty("Name").GetString()} · {c.GetProperty("Id").GetString()}\n{c.GetRawText()}"));
   if(root.ValueKind==JsonValueKind.Array)return string.Join("\n",root.EnumerateArray().Select((scene,i)=>{var key="scene:"+scene.GetProperty("Id").GetGuid();using var heading=JsonDocument.Parse(values[key]);return $"{i+1:00}. {heading.RootElement.GetProperty("Heading").GetString()} · {scene.GetProperty("Blocks").GetArrayLength()} bloques";}));
   if(root.ValueKind==JsonValueKind.Object){var labels=new Dictionary<string,string>{{"Kind","Tipo"},{"CharacterId","Personaje"},{"Mode","Modalidad"},{"Parenthetical","Acotación"},{"Text","Texto"},{"Cue","Indicación"},{"SpeakerCue","Nombre de diálogo"},{"ExportStyle","Estilo de salida"},{"SourceLines","Origen"},{"Heading","Encabezado"},{"SourceHeading","Encabezado original"},{"DisplayNumber","Numeración visible"},{"VisualHeader","Encabezado visual"},{"VisualEnd","Cierre visual"},{"VisualLabel","Etiqueta visible"},{"Title","Título"},{"Authors","Autores"},{"Season","Temporada"},{"Episode","Capítulo"},{"SceneNumberOffset","Inicio de numeración"}};
    var translations=new Dictionary<string,string>{{"Action","Acción"},{"Dialogue","Diálogo"},{"Spoken","Presencial"},{"VoiceOver","V.O."},{"OffScreen","O.S."},{"Phone","Teléfono"},{"Thought","Pensamiento"},{"Song","Canto"},{"Written","Mensaje escrito"},{"Parenthetical","Acotación"},{"Transition","Transición"},{"SubjectiveStart","Subjetivo"},{"SubjectiveEnd","Fin de subjetivo"}};
    return string.Join("\n",root.EnumerateObject().Where(p=>p.Name!="Id"&&p.Value.ValueKind!=JsonValueKind.Null&&!(p.Value.ValueKind==JsonValueKind.String&&string.IsNullOrEmpty(p.Value.GetString()))&&!(p.Name=="Mode"&&root.TryGetProperty("Kind",out var kind)&&kind.GetString()!="Dialogue")&&p.Name!="SourceLines").Select(p=>{var text=p.Value.ValueKind==JsonValueKind.String?p.Value.GetString()??"":p.Value.GetRawText();if(p.Name=="CharacterId")text=doc.Characters.FirstOrDefault(c=>c.Id==text)?.FullName??text;return labels.GetValueOrDefault(p.Name,p.Name)+": "+translations.GetValueOrDefault(text,text);}));
   }
  }catch(Exception ex)when(ex is JsonException or KeyNotFoundException or InvalidOperationException){}return raw;
 }

}
public static class SaveStatusPresentation
{
 public static string Describe(bool localDirty,bool connected,bool sharedPending,bool conflict,DriveSaveState drive)
 {
  var local=localDirty?"Local: guardando…":"Local: guardado";
  var shared=conflict?"Estudio: conflicto por revisar":!connected?"Estudio: sin conexión":sharedPending?"Estudio: confirmación pendiente":"Estudio: confirmado";
  return local+" · "+shared+"\n"+drive.Label;
 }
}
