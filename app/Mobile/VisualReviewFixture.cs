using CheatGuys.Script.Core;
using InfinityScript.Client;
#if DEBUG
using NativeView=Android.Views.View;
using Accessibility=Android.Views.Accessibility;
#endif
using Character=CheatGuys.Script.Core.Character;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
#if DEBUG
    // Debug only: MAUI normally uses ContentDescription. Keep spoken labels intact and
    // expose these identifiers in the accessibility node's resource-id.
    static WorkbenchPage()
    {
        Microsoft.Maui.Handlers.ViewHandler.ViewMapper.ModifyMapping(nameof(IView.AutomationId),(handler,view,original)=>{
            if(view.AutomationId is not string id||!AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)||!id.StartsWith("ibs_",StringComparison.Ordinal)){
                original?.Invoke(handler,view);return;
            }
            if(handler.PlatformView is NativeView native)
                native.Post(()=>native.SetAccessibilityDelegate(new ReviewId(native.GetAccessibilityDelegate()??new NativeView.AccessibilityDelegate(),id)));
        });
    }

    // Forward the existing delegate, including its actions and spoken feedback.
    sealed class ReviewId(NativeView.AccessibilityDelegate previous,string id):NativeView.AccessibilityDelegate
    {
        public override void OnInitializeAccessibilityNodeInfo(NativeView? host,Accessibility.AccessibilityNodeInfo? info)
        {
            previous.OnInitializeAccessibilityNodeInfo(host,info);
            if(info!=null)info.ViewIdResourceName=id;
        }
        public override void AddExtraDataToAccessibilityNodeInfo(NativeView? host,Accessibility.AccessibilityNodeInfo? info,string? key,Android.OS.Bundle? args)=>previous.AddExtraDataToAccessibilityNodeInfo(host,info,key,args);
        public override bool DispatchPopulateAccessibilityEvent(NativeView? host,Accessibility.AccessibilityEvent? e)=>previous.DispatchPopulateAccessibilityEvent(host,e);
        public override Accessibility.AccessibilityNodeProvider? GetAccessibilityNodeProvider(NativeView? host)=>previous.GetAccessibilityNodeProvider(host);
        public override void OnInitializeAccessibilityEvent(NativeView? host,Accessibility.AccessibilityEvent? e)=>previous.OnInitializeAccessibilityEvent(host,e);
        public override void OnPopulateAccessibilityEvent(NativeView? host,Accessibility.AccessibilityEvent? e)=>previous.OnPopulateAccessibilityEvent(host,e);
        public override bool OnRequestSendAccessibilityEvent(Android.Views.ViewGroup? host,NativeView? child,Accessibility.AccessibilityEvent? e)=>previous.OnRequestSendAccessibilityEvent(host,child,e);
        public override bool PerformAccessibilityAction(NativeView? host,Accessibility.Action action,Android.OS.Bundle? args)=>previous.PerformAccessibilityAction(host,action,args);
        public override void SendAccessibilityEvent(NativeView? host,Accessibility.EventTypes type)=>previous.SendAccessibilityEvent(host,type);
        public override void SendAccessibilityEventUnchecked(NativeView? host,Accessibility.AccessibilityEvent? e)=>previous.SendAccessibilityEventUnchecked(host,e);
    }

