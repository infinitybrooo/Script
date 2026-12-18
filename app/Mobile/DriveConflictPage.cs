using CheatGuys.Script.Core;
using InfinityScript.Client;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    // The conflict came from the shared room: open the chapter, let the room answer, and compare by blocks.
    async Task CompareSharedConflict(Guid key,Guid project)
    {
        if(workspace.Document?.Id!=key){
            var doc=workspace.Read(key);
            if(doc?.Identity?.ProjectId!=project||doc.Id!=key||!await Open(doc,true))return;
        }else RenderEditor();
        await Navigation.PopToRootAsync();
        await ConnectLive();
        for(var i=0;i<100&&live?.Ready!=true;i++)await Task.Delay(100);
        if(workspace.Document?.Id!=key)return;
        if(live?.Ready!=true||liveDocument!=key)throw new IOException("Sin conexión con la sala del estudio. Tu copia local se conserva; vuelve a intentarlo.");
        if(!live.Conflict&&live.Rejection==null)await FlushLive();
        if(workspace.Document?.Id!=key||live==null)return;
        if(live.Conflict||live.Rejection!=null){await ReviewConflict();return;}
        if(live.Pending)throw new IOException("Esperando la confirmación del estudio. Tu copia local se conserva.");
        // The room already matches this copy: nothing left to choose, only the Drive save.
        File.Delete(workspace.PathFor(key)+".conflict");PendingDriveQueue.Retry(workspace.PathFor(key));DriveState(Doc).Release();
        await Notice("Resolver versiones",await AutoPublish(true)?"Las versiones ya coinciden · guardado en Drive.":"Las versiones ya coinciden. El guardado en Drive se reintentará.","Aceptar");
    }

    // Drive revision changed under a pending local copy: compare, back up both, then let a person choose.
    async Task ResolveDriveConflict(Guid key)
    {
        var session=api.Session;if(session==null){await Account();return;}
        bool Current()=>ReferenceEquals(session,api.Session);
        var path=workspace.PathFor(key);
        if(workspace.Document?.Id==key)Flush();
        var resolver=new DriveConflictResolver(api,PublicationCast);
        DriveConflictView view;
        try{view=await resolver.Inspect(path);}
        catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){await Notice("Resolver versiones",ex.Message,"Aceptar");return;}
        if(!Current())return;
        var page=OutsidePage("Resolver versiones");
        var body=new VerticalStackLayout{Spacing=14,Padding=20};page.Body=Scroll(body);
        body.Add(OutsideText(view.Local.Title,22,false,true));
        body.Add(OutsideText("Elige la versión que continuará como guion principal. Antes se guardarán ambas copias en este dispositivo y el historial de Drive permanecerá intacto.",14,true));
        body.Add(OutsideText($"Este dispositivo: {view.Local.Scenes.Count} escenas · revisión {view.Local.Revision}\nDrive: {view.Remote.Scenes.Count} escenas · revisión {view.Remote.Revision} · {DateTimeOffset.FromUnixTimeSeconds(view.Row.Updated_at).ToLocalTime():g}",15));
        async Task Choose(bool keepLocal){
            if(!Current())throw new IOException("La cuenta cambió. Vuelve a abrir Sincronización.");
            await resolver.Resolve(workspace,path,view,keepLocal,Path.Combine(FileSystem.AppDataDirectory,"SyncBackups"));
            driveStates.Remove(key);
            if(workspace.Document?.Id==key&&!keepLocal&&workspace.Read(key) is {} reloaded)await Open(reloaded,true);
            await Navigation.PopAsync();
            await Notice("Resolver versiones","Conflicto resuelto · ambas copias respaldadas en este dispositivo.","Aceptar");
        }
        body.Add(OutsideButton("Publicar la versión de este dispositivo",()=>Choose(true),primary:true));
        body.Add(OutsideButton("Continuar con la versión de Drive",()=>Choose(false)));
        body.Add(OutsideButton("Decidir después",()=>Navigation.PopAsync()));
        await Navigation.PushAsync(page);
    }
}
