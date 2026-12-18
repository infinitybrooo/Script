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
        bool Has(Window window,string text)=>Controls<TextBlock>(window).Any(t=>t.Text.Contains(text));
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

        checks.Add("KNOWN W-01 Abrir aquí cierra la búsqueda antes de verificar la escena y el bloque.");
        checks.Add("KNOWN W-03 Con cero o un hito desaparecen la comparación y el impacto sin explicación.");
        checks.Add("KNOWN W-04 Ir a una coincidencia requiere doble clic. Enter no activa el salto.");
        checks.Add("KNOWN W-19 La etapa oculta los avisos de conflicto y guardado local pendiente.");
        checks.Add("KNOWN W-20 Cancelar Abrir archivo puede cerrar la biblioteca y regresar al editor.");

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
            var run=Dispatcher.InvokeAsync(async ()=>{
                var window=OwnedWindows.Cast<Window>().Single(w=>w.Title=="Buscar en la temporada");
                try{
                    await frame();
                    var fields=Controls<ComboBox>(window).ToArray();
                    fields[1].SelectedIndex=0;
                    fields[2].SelectedItem=fields[2].Items.OfType<CharacterChoice>().Single(c=>c.Character.Id=="visual-a");
                    string[] modes=["search","continuity","usage"];
                    string[] names=["texto","continuidad","estadisticas"];
                    string[] suffix=["","-vacia","-error"];
                    for(int mode=0;mode<3;mode++){
                        fields[0].SelectedIndex=mode;
                        await frame();
                        Controls<TextBox>(window).Single().Text=mode==0?"señal":"2";
                        for(int state=0;state<3;state++){
                            fixture.State=state;fixture.LastMode="";
                            Click(window,"Buscar");
                            await frame();
                            string expected=mode==2?state switch{0=>"1 réplica hablada",1=>"Sin episodios disponibles",_=>"Acceso denegado"}:
                                state switch{0=>line.Text,1=>"Sin resultados.",_=>"No se pudo descargar"};
                            var result=Controls<TextBlock>(window).FirstOrDefault(t=>t.Text.Contains(expected));
                            await Pair(window,$"{13+mode*3+state}-{names[mode]}{suffix[state]}",
                                ()=>fixture.LastMode==modes[mode]&&Has(window,expected)&&
                                    Controls<Button>(window).Count(b=>AutomationProperties.GetName(b)=="Abrir aquí")==((mode<2&&state==0)?1:0),
                                focus:result);
                        }
                    }
                }finally{window.Close();}
            },DispatcherPriority.ApplicationIdle);
            ShowSeasonSearch(project,_=>{});
            await run.Task.Unwrap();
        }finally{_nativeAccountOverride=previous;_profile=profile;}

        var board=await WorkflowFixtureService.ReviewFixture(_project).Read();
        var sources=board.Revisions.AsEnumerable().Reverse().Select(r=>new{id=r.Id,fingerprint=r.Fingerprint}).ToArray();
        var changes=scene.Blocks.Where(b=>b.Kind==BlockKind.Dialogue).Select((b,i)=>new ImpactChange(b.Id.ToString(),null,
            new(scene.Id.ToString(),i,new(b.CharacterId,null,b.Text,null,null,null,"Dialogue"),"1",0),
            [b.CharacterId!],["added"],"fixture","Grabar réplica")).ToArray();
        var impact=new SceneReviews(body=>Task.FromResult(JsonSerializer.SerializeToElement(new{
            from=sources[0].id,to=sources[1].id,sources,changes,next=(string?)null
        })));
        for(int count=0;count<=2;count++){
            var sample=board with{Revisions=board.Revisions.Take(count).ToList()};
            var review=ReviewWindow(impact,sample,()=>true);
            try{
                review.Show();
                await Pair(review,$"{22+count}-hitos-{count}",()=>Has(review,sample.Summary)&&
                    (count<2||ButtonNamed(review,"Impacto de producción").IsEnabled));
                if(count<2)continue;
                Click(review,"Impacto de producción");await frame();
                var filter=Controls<ComboBox>(review).Single(c=>c.Items.Contains("Todo el reparto"));
                var other=changes[1].After!.Block.Text!;
                await Pair(review,"25-impacto",()=>Has(review,"2 cambios")&&Has(review,line.Text)&&Has(review,other)&&
                    ButtonNamed(review,"Exportar CSV").IsEnabled,focus:Controls<TextBlock>(review).Single(t=>t.Text.Contains(other)));
                filter.SelectedItem="ELENA";
                await Pair(review,"26-impacto-elena",()=>Has(review,"1 cambio")&&Has(review,line.Text)&&!Has(review,other),focus:Controls<TextBlock>(review).Single(t=>t.Text.Contains(line.Text)));
            }finally{review.Close();}
        }

        var numbering=new EpisodeNumberWindow(this,account,project.ProjectId,1);
        try{
            numbering.Show();
            await Pair(numbering,"27-renumeracion",()=>fixture.HistoryLoaded&&Controls<DataGrid>(numbering).Single() is {Items.Count:6,ActualHeight:>60}&&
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
            await Pair(detail,"30-detalle",()=>Has(detail,reason)&&Has(detail,"Pendiente")&&ButtonNamed(detail,"Aprobar solicitud").IsEnabled&&
                ButtonNamed(detail,"Rechazar con motivo").IsEnabled,550,520,ButtonNamed(detail,"Rechazar con motivo"));
        }finally{production.Close();}
    }
}
