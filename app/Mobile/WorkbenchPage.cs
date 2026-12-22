using System.Text;

using System.Text.Json;

using CheatGuys.Script.Core;

using InfinityScript.Client;

using Microsoft.Maui.Controls.Shapes;

using Character=CheatGuys.Script.Core.Character;

namespace InfinityScript.Mobile;



public partial class WorkbenchPage : ContentPage

{

 // Nombres de los colores del tema; se aplican con Paint para que cambien sin reconstruir.
 const string Bg="Background",Surface="Surface",Raised="Raised",Ink="Ink",Muted="Muted",Accent="Accent";

 readonly Grid shell=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)}};

 readonly DocumentWorkspace workspace=new(System.IO.Path.Combine(FileSystem.AppDataDirectory,"Documents"));

#if INFINITY_MAINTENANCE_QA
 StudioClient api;
#else
 readonly StudioClient api;
#endif
 List<Character> catalog=[];StudioProfile? profile;int sceneIndex;Guid? selected;bool reading,initialized;double scriptSize=17;string scriptFont="monospace";string route="home";

 Label saveLabel=new Label{FontSize=12}.Paint(Label.TextColorProperty,Muted);readonly IDispatcherTimer saveTimer,cloudTimer;Editor? activeEditor;

 DateTimeOffset nextCoverPreview;bool switchingDocument,cloudTickRunning;
 bool BaseCanEdit=>studioAccess!=null&&api.HasSession?studioAccess.CanEdit(workspace.Document?.Identity?.ProjectId):SessionSafety.CanEdit(workspace.Document?.Identity?.ProjectId,api.HasSession?profile?.Role??api.Session?.User.Role:null,workspace.Document?.Identity?.ProjectId is Guid p?Preferences.Get("role:"+(profile?.Sub??"guest")+":"+p,"reader"):null);

 bool CanEdit=>BaseCanEdit&&WorkflowCanEdit;
 ScriptProject Doc=>workspace.Document!;Scene Scene=>Doc.Scenes[sceneIndex];

 static readonly Dictionary<BlockKind,string> Names=new(){[BlockKind.Action]="Acción",[BlockKind.Dialogue]="Diálogo",[BlockKind.Hud]="HUD de Akane",[BlockKind.Subjective]="Momento subjetivo",[BlockKind.Screen]="Texto en pantalla",[BlockKind.ObjectText]="Texto en objeto",[BlockKind.Sound]="Sonido",[BlockKind.Note]="Nota",[BlockKind.Imported]="Texto importado",[BlockKind.Transition]="Transición",[BlockKind.SequenceStart]="Inicio de secuencia",[BlockKind.SequenceEnd]="Fin de secuencia",[BlockKind.Camera]="Cámara",[BlockKind.SecondaryHeading]="Encabezado secundario",[BlockKind.Intercut]="Intercut",[BlockKind.Montage]="Montaje",[BlockKind.Flashback]="Flashback",[BlockKind.ReturnToPresent]="Regreso al presente",[BlockKind.InsertShot]="Inserto / plano detalle"};

 public WorkbenchPage(){
#if DEBUG
 api=CreateStudioClient();
#else
 api=new StudioClient();
#endif
 Running=this;api.SessionInvalidated=()=>MainThread.BeginInvokeOnMainThread(SessionEnded);this.Paint(BackgroundColorProperty,Bg);SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);Content=shell;ShowLoadingScreen();saveTimer=Dispatcher.CreateTimer();saveTimer.Interval=TimeSpan.FromMilliseconds(450);saveTimer.IsRepeating=false;cloudTimer=Dispatcher.CreateTimer();cloudTimer.Interval=TimeSpan.FromSeconds(1);cloudTimer.IsRepeating=true;cloudTimer.Tick+=async(_,_)=>{if(cloudTickRunning)return;cloudTickRunning=true;try{await AutoPublish();await ProcessClosedDrive();if(api.HasSession&&DateTimeOffset.UtcNow>=nextCoverPreview){nextCoverPreview=DateTimeOffset.UtcNow.AddSeconds(30);if(refreshVisibleProduction!=null)await refreshVisibleProduction();else if(route=="home")await RefreshHome();else if(!IsFocusedEditor()&&await RefreshDocumentCast()&&route=="editor")RenderEditor();}}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}finally{cloudTickRunning=false;}};cloudTimer.Start();saveTimer.Tick+=async(_,_)=>await SaveTick();Loaded+=async(_,_)=>{if(initialized)return;initialized=true;await Initialize();};Connectivity.ConnectivityChanged+=(_,e)=>{if(e.NetworkAccess==NetworkAccess.Internet)Dispatcher.Dispatch(async()=>await ResumeSync());};SizeChanged+=(_,_)=>{if(route=="editor"&&Width!=renderedWidth&&!IsFocusedEditor())RenderEditor();else if(initialized&&route=="home"&&Width>0&&homeWide!=(Width>=600)&&Navigation.ModalStack.Count==0&&Navigation.NavigationStack.LastOrDefault()==this)Home();};}

 async Task Initialize(){try{await Task.Yield();using var stream=await FileSystem.OpenAppPackageFileAsync("characters.json");catalog=await JsonSerializer.DeserializeAsync<List<Character>>(stream,ProjectCodec.Options)??[];try{var stored=await SecureStorage.GetAsync("studio-session");if(stored!=null)api.Session=JsonSerializer.Deserialize<StudioSession>(stored);}catch(Exception ex)when(ex is JsonException or System.Security.Cryptography.CryptographicException or IOException){SecureStorage.Remove("studio-session");needsLogin=true;}
#if INFINITY_MAINTENANCE_QA
if (Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario") == "performance" &&
    AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal) && DeviceInfo.DeviceType==DeviceType.Virtual && api.Session==null)
{
    Home();
    Dispatcher.Dispatch(async()=>await PerformanceJourney());
    return;
}
if (Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario") == "live" &&
    AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal) && DeviceInfo.DeviceType==DeviceType.Virtual && api.Session==null)
{
    Home();
    Dispatcher.Dispatch(async()=>await LiveJourney(8799));
    return;
}
if (Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario") == "maintenance-qa")
 await LoadMaintenanceSession();
#endif
if(await TryVisualReviewFixture())return;
#if DEBUG
if(IsCatalogVerification){
 api.Session=new StudioSession(new string('f',64),DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),new StudioUser("catalog-fixture","Prueba de catálogo","editor"));
 Home();await StudioDocuments(CatalogFixture.Project);return;
}
if(AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)&&DeviceInfo.DeviceType==DeviceType.Virtual&&Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario")=="expired-session"){
 var fixture=DocumentWorkspace.New("Ensayo sesión caducada",catalog);fixture.Scenes[0].Blocks[0].Text="LOCAL-QA-001";workspace.Open(fixture);api.Session=new StudioSession(new string('f',64),1,new StudioUser("qa","Cuenta de ensayo","editor"));
}
if(AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)&&DeviceInfo.DeviceType==DeviceType.Virtual&&Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario")=="scroll"){
 var fixture=DocumentWorkspace.New("Ensayo de desplazamiento · no canon",catalog);fixture.Scenes[0].Blocks=Enumerable.Range(1,35).Select(i=>new ScriptBlock{Kind=BlockKind.Action,Text=$"QA BLOQUE {i:00}. Esta es una copia de prueba para comprobar selección, teclado y desplazamiento.\nEl guion de producción no interviene en este ensayo."}).ToList();workspace.Open(fixture);
}
#endif

