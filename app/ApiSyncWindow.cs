using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;

public partial class MainWindow
{
    internal void ShowApiSync()
    {
        var window=new Window {Owner=this,Title="Sincronización del estudio",Width=780,Height=660,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(window);ExteriorUi.Apply(window);
        var body=new StackPanel {Margin=new Thickness(26)};window.Content=new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        void Render()
        {
            body.Children.Clear();ExteriorUi.Label(body,"Drive del estudio",28);ExteriorUi.Label(body,_apiNotice,14,true);
            ExteriorUi.Label(body,"Los cambios se guardan automáticamente en Drive. Los capítulos cerrados con pendientes también se reintentan mientras el programa está abierto; la cola se recupera al reiniciar. Los conflictos requieren revisión.",13,true);
            body.Children.Add(ExteriorUi.Button("Actualizar y reintentar pendientes",Symbol.ArrowClockwise24,async()=>{
                body.IsEnabled=false;try{foreach(var s in _sessions)if(!SaveSession(s))throw new IOException("Hay un guion con cambios locales sin guardar.");foreach(var s in _sessions.Where(s=>File.Exists(s.Path+".pending")&&!File.Exists(s.Path+".conflict")))if(!SaveProductionCopy(s))break;foreach(var d in Catalog.Read().SelectMany(p=>p.Documents))PendingDriveQueue.Retry(d.Location);await ProcessClosedDrive(true);await ReconcileApiProduction(wait:true);}catch(Exception ex){MessageBox.Show(window,ex.Message,"Sincronización");}finally{body.IsEnabled=true;Render();}
            },true));
            var docs=Catalog.Read().Where(p=>Production(p.ProjectId)?.Mode=="api").SelectMany(p=>p.Documents).ToList();
            var pending=docs.Where(d=>File.Exists(d.Location+".pending")||File.Exists(d.Location+".conflict")).ToList();
            var confirmed=docs.Count(d=>File.Exists(d.Location+".api.json")&&!File.Exists(d.Location+".pending")&&!File.Exists(d.Location+".conflict"));ExteriorUi.Label(body,$"{confirmed} con confirmación registrada · {pending.Count} por revisar",17);
            foreach(var doc in pending){var row=new StackPanel();ExteriorUi.Label(row,doc.Title,18);var conflict=File.Exists(doc.Location+".conflict");ExteriorUi.Label(row,conflict?"Conflicto: hay una versión distinta en Drive.":PendingDriveQueue.Read(doc.Location)?.Status??"Guardado local · pendiente de confirmar en Drive.",13,true);
                if(conflict)row.Children.Add(ExteriorUi.Button("Comparar y resolver",Symbol.Document24,async()=>{body.IsEnabled=false;try{await ResolveApiConflict(doc,window);}catch(Exception ex){MessageBox.Show(window,ex.Message,"No se cambió la versión confirmada");}finally{body.IsEnabled=true;Render();}}));body.Children.Add(ExteriorUi.Card(row));}
            if(pending.Count==0)ExteriorUi.Label(body,"No hay conflictos ni subidas pendientes en esta biblioteca.",14,true);
            ExteriorUi.Label(body,"Si estás sin conexión, conserva la copia local y vuelve a intentar cuando haya internet. Las versiones anteriores permanecen en Drive. La sesión del estudio dura ocho horas; una sesión caducada debe renovarse para publicar.",12,true);
        }
        Render();window.ShowDialog();if(HomeSurface.Visibility==Visibility.Visible)ShowStudioHome();
    }
    async Task ResolveApiConflict(CatalogDocument entry,Window owner,bool? verificationChoice=null)
    {
        var session=_sessions.SingleOrDefault(s=>s.Project.Id==entry.DocumentId);if(session!=null&&!SaveSession(session))throw new IOException("Guarda primero los cambios locales.");
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));var account=_apiAccountOverride??_identityAccount;
        var row=(await account.ApiDocuments(entry.ProjectId,timeout.Token)).Single(d=>d.Document_id==entry.DocumentId.ToString());
        var local=ProjectStore.Read(entry.Location);var localHash=CgsHash(entry.Location);var remote=await account.ApiDownload(row,"cgs",timeout.Token);var remoteDoc=ProjectCodec.Decode(System.Text.Encoding.UTF8.GetString(remote));
        if(remoteDoc.Id!=entry.DocumentId||remoteDoc.Identity?.ProjectId!=entry.ProjectId||Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(remote)).ToLowerInvariant()!=row.Hash)throw new IOException("La identidad o huella de Drive no coincide.");
        var choice=new Window {Owner=owner,Title="Resolver versiones",Width=640,Height=420,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(choice);ExteriorUi.Apply(choice);var panel=new StackPanel {Margin=new Thickness(26)};choice.Content=panel;
        ExteriorUi.Label(panel,entry.Title,24);ExteriorUi.Label(panel,"Elige la versión que continuará como guion principal. Antes se conservarán ambas copias en el respaldo local y el historial de Drive permanecerá intacto.",14,true);
        ExteriorUi.Label(panel,$"Este equipo: {local.Scenes.Count} escenas · revisión {local.Revision}\nDrive: {remoteDoc.Scenes.Count} escenas · revisión {remoteDoc.Revision} · {DateTimeOffset.FromUnixTimeSeconds(row.Updated_at).ToLocalTime():g}",15);
        var keepLocal=false;panel.Children.Add(ExteriorUi.Button("Publicar la versión de este equipo",Symbol.Cloud24,()=>{keepLocal=true;choice.DialogResult=true;},true));panel.Children.Add(ExteriorUi.Button("Continuar con la versión de Drive",Symbol.Document24,()=>choice.DialogResult=true));panel.Children.Add(ExteriorUi.Button("Decidir después",Symbol.Dismiss24,()=>choice.Close()));if(_verificationMode&&verificationChoice.HasValue)keepLocal=verificationChoice.Value;else if(choice.ShowDialog()!=true)return;
        if(CgsHash(entry.Location)!=localHash)throw new IOException("La copia local cambió durante la revisión. Vuelve a comparar.");
        var remoteWord=await account.ApiDownload(row,"word",timeout.Token);var backup=Path.Combine(Catalog.Root,"SyncBackups",entry.DocumentId.ToString(),DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(backup);File.Copy(entry.Location,Path.Combine(backup,"local.cgs.json"));AtomicBytes(Path.Combine(backup,"drive.cgs.json"),remote);AtomicBytes(Path.Combine(backup,"drive.docx"),remoteWord);var word=entry.Location[..^9]+".docx";if(File.Exists(word))File.Copy(word,Path.Combine(backup,"local.docx"));
        if(keepLocal){ScriptExport.Docx(local,local.Characters.Concat(Catalog.Project(entry.ProjectId).Characters).GroupBy(c=>c.Id).Select(g=>g.First()),word);var published=await account.PublishDocument(entry.ProjectId,entry.DocumentId,entry.Location,word,row.Hash,timeout.Token);AtomicBytes(entry.Location+".api.json",JsonSerializer.SerializeToUtf8Bytes(published));}
        else{AtomicBytes(entry.Location,remote);AtomicBytes(word,remoteWord);AtomicBytes(entry.Location+".api.json",JsonSerializer.SerializeToUtf8Bytes(row));if(session!=null){session.Project=remoteDoc;session.Dirty=false;session.ExternalConflict=false;session.DiskHash=LinkedProject.Fingerprint(entry.Location);session.Undo.Clear();session.Redo.Clear();session.Selected=null;session.SceneIndex=0;if(session==_session)RenderAll();}Catalog.Update(remoteDoc,entry.Location);}
        File.Delete(entry.Location+".pending");File.Delete(entry.Location+".conflict");Catalog.SetSyncState(entry.ProjectId,entry.DocumentId,"Confirmado en Drive por API");_apiNotice="Conflicto resuelto · ambas copias respaldadas";
    }
}
