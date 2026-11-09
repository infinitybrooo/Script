using CheatGuys.Script.Core;
using InfinityScript.Client;

namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
    // true means the import was handled (or cancelled); false continues import-as-new.
    async Task<bool> ChooseWordChapter(ScriptProject imported)
    {
        var mode=await AskChoice("Integrar guion de Word","Cancelar",null,
            "Capítulo nuevo","Actualizar capítulo existente");
        if(mode=="Capítulo nuevo")return false;
        if(mode!="Actualizar capítulo existente")return true;
        if(!api.HasSession){await Account();if(!api.HasSession)return true;}
        var projects=await api.Projects();
        var choices=new List<(RemoteDocument Row,string Label)>();
        foreach(var project in projects.OrderBy(p=>p.Name))
            foreach(var row in (await api.Documents(project.Id)).OrderBy(r=>r.Season)
                .ThenBy(r=>int.TryParse(r.Episode,out var n)?n:int.MaxValue).ThenBy(r=>r.Episode))
                choices.Add((row,$"{project.Name} · T{row.Season:00} · Cap. {row.Episode} · {row.Title}"));
        if(choices.Count==0){await Notice("Sin capítulos","No hay capítulos del estudio disponibles para actualizar.","Aceptar");return true;}
        var choice=await AskChoice("¿Qué capítulo vas a actualizar?","Cancelar",null,choices.Select(c=>c.Label).ToArray());
        var index=choices.FindIndex(c=>c.Label==choice);if(index<0)return true;
        var destination=choices[index];
        if(!await OpenStudioDocument(destination.Row))return true;
        var id=Guid.Parse(destination.Row.Document_id);
        if(Doc.Id!=id||Doc.Identity?.ProjectId!=Guid.Parse(destination.Row.Project_id))
            throw new IOException("La identidad del capítulo no coincide. No se reemplazó.");
        await RefreshStudioAccess();
        if(!CanEdit)throw new IOException("Tu cuenta no tiene permisos para actualizar este capítulo.");
        for(var i=0;i<100&&live?.Ready!=true;i++)await Task.Delay(100);
        if(live?.Ready!=true)throw new IOException("No se pudo verificar la versión compartida. Vuelve a importar cuando tengas conexión.");
        await FlushLive();
        if(live.Conflict||live.Pending)throw new IOException("Resuelve primero los cambios compartidos pendientes del capítulo.");
        var before=ProjectCodec.Encode(Doc);
        if(!await Confirm("Actualizar capítulo",destination.Label+"\n\nSe reemplazará su contenido por el Word importado, conservando el identificador y una copia de recuperación.","Actualizar capítulo","Cancelar"))return true;
        if(Doc.Id!=id||ProjectCodec.Encode(Doc)!=before)throw new IOException("El capítulo cambió mientras confirmabas. Vuelve a importar para revisar su versión actual.");
        var folder=System.IO.Path.Combine(FileSystem.AppDataDirectory,"Recovery");Directory.CreateDirectory(folder);
        ProjectStore.Save(System.IO.Path.Combine(folder,DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()+"__"+id+"__"+Guid.NewGuid()+".cgs.json"),Doc);
        Changed(p=>WordChapterUpdate.Apply(p,imported));sceneIndex=0;selected=null;
        Flush();RenderEditor();
        if(await AutoPublish(true))await Notice("Capítulo actualizado","El editable y su Word quedaron guardados en el Drive del estudio con el mismo identificador.","Aceptar");
        else await Notice("Actualización pendiente",DriveLabel()+". La copia editable y su respaldo están conservados; vuelve a intentar Guardar en Drive.","Aceptar");
        return true;
    }
}
