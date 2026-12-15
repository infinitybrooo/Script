using CheatGuys.Script.Core;

namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
    async Task ShowSceneReviews()
    {
        if(workspace.Document?.Identity?.ProjectId is not Guid project)return;
        var session=api.Session;
        var id=Doc.Id;
        bool Current()=>api.HasSession&&ReferenceEquals(session,api.Session)&&workspace.Document?.Id==id&&Doc.Identity?.ProjectId==project;
        bool Ready()=>liveDocument==id&&live is {Ready:true,Pending:false,Conflict:false,Rejection:null};
        await ReviewPage(api.Reviews(project,id),Current,Ready);
    }

    async Task ReviewPage(SceneReviews service,Func<bool> current,Func<bool> ready)
    {
        var page=OutsidePage("Revisiones y observaciones");
        var body=new VerticalStackLayout{Spacing=14,Padding=18};
        page.Body=Scroll(body);
        var scene=Scene.Id;
        var block=selected;
        var showResolved=false;
        void Check(){if(!current())throw new IOException("La cuenta o el guion cambió. Vuelve a abrir la bandeja.");}
        async Task Refresh(){
            Check();
            var board=await service.Read();
            Check();
            Render(board);
        }
        void Render(ReviewBoard board){
            body.Clear();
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
                body.Add(OutsideButton("Ver escenas afectadas",async()=>{
                    Check();
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var report=await service.Compare(a,b);Check();
                    var result=OutsidePage("Escenas afectadas");
                    var list=new VerticalStackLayout{Spacing=16,Padding=18};
                    list.Add(OutsideButton("Exportar lista",async()=>{
                        Check();
                        var file=System.IO.Path.Combine(FileSystem.CacheDirectory,"escenas-"+Guid.NewGuid().ToString("N")+".txt");
                        await File.WriteAllTextAsync(file,report.Describe(true));
                        await Share.Default.RequestAsync(new ShareFileRequest{Title="Escenas afectadas",File=new ShareFile(file)});
                    }));
                    list.Add(OutsideText(report.Describe(),15));result.Body=Scroll(list);
                    await Navigation.PushAsync(result);
                }));
            }else if(board.Revisions.Count==1)body.Add(OutsideText(board.Revisions[0].ToString(),14,true));
            body.Add(OutsideText("Observaciones por escena",19,false,true));
            if(board.CanComment)body.Add(OutsideButton("Añadir observación",async()=>{
                var target=block==null?"Escena":await AskChoice("Vincular a","Cancelar",null,"Escena","Bloque seleccionado");
                if(target is not ("Escena" or "Bloque seleccionado"))return;
                var text=await AskText("Observación","Escribe una indicación para el equipo.",maxLength:1500);
                if(string.IsNullOrWhiteSpace(text))return;
                var person=await AskText("Responsable","Nombre opcional",maxLength:100);
                if(person==null)return;
                Check();await service.Add(board,scene,target=="Escena"?null:block,text,person);await Refresh();
            }));
            body.Add(OutsideButton(showResolved?"Solo pendientes":"Incluir resueltas",()=>{
                showResolved=!showResolved;Render(board);return Task.CompletedTask;
            }));
            if(pending==0&&!showResolved)body.Add(OutsideText("Sin observaciones pendientes.",14,true));
            foreach(var note in board.Inbox(Doc).Where(n=>n.Open||showResolved)){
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
                        Check();await service.Update(board,note,!note.Open,note.Assignee);await Refresh();
                    }));
                    card.Add(OutsideButton("Cambiar responsable",async()=>{
                        var name=await AskText("Responsable","Deja el nombre vacío para quitar la asignación.",maxLength:100,initialValue:note.Assignee);
                        if(name==null)return;
                        Check();await service.Update(board,note,note.Open,name);await Refresh();
                    }));
                }
                body.Add(OutsideCard(card));
            }
        }
        await Refresh();
        await Navigation.PushAsync(page);
    }
}
