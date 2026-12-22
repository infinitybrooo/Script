using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using InfinityScript.Verification;

namespace CheatGuys.Script;

public partial class MainWindow
{
    sealed class ProductionVisualFixture(StudioProject project,SeasonHit hit):HttpMessageHandler
    {
        internal int State;
        internal string LastMode="";
        internal bool HistoryLoaded;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            var path=request.RequestUri!.AbsolutePath;
            var root=$"/v1/projects/{project.ProjectId}/";
            static HttpResponseMessage Ok<T>(T value)=>new(HttpStatusCode.OK){Content=JsonContent.Create(value)};
            if(path==root+"documents")
                return Ok(project.Documents.Select(d=>new NumberingDocument(d.DocumentId.ToString(),new string('a',64),d.Title,d.Season??1,d.Episode,"Episodio")));
            if(path==root+"episode-numbering/episode_renumber_status"){
                HistoryLoaded=true;
                return Ok(new{operations=Array.Empty<object>()});
            }
            var body=await request.Content!.ReadFromJsonAsync<JsonElement>(token);
            if(path==root+"season/usage"){
                LastMode="usage";
                if(State==2)return new(HttpStatusCode.Forbidden){Content=JsonContent.Create(new{error="forbidden"})};
                return Ok(State==1?new UsagePage(0,[],[],null):new UsagePage(1,
                    [new(0,hit.DocumentId,1,hit.Episode,"fixture",[new("visual-a","ELENA",1,8,1,0,0,0)],[])],[],null));
            }
            if(path!=root+"season/search")throw new IOException("Ruta de ensayo inesperada.");
            LastMode=body.GetProperty("mode").GetString()!;
            // An unreadable episode is reported inline. Transport failures here open a native message box.
            return Ok(State switch{
                0=>new SeasonPage([hit],[],null),
                1=>new SeasonPage([],[],null),
                _=>new SeasonPage([],[new(hit.DocumentId,"document_download_failed")],null)
            });
        }
    }

    async Task VerifyProductionVisuals(StudioProject project,string identity,Func<Task> frame,
        Action<FrameworkElement,string> capture,Func<DependencyObject,IEnumerable<FrameworkElement>> children,
        Action<bool,string> check,List<string> checks)
    {
        IEnumerable<T> Controls<T>(Window window) where T:FrameworkElement=>children(window).OfType<T>().Where(c=>c.IsVisible);
        static string Displayed(TextBlock t)=>new System.Windows.Documents.TextRange(t.ContentStart,t.ContentEnd).Text;
        bool Has(Window window,string text)=>Controls<TextBlock>(window).Any(t=>Displayed(t).Contains(text));
        Button ButtonNamed(Window window,string name)=>Controls<Button>(window).Single(b=>b.Content as string==name||AutomationProperties.GetName(b)==name);
        void Click(Window window,string name)=>ButtonNamed(window,name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        // Ask WPF to scroll each action into view, then check the actual viewport and layout clips.
        bool Reachable(Window window,Button button){
            button.BringIntoView();
            window.UpdateLayout();
            var bounds=new Rect(button.RenderSize);
            if(bounds.Width<1||bounds.Height<1)return false;
            for(Visual? parent=button;parent!=null;parent=VisualTreeHelper.GetParent(parent) as Visual){
                var clip=VisualTreeHelper.GetClip(parent)?.Bounds;
                if(parent==window.Content)clip=new Rect(((FrameworkElement)parent).RenderSize);
                if(clip is not Rect area)continue;
                area.Inflate(1,1);
                if(!area.Contains(button.TransformToAncestor(parent).TransformBounds(bounds)))return false;
            }
            return true;
        }
        async Task Pair(Window window,string name,Func<bool> valid,int width=490,int height=560,FrameworkElement? focus=null){
            var normal=new Size(window.Width,window.Height);
            foreach(var compact in new[]{false,true}){
                window.Width=compact?width:normal.Width;
                window.Height=compact?height:normal.Height;
                await frame();
                var label=name+(compact?"-compacta":"-normal");
                focus?.BringIntoView();
                window.UpdateLayout();
                capture((FrameworkElement)VisualTreeHelper.GetChild(window,0),label);
                check(valid(),label+" · estado esperado");
                var buttons=Controls<Button>(window).Where(b=>b.IsEnabled).ToList();
                var missed=buttons.FirstOrDefault(b=>!Reachable(window,b));
                check(buttons.Count>0&&missed==null,label+" · botones accesibles"+(missed==null?"":" · "+AutomationProperties.GetName(missed)+" "+missed));
                foreach(var scroll in Controls<ScrollViewer>(window))scroll.ScrollToHome();
            }
            window.Width=normal.Width;window.Height=normal.Height;
            await frame();
        }


        var doc=project.Documents[0];
        var scene=_project.Scenes[0];
        var line=scene.Blocks.First(b=>b.Kind==BlockKind.Dialogue);
        var fixture=new ProductionVisualFixture(project,new(doc.DocumentId,1,doc.Episode!,doc.Title,scene.Id.ToString(),
            line.Id.ToString(),"Escena 1","ELENA",line.Text,null));
        var account=new StudioAccount(identity,fixture);
        var previous=_nativeAccountOverride;
        var profile=_profile;
        try{
            _profile=new("fixture","Ensayo","administrator",true);
            _nativeAccountOverride=account;
            // ShowSeasonSearch runs a modal dispatcher. Drive only its owned window and propagate failures.
            var openResult=true;
            var run=Dispatcher.InvokeAsync(async ()=>{
                var window=OwnedWindows.Cast<Window>().Single(w=>w.Title=="Buscar en la temporada");
                try{
                    await frame();
                    var fields=Controls<ComboBox>(window).ToArray();
                    fields.Single(c=>AutomationProperties.GetName(c)=="Temporada").SelectedIndex=0;
                    var personField=fields.Single(c=>AutomationProperties.GetName(c)=="Personaje");
                    personField.SelectedItem=personField.Items.OfType<CharacterChoice>().Single(c=>c.Character.Id=="visual-a");
                    string[] modes=["search","continuity","usage"];
                    string[] names=["texto","continuidad","estadisticas"];
                    string[] suffix=["","-vacia","-error"];
                    for(int mode=0;mode<3;mode++){
                        Click(window,new[]{"Texto","Continuidad","Estadísticas"}[mode]);
                        await frame();
                        Controls<TextBox>(window).Single().Text=mode==0?"señal":"2";
                        for(int state=0;state<3;state++){
                            fixture.State=state;fixture.LastMode="";
                            Click(window,mode switch{1=>"Consultar continuidad",2=>"Calcular estadísticas",_=>"Buscar"});
                            await frame();
                            string expected=mode==2?state switch{0=>"1 réplica hablada",1=>"Sin episodios disponibles",_=>"Acceso denegado"}:
                                state switch{0=>line.Text,1=>"Sin resultados.",_=>"No se pudo descargar"};
                            var result=Controls<TextBlock>(window).FirstOrDefault(t=>Displayed(t).Contains(expected));
                            await Pair(window,$"{13+mode*3+state}-{names[mode]}{suffix[state]}",
                                ()=>fixture.LastMode==modes[mode]&&Has(window,expected)&&
                                    Controls<Button>(window).Count(b=>AutomationProperties.GetName(b)=="Ir al texto")==((mode<2&&state==0)?1:0),
                                focus:result);
                        }
                    }
                    // W-01: Ir al texto no cierra la búsqueda hasta llegar a la escena; si ya no existe, lo dice.
                    Click(window,"Texto");await frame();Controls<TextBox>(window).Single().Text="señal";fixture.State=0;Click(window,"Buscar");await frame();
                    check(string.Equals(_session?.Path,doc.Location,StringComparison.OrdinalIgnoreCase),"W-01 el guion del resultado es el abierto");
                    openResult=false;Click(window,"Ir al texto");await frame();
                    check(window.IsVisible&&Has(window,"No se abrió el guion")&&Controls<Button>(window).Count(b=>AutomationProperties.GetName(b)=="Ir al texto")==1,"W-01 si el guion no se abre, la búsqueda conserva los resultados");openResult=true;
                    var oldScene=scene.Id;scene.Id=Guid.NewGuid();
                    try{Click(window,"Ir al texto");await frame();check(window.IsVisible&&Has(window,"Esa escena ya no existe"),"W-01 una escena inexistente se avisa y conserva los resultados");
                        check(Controls<Button>(window).Count(b=>AutomationProperties.GetName(b)=="Ir al texto")==1,"W-01 los resultados siguen disponibles tras el aviso");}
                    finally{scene.Id=oldScene;}
                    Click(window,"Ir al texto");await frame();check(!window.IsVisible,"W-01 llegar a la escena y al bloque cierra la búsqueda");
                }finally{if(window.IsVisible)window.Close();}
            },DispatcherPriority.ApplicationIdle);
            ShowSeasonSearch(project,_=>openResult);
            await run.Task.Unwrap();
        }finally{_nativeAccountOverride=previous;_profile=profile;}

        check(GoToSeasonHit(new SeasonHit(doc.DocumentId,1,doc.Episode!,doc.Title,scene.Id.ToString(),Guid.NewGuid().ToString(),"Escena 1","ELENA","x",null))==SeasonHitResult.BlockMissing
            &&GoToSeasonHit(new SeasonHit(doc.DocumentId,1,doc.Episode!,doc.Title,Guid.NewGuid().ToString(),line.Id.ToString(),"Escena 1","ELENA","x",null))==SeasonHitResult.SceneMissing
            &&GoToSeasonHit(new SeasonHit(doc.DocumentId,1,doc.Episode!,doc.Title,scene.Id.ToString(),line.Id.ToString(),"Escena 1","ELENA","x",null))==SeasonHitResult.Found,"W-01 el salto informa escena y bloque inexistentes");
        // W-04: Enter, doble clic y el botón hacen lo mismo.
        var needle=line.Text[..Math.Min(5,line.Text.Length)];
        foreach(var how in new[]{"Enter","doble clic","botón"}){
            var arrivals=0;var finder=new FindReplaceWindow(_project,(_,_,_)=>0,(_,_)=>arrivals++){Owner=this};
            try{
                finder.Show();await frame();Controls<TextBox>(finder).First().Text=needle;Click(finder,"Buscar");await frame();
                var matches=Controls<ListBox>(finder).Single();
                check(matches.Items.Count>0&&!ButtonNamed(finder,"Ir al texto").IsEnabled,"W-04 sin coincidencia elegida el botón espera");
                matches.SelectedIndex=0;await frame();
                if(how=="Enter")matches.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("w04")),0,System.Windows.Input.Key.Enter){RoutedEvent=System.Windows.Input.Keyboard.KeyDownEvent});
                else if(how=="doble clic")matches.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,Environment.TickCount,System.Windows.Input.MouseButton.Left){RoutedEvent=Control.MouseDoubleClickEvent});
                else Click(finder,"Ir al texto");
                check(arrivals==1&&!finder.IsVisible,"W-04 "+how+" lleva a la coincidencia");
            }finally{if(finder.IsVisible)finder.Close();}
        }

        var board=await WorkflowFixtureService.ReviewFixture(_project).Read();
        var sources=board.Revisions.AsEnumerable().Reverse().Select(r=>new{id=r.Id,fingerprint=r.Fingerprint}).ToArray();
        var changes=scene.Blocks.Where(b=>b.Kind==BlockKind.Dialogue).Select((b,i)=>new ImpactChange(b.Id.ToString(),null,
            new(scene.Id.ToString(),i,new(b.CharacterId,null,b.Text,null,null,null,"Dialogue"),"1",0),
            [b.CharacterId!],["added"],"fixture","Grabar réplica")).ToArray();
        var impact=new SceneReviews(body=>Task.FromResult(JsonSerializer.SerializeToElement(new{
            from=sources[0].id,to=sources[1].id,sources,changes,next=(string?)null
        })));
        static string Hitos(ReviewBoard b)=>(b.Revisions.Count==1?"1 hito":$"{b.Revisions.Count} hitos")+" · "+(b.Pending==1?"1 pendiente":$"{b.Pending} pendientes");
        for(int count=0;count<=2;count++){
            var sample=board with{Revisions=board.Revisions.Take(count).ToList()};
            var review=ReviewWindow(impact,sample,()=>true);
            try{
                review.Show();
                await Pair(review,$"{22+count}-hitos-{count}",()=>Has(review,Hitos(sample))&&
                    (count>=2?ButtonNamed(review,"Calcular impacto").IsEnabled:Has(review,count==1?"Falta 1 hito":"Faltan 2 hitos")));
                if(count<2)continue;
                Click(review,"Calcular impacto");await frame();
                var filter=ButtonNamed(review,"ELENA");
                var other=changes[1].After!.Block.Text!;
                await Pair(review,"25-impacto",()=>Has(review,"2 cambios")&&Has(review,line.Text)&&Has(review,other)&&
                    ButtonNamed(review,"Exportar selección a CSV").IsEnabled,focus:Controls<TextBlock>(review).Single(t=>Displayed(t).Contains(other)));
                filter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                await Pair(review,"26-impacto-elena",()=>Has(review,"1 cambio")&&Has(review,line.Text)&&!Has(review,other),focus:Controls<TextBlock>(review).Single(t=>Displayed(t).Contains(line.Text)));
            }finally{review.Close();}
        }

        var numbering=new EpisodeNumberWindow(this,account,project.ProjectId,1);
        try{
            numbering.Show();
            await Pair(numbering,"27-renumeracion",()=>fixture.HistoryLoaded&&Controls<DataGrid>(numbering).Single() is {Items.Count:6,ActualHeight:>=170}&&
                ButtonNamed(numbering,"Vista previa").IsEnabled,800,680);
        }finally{numbering.Close();}

        var workflow=new WorkflowFixtureService{Role="editor"};
        var chapter=(await workflow.Production())[0];
        var basis=await workflow.Workflow(chapter.ProjectId,chapter.DocumentId);
        const string reason="Revisar la continuidad del viaje.";
        await workflow.ChangeWorkflow(chapter.ProjectId,chapter.DocumentId,"request",WorkflowMutation.Create(basis,"review",reason:reason));
        workflow.Role="administrator";
        var production=new ProductionWindow(workflow,_=>{},chapter.ProjectId){Owner=this};
        try{
            production.Show();
            await Pair(production,"28-tablero",()=>Has(production,chapter.Title)&&Has(production,"1 solicitudes pendientes"),760,620);
            Click(production,"Solicitudes");
            await Pair(production,"29-solicitud",()=>Has(production,reason)&&Has(production,"Pendiente"),760,620);
            Click(production,"Revisar solicitud");await frame();
            var detail=production.OwnedWindows.OfType<WorkflowDetailWindow>().Single();
            await Pair(detail,"30-detalle",()=>Has(detail,reason)&&Has(detail,"Solicitud pendiente")&&ButtonNamed(detail,"Aprobar solicitud").IsEnabled&&
                ButtonNamed(detail,"Rechazar con motivo").IsEnabled,550,520,ButtonNamed(detail,"Rechazar con motivo"));
        }finally{production.Close();}
    }
}
