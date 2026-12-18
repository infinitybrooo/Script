using CheatGuys.Script.Core;

namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
    async Task ShowSceneReviews()
    {
        if(workspace.Document?.Identity?.ProjectId is not Guid project)return;
        var session=api.Session;
        var id=Doc.Id;var origin=Navigation.NavigationStack.LastOrDefault();
        bool Current()=>api.HasSession&&ReferenceEquals(session,api.Session)&&workspace.Document?.Id==id&&Doc.Identity?.ProjectId==project;
        bool Ready()=>liveDocument==id&&live is {Ready:true,Pending:false,Conflict:false,Rejection:null};
        // Older studios without the member list keep the free-text responsible field.
        List<StudioMember>? members=null;
        try{members=(await api.Members(project)).Where(m=>m.CanReview).ToList();}catch(Exception ex)when(ex is IOException or HttpRequestException){}
        if(!Current()||Navigation.NavigationStack.LastOrDefault()!=origin)return;
        await ReviewPage(api.Reviews(project,id),Current,Ready,members,session?.User.Sub);
    }

    async Task ReviewPage(SceneReviews service,Func<bool> current,Func<bool> ready,List<StudioMember>? members=null,string? me=null)
    {
        var mineOnly=false;
        async Task<ReviewAssignee?> PickMember(){
            var labels=new List<string>{"Sin responsable"};labels.AddRange(members!.Select(m=>m.Name+" · "+(m.Role switch{"administrator"=>"Administración","editor"=>"Edición",_=>"Revisión"})));
            var pick=await AskChoice("Responsable","Cancelar",null,labels.ToArray());
            var index=pick==null?-1:labels.IndexOf(pick);
            return index<0?null:index==0?ReviewAssignee.Nobody:ReviewAssignee.To(members[index-1]);
        }
        var origin=Navigation.NavigationStack.LastOrDefault();
        var page=OutsidePage("Revisiones y observaciones");
        var body=new VerticalStackLayout{Spacing=14,Padding=18};
        page.Body=Scroll(body);
        var scene=Scene.Id;
        var block=selected;
        var showResolved=false;
        int generation=0;
        page.Disappearing+=(_,_)=>generation++;
        void Check(){if(!current())throw new IOException("La cuenta o el guion cambió. Vuelve a abrir la bandeja.");}
        async Task Refresh(){
            Check();
            var board=await service.Read();
            Check();
            Render(board);
        }
        void Render(ReviewBoard board){
            generation++;body.Clear();
            var pending=board.Pending;
            body.Add(OutsideText(Doc.Title,22,false,true));
            body.Add(OutsideText(board.Summary,15,true));
            body.Add(OutsideButton("Actualizar bandeja",Refresh));
            if(board.CanName)body.Add(OutsideButton("Nombrar revisión compartida",async()=>{
                var name=await AskText("Nombrar revisión","Se conserva la versión compartida sin publicarla en Drive.",maxLength:100);
                if(string.IsNullOrWhiteSpace(name))return;
                Check();
                if(!ready())throw new IOException("Espera la confirmación del estudio antes de nombrar la revisión.");
                await service.Name(board,name);await Refresh();
            },primary:true));
            if(board.Revisions.Count>=2){
                Picker Choice(string title,int index)=>new(){Title=title,ItemsSource=board.Revisions,SelectedIndex=index,
                    TextColor=OutsideInk,BackgroundColor=OutsideSurface,FontSize=14};
                var from=Choice("Desde",1);var to=Choice("Hasta",0);
                body.Add(OutsideText("Comparar revisiones",18,false,true));
                body.Add(OutsideText("Desde",13,true));body.Add(from);
                body.Add(OutsideText("Hasta",13,true));body.Add(to);
                body.Add(OutsideButton("Impacto de producción",async()=>{
                    Check();
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var request=++generation;
                    var impact=await service.Impact(a,b);
                    if(request!=generation||!Equals(from.SelectedItem,a)||!Equals(to.SelectedItem,b))return;
                    Check();
                    var actors=impact.Actors;
                    var cast=DisplayCast;
                    string Name(string key)=>cast.FirstOrDefault(c=>c.Id==key)?.Name??"Personaje "+(Array.IndexOf(actors,key)+1);
                    var labels=new List<string>{"Todo el reparto"};
                    labels.AddRange(actors.Select(Name));
                    var output=OutsidePage("Impacto de producción");
                    var panel=new VerticalStackLayout{Spacing=12,Padding=18};
                    var filter=new Picker{Title="Filtrar por personaje",ItemsSource=labels,SelectedIndex=0,TextColor=OutsideInk};
                    panel.Add(filter);
                    panel.Add(OutsideButton("Exportar CSV",async()=>{
                        Check();
                        var actor=SelectedActor();
                        var folder=Directory.CreateDirectory(System.IO.Path.Combine(FileSystem.CacheDirectory,"Export",Guid.NewGuid().ToString("N")));
                        var file=System.IO.Path.Combine(folder.FullName,ProductionCsv.FileName("Impacto",Doc.Title));
                        await File.WriteAllBytesAsync(file,ProductionCsv.Impact(impact,Name,actor));
                        if(!current()||Navigation.NavigationStack.LastOrDefault()!=output||actor!=SelectedActor())return;
                        await Share.Default.RequestAsync(new ShareFileRequest{Title="Impacto de producción",File=new ShareFile(file)});
                    }));
                    string? SelectedActor()=>filter.SelectedIndex>0?actors[filter.SelectedIndex-1]:null;
                    var rows=new VerticalStackLayout{Spacing=12};
                    panel.Add(rows);
                    void RefreshImpact(){
                        var preview=impact.Preview(Name,SelectedActor());
                        rows.Clear();
                        rows.Add(OutsideText(preview.Summary,15));
                        foreach(var item in preview.Items)rows.Add(OutsideText(item,15));
                    }
                    filter.SelectedIndexChanged+=(_,_)=>RefreshImpact();
                    RefreshImpact();
                    output.Body=Scroll(panel);
                    await Navigation.PushAsync(output);
                }));
                body.Add(OutsideButton("Ver escenas afectadas",async()=>{
                    Check();
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var request=++generation;
                    var report=await service.Compare(a,b);
                    if(request!=generation||!Equals(from.SelectedItem,a)||!Equals(to.SelectedItem,b))return;
                    Check();
                    var result=OutsidePage("Escenas afectadas");
                    var list=new VerticalStackLayout{Spacing=16,Padding=18};
                    list.Add(OutsideButton("Exportar lista",async()=>{
                        Check();
                        var file=System.IO.Path.Combine(FileSystem.CacheDirectory,"escenas-"+Guid.NewGuid().ToString("N")+".txt");
                        await File.WriteAllTextAsync(file,report.Describe(true));
                        await Share.Default.RequestAsync(new ShareFileRequest{Title="Escenas afectadas",File=new ShareFile(file)});
                    }));
                    list.Add(OutsideText(report.Describe(),15));
                    if(board.CanName){
                        // Restoring brings «Desde» back as a new shared revision; the studio names a milestone of the current text first.
                        list.Add(OutsideText($"Restaurar desde «{a.Name}»",18,false,true));
                        var picks=new List<(CheckBox Box,Guid Scene)>();
                        foreach(var change in report.Changes.Where(c=>c.Restorable)){
                            var box=new CheckBox{Color=OutsideInk};picks.Add((box,change.SceneId));
                            list.Add(new HorizontalStackLayout{Spacing=8,Children={box,new Label{Text=change.ToString(),TextColor=OutsideInk,FontSize=14,VerticalOptions=LayoutOptions.Center,LineBreakMode=LineBreakMode.WordWrap,MaximumWidthRequest=Math.Max(200,Width-90)}}});
                        }
                        async Task Restore(IReadOnlyList<string>? scenes){
                            Check();
                            if(!ready())throw new IOException("Espera la confirmación del estudio antes de restaurar.");
                            var what=scenes==null?$"todo el guion como estaba en «{a.Name}»":$"{scenes.Count} escena(s) como estaban en «{a.Name}»";
                            if(!await Confirm("Restaurar revisión",$"Se restaurará {what}. Antes se guardará un hito con la versión actual.","Restaurar","Cancelar"))return;
                            var done=await service.Restore(board,a,scenes);Check();
                            await Confirm("Restaurar revisión",$"Restauración registrada · {done.RestoredScenes} escena(s). Se guardó un hito previo.","Aceptar","Cerrar");
                            await Navigation.PopAsync();await Refresh();
                        }
                        if(picks.Count>0)list.Add(OutsideButton("Restaurar escenas seleccionadas",async()=>{
                            var scenes=picks.Where(p=>p.Box.IsChecked).Select(p=>p.Scene.ToString()).ToList();
                            if(scenes.Count==0)throw new IOException("Marca al menos una escena.");
                            await Restore(scenes);
                        }));
                        list.Add(OutsideButton($"Restaurar todo «{a.Name}»",()=>Restore(null)));
                    }
                    result.Body=Scroll(list);
                    await Navigation.PushAsync(result);
                }));
            }else if(board.Revisions.Count==1)body.Add(OutsideText(board.Revisions[0].ToString(),14,true));
            body.Add(OutsideText("Observaciones por escena",19,false,true));
            if(board.CanComment)body.Add(OutsideButton("Añadir observación",async()=>{
                var target=block==null?"Escena":await AskChoice("Vincular a","Cancelar",null,"Escena","Bloque seleccionado");
                if(target is not ("Escena" or "Bloque seleccionado"))return;
                var text=await AskText("Observación","Escribe una indicación para el equipo.",maxLength:1500);
                if(string.IsNullOrWhiteSpace(text))return;
                if(members!=null){
                    var chosen=await PickMember();if(chosen==null)return;
                    Check();await service.Add(board,scene,target=="Escena"?null:block,text,chosen.Member);await Refresh();return;
                }
                var person=await AskText("Responsable","Nombre opcional",maxLength:100);
                if(person==null)return;
                Check();await service.Add(board,scene,target=="Escena"?null:block,text,person);await Refresh();
            }));
            body.Add(OutsideButton(showResolved?"Solo pendientes":"Incluir resueltas",()=>{
                showResolved=!showResolved;Render(board);return Task.CompletedTask;
            }));
            if(members?.Any(m=>m.Sub==me)==true)body.Add(OutsideButton(mineOnly?"Ver todas":$"Asignadas a mí · {board.AssignedTo(me!).Count()}",()=>{
                mineOnly=!mineOnly;Render(board);return Task.CompletedTask;
            }));
            if(pending==0&&!showResolved)body.Add(OutsideText("Sin observaciones pendientes.",14,true));
            foreach(var note in board.Inbox(Doc).Where(n=>(n.Open||showResolved)&&(!mineOnly||n.AssigneeSub==me))){
                var card=new VerticalStackLayout{Spacing=9};
                card.Add(OutsideText(note.Reference,16,false,true));
                card.Add(OutsideText(note.Caption,14,true));
                card.Add(OutsideText(note.Text,16));
                card.Add(OutsideText($"{note.Author} · {DateTimeOffset.FromUnixTimeMilliseconds(note.At).LocalDateTime:dd/MM/yyyy HH:mm}",13,true));
                if(note.Locate(Doc)>=0)card.Add(OutsideButton("Ir al guion",async()=>{
                    Check();var index=note.Locate(Doc);
                    if(index<0)throw new IOException("La referencia cambió. Actualiza la bandeja.");
                    sceneIndex=index;selected=note.BlockId??Scene.Blocks.FirstOrDefault()?.Id;reviewAnchor=selected;
                    reading=false;RenderEditor();await Navigation.PopToRootAsync();
                }));
                if(board.CanComment){
                    card.Add(OutsideButton(note.Open?"Resolver":"Reabrir",async()=>{
                        Check();
                        if(members!=null)await service.Update(board,note,!note.Open,ReviewAssignee.Keep);
                        else await service.Update(board,note,!note.Open,note.Assignee);
                        await Refresh();
                    }));
                    card.Add(OutsideButton("Cambiar responsable",async()=>{
                        if(members!=null){var chosen=await PickMember();if(chosen==null)return;Check();await service.Update(board,note,note.Open,chosen);await Refresh();return;}
                        var name=await AskText("Responsable","Deja el nombre vacío para quitar la asignación.",maxLength:100,initialValue:note.Assignee);
                        if(name==null)return;
                        Check();await service.Update(board,note,note.Open,name);await Refresh();
                    }));
                }
                body.Add(OutsideCard(card));
            }
        }
        await Refresh();
        if(current()&&Navigation.NavigationStack.LastOrDefault()==origin)await Navigation.PushAsync(page);
    }
}
