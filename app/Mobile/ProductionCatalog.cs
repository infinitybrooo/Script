using System.Text.Json;
using Microsoft.Maui.Layouts;
using CheatGuys.Script.Core;
using InfinityScript.Client;
using RemoteProject=InfinityScript.Client.StudioProject;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    readonly SemaphoreSlim productionCatalogSync=new(1);
    Func<Task>? refreshVisibleProduction;
    string ProductionRoot(string owner)=>System.IO.Path.Combine(FileSystem.AppDataDirectory,"Production",StudioClient.Hash(owner));
    StudioCatalog ProductionCast(string owner)=>new(System.IO.Path.Combine(ProductionRoot(owner),"Cast"));
    ProductionLibraryCache ProductionDocuments(string owner)=>new(System.IO.Path.Combine(ProductionRoot(owner),"Library"));

    string CatalogStatus(RemoteProject project,string owner)
    {
        var inventory=ProductionDocuments(owner).Read(Guid.Parse(project.Id));
        var cast=ProductionCast(owner).Read().FirstOrDefault(p=>p.ProjectId.ToString()==project.Id);
        var scripts=project.Drive_folder_id==null?"Vinculación con Drive pendiente":inventory==null?"Catálogo por descargar":inventory.Documents.Count==0?"Producción vacía":$"{inventory.Documents.Count} guiones";
        if(inventory?.DownloadsPending==true)scripts+=" · descarga pendiente";
        return cast?.RemoteCharactersLoaded==true?$"{scripts} · {cast.Characters.Count(CharacterHierarchy.HasDossier)} personajes":scripts;
    }

    async Task SyncProduction(RemoteProject project)
    {
        var session=api.Session;
        if(session==null)return;
        var id=Guid.Parse(project.Id);
        await productionCatalogSync.WaitAsync();
        try{
            if(!ReferenceEquals(api.Session,session))return;
            using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(3));
            // Leer, comprobar y guardar la producción entera no puede ocupar la pantalla.
            await Task.Run(async()=>{
                var cast=ProductionCast(session.User.Sub);
                cast.RegisterStudioProject(id,project.Name,null,project.Drive_folder_id,null,project.Storage_state,[]);
                if(project.Drive_folder_id!=null)
                    await ProductionDocuments(session.User.Sub).Refresh(id,api,timeout.Token);
                try{
                    await ProjectCastSync.Pull(cast,id,after=>api.ListProjectCharacters(id,after,timeout.Token),
                        key=>api.ReadProjectCharacter(id,key,timeout.Token),()=>ReferenceEquals(api.Session,session));
                }catch(StudioApiException ex)when(ex.Status==404){}
            });
        }finally{productionCatalogSync.Release();}
    }

    async Task SyncAssignedProductions(IEnumerable<RemoteProject> projects,Action afterSync)
    {
        var session=api.Session;
        foreach(var project in projects){
            if(!ReferenceEquals(api.Session,session))return;
            try{await SyncProduction(project);}
            catch(Exception ex)when(ex is IOException or OperationCanceledException or HttpRequestException or InvalidDataException or JsonException){}
            afterSync();
        }
    }

    async Task ProjectPeople(RemoteProject remote)
    {
        var session=api.Session??throw new IOException("Inicia sesión para consultar el catálogo.");
        var id=Guid.Parse(remote.Id);
        var cache=ProductionCast(session.User.Sub);
        var page=OutsidePage("Personajes · "+remote.Name);
        var root=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)},Padding=20,RowSpacing=10};
        var actions=new FlexLayout{Direction=FlexDirection.Row,Wrap=FlexWrap.Wrap,AlignItems=FlexAlignItems.Start};
        var list=OutsideRows([]);
        root.Add(actions);root.Add(list,0,1);page.Body=root;
        var canWrite=remote.Effective_role is "administrator" or "editor";
        void Render(){
            if(!ReferenceEquals(api.Session,session)){list.ItemsSource=null;return;}
            var p=cache.Read().SingleOrDefault(p=>p.ProjectId==id);
            list.ItemsSource=(p?.Characters??[]).Concat(p?.CharacterDrafts.Values.Select(d=>d.Profile)??[])
                .DistinctBy(c=>c.Id).Where(CharacterHierarchy.HasDossier).OrderBy(c=>CharacterHierarchy.Type(c).Order).ThenBy(c=>c.FullName).Select(c=>new OutsideRow(
                c.FullName,CharacterHierarchy.Type(c).Name+(p!.CharacterDrafts.ContainsKey(c.Id)?" · Borrador conservado":""),OutsideInitials(c.Name),
                ()=>EditProjectPerson(remote,c.Id,canWrite),ReferenceImage:c.ReferenceImageBase64)).ToList();
        }
        async Task Load(){try{await SyncProduction(remote);}finally{Render();}}
        actions.Add(OutsideButton("Actualizar",Load,"redo"));
        if(canWrite)actions.Add(OutsideButton("Crear ficha",()=>EditProjectPerson(remote,null,true),"plus"));
        foreach(var action in actions.Children.OfType<View>())action.Margin=new Thickness(0,0,8,8);
        page.Appearing+=(_,_)=>{Render();refreshVisibleProduction=Load;};
        page.Disappearing+=(_,_)=>{if(refreshVisibleProduction==Load)refreshVisibleProduction=null;};
        await Navigation.PushAsync(page);
        await Load();
    }

    async Task EditProjectPerson(RemoteProject remote,string? characterId,bool canWrite)
    {
        var session=api.Session??throw new IOException("Inicia sesión para consultar el catálogo.");
        var id=Guid.Parse(remote.Id);
        var cache=ProductionCast(session.User.Sub);
        var project=cache.Project(id);
        var archived=characterId==null?null:project.ArchivedCharacters.GetValueOrDefault(characterId);
        if(archived!=null)canWrite=false;
        var current=project.Characters.FirstOrDefault(c=>c.Id==characterId)??archived;
        if(current!=null&&!CharacterHierarchy.HasDossier(current))return;
        var draft=characterId==null?null:project.CharacterDrafts.GetValueOrDefault(characterId);
        var basis=current==null?0:project.CharacterRevisions.GetValueOrDefault(current.Id);
        var useDraft=false;
        if(draft!=null){
            var chosen=await AskChoice("Hay un borrador conservado","Cancelar",null,"Ver ficha del estudio","Abrir borrador");
            if(chosen=="Cancelar")return;
            useDraft=chosen=="Abrir borrador";
        }
        var person=useDraft?draft!.Profile:current??new Character{Id=characterId??"local:"+Guid.NewGuid().ToString("N")};
        if(useDraft&&canWrite&&draft!.ExpectedRevision!=basis){
            var choice=await AskChoice("La ficha del estudio cambió","Cancelar",null,"Revisar borrador sin guardar","Editar borrador sobre la revisión "+basis);
            if(choice=="Cancelar")return;
            canWrite&=choice.StartsWith("Editar borrador",StringComparison.Ordinal);
        }
        person=JsonSerializer.Deserialize<Character>(JsonSerializer.Serialize(person,ProjectCodec.Options),ProjectCodec.Options)!;
        var page=OutsidePage("Ficha de producción");
        var body=new VerticalStackLayout{Spacing=10,Padding=20};
        body.Add(OutsideText(archived==null?person.Id:$"{person.Id} · Ficha archivada",12,true));
        var name=new Entry{Text=person.Name,MaxLength=100,IsReadOnly=!canWrite};
        var full=new Entry{Text=person.FullName,MaxLength=250,IsReadOnly=!canWrite};
        Editor Field(string label,string initial){
            body.Add(OutsideText(label,14));
            var input=new Editor{Text=initial,AutoSize=EditorAutoSizeOption.TextChanges,IsReadOnly=!canWrite};
            body.Add(input);return input;
        }
        body.Add(OutsideText("Nombre de diálogo",14));body.Add(name);
        body.Add(OutsideText("Nombre completo",14));body.Add(full);
        var voice=Field("Voz de referencia",person.VoiceT1);
        var working=Field("Perfil de trabajo",person.WorkingProfile);
        var bible=Field("Perfil de referencia",person.BibleProfile);
        var source=Field("Fuente",person.SourceUrl);
        var notes=Field("Notas de producción",person.Notes);
        var color=new Entry{Text=person.AccentColor,MaxLength=7,IsReadOnly=!canWrite};
        body.Add(OutsideText("Color de diálogo",14));body.Add(color);
        var image=new Image{HeightRequest=160,IsVisible=false};
        void ShowImage(){
            image.IsVisible=person.ReferenceImageBase64!=null;
            var screen=DeviceDisplay.Current.MainDisplayInfo;
            StudioImages.Show(image,person.ReferenceImageBase64,screen.Width/screen.Density,160);
        }
        body.Add(image);ShowImage();
        if(canWrite){
            body.Add(OutsideButton("Cambiar imagen",async()=>{var photo=await PickCharacterReference();if(photo!=null){person.ReferenceImageBase64=photo;ShowImage();}}));
            body.Add(OutsideButton("Quitar imagen",()=>{person.ReferenceImageBase64=null;ShowImage();return Task.CompletedTask;}));
        }
        var custom=new VerticalStackLayout{Spacing=8};
        body.Add(custom);
        var editors=new Dictionary<string,Editor>();
        void CustomField(string key,string value){
            var editor=new Editor{Text=value,IsReadOnly=!canWrite,AutoSize=EditorAutoSizeOption.TextChanges};
            custom.Add(OutsideText(key switch{"aliases"=>"Alias (lista JSON)","hierarchy"=>"Tipo de personaje",_=>CharacterDossier.Field(person,key,1,true).Title},14));custom.Add(editor);
            editors.Add(key,editor);
        }
        foreach(var field in person.ProfileFields.OrderBy(f=>f.Key))CustomField(field.Key,field.Value);
        if(canWrite){
            if(!editors.ContainsKey("aliases"))CustomField("aliases","");
            foreach(var key in new[]{"hierarchy","voice","personality","motivation","acting","vulnerability","humor","limits","relationships","appearance","physical","variants","continuity","objects","animation"})
                if(!editors.ContainsKey(key))CustomField(key,"");
            body.Add(OutsideButton("Añadir campo",async()=>{
                var key=await AskText("Nuevo campo","Nombre del campo","Añadir","Cancelar",maxLength:100);
                if(!string.IsNullOrWhiteSpace(key)&&!editors.ContainsKey(key.Trim()))CustomField(key.Trim(),"");
            }));
        }
        if(canWrite)body.Add(OutsideButton("Guardar ficha",async()=>{
            if(!ReferenceEquals(api.Session,session))throw new IOException("La cuenta cambió.");
            if(string.IsNullOrWhiteSpace(name.Text))throw new IOException("Escribe el nombre de diálogo.");
            if(!System.Text.RegularExpressions.Regex.IsMatch(color.Text??"", "^#[0-9A-Fa-f]{6}$"))
                throw new IOException("Escribe un color como #C2ACFF.");
            if(editors.TryGetValue("aliases",out var aliases)&&!string.IsNullOrWhiteSpace(aliases.Text)){
                try{if(JsonSerializer.Deserialize<string[]>(aliases.Text)==null)throw new JsonException();}
                catch(JsonException){throw new IOException("Escribe los alias como una lista JSON de nombres.");}
            }
            person.Name=name.Text.Trim();person.FullName=string.IsNullOrWhiteSpace(full.Text)?person.Name:full.Text.Trim();
            person.AccentColor=color.Text!;person.Notes=notes.Text??"";person.SourceUrl=source.Text??"";
            person.VoiceT1=voice.Text??"";person.WorkingProfile=working.Text??"";person.BibleProfile=bible.Text??"";
            foreach(var field in editors)
                if(field.Value.Text is {Length:>0}||person.ProfileFields.ContainsKey(field.Key))person.ProfileFields[field.Key]=field.Value.Text??"";
            if(!CharacterHierarchy.HasDossier(person))
                throw new IOException("Usa un hablante incidental directamente en el diálogo.");
            await ProjectCastSync.Save(cache,id,person,basis,d=>api.WriteProjectCharacter(id,d),
                ()=>ReferenceEquals(api.Session,session));
            documentCastKey=null;
            await Navigation.PopAsync();
        },"check"));
        page.Body=new ScrollView{Content=body};await Navigation.PushAsync(page);
    }

