using System.IO;
using System.IO.Compression;
using System.Net.Http;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 async Task VerifyAutomaticDrive(string endpoint,string folder)
 {
  var checks=new List<string>();Directory.CreateDirectory(folder);
  void Check(bool ok,string text){if(!ok)throw new IOException(text);checks.Add("PASS "+text);}
  async Task Until(Func<bool> condition){for(var n=0;n<500;n++){if(condition())return;await Task.Delay(50);}throw new IOException("Tiempo agotado esperando Drive");}
  try{
   var uri=new Uri(endpoint);if(!uri.IsLoopback)throw new IOException("Esta verificación solo admite localhost y datos técnicos.");
   var identity=Path.Combine(folder,"Identity");await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('a',64),DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds(),new("fixture","Technical tester","administrator"),false));
   var account=new StudioAccount(identity,testEndpoint:uri);_apiAccountOverride=account;_nativeAccountOverride=account;_productionConfigOverride=Path.Combine(folder,"no-production.json");_studioCatalog=new StudioCatalog(Path.Combine(folder,"Library"));
   var project=Guid.Parse((await account.Projects(CancellationToken.None)).Single().Id);Catalog.RegisterStudioProject(project,"Technical fixture",null,"fixture-root","Technical fixture","ready",[]);
   var row=(await account.ApiDocuments(project,CancellationToken.None)).Single();var bytes=await account.ApiDownload(row,"cgs",CancellationToken.None);var path=Path.Combine(folder,"technical.cgs.json");File.WriteAllBytes(path,bytes);LocalStateFile.Write(path+".api.json",row);var doc=ProjectStore.Read(path);path=Catalog.Import(project,doc,path,doc.Title,doc.Identity!.Category,doc.Identity.Season,doc.Identity.Episode);LocalStateFile.Write(path+".api.json",row);OpenProject(path);HideHome();await ConnectNativeScript();await Until(()=>_live[doc.Id].Ready);
   _project.Scenes[0].Blocks[0].Text="Technical native autosave verification "+Guid.NewGuid().ToString("N");Changed(true);var start=DriveState(_session).LastChange;
   while(!DriveState(_session).Due(DateTimeOffset.UtcNow))await Task.Delay(100);
   Check(DateTimeOffset.UtcNow-start>=TimeSpan.FromSeconds(5),"el guardado respeta la pausa de cinco segundos");await QueueDriveSave(_session);Check(!DriveState(_session).Pending&&DriveLabel(_session).Contains("Guardado en Drive"),"el editor nativo muestra la confirmación real y su hora: "+DriveLabel(_session));
   row=(await account.ApiDocuments(project,CancellationToken.None)).Single();bytes=await account.ApiDownload(row,"cgs",CancellationToken.None);var remote=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(bytes));Check(remote.Scenes[0].Blocks[0].Text==_project.Scenes[0].Blocks[0].Text&&!File.Exists(path+".pending"),"el texto descargado coincide y la cola local queda confirmada");
   using(var zip=new ZipArchive(new MemoryStream(await account.ApiDownload(row,"word",CancellationToken.None))))Check(zip.GetEntry("word/document.xml")!=null,"la pareja Word publicada por el cliente es un DOCX válido");
   UpdateLayout();CaptureWindow(Path.Combine(folder,"guardado-en-drive.png"));Check(SaveProductionCopy(_session),"cerrar confirma la pareja de producción antes de permitir la salida");
   var queued=_session;queued.Project.Scenes[0].Blocks[0].Text="Capítulo cerrado enviado por la cola · "+Guid.NewGuid().ToString("N");queued.Dirty=true;MarkDriveChanged(queued);CaptureLiveChanges(queued);SaveSession(queued);File.WriteAllText(queued.Path+".pending","fixture");PendingDriveQueue.Track(queued.Path,queued.Project,"fixture");var queuedText=queued.Project.Scenes[0].Blocks[0].Text;
   var scratch=new DocumentSession{Project=new(){Title="Otro guion activo · ensayo"},Path=Path.Combine(folder,"active.cgs.json"),Dirty=true};AttachSession(scratch);SaveSession(scratch);CloseSession(queued);
   Check(!_sessions.Contains(queued)&&File.Exists(queued.Path+".pending")&&PendingDriveQueue.Read(queued.Path)?.Owner=="fixture","cerrar la pestaña conserva la cola y sus bases sin cambiar el guion activo");
   await ProcessClosedDrive(true);row=(await account.ApiDocuments(project,CancellationToken.None)).Single();remote=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(await account.ApiDownload(row,"cgs",CancellationToken.None)));
   Check(remote.Scenes[0].Blocks[0].Text==queuedText&&!File.Exists(queued.Path+".pending")&&!File.Exists(PendingDriveQueue.StatePath(queued.Path)),"la cola nativa publica un capítulo cerrado y verifica el recibo completo");
   Check(_session==scratch&&scratch.Project.Title=="Otro guion activo · ensayo","publicar el capítulo cerrado no sustituye la pestaña activa");
   checks.Add("RESULT 8 native Drive checks passed (local workerd and mocked Google API)");
  }catch(Exception ex){checks.Add("FAILED "+ex.Message);}
  finally{driveTimer.Stop();foreach(var live in _live.Values)live.Socket?.Dispose();_live.Clear();foreach(var session in _sessions)session.Dirty=false;_apiAccountOverride=null;}
  File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
 }
}