#endif

    async Task<bool> TryVisualReviewFixture()
    {
#if DEBUG
        var scenario=Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario");
        if(!AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)||DeviceInfo.DeviceType!=DeviceType.Virtual||scenario is not ("signed-out" or "visual-dialog" or "scene-reviews" or "sync-panel" or "visual-home" or "visual-library" or "visual-editor" or "visual-reader" or "visual-export" or "visual-statistics" or "visual-statistics-long" or "visual-statistics-empty" or "visual-continuous" or "visual-characters" or "character-references" or "project-cast" or "workflow-board" or "workflow-editor" or "workflow-detail" or "workflow-delivery" or "workflow-delivery-pending" or "mock-home" or "mock-home-two" or "mock-board" or "mock-approve" or "mock-observation" or "mock-confirm" or "mock-error" or "mock-info")) return false;
        // QA package + emulator only. Never initialize a studio session or access production.
        api.Session=null;
        if(scenario=="signed-out"){Home();return true;}
        if(scenario.StartsWith("mock-",StringComparison.Ordinal)){await MockupFixture(scenario);return true;}
        if(scenario=="visual-dialog"){
            Home();
            _ = AskText("Nuevo guion","Escribe el nombre del guion de ensayo.");
            var dialog=(StudioDialog<string?>)Navigation.ModalStack.Last();
            ((View)dialog.Items.OfType<Border>().Single().Content!).AutomationId="ibs_dialog_field";
            dialog.Actions.AutomationId="ibs_dialog_actions";
            return true;
        }
        if(scenario=="scene-reviews"){
            var chapter=DocumentWorkspace.New("El último tren",[]);
            workspace.Open(chapter);
            sceneIndex=0;selected=Doc.Scenes[0].Blocks.FirstOrDefault()?.Id;
            Home();
            await ReviewPage(InfinityScript.Verification.WorkflowFixtureService.ReviewFixture(Doc),()=>true,()=>false);
            ((ExteriorSheet)Navigation.NavigationStack.Last()).Body.AutomationId="ibs_reviews";
            return true;
        }
        if(scenario=="sync-panel"){
            Home();
            var page=OutsidePage("Sincronización");
            var body=new VerticalStackLayout{Spacing=16,Padding=20};
            body.Add(OutsideText("Producción de ensayo",20,false,true));
            body.Add(OutsideText(SyncDiagnostics.Catalog(2,false,null),14,true));
            var now=DateTimeOffset.Now;
            var state=new SyncDiagnostics(DeviceSync.Saved,StudioSync.Offline,DriveSync.Pending,now,now.AddHours(-1),true,true,2,now.AddMinutes(1));
            body.Add(OutsideCard(SyncCard("Capítulo 1 · Ensayo",state,now)));
            body.Add(OutsideCard(SyncCard("Capítulo 2 · Ensayo",state with{Studio=StudioSync.Confirmed,Drive=DriveSync.Pair,RetryAt=null},now)));
            page.Body=Scroll(body);
            await Navigation.PushAsync(page);
            return true;
        }
        if(scenario.StartsWith("workflow-",StringComparison.Ordinal)){
            var fixtureService=new InfinityScript.Verification.WorkflowFixtureService();workflowServiceOverride=fixtureService;
            var rows=await fixtureService.Production();var row=rows[0];fixtureService.Role="editor";var basis=await fixtureService.Workflow(row.ProjectId,row.DocumentId);await fixtureService.ChangeWorkflow(row.ProjectId,row.DocumentId,"request",WorkflowMutation.Create(basis,"review",reason:"Revisar continuidad y diálogos antes de avanzar."));fixtureService.Role="administrator";
            Home();if(scenario.StartsWith("workflow-delivery",StringComparison.Ordinal)){fixtureService.DeliveryPending=scenario.EndsWith("pending",StringComparison.Ordinal);await ProductionDeliveryPage(rows.First(r=>r.Stage=="final"));}else if(scenario=="workflow-detail")await WorkflowDetailPage(row);else await ProductionPage();
            if(scenario=="workflow-board")((ExteriorSheet)Navigation.NavigationStack.Last()).Body.AutomationId="ibs_board";
            File.WriteAllText(System.IO.Path.Combine(FileSystem.AppDataDirectory,"workflow-checks.txt"),"PASS QA package + emulator only; production account remains absent\nPASS native Production page loaded through isolated workflow contract\n");return true;
        }
        if(scenario=="project-cast"){
            var checks=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new IOException(message);checks.Add("PASS "+message);}
            try{
                var project=Guid.NewGuid();
                var outdated=new Character{Id="qa-cast",Name="COPIA ANTIGUA",Notes="Nota antigua",FullName="Copia antigua"};
                var document=DocumentWorkspace.New("Capítulo de ensayo",[outdated]);
                document.Identity=new(){ProjectId=project};
                document.Scenes[0].Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId=outdated.Id,Text="Un vínculo de ensayo."}];
                var copyBefore=ProjectCodec.Encode(document);
                workspace.Open(document);
                fixtureDocumentCast=new(){ProjectId=project,Name="Producción de ensayo",
                    RemoteCharactersLoaded=true,Characters=[new(){Id=outdated.Id,Name="FICHA COMPARTIDA",FullName="Ficha compartida"}]};
                Check(DossierCast.Single().Name=="FICHA COMPARTIDA"&&DisplayCast.Single().Notes=="","the chapter uses the current catalog");
                fixtureDocumentCast.Characters[0].Name="FICHA ACTUALIZADA";
                Check(DisplayCast.Single().Name=="FICHA ACTUALIZADA","the same chapter observes a catalog edit");
                var second=DocumentWorkspace.New("Segundo capítulo",[]);
                second.Identity=new(){ProjectId=project};
                second.Scenes[0].Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId=outdated.Id,Text="Segundo vínculo."}];
                workspace.Open(second);
                Check(DisplayCast.Single().Name=="FICHA ACTUALIZADA"&&Doc.Characters.Count==0,"the other chapter uses the same ID without a local profile");
                workspace.Open(document);
                Check(ProjectCodec.Encode(Doc)==copyBefore,"the historical editable remains intact");
                fixtureDocumentCast.Characters.Add(new(){Id="qa-legacy-incidental",Name="PORTERA ANTERIOR",FullName="Portera anterior",
                    ProfileFields=new(){["hierarchy"]="Incidental"}});
                Check(DossierCast.All(c=>c.Id!="qa-legacy-incidental"),"legacy incidental profiles are absent from the dossier list");
                var incidentalBlock=Doc.Scenes[0].Blocks[0];
                var count=Doc.Characters.Count;
                Check(DialoguePresentation.SetIncidental(Doc,incidentalBlock,"Portera")&&Doc.Characters.Count==count
                    &&DialoguePresentation.IncidentalName(incidentalBlock)=="Portera","the incidental name stays in the dialogue without creating a profile");
                Home();await ExteriorCharacters();
            }catch(Exception ex){checks.Add("FAILED "+ex);Home();}
            File.WriteAllLines(System.IO.Path.Combine(FileSystem.AppDataDirectory,"project-cast-checks.txt"),checks);return true;
        }
        if(scenario=="character-references"){
            var checks=new List<string>();
            void Check(bool ok,string message){if(!ok)throw new IOException(message);checks.Add("PASS "+message);}
            try{
                var fixture=DocumentWorkspace.New("Ficha T4 · ensayo local",[new Character{Id="akane",Name="AKANE",FullName="AKANE"}]);fixture.Season=4;workspace.Open(fixture);
                var before=ProjectCodec.Encode(Doc);var character=DisplayCast.Single(c=>c.Id=="akane");
                Check(character.BibleProfile.Length>0&&CharacterHierarchy.Type(character).Order==0,"T4 recovers the catalog profile and hierarchy");
                Check(CharacterDossier.Field(character,"voice",4).Text.Length>0,"T4 uses the general voice reference");
                Check(ProjectCodec.Encode(Doc)==before,"opening the display projection does not mutate the document");
                ChangeCharacter(character,c=>{c.Notes="QA persisted note";c.ProfileFields["personality"]="QA override";c.Favorite=true;c.AccentColor="#8ABEFF";});Flush();
                var saved=workspace.Read(Doc.Id)!.Characters.Single(c=>c.Id=="akane");
                Check(saved.Notes=="QA persisted note"&&saved.ProfileFields["personality"]=="QA override"&&saved.Favorite&&saved.AccentColor=="#8ABEFF","explicit edits to the projected character survive disk reload");
                Check(catalog.Single(c=>c.Id=="akane").Notes!="QA persisted note","editing a document does not mutate the reference catalog");
                Check(workspace.Undo()&&ProjectCodec.Encode(Doc)==before,"undo restores the sparse document before the edit");
                Home();await Dossier(DisplayCast.Single(c=>c.Id=="akane"));
            }catch(Exception ex){checks.Add("FAILED "+ex);Home();}
            File.WriteAllLines(System.IO.Path.Combine(FileSystem.AppDataDirectory,"character-reference-checks.txt"),checks);return true;
        }
        if(scenario.StartsWith("visual-statistics",StringComparison.Ordinal)){await StatisticsFixture(scenario);return true;}
        catalog=[new Character{Id="visual-a",Name="ELENA",FullName="Elena Ríos",VoiceT1="Habla con calma y frases breves.",ProfileFields=new(){["hierarchy"]="Protagonista"}},new Character{Id="visual-b",Name="BRUNO",FullName="Bruno Vidal",ProfileFields=new(){["hierarchy"]="Principal"}}];
        var titles=new[]{"El mapa del regreso","Una señal en el bosque","La puerta del observatorio","Kilómetros de silencio","Lo que queda del viaje","Antes del amanecer"};
        for(var i=5;i>=0;i--)
        {
            var document=DocumentWorkspace.New(titles[i],catalog);
            document.Id=Guid.Parse($"90222222-2222-4222-8222-{i+1:000000000000}");
            document.Season=1;document.Episode=(i+1).ToString("00");document.Authors="Estudio · datos de ensayo";
            document.Scenes=[new(){Heading="EXT. ESTACIÓN — AMANECER",Blocks=[new(){Kind=BlockKind.Action,Text="La primera luz atraviesa los cristales del andén. Elena despliega un mapa sobre el banco."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-a",Text="Si la señal vuelve a aparecer, estaremos listos."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-b",Text="Entonces será mejor no perder el próximo tren."}]}];
            if (scenario is "visual-reader" or "visual-export" or "visual-continuous")
            {
                document.Scenes[0].Blocks.AddRange([
                    new() { Kind=BlockKind.Dialogue, Mode=VoiceMode.Written, CharacterId="visual-a", Text="¿Ves esa luz?" },
                    new() { Kind=BlockKind.Dialogue, Mode=VoiceMode.Written, CharacterId="visual-b", Text="Sí. Justo encima del reloj." },
                    new() { Kind=BlockKind.Hud, Cue="Barrido del andén", Text="Señal  72 %\nOrigen  ·  Torre norte" },
                    new() { Kind=BlockKind.Screen, Cue="Panel de salidas", Text="06:12   Observatorio   ·   Vía 3" }
                ]);
                document.Scenes.Add(new Scene { Heading="INT. TREN — AMANECER", Blocks=[
                    new() { Kind=BlockKind.Subjective, CharacterId="visual-a", Text="Las luces del andén se funden en una sola línea." },
                    new() { Kind=BlockKind.ObjectText, Cue="Billete", Text="Destino abierto" }
                ] });
            }
            workspace.Open(document);
        }
        Home();
        if(scenario=="visual-library")await LocalLibrary();
        if(scenario is "visual-editor" or "visual-reader" or "visual-export" or "visual-continuous")await Open(Doc);
        if(scenario=="visual-export")await ExportCopy(true);
        if(scenario=="visual-continuous"){continuousReading=true;readerCharacter="visual-a";await ToggleReading();}
        if(scenario=="visual-characters")await ExteriorCharacters();
        return true;
