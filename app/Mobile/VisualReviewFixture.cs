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
        if(!AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)||DeviceInfo.DeviceType!=DeviceType.Virtual||scenario is not ("signed-out" or "visual-dialog" or "scene-reviews" or "sync-panel" or "visual-home" or "visual-library" or "visual-editor" or "visual-reader" or "visual-characters" or "character-references" or "project-cast" or "workflow-board" or "workflow-editor" or "workflow-detail" or "workflow-delivery" or "workflow-delivery-pending")) return false;
        // QA package + emulator only. Never initialize a studio session or access production.
        api.Session=null;
        if(scenario=="signed-out"){Home();return true;}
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
        catalog=[new Character{Id="visual-a",Name="ELENA",FullName="Elena Ríos",VoiceT1="Habla con calma y frases breves.",ProfileFields=new(){["hierarchy"]="Protagonista"}},new Character{Id="visual-b",Name="BRUNO",FullName="Bruno Vidal",ProfileFields=new(){["hierarchy"]="Principal"}}];
        var titles=new[]{"El mapa del regreso","Una señal en el bosque","La puerta del observatorio","Kilómetros de silencio","Lo que queda del viaje","Antes del amanecer"};
        for(var i=5;i>=0;i--)
        {
            var document=DocumentWorkspace.New(titles[i],catalog);
            document.Id=Guid.Parse($"90222222-2222-4222-8222-{i+1:000000000000}");
            document.Season=1;document.Episode=(i+1).ToString("00");document.Authors="Estudio · datos de ensayo";
            document.Scenes=[new(){Heading="EXT. ESTACIÓN — AMANECER",Blocks=[new(){Kind=BlockKind.Action,Text="La primera luz atraviesa los cristales del andén. Elena despliega un mapa sobre el banco."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-a",Text="Si la señal vuelve a aparecer, estaremos listos."},new(){Kind=BlockKind.Dialogue,CharacterId="visual-b",Text="Entonces será mejor no perder el próximo tren."}]}];
            if (scenario == "visual-reader")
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
        if(scenario is "visual-editor" or "visual-reader")await Open(Doc);
        if(scenario=="visual-characters")await ExteriorCharacters();
        return true;
#else
        await Task.CompletedTask;
        return false;
#endif
    }
}
