using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    async Task ShowDriveQueue()
    {
        if(!api.HasSession){await Account();return;}
        var session=api.Session!;
        var owner=session.User.Sub;
        var page=OutsidePage("Sincronización");
        var body=new VerticalStackLayout{Spacing=16,Padding=20};
        page.Body=Scroll(body);
        var limits=new Dictionary<Guid,int>();
        bool Current()=>api.HasSession&&ReferenceEquals(session,api.Session);
        void Render()
        {
            body.Clear();
            if(!Current()){body.Add(OutsideText("La sesión cambió. Vuelve a abrir Sincronización."));return;}
            var observed=DateTimeOffset.Now;
            body.Add(OutsideText("Estado por producción",24,false,true));
            body.Add(OutsideText($"Consulta local · {observed:HH:mm:ss}\nEl último registro de Drive puede corresponder a una versión anterior.",13,true));
            body.Add(OutsideButton("Actualizar vista",()=>{Render();return Task.CompletedTask;}));
            body.Add(OutsideButton("Sincronizar y reintentar",async()=>{
                body.IsEnabled=false;
                try{
                    if(!Current())return;
                    await RefreshStudioAccess();
                    if(!Current()||studioAccess?.Profile.Sub!=owner)return;
                    var allowed=studioAccess.Projects;
                    foreach(var path in workspace.DocumentPaths()){
                        var job=PendingDriveQueue.Read(path);
                        if(job==null||job.Owner!=null&&job.Owner!=owner||File.Exists(path+".conflict"))continue;
                        if(allowed.Any(p=>p.Id==job.ProjectId.ToString()))PendingDriveQueue.Retry(path);
                    }
                    if(workspace.Document?.Identity?.ProjectId is Guid id&&allowed.Any(p=>p.Id==id.ToString())){
                        var path=workspace.PathFor(Doc.Id);
                        var author=PendingDriveQueue.Read(path)?.Owner;
                        if((author==null||author==owner)&&!File.Exists(path+".conflict")&&live?.Conflict!=true&&live?.Rejection==null)
                            await AutoPublish(true);
                    }
                    if(Current())await ProcessClosedDrive(true);
                    foreach(var project in allowed){
                        if(!Current())break;
                        await SyncProduction(project);
                    }
                }finally{body.IsEnabled=true;Render();}
            },"cloud",true));
            if(studioAccess?.Profile.Sub!=owner||studioAccess.Projects.Count==0){
                body.Add(OutsideText("Sin producciones disponibles. Verifica la sesión y vuelve a sincronizar."));return;
            }
            var library=ProductionDocuments(owner);
            var casts=ProductionCast(owner).Read();
            var copies=new SyncInventory(workspace,owner);
            if(copies.NeedsRecovery)body.Add(OutsideText("Hay una copia que requiere recuperación local.",13,true));
            foreach(var project in studioAccess.Projects){
                if(!Guid.TryParse(project.Id,out var id))continue;
                var inventory=library.Read(id);
                body.Add(OutsideText(project.Name,20,false,true));
                body.Add(OutsideText(SyncDiagnostics.Catalog(inventory?.Documents.Count,inventory?.DownloadsPending==true,
                    casts.FirstOrDefault(c=>c.ProjectId==id)),14,true));
                var current=workspace.Document?.Identity?.ProjectId==id?workspace.Document.Id:(Guid?)null;
                var link=current!=null&&liveDocument==current?live:null;
                var shared=SyncDiagnostics.Collaboration(current!=null,link?.Ready==true,link?.Pending==true,link?.Conflict==true,link?.Rejection!=null);
                var rows=copies.Rows(id,library,inventory,current,workspace.Dirty,shared,
                    current is Guid key?driveStates.GetValueOrDefault(key):null).ToList();
                var limit=limits.GetValueOrDefault(id,10);
                foreach(var row in rows.OrderByDescending(r=>r.State.NeedsReview).Take(limit)){
                    var card=SyncCard(row.Title,row.State,observed);
                    if(row.Working&&row.State.NeedsReview)card.Add(OutsideButton("Abrir y revisar",async()=>{
                        if(!Current()||studioAccess?.Projects.Any(p=>p.Id==project.Id)!=true)return;
                        if(workspace.Document?.Id==row.Key){
                            if(workspace.Document.Identity?.ProjectId!=id)return;
                            RenderEditor();
                        }else{
                            var doc=workspace.Read(row.Key);
                            if(doc?.Identity?.ProjectId!=id||doc.Id!=row.Key||!await Open(doc,true))return;
                        }
                        await Navigation.PopToRootAsync();
                        if(liveDocument==row.Key&&live?.Conflict==true)await ReviewConflict();
                    }));
                    // A Drive conflict (not a live one) is settled by choosing a whole version, as on Windows.
                    if(File.Exists(workspace.PathFor(row.Key)+".conflict")&&!(liveDocument==row.Key&&live?.Conflict==true))
                        card.Add(OutsideButton("Resolver versiones",async()=>{
                            if(!Current()||studioAccess?.Projects.Any(p=>p.Id==project.Id)!=true)return;
                            if(DriveConflictResolver.NeedsComparison(workspace.PathFor(row.Key)))await CompareSharedConflict(row.Key,id);
                            else{await ResolveDriveConflict(row.Key);Render();}
                        },primary:true));
                    body.Add(OutsideCard(card));
                }
                if(rows.Count>limit)body.Add(OutsideButton($"Ver más guiones ({rows.Count-limit} restantes)",()=>{
                    limits[id]=limit+10;
                    Render();
                    return Task.CompletedTask;
                }));
            }
        }
        page.Appearing+=(_,_)=>{
            try{Render();}
            catch(Exception ex)when(ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException){
                body.Clear();
                body.Add(OutsideText("No se pudo leer la biblioteca. Conserva las copias locales y vuelve a abrir Sincronización."));
            }
        };
        await Navigation.PushAsync(page);
    }

    VerticalStackLayout SyncCard(string title,SyncDiagnostics state,DateTimeOffset observed)
    {
        var card=new VerticalStackLayout{Spacing=8};
        card.Add(OutsideText(title,17,false,true));
        card.Add(OutsideText(state.Details(),14,true));
        var report=state.Report(AppInfo.Version,observed,Guid.NewGuid());
        card.Add(OutsideButton("Copiar diagnóstico",async()=>{
            await Clipboard.Default.SetTextAsync(report);
            await Notice("Sincronización","Diagnóstico copiado sin datos del guion.","Aceptar");
        }));
        return card;
    }
}