#if DEBUG
if(AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)&&DeviceInfo.DeviceType==DeviceType.Virtual&&Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario")=="installer"){
 var probe=new VerticalStackLayout{Padding=24,Spacing=20};probe.Add(Text("Ensayo del instalador · emulador QA",22));probe.Add(Button("Probar instalador verificado",async()=>{var release=JsonSerializer.Deserialize<AndroidRelease>(await File.ReadAllTextAsync(System.IO.Path.Combine(FileSystem.CacheDirectory,"Updates","probe.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??throw new IOException("Falta el manifiesto de ensayo");ApkInstallActivity.Begin(System.IO.Path.Combine(FileSystem.CacheDirectory,"Updates","probe.apk"),release);}));Content=probe;return;
}
#endif
#if DEBUG
if(AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)&&DeviceInfo.DeviceType==DeviceType.Virtual&&Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario")=="conflict-review"){
 var fixture=DocumentWorkspace.New("Comparación técnica · no canon",catalog);fixture.Identity=new(){ProjectId=Guid.NewGuid()};fixture.Scenes[0].Blocks[0].Text="Propuesta compartida";workspace.Open(fixture);liveDocument=fixture.Id;live=new LiveSession(workspace.PathFor(fixture.Id)+".live.json");
 await live.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=SharedScript.Elements(fixture).ToDictionary(p=>p.Key,p=>new{value=p.Value,revision=6}),history=Array.Empty<object>()}),Doc,false);
 workspace.Change(p=>p.Scenes[0].Blocks[0].Text="Propuesta local conservada");Flush();live.Capture(Doc);RenderEditor();await ReviewConflict();return;
}
#endif
if(api.Session!=null&&!api.HasSession)api.Invalidate(api.Session);if(loadingMessage!=null)loadingMessage.Text="Recuperando tu cuenta y biblioteca…";if(api.HasSession)try{await RefreshStudioAccess();}catch(StudioApiException ex)when(ex.Status==401){SessionEnded();}catch(HttpRequestException){}catch(IOException){}if(workspace.Document==null&&api.HasSession){var pending=PendingDocuments().FirstOrDefault(d=>d.Identity?.ProjectId!=null&&workspace.Remote(d.Id)!=null);if(pending!=null)await workspace.OpenAsync(pending);}Home();if(workspace.Document?.Identity?.ProjectId!=null&&api.HasSession)_ = ResumeSync();}catch(Exception ex){await Error(ex);Home();}finally{await EndLoadingScreen();}}

 bool IsFocusedEditor()=>activeEditor?.IsFocused==true;

 internal void PausePolling()=>cloudTimer.Stop();
 internal void ResumePolling(){if(Running==this&&!cloudTimer.IsRunning)cloudTimer.Start();}
 public void Flush(){try{var changed=workspace.Dirty;workspace.Flush();if(changed)TrackPendingDrive();if(route=="editor")RefreshSaveIndicator();}catch(Exception ex){saveLabel.Text="Error de guardado · exporta una copia";System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}}

 int edits;
 // Guardado al dejar de teclear: la escritura va fuera del hilo de la interfaz y la colaboración se envía después.
 async Task SaveLocal(){var id=workspace.Document?.Id;
  try{if(await workspace.SaveAsync()&&workspace.Document?.Id==id){TrackPendingDrive();if(route=="editor")RefreshSaveIndicator();}}catch(Exception ex){saveLabel.Text="Error de guardado · exporta una copia";System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}}
 async Task SaveTick(){var mark=edits;var id=workspace.Document?.Id;
  await SaveLocal();
  // Si se editó mientras tanto, el temporizador ya está en marcha y envía después de guardar esa versión.
  if(mark==edits&&workspace.Document?.Id==id&&live?.Ready==true&&!live.Conflict&&id==liveDocument)try{await SendLive(live,Doc.Id);}catch{saveLabel.Text="Sin conexión · copia local conservada";}}

 void Changed(Action<ScriptProject> edit,bool checkpoint=true,ScriptBlock? changedBlock=null){if(!CanEdit)throw new IOException("Tu rol permite consultar o comentar este guion, no editarlo.");workspace.Change(edit,checkpoint);MarkDriveChanged();if(liveDocument==workspace.Document?.Id){if(changedBlock!=null)live?.CaptureBlock(changedBlock);else CaptureLive();}edits++;editorBlocks?.Busy();saveTimer.Stop();saveTimer.Start();
 // El estado local no cambia entre teclas. El estudio sí puede recibir confirmaciones.
 if(Doc.Identity?.ProjectId!=null || saveLabel.Text!=workspace.Status || refreshHistory!=null){
     saveLabel.Text="Guardando en este dispositivo…";
     RefreshSaveIndicator();
 }}

 Label Text(string text,double size=16,string? color=null,bool bold=false)=>new Label{Text=text,FontSize=size,FontFamily=size>=26?"InstrumentSansBold":bold?"InstrumentSansSemiBold":"InstrumentSans",FontAttributes=FontAttributes.None,LineBreakMode=LineBreakMode.WordWrap}.Paint(Label.TextColorProperty,color??Ink);

 Button Button(string text,Func<Task> action,bool primary=false){var b=new Button{Text=text,CornerRadius=12,MinimumHeightRequest=48,Padding=new Thickness(14,8),FontSize=14,FontFamily="InstrumentSans"}.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,primary?"OnAccent":Ink).Paint(BackgroundColorProperty,primary?Accent:"Transparent");b.Clicked+=async(_,_)=>{if(!b.IsEnabled)return;b.IsEnabled=false;try{await Run(action);}finally{b.IsEnabled=true;}};return b;}

 ImageButton Icon(string image,string label,Func<Task> action){var b=new ImageButton{Source=image+".png",HeightRequest=48,WidthRequest=48,Padding=13,BackgroundColor=Colors.Transparent,CornerRadius=12};SemanticProperties.SetDescription(b,label);b.Clicked+=async(_,_)=>{if(!b.IsEnabled)return;b.IsEnabled=false;try{await Run(action);}finally{b.IsEnabled=true;}};return b;}

 async Task Run(Func<Task> action){try{await action();}catch(OperationCanceledException){}catch(StudioApiException ex)when(ex.Status==401){SessionEnded();await Account();}catch(Exception ex){await Error(ex);}}

 Task Error(Exception ex)=>Notice("No se completó la operación",ex is System.Net.WebSockets.WebSocketException?"No se pudo conectar al estudio. Puedes seguir con la copia local y revisar tu cuenta.":ex is HttpRequestException?"No se pudo conectar. Tu copia local se conserva.":ex is IOException?ex.Message:"No se completó la operación. Tu copia local está conservada. Inténtalo de nuevo.","Aceptar",true,ex switch{StudioApiException api=>"Código "+api.Status+(api.Code==null?"":" · "+api.Code),HttpRequestException or System.Net.WebSockets.WebSocketException=>ex.Message,IOException=>null,_=>ex.GetType().Name});

 Border Panel(View view,Thickness? padding=null)=>new Border{Content=view,Padding=padding??new Thickness(16),StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=16}}.Paint(BackgroundColorProperty,Surface).Paint(Border.StrokeProperty,"Line");

 static VerticalStackLayout Stack(params View[] items){var s=new VerticalStackLayout{Spacing=12};foreach(var i in items)s.Add(i);return s;}

 void Clear(string next){_=SaveLocal();editorBlocks=null;route=next;activeEditor=null;editorFooter=null;renderedSelection=null;foreach(var child in shell.Children.Where(child=>!ReferenceEquals(child,startupView)).ToArray())shell.Children.Remove(child);}

 void Add(View view,int row){shell.Add(view,0,row);}

 Grid? accountHost;
 void UpdateAccountHeader(){if(accountHost==null)return;accountHost.Clear();if(api.HasSession&&profile!=null){var avatar=new ImageButton{AutomationId="ibs_avatar",Source=profile.Picture_url??"circle_user_round.png",HeightRequest=40,WidthRequest=40,CornerRadius=20}.Paint(BackgroundColorProperty,Raised);SemanticProperties.SetDescription(avatar,"Cuenta de "+profile.DisplayName);avatar.Clicked+=async(_,_)=>await Run(Account);accountHost.Add(avatar);}else{var entry=Button("Entrar",Account);entry.FontSize=12;entry.Padding=new Thickness(10,0);accountHost.Add(entry);}}
 View Header(string title,bool back=true){var grid=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},Padding=new Thickness(8,4),ColumnSpacing=4};grid.Add(Icon(back?"arrow_left":"library",back?"Biblioteca":"Inicio",()=>{Home();return Task.CompletedTask;}),0,0);var identity=new VerticalStackLayout{Spacing=2,VerticalOptions=LayoutOptions.Center};var titleLabel=Text(title,16,bold:true);titleLabel.MaxLines=1;titleLabel.LineBreakMode=LineBreakMode.TailTruncation;SemanticProperties.SetDescription(titleLabel,title);identity.Add(titleLabel);if(back&&workspace.Document?.Identity?.ProjectId!=null)identity.Add(WorkflowBadgeView());identity.Add(Text(api.HasSession?profile?.DisplayName??"Conectando al estudio":needsLogin?"Sesión finalizada · copia local":"Escritura local",11,Muted));grid.Add(identity,1,0);if(back)grid.Add(Icon("history","Historial y comentarios",ShowHistory),2,0);accountHost=new Grid{VerticalOptions=LayoutOptions.Center};grid.Add(accountHost,3,0);UpdateAccountHeader();return grid;}

 View Scroll(View content)=>new ScrollView{Content=content};

 Button HomeNav(string label,string icon,Func<Task> action,bool selected=false){var b=Button(label,action);b.ImageSource=icon+".png";b.ContentLayout=new Microsoft.Maui.Controls.Button.ButtonContentLayout(Microsoft.Maui.Controls.Button.ButtonContentLayout.ImagePosition.Top,3);b.FontSize=11;b.Padding=new Thickness(8,4);b.MinimumHeightRequest=60;b.Paint(BackgroundColorProperty,selected?Raised:"Transparent");b.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,selected?Accent:Muted);b.Paint(StudioPaint.TintProperty,selected?Accent:Muted);return b;}
 void Home(){if(route=="editor"){_ = Run(ReturnHome);return;}Clear("home");ExteriorHome();}

 async Task<bool> Open(ScriptProject document,bool reloadLocal=false){
 if(switchingDocument)return false;switchingDocument=true;
 try{
 await StopClosedDrive();
 if(reloadLocal&&File.Exists(workspace.PathFor(document.Id)))document=ProjectStore.Read(workspace.PathFor(document.Id));
 if(workspace.Document!=null){await SaveLocal();if(!await AutoPublish(true)&&!await Confirm("Guardado en Drive pendiente",DriveLabel()+". La copia local está conservada y queda en cola para reintentar con la aplicación abierta.","Cambiar de guion","Seguir editando"))return false;}
 // Valida, clona, guarda y compara con Drive fuera de la pantalla, antes de cambiar de guion.
 var opening=document;var drive=await Task.Run(()=>ReadDriveState(opening));
 await workspace.OpenAsync(document);
 document=Doc;
 if(liveDocument!=document.Id){live?.Dispose();live=null;liveDocument=null;}driveStates[document.Id]=drive;LoadCachedWorkflow();sceneIndex=0;selected=document.Scenes[0].Blocks.FirstOrDefault()?.Id;reading=false;RenderEditor();Dispatcher.Dispatch(async()=>{try{if(workspace.Document?.Id!=document.Id)return;await RefreshDocumentWorkflow();try{if(await RefreshDocumentCast()&&workspace.Document?.Id==document.Id&&route=="editor")RefreshEditor();}
 catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}
 if(workspace.Document?.Id==document.Id&&api.HasSession&&document.Identity?.ProjectId!=null&&workspace.Remote(document.Id)!=null){if(live==null)await ConnectLive();for(var i=0;i<100&&live?.Ready!=true;i++)await Task.Delay(100);}}catch{saveLabel.Text="Revisión pendiente · copia local conservada";}});return true;}finally{switchingDocument=false;}}

 async Task NewDocument(){var title=await AskText("Nuevo guion","Título","Crear","Cancelar",maxLength:250);if(string.IsNullOrWhiteSpace(title))return;if(await Open(DocumentWorkspace.New(title,catalog)))Flush();}

 Guid? renderedSelection;
 Grid? editorFooter;
 ScrollView? editorReference;

 void SelectEditorBlock(Guid id)
 {
     selected=id;
     // Las opciones de bloque también cambian selected. Usar la selección que sigue en pantalla.
     if((Width>=700)!=(editorReference!=null) || !CanEdit || deferredRender || reviewAnchor!=null || renderedScene!=Scene.Id ||
        editorViewport==null || editorFooter==null ||
        renderedSelection is not Guid old || old==id ||
        !blockViews.TryGetValue(old,out var previous) || !blockViews.TryGetValue(id,out var next) ||
        Scene.Blocks.FirstOrDefault(b=>b.Id==old) is not {} inactive ||
        Scene.Blocks.FirstOrDefault(b=>b.Id==id) is not {} active)
     {
         RenderEditor();
         return;
     }

     _=SaveLocal();
     var cast=editorCast=DisplayCast;
     var replacement=EditorBlock(active,cast);
     editorBlocks?.Keep(id);
     ReplaceBlock(previous,blockViews[old]=EditorBlock(inactive,cast));
     ReplaceBlock(next,blockViews[id]=replacement);
     renderedSelection=drawnSelection=id;
     RefreshSelectionViews(cast);
 }
 // Tipo, personaje, acotación y voz solo cambian el bloque activo, el pie y la referencia.
 void RefreshActiveBlock()
 {
     if(route!="editor" || reading || !CanEdit || deferredRender || reviewAnchor!=null || renderedScene!=Scene.Id ||
        (Width>=700)!=(editorReference!=null) || editorViewport==null || editorFooter==null ||
        renderedSelection is not Guid id || selected!=id || !blockViews.TryGetValue(id,out var previous) ||
        Active is not {} active)
     {
         RenderEditor();
         return;
     }

     _=SaveLocal();
     var cast=editorCast=DisplayCast;
     var replacement=EditorBlock(active,cast);
     editorBlocks?.Keep(id);
     ReplaceBlock(previous,blockViews[id]=replacement);
     RefreshSelectionViews(cast);
 }
 void RefreshSelectionViews(List<Character> cast)
 {
     shell.Children.Remove(editorFooter!);
     saveLabel=new Label{FontSize=12}.Paint(Label.TextColorProperty,Muted);
     editorFooter=EditorFooter(cast);
     Add(editorFooter,2);
     if(editorReference!=null)editorReference.Content=WritingReference();
 }
 VerticalStackLayout WritingReference()
 {
     var chosen=DossierCast.FirstOrDefault(c=>c.Id==Scene.Blocks.FirstOrDefault(b=>b.Id==selected)?.CharacterId);var reference=Stack(Text("REFERENCIA DE ESCRITURA",11,Muted));reference.Padding=18;if(chosen!=null){reference.Add(Text(chosen.FullName,20,bold:true));foreach(var key in new[]{"voice","personality","acting"}){var f=CharacterDossier.Field(chosen,key,Doc.Season);reference.Add(Text(f.Title,15,Accent,true));reference.Add(Text(string.IsNullOrEmpty(f.Text)?"Sin datos documentados.":f.Text,14));}}else reference.Add(Text("Selecciona un diálogo para consultar a su personaje.",14,Muted));
     return reference;
 }
 // El teclado solo cambia la altura: la escena se vuelve a crear únicamente si cambia el ancho.
 double renderedWidth=-1;
 void RenderEditor()
 {
     if (workspace.Document == null) { Home(); return; }
     renderedWidth = Width;
     renderedSession = SessionSign();
     sceneIndex = Math.Clamp(sceneIndex, 0, Doc.Scenes.Count - 1);
     if (reading) { RenderReading(); return; }
     var viewport = CaptureViewport();
     blockViews.Clear();
     blockSigns.Clear();
     if(heightsFor!=(Width,scriptSize,scriptFont)){blockHeights.Clear();heightsFor=(Width,scriptSize,scriptFont);}
     deferredRender=false;
     Clear("editor");
     saveLabel = new Label { FontSize = 12 }.Paint(Label.TextColorProperty, Muted);
     Add(Header(Doc.Title), 0);
     var main = new Grid { AutomationId = "ibs_editor", RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
     var controls = new Grid
     {
         ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Auto) },
         Padding = new Thickness(8, 0)
     };
     var scenes = Button($"Escena {sceneIndex+1:00} / {Doc.Scenes.Count:00}", Scenes);
     scenes.Padding = new Thickness(4, 0);
     controls.Add(scenes, 0, 0);
     controls.Add(Icon("eye", "Modo de lectura", ToggleReading), 1, 0);
     controls.Add(Icon("users_round", "Fichas de personajes", Characters), 2, 0);
     controls.Add(Icon("ellipsis", "Herramientas del guion", Tools), 3, 0);
     main.Add(controls, 0, 0);

 var sceneScroll=new ScrollView();var blocks=new LazyBlocks(sceneScroll,()=>ReferenceEquals(editorViewport,sceneScroll)&&route=="editor"&&!reading,blockHeights){Spacing=22,Padding=new Thickness(24,24)};var heading=Text(ScriptText.Heading(Doc,sceneIndex),16,bold:true);heading.FontFamily="monospace";var headingTap=new TapGestureRecognizer();headingTap.Tapped+=async(_,_)=>await Run(EditHeading);heading.GestureRecognizers.Add(headingTap);blocks.Add(heading);

 if(Scene.Blocks.Count==0)blocks.Add(Button("Añadir primer bloque",AddBlock,true));

 var displayCast=editorCast=DisplayCast;
 blocks.SetItems(Scene.Blocks.Select(EditorItem).ToList());
 // De entrada solo la pantalla que se va a mostrar.
 var top=viewport.Anchor is Guid anchor?Math.Max(0,blocks.Expected(anchor)-viewport.Relative):viewport.Offset;
 blocks.Cover(top-100,top+(Height>0?Height:800));
 editorBlocks=blocks;drawnOrder=Scene.Blocks.Select(b=>b.Id).ToList();drawnSelection=selected;renderedFrame=FrameSign();
 renderedSelection=CanEdit?selected:null;

 sceneScroll.Content=blocks;AttachViewport(sceneScroll,viewport);main.Add(sceneScroll,0,1);

 editorReference=null;
 if(Width>=700){var split=new Grid{ColumnDefinitions={new(GridLength.Star),new(new GridLength(240))}};split.Add(main,0,0);editorReference=new ScrollView{Content=WritingReference()};split.Add(editorReference,1,0);Add(split,1);}else Add(main,1);

 editorFooter=EditorFooter(displayCast);
 Add(editorFooter,2);
 }

 static string BlockLabel(ScriptBlock block,Character? c,List<Character> cast)=>block.Kind==BlockKind.Dialogue?DialoguePresentation.Label(block,c?.Name??"ELIGE PERSONAJE"):BlockPresentation.Resource(block.Kind)||block.Kind==BlockKind.Imported?BlockPresentation.Label(block,cast):Names[block.Kind].ToUpperInvariant();

 View EditorBlock(ScriptBlock block,List<Character> displayCast)
 {
 var active=block.Id==selected&&CanEdit;var c=displayCast.FirstOrDefault(c=>c.Id==block.CharacterId);var color=c==null?Accent:StudioThemeService.Character(c.AccentColor);var section=new VerticalStackLayout{Spacing=6};var label=BlockLabel(block,c,displayCast);blockSigns[block.Id]=BlockSign(block,displayCast);var badge=Text(label,11,block.Kind==BlockKind.Imported&&BlockPresentation.ImportedLabel(block)==null?"Pending":active||BlockPresentation.Resource(block.Kind)?color:Muted,true);var blockHead=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)}};blockHead.Add(badge,0);if(CanEdit)blockHead.Add(Icon("ellipsis","Opciones de este bloque",async()=>{selected=block.Id;await BlockTools();}),1);section.Add(blockHead);if(block.Kind==BlockKind.Dialogue&&!string.IsNullOrWhiteSpace(block.Parenthetical))section.Add(Text("("+block.Parenthetical.Trim('(',')')+")",14,Muted));

 if(active){var editor=new Editor{Text=block.Text,FontFamily=scriptFont,FontSize=scriptSize,BackgroundColor=Colors.Transparent,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=120,IsSpellCheckEnabled=true,IsTextPredictionEnabled=true,Placeholder="Escribe aquí…"};activeEditor=editor;editor.Focused+=(_,_)=>workspace.Checkpoint();editor.TextChanged+=(_,e)=>{var target=Scene.Blocks.FirstOrDefault(b=>b.Id==block.Id);if(target==null||e.NewTextValue==target.Text)return;if(!CanEdit){editor.IsReadOnly=true;editor.Text=target.Text;saveLabel.Text="Entra de nuevo para editar el guion del estudio.";if(api.Session!=null&&!api.HasSession)api.Invalidate(api.Session);return;}try{Changed(_=>{target.Text=e.NewTextValue??"";target.SourceLines=null;},false,target);}catch(IOException){saveLabel.Text="Cambio sin confirmar · conserva esta ventana y exporta una copia.";}};editor.Unfocused+=(_,_)=>{if(deferredRender){deferredRender=false;Dispatcher.Dispatch(RenderEditor);}};section.Add(editor);}else{var text=Text(string.IsNullOrEmpty(block.Text)?"Toca para escribir…":block.Text,scriptSize,Ink);text.FontFamily=scriptFont;text.LineHeight=1.4;section.Add(text);var tap=new TapGestureRecognizer();tap.Tapped+=(_,_)=>SelectEditorBlock(block.Id);section.GestureRecognizers.Add(tap);}

 // Sin fondo ni línea no hace falta un marco: es lo más caro de crear en cada bloque.
 if(!active&&!BlockPresentation.Resource(block.Kind)&&block.Kind!=BlockKind.Imported){section.Padding=new Thickness(0,10);return section;}
 var container=new Border{Content=section,Padding=new Thickness(active||BlockPresentation.Resource(block.Kind)?14:0,10),StrokeThickness=BlockPresentation.Resource(block.Kind)||block.Kind==BlockKind.Imported?1:0,StrokeShape=new RoundRectangle{CornerRadius=10}}.Paint(Border.StrokeProperty,Accent).Paint(BackgroundColorProperty,active||BlockPresentation.Resource(block.Kind)?"Selected":"Transparent");
     return container;
 }

 Grid EditorFooter(List<Character> displayCast)
 {
 var foot=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto)},Padding=new Thickness(10,4)}.Paint(BackgroundColorProperty,Surface);var compactTools=Width<380;var tools=new Grid{ColumnDefinitions={new(GridLength.Star),new(compactTools?GridLength.Auto:GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=4};var current=Scene.Blocks.FirstOrDefault(b=>b.Id==selected);tools.Add(Button(current==null?"Tipo":Names[current.Kind],ChangeType),0,0);if(compactTools)tools.Add(Icon(current?.Kind is BlockKind.Dialogue or BlockKind.Subjective?"users_round":"ellipsis",current?.Kind is BlockKind.Dialogue or BlockKind.Subjective?"Seleccionar personaje":"Herramientas",current?.Kind is BlockKind.Dialogue or BlockKind.Subjective?ChooseSpeaker:Tools),1,0);else tools.Add(Button(current?.Kind is BlockKind.Dialogue or BlockKind.Subjective?(DialoguePresentation.IncidentalName(current)??displayCast.FirstOrDefault(c=>c.Id==current.CharacterId)?.Name??"Personaje"):"Herramientas",current?.Kind is BlockKind.Dialogue or BlockKind.Subjective?ChooseSpeaker:Tools),1,0);tools.Add(Icon("undo_2","Deshacer",()=>{HistoryStep(false);return Task.CompletedTask;}),2,0);tools.Add(Icon("plus","Añadir bloque",AddBlock),3,0);foreach(var control in tools.Children.OfType<Button>()){control.Paint(BackgroundColorProperty,Raised);control.FontSize=13;}foot.Add(tools,0,0);if(current?.Kind==BlockKind.Dialogue){var voice=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=6};var mode=ScriptText.ModeLabel(DialoguePresentation.Effective(current));voice.Add(Button("Voz · "+(mode.Length>0?mode:"Presencial"),ChooseVoiceMode));voice.Add(Button("Acotación",DialogueSettings),1);foot.Add(voice,0,1);}saveLabel.MaxLines=2;saveLabel.LineBreakMode=LineBreakMode.TailTruncation;var details=new TapGestureRecognizer();details.Tapped+=async(_,_)=>await Run(ShowHistory);saveLabel.GestureRecognizers.Add(details);saveLabel.Text=DriveLabel();saveLabel.Margin=new Thickness(8,4);foot.Add(saveLabel,0,2);return foot;
 }


 ScriptBlock? Active=>Scene.Blocks.FirstOrDefault(b=>b.Id==selected);

 async Task AddBlock(){var choice=await AskChoice("Añadir bloque","Cancelar",null,Names.Where(x=>x.Key!=BlockKind.Imported).Select(x=>x.Value).ToArray());if(choice==null||choice=="Cancelar")return;var kind=Names.Single(k=>k.Value==choice).Key;var block=new ScriptBlock{Kind=kind};if(kind==BlockKind.Transition){var transition=await TransitionText();if(transition==null)return;block.Text=transition;}Changed(_=>{var index=Scene.Blocks.FindIndex(b=>b.Id==selected);Scene.Blocks.Insert(index<0?Scene.Blocks.Count:index+1,block);});selected=block.Id;RenderEditor();}

 async Task ChangeType(){if(Active==null){await AddBlock();return;}var choice=await AskChoice("Tipo de bloque","Cancelar",null,Names.Where(x=>x.Key!=BlockKind.Imported).Select(x=>x.Value).ToArray());if(choice==null||choice=="Cancelar")return;var target=Active!;var kind=Names.Single(k=>k.Value==choice).Key;string? transition=null;if(kind==BlockKind.Transition){transition=await TransitionText();if(transition==null)return;}Changed(_=>{DialoguePresentation.SetKind(target,kind);if(transition!=null)target.Text=transition;});RefreshActiveBlock();if(kind==BlockKind.Subjective)await ChooseSpeaker();}

 async Task<string?> TransitionText(){var value=await AskChoice("Corte o transición","Cancelar",null,"CORTE A:","FUNDIDO A NEGRO","ENCADENADO A:","Personalizada…");if(value=="Personalizada…")value=await AskText("Transición","Texto de la transición");return string.IsNullOrWhiteSpace(value)||value=="Cancelar"?null:value;}

 async Task ChooseSpeaker()
 {
  if(Active is not {Kind:BlockKind.Dialogue or BlockKind.Subjective} active||!CanEdit)return;
  var block=active.Id;
  var document=Doc.Id;
  var production=Doc.Identity?.ProjectId!=null;
  var characters=CharacterHierarchy.Sort(DossierCast);
  var create=production?"＋ Crear personaje de producción":"＋ Crear personaje para este guion";
  const string incidental="Hablante incidental sin ficha";
  var fixedOptions=new List<string>();
  if(active.Kind==BlockKind.Dialogue)fixedOptions.Add(incidental);
  if(!(production&&!api.HasSession))fixedOptions.Add(create);
  var names=ChoiceLabels.Characters(characters,fixedOptions.ToArray());
  var options=fixedOptions.Concat(names).ToArray();
  var position=await AskChoiceIndex("Personaje del bloque","Cancelar",null,options);
  if(workspace.Document?.Id!=document||Active?.Id!=block)return;
  var choice=position<0?null:position<fixedOptions.Count?fixedOptions[position]:null;
  if(choice==incidental){
   var cue=await AskText("Hablante incidental","Nombre que aparecerá en el diálogo","Asignar","Cancelar",
    maxLength:100,initialValue:DialoguePresentation.IncidentalName(active)??"");
   if(string.IsNullOrWhiteSpace(cue)||workspace.Document?.Id!=document||!ReferenceEquals(Active,active)||active.Kind!=BlockKind.Dialogue||!CanEdit)return;
   Changed(p=>DialoguePresentation.SetIncidental(p,active,cue));RefreshActiveBlock();return;
  }
  if(choice==create){await CreateScriptCharacter(true);return;}
  var index=position-fixedOptions.Count;
  if(index<0)return;
  Changed(p=>DialoguePresentation.SetSpeaker(Active!,characters[index].Id));RefreshActiveBlock();
 }
 async Task EditHeading(){var heading=await AskText("Encabezado de escena","Interior/exterior, lugar y momento","Guardar","Cancelar",initialValue:Scene.Heading,maxLength:1000);if(heading==null)return;Changed(_=>{Scene.Heading=heading;Scene.SourceHeading=null;});RenderEditor();}

 async Task Scenes(){Flush();var page=Sheet("Escenas");var list=Stack();foreach(var item in Doc.Scenes.Select((s,i)=>(s,i))){var index=item.i;list.Add(Button(ScriptText.Heading(Doc,index),async()=>{sceneIndex=index;selected=Doc.Scenes[index].Blocks.FirstOrDefault()?.Id;await Navigation.PopAsync();RenderEditor();}));}list.Add(Button("Nueva escena",async()=>{Changed(p=>p.Scenes.Add(new Scene{Blocks=[new(){Kind=BlockKind.Action}]}));sceneIndex=Doc.Scenes.Count-1;selected=Scene.Blocks[0].Id;await Navigation.PopAsync();RenderEditor();},true));list.Add(Button("Mover escena actual",async()=>{var position=await AskText("Mover escena","Posición de destino",keyboard:Keyboard.Numeric,initialValue:(sceneIndex+1).ToString());if(int.TryParse(position,out var n)&&n>=1&&n<=Doc.Scenes.Count){Changed(p=>SceneEditing.Move(p,sceneIndex,n-1));sceneIndex=n-1;await Navigation.PopAsync();RenderEditor();}}));list.Add(Button("Fusionar con la siguiente",async()=>{if(sceneIndex+1>=Doc.Scenes.Count)return;if(await Confirm("Fusionar escenas","Se conservarán los bloques y el encabezado de la siguiente como acción.","Fusionar","Cancelar")){Changed(p=>SceneEditing.Merge(p,sceneIndex,sceneIndex+1,true));await Navigation.PopAsync();RenderEditor();}}));list.Add(Button("Eliminar escena actual",async()=>{if(Doc.Scenes.Count<=1){await Notice("Escena necesaria","El guion debe conservar una escena.","Aceptar");return;}if(await Confirm("Eliminar escena","Sus bloques se quitarán. Puedes deshacer desde el editor.","Eliminar","Cancelar",true)){Changed(p=>SceneEditing.Remove(p,sceneIndex));sceneIndex=Math.Min(sceneIndex,Doc.Scenes.Count-1);selected=null;await Navigation.PopAsync();RenderEditor();}}));page.Body=Scroll(Padded(list));await Navigation.PushAsync(page);}

 StudioSheet Sheet(string title)=>new(title);

 View Padded(VerticalStackLayout content){content.Padding=20;return content;}



 async Task DialogueSettings(){if(Active?.Kind!=BlockKind.Dialogue)return;var block=Active;var text=await AskText("Acotación","Cómo se dice o actúa este parlamento","Guardar","Cancelar",initialValue:block.Parenthetical);if(text==null)return;Changed(_=>{block.Parenthetical=text;block.SourceLines=null;});RefreshActiveBlock();}
 async Task ChooseVoiceMode(){if(Active?.Kind!=BlockKind.Dialogue)return;var block=Active;var modes=Enum.GetValues<VoiceMode>();string[] labels=["Presencial","V.O. · Voz en off","O.S. · Fuera de campo","TELÉFONO","Pensamiento audible","Canto","Mensaje escrito"];var choice=await AskChoice("Modalidad del diálogo","Cancelar",null,labels);var index=Array.IndexOf(labels,choice);if(index<0)return;Changed(_=>DialoguePresentation.SetMode(block,modes[index]));RefreshActiveBlock();}


 async Task BlockTools(){if(Active==null)return;var block=Active;var choice=await AskChoice("Bloque activo","Cancelar",null,"Subir","Bajar","Duplicar","Eliminar");if(choice is not ("Subir" or "Bajar" or "Duplicar" or "Eliminar"))return;var position=Scene.Blocks.IndexOf(block);if(choice=="Subir"&&position<=0||choice=="Bajar"&&position>=Scene.Blocks.Count-1)return;Changed(_=>{var i=Scene.Blocks.IndexOf(block);if(choice=="Eliminar"){Scene.Blocks.Remove(block);selected=Scene.Blocks.ElementAtOrDefault(Math.Min(i,Scene.Blocks.Count-1))?.Id;}if(choice=="Duplicar"){var copy=System.Text.Json.JsonSerializer.Deserialize<ScriptBlock>(System.Text.Json.JsonSerializer.Serialize(block,ProjectCodec.Options),ProjectCodec.Options)!;copy.Id=Guid.NewGuid();Scene.Blocks.Insert(i+1,copy);selected=copy.Id;}if(choice=="Subir"&&i>0){Scene.Blocks.RemoveAt(i);Scene.Blocks.Insert(i-1,block);}if(choice=="Bajar"&&i<Scene.Blocks.Count-1){Scene.Blocks.RemoveAt(i);Scene.Blocks.Insert(i+1,block);}});RenderEditor();}

 async Task ViewSettings(){var size=await AskChoice("Tamaño de lectura","Cancelar",null,"16","18","20","24");if(!double.TryParse(size,out var n))return;var font=await AskChoice("Fuente de vista","Cancelar",null,"Monoespaciada","Sans serif");if(font is not ("Monoespaciada" or "Sans serif"))return;scriptSize=n;scriptFont=font=="Monoespaciada"?"monospace":"InstrumentSans";RenderEditor();}

 async Task Metadata(){var title=await AskText("Datos del guion","Título","Guardar","Cancelar",initialValue:Doc.Title,maxLength:250);if(string.IsNullOrWhiteSpace(title))return;var season=await AskText("Temporada","Número","Guardar","Cancelar",initialValue:Doc.Season.ToString(),keyboard:Keyboard.Numeric);if(!int.TryParse(season,out var n)||n<1||n>99)return;var episode=await AskText("Episodio","Identificador","Guardar","Cancelar",initialValue:Doc.Episode,maxLength:50);if(episode==null)return;Changed(p=>{p.Title=title;p.Season=n;p.Episode=episode;if(p.Identity!=null){p.Identity.Season=n;p.Identity.Episode=episode;}});RenderEditor();}

 async Task Search(){var query=await AskText("Buscar en el guion","Texto");if(string.IsNullOrWhiteSpace(query))return;var results=Doc.Scenes.SelectMany((s,i)=>s.Blocks.Where(b=>b.Text.Contains(query,StringComparison.CurrentCultureIgnoreCase)).Select(b=>(i,b))).Take(100).ToList();if(results.Count==0){await Notice("Buscar","No se encontraron coincidencias.","Aceptar");return;}var labels=results.Select((r,i)=>$"{i+1}. Escena {r.i+1} · {r.b.Text[..Math.Min(70,r.b.Text.Length)]}").ToArray();var choice=await AskChoice("Coincidencias","Cancelar",null,labels);var index=Array.IndexOf(labels,choice);if(index>=0){sceneIndex=results[index].i;selected=results[index].b.Id;RenderEditor();}}

 async Task ShareStatistics()
 {
  Flush();
  var snapshot=ProjectCodec.Clone(Doc);
  var cast=DisplayCast.Select(c=>new Character{Id=c.Id,Name=c.Name}).ToArray();
  var session=api.Session;var origin=Navigation.NavigationStack.LastOrDefault();
  var folder=Directory.CreateDirectory(System.IO.Path.Combine(FileSystem.CacheDirectory,"Export",Guid.NewGuid().ToString("N")));
  var path=System.IO.Path.Combine(folder.FullName,ProductionCsv.FileName("Estadísticas",snapshot.Title));
  await Task.Run(()=>File.WriteAllBytes(path,StatisticsCsv.Write(snapshot,cast)));
  if(workspace.Document?.Id!=snapshot.Id||Doc.Identity?.ProjectId!=snapshot.Identity?.ProjectId||!ReferenceEquals(session,api.Session)||Navigation.NavigationStack.LastOrDefault()!=origin)return;
  await Share.RequestAsync(new ShareFileRequest{Title="Estadísticas CSV",File=new ShareFile(path,"text/csv")});
 }
 async Task Export(){Flush();if(documentWorkflow?.Workflow?.Stage=="final"&&Doc.Identity?.ProjectId is Guid production){await ProductionDeliveryPage(new(production.ToString(),"Producción del estudio",Doc.Id.ToString(),Doc.Title,Doc.Season,Doc.Episode,"final",documentWorkflow.Version??0,documentWorkflow.Revision,documentWorkflow.Hash??"",[]));return;}var format=await AskChoice("Exportar una copia","Cancelar",null,"Editable CGS","Word DOCX","Markdown para IA","Estadísticas CSV");if(format=="Estadísticas CSV"){await ShareStatistics();return;}if(format==null||format=="Cancelar")return;var ext=format=="Editable CGS"?".cgs.json":format=="Word DOCX"?".docx":".md";var path=System.IO.Path.Combine(FileSystem.CacheDirectory,"Export",Doc.Id+ext);Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);var snapshot=ProjectCodec.Clone(Doc);var cast=DisplayCast;await Task.Run(()=>{if(ext==".docx")DocxWriter.Docx(snapshot,cast,path);else File.WriteAllText(path,ext==".md"?MarkdownExport.Write(snapshot,cast):ProjectCodec.Encode(snapshot),Encoding.UTF8);});await Share.RequestAsync(new ShareFileRequest{Title="Exportar "+Doc.Title,File=new ShareFile(path)});}

 void HistoryStep(bool redo){if(!CanEdit)return;if(redo?workspace.Redo():workspace.Undo()){MarkDriveChanged();CaptureLive();RefreshSaveIndicator();}RenderEditor();}
 bool coveredByDialog;
 protected override void OnDisappearing(){base.OnDisappearing();coveredByDialog=StudioDialogs.Opening;}
 // Cerrar un diálogo no cambia la escena: cada acción ya actualiza lo suyo. Las opciones de un bloque sí mueven la selección.
 bool KeepAfterDialog()
 {
     var covered=coveredByDialog;coveredByDialog=false;
     if(!covered || deferredRender || Width!=renderedWidth)return false;
     if(reading)return readerSceneId==Scene.Id;
     if(renderedScene!=Scene.Id || editorFooter==null || (renderedSelection!=null)!=CanEdit)return false;
     if(CanEdit && selected is Guid id && id!=renderedSelection)SelectEditorBlock(id);
     return true;
 }
 // Al volver de otra página solo se dibuja lo que cambió: abrir un guion ya dejó la escena lista.
 void ReturnToEditor()
 {
     if(deferredRender || reviewAnchor!=null || Width!=renderedWidth || renderedSession!=SessionSign() ||
        !reading && (renderedScene!=Scene.Id || selected!=drawnSelection))RenderEditor();
     else RefreshEditor();
 }
 string renderedSession="";
 string SessionSign()=>string.Join('|',api.HasSession,profile?.DisplayName,needsLogin);
 protected override void OnAppearing(){base.OnAppearing();if(initialized&&workspace.Document!=null&&route=="editor"){if(!KeepAfterDialog())ReturnToEditor();}else if(initialized&&route=="home"&&Width>0&&homeWide!=(Width>=600))Home();}

}
