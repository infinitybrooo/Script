using System.Net;
using System.Net.Http.Json;
using System.Text;
using CheatGuys.Script.Core;
using InfinityScript.Client;

static class DriveConflictTests
{
    public static async Task Run(Action<bool,string> check,string root)
    {
        var dir=Path.Combine(root,"drive-conflict");Directory.CreateDirectory(dir);var ws=new DocumentWorkspace(dir);var project=Guid.NewGuid();
        var backups=Path.Combine(root,"drive-conflict-backups");
        ScriptProject Make(){var d=DocumentWorkspace.New("Conflicto de ensayo",[]);d.Identity=new(){ProjectId=project,Category=ScriptCategory.Episode,Season=1,Episode="1"};d.Scenes[0].Blocks[0].Text="local";return d;}
        (string Path,ScriptProject Local,ScriptProject Remote) Setup(){
            var local=Make();var remote=ProjectCodec.Clone(local);remote.Scenes[0].Blocks[0].Text="drive";var path=ws.PathFor(local.Id);
            new LocalDocumentRepository().Save(path,local,null);
            File.WriteAllText(path+".pending","x");File.WriteAllText(path+".conflict","x");File.WriteAllText(path+".drive.json","{}");PendingDriveQueue.Track(path,local,"fixture");
            return(path,local,remote);
        }
        StudioClient Api(ScriptProject remote,List<(HttpMethod Method,string Path,string Body)> log){
            var text=ProjectCodec.Encode(remote);var bytes=Encoding.UTF8.GetBytes(text);
            var row=new RemoteDocument(project.ToString(),remote.Id.ToString(),StudioClient.Hash(text),remote.Title,1,"1");
            return new StudioClient(new ResponseHandler(r=>{
                var path=r.RequestUri!.AbsolutePath;log.Add((r.Method,path,r.Content?.ReadAsStringAsync().Result??""));
                if(r.Method==HttpMethod.Get&&path.EndsWith("/documents"))return new(HttpStatusCode.OK){Content=JsonContent.Create(new[]{row})};
                if(path.EndsWith("/cgs"))return new(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};
                if(path.EndsWith("/word"))return new(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};
                if(r.Method==HttpMethod.Post)return new(HttpStatusCode.OK){Content=JsonContent.Create(row with{Hash=new string('9',64)})};
                return new(HttpStatusCode.NotFound){Content=new StringContent("{}")};
            })){Session=new(new string('f',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+1000,new("fixture","Fixture","editor"))};
        }
        bool Clean(string path)=>!File.Exists(path+".pending")&&!File.Exists(path+".conflict")&&!File.Exists(path+".drive.json")&&PendingDriveQueue.Read(path)==null;

        var keep=Setup();var log=new List<(HttpMethod Method,string Path,string Body)>();var api=Api(keep.Remote,log);var resolver=new DriveConflictResolver(api,d=>d.Characters);
        var view=await resolver.Inspect(keep.Path);
        await resolver.Resolve(ws,keep.Path,view,keepLocal:true,backups);
        var folder=Directory.GetDirectories(Path.Combine(backups,keep.Local.Id.ToString())).Single();
        check(File.Exists(Path.Combine(folder,"local.cgs.json"))&&File.Exists(Path.Combine(folder,"drive.cgs.json"))&&File.ReadAllBytes(Path.Combine(folder,"drive.docx")).Length==3,"Resolving a Drive conflict backs up both versions first");
        check(log.Any(c=>c.Method==HttpMethod.Post&&c.Body.Contains(view.Row.Hash))&&ws.Remote(keep.Local.Id)?.Hash==new string('9',64)&&Clean(keep.Path),"Keeping this device publishes over the Drive revision it compared and clears the conflict");

        var take=Setup();log.Clear();api=Api(take.Remote,log);resolver=new DriveConflictResolver(api,d=>d.Characters);
        view=await resolver.Inspect(take.Path);await resolver.Resolve(ws,take.Path,view,keepLocal:false,backups);
        check(new LocalDocumentRepository().Read(take.Path).Project.Scenes[0].Blocks[0].Text=="drive"&&!log.Any(c=>c.Method==HttpMethod.Post)&&Clean(take.Path)&&ws.Remote(take.Local.Id)?.Hash==view.Row.Hash,"Continuing with Drive replaces the local copy without publishing");

        var moved=Setup();log.Clear();api=Api(moved.Remote,log);resolver=new DriveConflictResolver(api,d=>d.Characters);
        view=await resolver.Inspect(moved.Path);var edited=ProjectCodec.Clone(moved.Local);edited.Scenes[0].Blocks[0].Text="otra edición";new LocalDocumentRepository().Save(moved.Path,edited,view.LocalRevision);
        var refused=false;try{await resolver.Resolve(ws,moved.Path,view,keepLocal:true,backups);}catch(IOException){refused=true;}
        check(refused&&!log.Any(c=>c.Method==HttpMethod.Post)&&File.Exists(moved.Path+".conflict"),"A local edit during the comparison stops the resolution untouched");

        var inherited=Setup();log.Clear();File.Delete(PendingDriveQueue.StatePath(inherited.Path));PendingDriveQueue.Track(inherited.Path,inherited.Local,"author");api=Api(inherited.Remote,log);resolver=new DriveConflictResolver(api,d=>d.Characters);
        view=await resolver.Inspect(inherited.Path);
        async Task<bool> Blocked(string path,bool keepLocal){try{await resolver.Resolve(ws,path,view,keepLocal,backups);return false;}catch(DriveHoldException ex){return ex.Code=="account_changed"&&!log.Any(c=>c.Method==HttpMethod.Post)&&File.Exists(path+".conflict");}}
        check(await Blocked(inherited.Path,true)&&await Blocked(inherited.Path,false)&&new LocalDocumentRepository().Read(inherited.Path).Project.Scenes[0].Blocks[0].Text=="local","Another account can neither publish nor discard the author's pending version");

        var switched=Setup();log.Clear();api=Api(switched.Remote,log);resolver=new DriveConflictResolver(api,d=>{api.Session=api.Session! with{User=new("other","Otra","editor")};return d.Characters;});
        view=await resolver.Inspect(switched.Path);
        check(await Blocked(switched.Path,true),"Switching accounts while the resolution is prepared prevents publishing");

        var shared=Setup();log.Clear();File.WriteAllText(shared.Path+".live.json","{}");api=Api(shared.Remote,log);resolver=new DriveConflictResolver(api,d=>d.Characters);
        refused=false;try{await resolver.Inspect(shared.Path);}catch(IOException ex){refused=ex.Message.Contains("Compara");}
        check(refused&&DriveConflictResolver.NeedsComparison(shared.Path)&&log.Count==0,"A conflict in the shared room is resolved block by block, never by replacing Drive");

        var foreign=Setup();log.Clear();var other=ProjectCodec.Clone(foreign.Remote);other.Identity=new(){ProjectId=Guid.NewGuid(),Category=ScriptCategory.Episode,Season=1,Episode="1"};
        api=Api(other,log);resolver=new DriveConflictResolver(api,d=>d.Characters);
        refused=false;try{await resolver.Inspect(foreign.Path);}catch(IOException){refused=true;}
        check(refused&&File.Exists(foreign.Path+".conflict"),"A Drive copy of another production is never offered as a resolution");
    }
}
