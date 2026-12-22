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
        BuildSyncWindow().ShowDialog();
        if(HomeSurface.Visibility==Visibility.Visible)ShowStudioHome();
    }

    Window BuildSyncWindow()
    {
        var limits=new Dictionary<Guid,int>();
        var window=new Window {Owner=this,Title="Sincronización del estudio",Width=780,Height=660,WindowStartupLocation=WindowStartupLocation.CenterOwner};WindowTheme.Apply(window);ExteriorUi.Apply(window);
        var body=new StackPanel {Margin=new Thickness(26)};window.Content=new ScrollViewer {Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        void Render()
        {
            body.Children.Clear();
            var observed=DateTimeOffset.Now;
            var owner=_profile?.Sub;
            var projects=Catalog.Read().Where(p=>studioReadable.Contains(p.ProjectId)&&
                (p.StudioRegistered||Production(p.ProjectId)?.Mode=="api")).ToArray();
            ExteriorUi.Label(body,"Sincronización del estudio",26);
            ExteriorUi.Label(body,$"Estado local consultado a las {observed:HH:mm:ss} · {_apiNotice}",13,true);
            ExteriorUi.Label(body,"El último registro de Drive puede corresponder a una versión anterior. Los conflictos se revisan por separado.",13,true);
            var actions=new WrapPanel();
            body.Children.Add(actions);
            actions.Children.Add(ExteriorUi.Button("Actualizar vista",Symbol.ArrowClockwise24,Render));
            actions.Children.Add(ExteriorUi.Button("Sincronizar y reintentar",Symbol.ArrowClockwise24,async()=>{
                body.IsEnabled=false;
                try{
                    if(owner==null||owner!=_profile?.Sub||!StudioSessionValid())throw new IOException("Vuelve a iniciar sesión.");
                    foreach(var s in _sessions)if(!SaveSession(s))throw new IOException("Hay un guion con cambios locales sin guardar.");
                    foreach(var doc in projects.Where(p=>Production(p.ProjectId)?.Mode=="api").SelectMany(p=>p.Documents)){
                        var path=doc.Location;
                        if(!File.Exists(path+".pending")||File.Exists(path+".conflict"))continue;
                        if(PendingDriveQueue.Read(path)?.Owner is {} author&&author!=owner)continue;
                        var session=_sessions.FirstOrDefault(s=>s.Path==path);
                        if(session!=null){
                            if(_live.TryGetValue(doc.DocumentId,out var link)&&(link.Conflict||link.Rejection!=null))continue;
                            if(!SaveProductionCopy(session))break;
                        }else PendingDriveQueue.Retry(path);
                    }
                    await ProcessClosedDrive(true);
                    await ReconcileApiProduction(wait:true);
                }catch(Exception ex){StudioDialog.Show(window,ex.Message,"Sincronización");}
                finally{body.IsEnabled=true;Render();}
            },true));
            if(projects.Length==0)ExteriorUi.Label(body,"Sin producciones disponibles. Verifica la sesión y actualiza el catálogo.",14,true);
            foreach(var project in projects){
                ExteriorUi.Label(body,project.Name,20);
                ExteriorUi.Label(body,SyncDiagnostics.Catalog(project.RemoteDocumentCount,project.RemoteDownloadsPending,project),14,true);
                var rows=new List<(CatalogDocument Doc,SyncDiagnostics State)>();
                foreach(var doc in project.Documents){
                    var job=PendingDriveQueue.Read(doc.Location);
                    if(job?.Owner!=null&&job.Owner!=owner)continue;
                    var current=_sessions.FirstOrDefault(s=>s.Path==doc.Location);
                    var live=current!=null?_live.GetValueOrDefault(doc.DocumentId):null;
                    var studio=SyncDiagnostics.Collaboration(current!=null,live?.Ready==true&&live.Socket?.Connected==true,
                        live?.Pending!=null||live?.Bases.Count>0,live?.Conflict==true,live?.Rejection!=null);
                    var receipt=LocalStateFile.Read<ApiDocument>(doc.Location+".api.json");
                    if(receipt?.Project_id!=project.ProjectId.ToString()||receipt.Document_id!=doc.DocumentId.ToString())receipt=null;
                    rows.Add((doc,SyncDiagnostics.Inspect(doc.Location,current?.Dirty==true,studio,current?.DriveSave,
                        receipt?.Cgs_id,receipt?.Word_id,receipt?.Updated_at??0,job)));
                }
                var limit=limits.GetValueOrDefault(project.ProjectId,10);
                foreach(var (doc,state) in rows.OrderByDescending(r=>r.State.NeedsReview).Take(limit)){
                    var row=new StackPanel();
                    ExteriorUi.Label(row,doc.Title,17);
                    ExteriorUi.Label(row,state.Details(),14,true);
                    var buttons=new WrapPanel();
                    row.Children.Add(buttons);
                    if(state.Drive==DriveSync.Conflict)buttons.Children.Add(ExteriorUi.Button("Comparar con Drive",Symbol.Document24,async()=>{
                        body.IsEnabled=false;
                        try{if(owner!=null&&owner==_profile?.Sub&&CanShowStudioProject(project.ProjectId))await ResolveApiConflict(doc,window);}
                        catch(Exception ex){StudioDialog.Show(window,ex.Message,"No se cambió la versión confirmada");}
                        finally{body.IsEnabled=true;Render();}
                    }));
                    if(state.Studio==StudioSync.Conflict)buttons.Children.Add(ExteriorUi.Button("Comparar con el estudio",Symbol.Document24,()=>{
                        var session=_sessions.FirstOrDefault(s=>s.Path==doc.Location);
                        if(session==null||!CanShowStudioProject(project.ProjectId))return;
                        window.Close();SwitchSession(session);if(_session==session)ReviewNativeConflict(false);
                    }));
                    var report=state.Report(typeof(MainWindow).Assembly.GetName().Version!,observed,Guid.NewGuid());
                    buttons.Children.Add(ExteriorUi.Button("Copiar diagnóstico",Symbol.Copy24,()=>{
                        Clipboard.SetText(report);StudioDialog.Show(window,"Diagnóstico copiado sin datos del guion.","Sincronización");
                    }));
                    body.Children.Add(ExteriorUi.Card(row));
                }
                if(rows.Count>limit)body.Children.Add(ExteriorUi.Button($"Ver más guiones ({rows.Count-limit} restantes)",Symbol.Document24,()=>{
                    limits[project.ProjectId]=limit+10;
                    Render();
                }));
            }
        }
        Render();return window;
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
        if(keepLocal){ScriptExport.Docx(local,PublicationCast(local),word);var published=await account.PublishDocument(entry.ProjectId,entry.DocumentId,entry.Location,word,row.Hash,timeout.Token,expectedSub:PendingDriveQueue.Read(entry.Location)?.Owner);AtomicBytes(entry.Location+".api.json",JsonSerializer.SerializeToUtf8Bytes(published));}
        else{AtomicBytes(entry.Location,remote);AtomicBytes(word,remoteWord);AtomicBytes(entry.Location+".api.json",JsonSerializer.SerializeToUtf8Bytes(row));if(session!=null){session.Project=remoteDoc;session.Dirty=false;session.ExternalConflict=false;session.DiskHash=LinkedProject.Fingerprint(entry.Location);session.Undo.Clear();session.Redo.Clear();session.Selected=null;session.SceneIndex=0;if(session==_session)RenderAll();}Catalog.Update(remoteDoc,entry.Location);}
        File.Delete(entry.Location+".pending");File.Delete(entry.Location+".conflict");PendingDriveQueue.Complete(entry.Location);File.Delete(entry.Location+".drive.json");if(session!=null){session.DriveSave=null;DriveState(session);}Catalog.SetSyncState(entry.ProjectId,entry.DocumentId,"Confirmado en Drive por API");_apiNotice="Conflicto resuelto · ambas copias respaldadas";
    }
}
