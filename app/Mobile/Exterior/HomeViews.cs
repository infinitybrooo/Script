using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text.Json;
using RemoteProject=InfinityScript.Client.StudioProject;

namespace InfinityScript.Mobile;

// Inicio abre la biblioteca de la última producción usada; sin producciones queda la portada.
internal sealed record HomeData(string Owner,string UserName,string? Picture,IReadOnlyList<RemoteProject> Projects,
    Func<RemoteProject,IReadOnlyList<RemoteDocument>> Documents,Func<RemoteProject,IReadOnlyDictionary<string,string>?> Stages);

public partial class WorkbenchPage
{
    List<RemoteProject>? homeProjects;string? homeProjectsOwner,homeNotice,homeShown;bool homeRefreshing;
    readonly Dictionary<string,Dictionary<string,string>> homeStages=[];
#if DEBUG || INFINITY_MAINTENANCE_QA
    HomeData? homeFixture;
#endif

    HomeData? CurrentHome()
    {
#if DEBUG || INFINITY_MAINTENANCE_QA
        if(homeFixture!=null)return homeFixture;
#endif
        if(!api.HasSession||api.Session is not {} session)return null;
        var owner=session.User.Sub;
        var projects=homeProjectsOwner==owner&&homeProjects!=null?homeProjects
            :ProductionCast(owner).Read().Where(p=>p.StudioRegistered).Select(p=>new RemoteProject(p.ProjectId.ToString(),p.Name,
                Preferences.Get("role:"+owner+":"+p.ProjectId,"reader"),p.CoverImageBase64,Drive_folder_id:p.DriveFolderId,Storage_state:p.StorageState)).ToList();
        return new(owner,profile?.DisplayName??session.User.DisplayName,SessionSafety.GooglePicture(profile?.Picture_url)?profile!.Picture_url:null,projects,
            p=>ProductionDocuments(owner).Read(Guid.Parse(p.Id))?.Documents.ToList()??[],p=>homeStages.GetValueOrDefault(p.Id));
    }

    void ExteriorHome()
    {
        homeWide=Width>=600;
        RenderHome();
        if(api.HasSession)_=RefreshHome();
    }

    RemoteProject? HomeProject(HomeData data)
    {
        var last=Preferences.Get("home-production:"+data.Owner,"");
        return data.Projects.FirstOrDefault(p=>p.Id==last)??data.Projects.FirstOrDefault();
    }

    void RenderHome()
    {
        foreach(var child in shell.Children.Where(child=>!ReferenceEquals(child,startupView)).ToArray())shell.Children.Remove(child);
        var data=CurrentHome();var project=data==null?null:HomeProject(data);
        if(data==null||project==null){homeShown=data==null?null:HomeSignature(data);ExteriorCover();return;}
        var owner=data.Owner;var documents=data.Documents(project);var stages=data.Stages(project);
        homeShown=HomeSignature(data);
        var key=owner+":"+project.Id;
        var header=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=10,Padding=new Thickness(16,4,8,4),MinimumHeightRequest=56};
        var mark=StudioKit.Box(new Image{Source="infinity_brand.png",WidthRequest=32,HeightRequest=32,Aspect=Aspect.AspectFit},"Surface","Surface",8,new Thickness(0));
        mark.WidthRequest=mark.HeightRequest=32;mark.VerticalOptions=LayoutOptions.Center;header.Add(mark);
        var brand=StudioKit.Text("Infinity",20,"Ink",600);brand.VerticalOptions=LayoutOptions.Center;header.Add(brand,1);
        var more=new ImageButton{AutomationId="ibs_more",Source="ui_more.png",WidthRequest=48,HeightRequest=48,Padding=12,BackgroundColor=Colors.Transparent};
        SemanticProperties.SetDescription(more,"Más opciones");more.Clicked+=async(_,_)=>await Run(()=>HomeMenu(key));header.Add(more,2);
        View face=data.Picture!=null?new Image{Source=data.Picture,Aspect=Aspect.AspectFill}:CenteredText(OutsideInitials(data.UserName).ToUpperInvariant(),14,"Ink");
        var avatar=StudioKit.Box(face,"Selected","Control",18,new Thickness(0));avatar.WidthRequest=avatar.HeightRequest=36;avatar.HorizontalOptions=avatar.VerticalOptions=LayoutOptions.Center;
        var account=StudioKit.Tap(new Grid{WidthRequest=48,HeightRequest=48,Children={avatar}},"Cuenta: "+data.UserName,()=>Run(Account));header.Add(account,3);
        Add(header,0);