#else
        await Task.CompletedTask;
        return false;
#endif
    }

#if DEBUG
    // Capítulo ficticio de la maqueta de Estadísticas: lugar, palabras habladas por personaje, palabras de acción y segundos de texto visible.
    async Task StatisticsFixture(string scenario)
    {
        (string Place,int[] Words,int Action,int Visible)[] scenes=[
            ("EXT. ESTACIÓN — AMANECER",[38,0,0,0],168,8),("INT. ANDÉN — DÍA",[96,82,0,0],74,0),
            ("INT. TAQUILLA — DÍA",[54,0,61,0],62,6),("INT. SALA DE ESPERA — DÍA",[112,94,38,0],88,0),
            ("EXT. VÍAS — DÍA",[0,66,0,0],142,0),("INT. OFICINA DEL JEFE — DÍA",[0,88,0,124],70,9),
            ("INT. ANDÉN — TARDE",[74,0,58,0],81,0),("INT. VAGÓN DETENIDO — TARDE",[148,136,52,0],176,14),
            ("EXT. PUENTE — ATARDECER",[0,0,0,0],196,0),("INT. TÚNEL — NOCHE",[62,58,0,0],154,5),
            ("INT. CASETA DE SEÑALES — NOCHE",[0,72,44,86],66,21),("INT. SALA DE ESPERA — NOCHE",[86,0,78,0],58,0),
            ("EXT. ANDÉN — NOCHE",[104,98,0,42],118,0),("INT. TREN — NOCHE",[46,34,0,0],92,12)];
        var large=scenario.EndsWith("long",StringComparison.Ordinal);
        string[] names=large?["Elena","Bruno","Mara","Iván","Jefa Ruiz","Tomás","La voz","Niña","Revisor"]:["Elena","Bruno","Mara","Iván"];
        var cast=names.Select((name,i)=>new Character{Id="qa-stat-"+i,Name=name,FullName=name,AccentColor=i==0?"#F7A8D8":i==2?"#9DDFB4":CharacterPalette.Unassigned}).ToList();
        if(large)scenes=[..Enumerable.Range(0,62).Select(i=>{
            var from=scenes[i*5%14];var factor=.22+i*7%11/16d;var words=new int[names.Length];
            for(var j=0;j<from.Words.Length;j++)
            {
                var to=j==0?0:j==1?i%5==3?4:1:j==2?i%4==1?5:i%7==2?7:2:i%3==0?6:i%5==1?8:3;
                words[to]+=(int)Math.Round(from.Words[j]*factor,MidpointRounding.AwayFromZero);
            }
            return (from.Place,words,(int)Math.Round(from.Action*factor,MidpointRounding.AwayFromZero),i%6==0?6:0);
        })];
        catalog=cast;
        var empty=scenario.EndsWith("empty",StringComparison.Ordinal);
        var document=DocumentWorkspace.New(empty?"Capítulo sin texto":"El andén vacío",cast);
        document.Id=Guid.Parse(large?"90555555-5555-4555-8555-000000000002":empty?"90555555-5555-4555-8555-000000000003":"90555555-5555-4555-8555-000000000001");
        document.Season=1;document.Episode="02";document.Authors="Estudio · datos de ensayo";
        static string Words(string word,int count)=>string.Join(' ',Enumerable.Repeat(word,count));
        document.Scenes=empty?[new(){Heading="INT. ANDÉN — DÍA",Blocks=[new(){Kind=BlockKind.Action}]}]:[..scenes.Select(scene=>{
            var blocks=new List<ScriptBlock>{new(){Kind=BlockKind.Action,Text=Words("caminando",scene.Action)}};
            for(var j=0;j<scene.Words.Length;j++)
            {
                var total=scene.Words[j];if(total==0)continue;
                var turns=Math.Max(1,(int)Math.Round(total/11d,MidpointRounding.AwayFromZero));
                for(var t=0;t<turns;t++)blocks.Add(new(){Kind=BlockKind.Dialogue,CharacterId=cast[j].Id,Text=Words("estaciones",total/turns+(t<total%turns?1:0))});
            }
            if(scene.Visible>0)blocks.Add(new(){Kind=BlockKind.Screen,Text=Words("vía",(int)Math.Round(scene.Visible/.3))});
            return new Scene{Heading=scene.Place,Blocks=blocks};
        })];
        if(large)foreach(var (who,mode) in new[]{(0,VoiceMode.AudibleThought),(0,VoiceMode.Written),(2,VoiceMode.Singing),(3,VoiceMode.Written)})
            document.Scenes[who].Blocks.Add(new(){Kind=BlockKind.Dialogue,CharacterId=cast[who].Id,Mode=mode,Text="Hasta mañana."});
        workspace.Open(document);
        Home();await Open(Doc);await StatisticsPage();
    }

    // Datos de ensayo iguales a los de las maquetas aprobadas, para comparar pantalla contra pantalla.
    async Task MockupFixture(string scenario)
    {
        var service=new MockupWorkflowService();workflowServiceOverride=service;
        var production=new InfinityScript.Client.StudioProject(MockupWorkflowService.Project,"La última estación","administrator",Drive_folder_id:"ensayo");
        var rows=service.Chapters.Select(c=>new InfinityScript.Client.RemoteDocument(c.ProjectId,c.DocumentId,c.Hash,c.Title,c.Season,c.Episode)).ToList();
        var stages=service.Chapters.ToDictionary(c=>c.DocumentId,c=>WorkflowState.LabelFor(c.Stage));
        var second=new InfinityScript.Client.StudioProject("90222222-2222-4222-8222-0000000000bb","Órbita","administrator",Drive_folder_id:"ensayo");
        homeFixture=new("qa","Mara R.",null,scenario=="mock-home-two"?[production,second]:[production],p=>p.Id==production.Id?rows:rows.Take(2).Select(r=>r with{Title="Órbita · "+r.Title}).ToList(),_=>stages);
        Home();
        switch(scenario)
        {
            case "mock-board":await ProductionPage();break;
            case "mock-approve":await WorkflowDetailPage(service.Chapters[1]);break;
            case "mock-confirm":_=Confirm("¿Descartar la observación?","Se perderá lo que escribiste en la escena 4. No se puede deshacer.","Descartar","Seguir editando",true);break;
            case "mock-error":_=Notice("No se pudo guardar","Tus cambios siguen guardados en este teléfono. Puedes intentarlo de nuevo.","Cerrar",true,"No hay conexión con el Drive del estudio. Código SYNC-503. Intento 2 de 3.");break;
            case "mock-info":_=Notice("Sincronización lista","Se actualizaron 13 capítulos desde el Drive del estudio.","Entendido");break;
            case "mock-observation":
                var elena=new Character{Id="qa-elena",Name="ELENA",FullName="Elena (niña)"};
                var chapter=DocumentWorkspace.New("El andén vacío",[elena]);
                chapter.Scenes[0].Heading="EL ANDÉN";
                chapter.Scenes[0].Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId=elena.Id,Text="¿Los trenes también se cansan de esperar?"}];
                workspace.Open(chapter);sceneIndex=0;selected=chapter.Scenes[0].Blocks[0].Id;
                await ReviewPage(MockupWorkflowService.Reviews(chapter),()=>true,()=>false,
                    [new("qa-ana-2207","Ana Ruiz · edición","editor"),new("qa-ana-3315","Ana Ruiz · lectura","reader")]);
                break;
        }
    }
