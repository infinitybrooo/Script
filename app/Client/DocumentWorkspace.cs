using CheatGuys.Script.Core;
using System.Text.Json;
namespace InfinityScript.Client;
public sealed class DocumentWorkspace
{
 readonly string root;readonly object gate=new();readonly Stack<string> undo=new(),redo=new();
 public ScriptProject? Document {get;private set;} public bool Dirty {get;private set;} public string Status {get;private set;}="Guardado en este dispositivo";
 public DocumentWorkspace(string root){this.root=root;Directory.CreateDirectory(root);}
 public string PathFor(Guid id)=>Path.Combine(root,id+".cgs.json");
 public IEnumerable<(string Path,ScriptProject Document)> Documents(){foreach(var file in Directory.EnumerateFiles(root,"*.cgs.json").OrderByDescending(File.GetLastWriteTimeUtc)){ScriptProject? p=null;try{p=ProjectStore.Read(file);}catch(IOException){}catch(JsonException){}catch(InvalidDataException){}if(p!=null)yield return(file,p);}}
 public void Open(ScriptProject project){Flush();Document=ProjectCodec.Clone(project);undo.Clear();redo.Clear();Dirty=true;Flush();}
 public void Checkpoint(){if(Document==null)return;var json=ProjectCodec.Encode(Document);if(undo.Count==0||undo.Peek()!=json)undo.Push(json);redo.Clear();}
 public void Change(Action<ScriptProject> edit,bool checkpoint=true){if(Document==null)return;if(checkpoint)Checkpoint();edit(Document);Document.Revision++;Document.UpdatedAt=DateTimeOffset.UtcNow;Dirty=true;MarkPending();Status="Cambios en este dispositivo";}
 public void ReplaceRemote(ScriptProject project){var previous=Document;var dirty=Dirty;Document=ProjectCodec.Clone(project);Dirty=true;try{Flush();}catch{Document=previous;Dirty=dirty;throw;}undo.Clear();redo.Clear();}
 void MarkPending(){if(Document?.Identity?.ProjectId!=null){var marker=PathFor(Document.Id)+".pending";if(!File.Exists(marker))File.WriteAllText(marker,"local");}}
 public string[] DocumentPaths()=>Directory.GetFiles(root,"*.cgs.json");
 public ScriptProject? Read(Guid id)=>File.Exists(PathFor(id))?ProjectStore.Read(PathFor(id)):null;
 public bool Undo(){if(Document==null||undo.Count==0)return false;redo.Push(ProjectCodec.Encode(Document));Document=ProjectCodec.Decode(undo.Pop());Dirty=true;MarkPending();Flush();return true;}
 public bool Redo(){if(Document==null||redo.Count==0)return false;undo.Push(ProjectCodec.Encode(Document));Document=ProjectCodec.Decode(redo.Pop());Dirty=true;MarkPending();Flush();return true;}
 public void Flush(){lock(gate){if(Document==null||!Dirty&&File.Exists(PathFor(Document.Id)))return;ProjectStore.Save(PathFor(Document.Id),Document);Dirty=false;Status="Guardado en este dispositivo";}}
 public void RememberRemote(Guid id,RemoteDocument row)=>LocalStateFile.Write(PathFor(id)+".remote.json",row);
 public RemoteDocument? Remote(Guid id){var file=PathFor(id)+".remote.json";return LocalStateFile.Read<RemoteDocument>(file);}
 public static ScriptProject New(string title,IEnumerable<Character> cast)=>new(){Title=title.Trim(),Authors="",Characters=JsonSerializer.Deserialize<List<Character>>(JsonSerializer.Serialize(cast,ProjectCodec.Options),ProjectCodec.Options)??[]};
}