        var screen=new LibraryScreen(documents,row=>OpenStudioDocument(row),key,project.Name)
        {
            Stages=stages,Cover=project.Cover_image_base64,Notice=homeNotice??HomeCatalogNotice(project,owner),
            ChooseProduction=data.Projects.Count<2?null:async()=>{
                var names=ChoiceLabels.Unique(data.Projects,p=>p.Name,p=>p.Id,"producción");
                var index=await AskChoiceIndex("Producción","Cancelar",null,names);if(index<0)return;
                Preferences.Set("home-production:"+owner,data.Projects[index].Id);if(route=="home")RenderHome();
            },
            People=()=>ProjectPeople(project),DeepSearch=()=>SeasonSearch(project),Refresh=()=>RefreshHome(project),
            Pending=PendingNotice(project.Id)
        };
        AddHomeBody(NightLibrary(screen));
    }

    static Label CenteredText(string text,double size,string token)
    {
        var label=StudioKit.Text(text,size,token,600);label.HorizontalTextAlignment=label.VerticalTextAlignment=TextAlignment.Center;return label;
    }

    void AddHomeBody(View content)
    {
        var host=new Grid{AutomationId=content.AutomationId==null?"ibs_home":null};host.Add(content);
        View body=content.AutomationId=="ibs_home"?content:host;
        if(homeWide){var layout=new Grid{ColumnDefinitions={new(new GridLength(98)),new(GridLength.Star)}};layout.Add(OutsideNavigation(true));layout.Add(body,1);Grid.SetRowSpan(layout,2);Add(layout,1);}
        else{Add(body,1);Add(OutsideNavigation(),2);}
    }

    string? HomeCatalogNotice(RemoteProject project,string owner)
    {
#if DEBUG || INFINITY_MAINTENANCE_QA
        if(homeFixture!=null)return null;
#endif
        var inventory=ProductionDocuments(owner).Read(Guid.Parse(project.Id));
        if(inventory==null)return project.Drive_folder_id==null?"Vinculación con Drive pendiente":"Catálogo por descargar";
        return inventory.DownloadsPending?"Descarga pendiente · se conservan tus copias":null;
    }

    // Solo se leen los guiones con cambios pendientes; el resto de la biblioteca no se deserializa.
    IEnumerable<ScriptProject> PendingDocuments()
    {
        foreach(var path in workspace.DocumentPaths().Where(p=>File.Exists(p+".pending")).OrderByDescending(File.GetLastWriteTimeUtc))
        {
            ScriptProject? document=null;
            try{document=ProjectStore.Read(path);}
            catch(Exception ex)when(ex is IOException or JsonException or InvalidDataException){}
            if(document!=null)yield return document;
        }
    }

    (string,Func<Task>)? PendingNotice(string projectId)
    {
#if DEBUG || INFINITY_MAINTENANCE_QA
        if(homeFixture!=null)return ("T1 · E04",()=>Task.CompletedTask);
#endif
        var pending=PendingDocuments().Where(d=>d.Identity?.ProjectId.ToString()==projectId).ToList();
        if(pending.Count==0)return null;
        var first=pending[0];var code=$"T{first.Season} · {(string.IsNullOrWhiteSpace(first.Episode)?first.Title:"E"+first.Episode)}";
        return (pending.Count==1?code:code+" y "+(pending.Count-1)+" más",ShowDriveQueue);
    }

    // Solo se vuelve a pintar Inicio si cambia algo visible, para no perder el desplazamiento.
    string HomeSignature(HomeData data)
    {
        var project=HomeProject(data);if(project==null)return "portada:"+(homeProjects!=null)+homeNotice;
        return string.Join("|",data.Projects.Select(p=>p.Id+p.Name))+"#"+project.Id+"#"+string.Join("|",data.Documents(project))+"#"
            +string.Join("|",data.Stages(project)?.OrderBy(p=>p.Key).Select(p=>p.Key+p.Value)??[])+"#"+homeNotice+HomeCatalogNotice(project,data.Owner)+PendingNotice(project.Id)?.Item1;
    }

    void RepaintHome(){if(route=="home"&&CurrentHome() is{} data&&HomeSignature(data)!=homeShown)RenderHome();}

    Task RefreshHome()=>RefreshHome(null);
    async Task RefreshHome(RemoteProject? chosen)
    {
        if(homeRefreshing||!api.HasSession||api.Session is not {} session)return;
#if DEBUG || INFINITY_MAINTENANCE_QA
        if(homeFixture!=null)return;
#endif
        homeRefreshing=true;var owner=session.User.Sub;
        bool Current()=>ReferenceEquals(api.Session,session);
        refreshVisibleProduction=RefreshHome;
        try{
            var projects=await api.Projects();if(!Current())return;
            foreach(var p in projects)Preferences.Set("role:"+owner+":"+p.Id,p.Effective_role??"reader");
            homeProjects=projects;homeProjectsOwner=owner;homeNotice=null;
            await SyncCharacterImages(projects);
            RepaintHome();
            var data=CurrentHome();var project=data==null?null:HomeProject(data);
            if(project!=null&&Current()){await SyncProduction(project);await LoadStages(project);RepaintHome();}
            await SyncAssignedProductions(projects.Where(p=>p.Id!=project?.Id),()=>{});
        }
        catch(StudioApiException ex)when(ex.Status is 401 or 403){homeNotice="Revisa la sesión y el acceso a esta producción.";RepaintHome();}
        catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or InvalidDataException or JsonException){
            if(Current()){homeNotice="Sin conexión con el estudio. Puedes abrir tus copias locales.";RepaintHome();}
        }
        finally{homeRefreshing=false;}
    }

    // Etapa de cada capítulo y observaciones asignadas a mí; los estudios antiguos no muestran ninguna.
    async Task LoadStages(RemoteProject project)
    {
        if(api.Session is not {} session)return;
        try{
            homeStages[project.Id]=(await WorkflowService.Production()).Where(c=>c.ProjectId==project.Id).ToDictionary(c=>c.DocumentId,c=>WorkflowState.LabelFor(c.Stage));
        }catch(Exception ex)when(ex is IOException or HttpRequestException){return;}
        try{
            var assigned=await api.Assignments(Guid.Parse(project.Id));var stages=homeStages[project.Id];
            foreach(var row in ProductionDocuments(session.User.Sub).Read(Guid.Parse(project.Id))?.Documents??[])
                if(Guid.TryParse(row.Document_id,out var doc)&&assigned.Count(doc)>0)stages[row.Document_id]=assigned.Label(stages.GetValueOrDefault(row.Document_id)??"Etapa por consultar",doc);
        }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException){}
    }

    // Lo que la maqueta no muestra en Inicio se conserva aquí.
    async Task HomeMenu(string key)
    {
        var recent=await Task.Run(()=>workspace.Documents().FirstOrDefault().Document);
        var entries=new List<(string Name,Func<Task> Run)>();
        if(recent!=null)entries.Add(($"Continuar escribiendo · T{recent.Season} · {recent.Episode} {recent.Title}",async()=>{await Open(recent,true);}));
        entries.Add(("Nuevo guion",NewDocument));
        entries.Add(("Abrir archivo",Import));
        entries.Add(("En este dispositivo",LocalLibrary));
        entries.Add(("Sincronización",ShowDriveQueue));
        entries.Add(("Tipo de guion: "+LibraryKinds[outsideKinds.GetValueOrDefault(key)],async()=>{await ChooseLibraryKind(key);if(route=="home")RenderHome();}));
        entries.Add(("Todas las producciones",StudioProjects));
        var index=await AskChoiceIndex("Más","Cerrar",null,entries.Select(e=>e.Name).ToArray());
        if(index>=0)await entries[index].Run();
    }
}