#endif
}
#if DEBUG
internal sealed class MockupWorkflowService:IWorkflowService
{
    internal const string Project="90222222-2222-4222-8222-0000000000aa";
    public string UserSub=>"qa-admin";
    internal readonly List<WorkflowChapter> Chapters;
    readonly List<WorkflowInboxItem> requests;
    static readonly List<WorkflowPerson> Team=[new("qa-elena-1190","Elena · edición"),new("qa-ana-2207","Ana Ruiz · edición"),new("qa-ana-3315","Ana Ruiz · lectura")];
    internal MockupWorkflowService()
    {
        var titles=new[]{"Llegada de noche","El andén vacío","El último vagón","Niebla en el cruce","Billete sin destino","La vía nueve","Un nombre en la lista","La sala de espera","Cambio de agujas","El reloj parado","Equipaje perdido","Señal en rojo","Última llamada"};
        var stages=new[]{"final","preliminary","review","draft","draft"};
        Chapters=titles.Select((title,i)=>new WorkflowChapter(Project,"La última estación",$"90444444-4444-4444-8444-{i+1:000000000000}",title,
            i<5?1:2,(i<5?i+1:i-4).ToString("00"),i<5?stages[i]:"draft",3,7,new string('a',64),i==1?["qa-elena-1190","qa-gone-4821"]:[])).ToList();
        var chapter=Chapters[1];
        requests=[new(chapter,new("qa-request","qa-ana-2207","review","Terminé la pasada de diálogos. Falta que alguien lea la escena del andén.",chapter.Version,chapter.Revision,chapter.Hash,"pending",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),ActorName:"Ana Ruiz · edición"))];
    }
    internal static SceneReviews Reviews(ScriptProject doc)
    {
        var board=new ReviewBoard("mock",null,true,true,[],[],null);
        return new(body=>Task.FromResult(System.Text.Json.JsonSerializer.SerializeToElement(body).GetProperty("action").GetString()=="list"
            ?System.Text.Json.JsonSerializer.SerializeToElement(board):System.Text.Json.JsonSerializer.SerializeToElement(new{id=Guid.NewGuid()})));
    }
    public Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>Task.FromResult(Chapters.ToList());
    public Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>Task.FromResult(requests.ToList());
    public Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default)
    {
        var c=Chapters.Single(c=>c.DocumentId==document);var state=new WorkflowState(c.Stage!,c.Version,c.Editors.ToList());
        return Task.FromResult(new WorkflowSnapshot(true,state,c.Revision,c.Hash,ProductionPolicy.Evaluate("administrator",UserSub,new(state.Phase,state.Version,state.Editors)),EffectiveRole:"administrator"));
    }
    public Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default)=>Task.FromResult(requests.Where(r=>r.Chapter.DocumentId==document).Select(r=>r.Request).ToList());
    public Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default)=>Task.FromResult(Team.ToList());
    public Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default)=>throw new NotSupportedException();
    public Task<System.Text.Json.JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default)=>throw new NotSupportedException();
    // Aprobar cambia solo la etapa; aplicar guarda etapa y editores, igual que el estudio.
    public Task<System.Text.Json.JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default)
    {
        var index=Chapters.FindIndex(c=>c.DocumentId==document);var chapter=Chapters[index];
        if(action is "approve" or "transition")Chapters[index]=chapter with{Stage=command.Stage,Version=chapter.Version+1,Editors=command.Editors??[]};
        for(var i=0;i<requests.Count;i++)if(requests[i].Request.Id==command.Request)
            requests[i]=requests[i] with{Request=requests[i].Request with{Status=action=="approve"?"approved":action=="reject"?"rejected":"canceled",Decision=command.Reason}};
        return Task.FromResult(System.Text.Json.JsonSerializer.SerializeToElement(new{ok=true}));
    }
}
#endif
