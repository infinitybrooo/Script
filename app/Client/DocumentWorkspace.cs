using CheatGuys.Script.Core;
using System.Runtime.CompilerServices;
using System.Text.Json;
[assembly:InternalsVisibleTo("InfinityScript.Client.Tests")]
namespace InfinityScript.Client;
public sealed class DocumentWorkspace
{
 readonly string root;readonly object gate=new();readonly Stack<(ScriptProject State,long Version)> undo=new();readonly Stack<ScriptProject> redo=new();
 // version identifica el contenido actual; queued/superseded ordenan las escrituras diferidas.
 long version,written=-1,queued,superseded;Task writes=Task.CompletedTask;bool failedEdit;
 internal Action? BeforeWrite,DuringWrite;
 public ScriptProject? Document {get;private set;} public bool Dirty {get;private set;} public string Status {get;private set;}="Guardado en este dispositivo";
 public DocumentWorkspace(string root){this.root=root;Directory.CreateDirectory(root);}
 public string PathFor(Guid id)=>Path.Combine(root,id+".cgs.json");
 public IEnumerable<(string Path,ScriptProject Document)> Documents(){foreach(var file in Directory.EnumerateFiles(root,"*.cgs.json").OrderByDescending(File.GetLastWriteTimeUtc)){ScriptProject? p=null;try{p=ProjectStore.Read(file);}catch(IOException){}catch(JsonException){}catch(InvalidDataException){}if(p!=null)yield return(file,p);}}
 public void Open(ScriptProject project){Flush();Document=ProjectCodec.Clone(project);undo.Clear();redo.Clear();version++;Dirty=true;Flush();}
 public void Checkpoint(){if(Document==null)return;if(undo.Count==0||!Unchanged(undo.Peek()))undo.Push((ProjectSnapshot.Of(Document),version));failedEdit=false;redo.Clear();}
 // Una edición que falló pudo dejar el documento a medias sin cambiar de versión: solo entonces se compara entero.
 bool Unchanged((ScriptProject State,long Version) top)=>top.Version==version&&(!failedEdit||ProjectCodec.Encode(top.State)==ProjectCodec.Encode(Document!));
 public void Change(Action<ScriptProject> edit,bool checkpoint=true){if(Document==null)return;if(checkpoint)Checkpoint();try{edit(Document);}catch{failedEdit=true;throw;}version++;Document.Revision++;Document.UpdatedAt=DateTimeOffset.UtcNow;Dirty=true;MarkPending();Status="Cambios en este dispositivo";}
 public void ReplaceRemote(ScriptProject project){var previous=Document;var dirty=Dirty;Document=ProjectCodec.Clone(project);var before=version++;Dirty=true;try{Flush();}catch{Document=previous;Dirty=dirty;version=before;throw;}undo.Clear();redo.Clear();}
 // Copia para trabajar fuera del hilo que edita.
 public ScriptProject Snapshot()=>ProjectSnapshot.Of(Document!);
 // El resultado ya es una copia propia: se muestra al momento y SaveAsync lo escribe después.
 public void AcceptRemote(ScriptProject project){Document=project;version++;Dirty=true;Status="Cambios en este dispositivo";undo.Clear();redo.Clear();}
 // Como Open, pero valida y escribe fuera del hilo que edita.
 public async Task OpenAsync(ScriptProject project){
  Flush();
  if(Document?.Id==project.Id){Open(project);return;}
  var copy=await Task.Run(()=>{var clone=ProjectCodec.Clone(project);lock(gate)ProjectStore.Save(PathFor(clone.Id),clone);return clone;});
  Flush(); // lo que se editara en el anterior mientras tanto
  Document=copy;undo.Clear();redo.Clear();version++;written=version;failedEdit=false;MarkSaved();
 }
 void MarkPending(){if(Document?.Identity?.ProjectId!=null){var marker=PathFor(Document.Id)+".pending";if(!File.Exists(marker))File.WriteAllText(marker,"local");}}
 public string[] DocumentPaths()=>Directory.GetFiles(root,"*.cgs.json");
 public ScriptProject? Read(Guid id)=>File.Exists(PathFor(id))?ProjectStore.Read(PathFor(id)):null;
 public bool Undo(){if(Document==null||undo.Count==0)return false;redo.Push(ProjectSnapshot.Of(Document));Document=ProjectCodec.Clone(undo.Pop().State);version++;Dirty=true;MarkPending();Flush();return true;}
 public bool Redo(){if(Document==null||redo.Count==0)return false;undo.Push((ProjectSnapshot.Of(Document),version));Document=ProjectCodec.Clone(redo.Pop());version++;Dirty=true;MarkPending();Flush();return true;}
 // Al volver, el documento actual está en disco: espera la escritura diferida en curso y anula las que no empezaron.
 public void Flush(){lock(gate){if(Document!=null){var path=PathFor(Document.Id);var exists=File.Exists(path);if(Dirty||!exists){if(written!=version||!exists){ProjectStore.Save(path,Document);written=version;}MarkSaved();}}superseded=queued;}}
 void MarkSaved(){Dirty=false;Status="Guardado en este dispositivo";}
 // Se llama desde el mismo hilo que edita: copia allí y serializa y escribe fuera, en orden.
 // Devuelve false si no había nada que guardar. Flush nunca espera a la continuación de esta tarea.
 public async Task<bool> SaveAsync(){
  if(Document==null||!Dirty&&File.Exists(PathFor(Document.Id)))return false;
  var copy=ProjectSnapshot.Of(Document);var path=PathFor(copy.Id);var captured=version;var ticket=++queued;
  var write=writes.ContinueWith(_=>{BeforeWrite?.Invoke();lock(gate){if(ticket<=superseded)return;DuringWrite?.Invoke();ProjectStore.Save(path,copy);written=captured;}},CancellationToken.None,TaskContinuationOptions.DenyChildAttach,TaskScheduler.Default);
  writes=write;
  // El fallo de una copia que Flush ya sustituyó no deja nada pendiente.
  try{await write;}catch when(ticket<=superseded){}
  if(captured==version)MarkSaved();
  return true;
 }
 public void RememberRemote(Guid id,RemoteDocument row)=>LocalStateFile.Write(PathFor(id)+".remote.json",row);
 public RemoteDocument? Remote(Guid id){var file=PathFor(id)+".remote.json";return LocalStateFile.Read<RemoteDocument>(file);}
 public static ScriptProject New(string title,IEnumerable<Character> cast)=>new(){Title=title.Trim(),Authors="",Characters=JsonSerializer.Deserialize<List<Character>>(JsonSerializer.Serialize(cast,ProjectCodec.Options),ProjectCodec.Options)??[]};
}