#if DEBUG
    CheatGuys.Script.Core.StudioProject? fixtureDocumentCast;
#endif
    CheatGuys.Script.Core.StudioProject? cachedDocumentCast;
    (string Owner,Guid Project,DateTime Stamp)? documentCastKey;

    CheatGuys.Script.Core.StudioProject? DocumentProductionCast(Guid? project=null)
    {
        if((project??workspace.Document?.Identity?.ProjectId) is not Guid id)return null;
#if DEBUG
        if(fixtureDocumentCast?.ProjectId==id)return fixtureDocumentCast;
#endif
        if(api.Session is not {} session)return null;
        var cache=ProductionCast(session.User.Sub);
        var key=(session.User.Sub,id,CastStamp(cache));
        if(documentCastKey!=key){
            cachedDocumentCast=cache.Read().SingleOrDefault(project=>project.ProjectId==id);
            documentCastKey=key;
        }
        return cachedDocumentCast;
    }

    static DateTime CastStamp(StudioCatalog cache)=>File.GetLastWriteTimeUtc(System.IO.Path.Combine(cache.Root,"studio-catalog.json"));

    async Task<bool> RefreshDocumentCast()
    {
        if(!api.HasSession||api.Session is not {} session||workspace.Document?.Identity?.ProjectId is not Guid id)return false;
        var cache=ProductionCast(session.User.Sub);
        await productionCatalogSync.WaitAsync();
        try{
            if(!ReferenceEquals(api.Session,session))return false;
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var (changed,fresh,stamp)=await Task.Run(async()=>{
                if(cache.Read().All(project=>project.ProjectId!=id)){
                    var remote=(await api.Projects(timeout.Token)).SingleOrDefault(project=>project.Id==id.ToString());
                    if(remote==null||!ReferenceEquals(api.Session,session))return (false,null,default);
                    cache.RegisterStudioProject(id,remote.Name,null,remote.Drive_folder_id,null,remote.Storage_state,[]);
                }
                var pulled=await ProjectCastSync.Pull(cache,id,after=>api.ListProjectCharacters(id,after,timeout.Token),
                    key=>api.ReadProjectCharacter(id,key,timeout.Token),()=>ReferenceEquals(api.Session,session));
                var written=CastStamp(cache);
                return (pulled,cache.Read().SingleOrDefault(project=>project.ProjectId==id),written);
            });
            if(ReferenceEquals(api.Session,session)&&stamp!=default){cachedDocumentCast=fresh;documentCastKey=(session.User.Sub,id,stamp);}
            return changed;
        }catch(StudioApiException ex)when(ex.Status==404){return false;}
        finally{productionCatalogSync.Release();}
    }

    async Task SaveDocumentCastCharacter(Character character)
    {
        var session=api.Session??throw new IOException("Inicia sesión para editar el catálogo de producción.");
        var id=Doc.Identity?.ProjectId??throw new IOException("Este guion no está vinculado a una producción.");
        await RefreshDocumentCast();
        if(!ReferenceEquals(session,api.Session)||workspace.Document?.Identity?.ProjectId!=id)
            throw new IOException("Cambió la cuenta o la producción.");
        var cache=ProductionCast(session.User.Sub);
        var existing=cache.Project(id);
        if(existing.Characters.Any(c=>c.Id==character.Id)||existing.ArchivedCharacters.ContainsKey(character.Id))
            throw new IOException("La ficha ya existe. Abre la revisión del catálogo.");
        await ProjectCastSync.Save(cache,id,character,0,draft=>api.WriteProjectCharacter(id,draft),
            ()=>ReferenceEquals(api.Session,session));
        documentCastKey=null;
    }

    async Task OpenDocumentCastEditor(string id)
    {
        var project=Doc.Identity?.ProjectId;
        var production=(await api.Projects()).SingleOrDefault(p=>p.Id==project?.ToString());
        if(production==null||workspace.Document?.Identity?.ProjectId!=project)return;
        await EditProjectPerson(production,id,production.Effective_role is "administrator" or "editor");
    }
}
