using System.Text;

using System.Text.Json;

using CheatGuys.Script.Core;

using InfinityScript.Client;

using Microsoft.Maui.Controls.Shapes;

using Character=CheatGuys.Script.Core.Character;

namespace InfinityScript.Mobile;



public partial class WorkbenchPage : ContentPage

{

 static readonly Color Bg=Color.FromArgb("#141519"),Surface=Color.FromArgb("#1D1F25"),Raised=Color.FromArgb("#282B34"),Ink=Color.FromArgb("#F1F0F5"),Muted=Color.FromArgb("#BCBDC9"),Accent=Color.FromArgb("#C2ACFF");

 readonly Grid shell=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)}};

 readonly DocumentWorkspace workspace=new(System.IO.Path.Combine(FileSystem.AppDataDirectory,"Documents"));

 readonly StudioClient api=new();List<Character> catalog=[];StudioProfile? profile;int sceneIndex;Guid? selected;bool reading,initialized;double scriptSize=17;string scriptFont="monospace";string route="home";

 Label saveLabel=new(){TextColor=Muted,FontSize=12};readonly IDispatcherTimer saveTimer,cloudTimer;Editor? activeEditor;

 bool CanEdit=>workspace.Document?.Identity?.ProjectId is not Guid project||profile==null||profile.Role=="administrator"||profile.Role=="editor"&&Preferences.Get("role:"+project,"reader")=="editor";

 ScriptProject Doc=>workspace.Document!;Scene Scene=>Doc.Scenes[sceneIndex];

 static readonly Dictionary<BlockKind,string> Names=new(){[BlockKind.Action]="Acción",[BlockKind.Dialogue]="Diálogo",[BlockKind.Hud]="HUD de Akane",[BlockKind.Subjective]="Momento subjetivo",[BlockKind.Screen]="Texto en pantalla",[BlockKind.ObjectText]="Texto en objeto",[BlockKind.Sound]="Sonido",[BlockKind.Note]="Nota",[BlockKind.Imported]="Texto importado",[BlockKind.Transition]="Transición",[BlockKind.SequenceStart]="Inicio de secuencia",[BlockKind.SequenceEnd]="Fin de secuencia",[BlockKind.Camera]="Cámara"};

 public WorkbenchPage(){BackgroundColor=Bg;SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);Content=shell;saveTimer=Dispatcher.CreateTimer();saveTimer.Interval=TimeSpan.FromMilliseconds(450);saveTimer.IsRepeating=false;cloudTimer=Dispatcher.CreateTimer();cloudTimer.Interval=TimeSpan.FromSeconds(5);cloudTimer.IsRepeating=false;cloudTimer.Tick+=async(_,_)=>await AutoPublish();saveTimer.Tick+=async(_,_)=>{Flush();if(live?.Ready==true&&!live.Conflict&&workspace.Document?.Id==liveDocument)try{await live.Flush(Doc);}catch{saveLabel.Text="Sin conexión · copia local conservada";}};Loaded+=async(_,_)=>{if(initialized)return;initialized=true;await Initialize();};Connectivity.ConnectivityChanged+=(_,e)=>{if(e.NetworkAccess==NetworkAccess.Internet)Dispatcher.Dispatch(async()=>await ResumeSync());};SizeChanged+=(_,_)=>{if(route=="editor"&&!IsFocusedEditor())RenderEditor();};}

 async Task Initialize(){try{using var stream=await FileSystem.OpenAppPackageFileAsync("characters.json");catalog=await JsonSerializer.DeserializeAsync<List<Character>>(stream,ProjectCodec.Options)??[];var stored=await SecureStorage.GetAsync("studio-session");if(stored!=null)api.Session=JsonSerializer.Deserialize<StudioSession>(stored);if(api.Session?.ExpiresAt>DateTimeOffset.UtcNow.ToUnixTimeSeconds())try{profile=await api.Profile();}catch(HttpRequestException){}catch(IOException){}Home();}catch(Exception ex){await Error(ex);Home();}}

 bool IsFocusedEditor()=>activeEditor?.IsFocused==true;

 public void Flush(){try{workspace.Flush();if(route=="editor")saveLabel.Text=workspace.Status;}catch(Exception ex){saveLabel.Text="Error de guardado · exporta una copia";System.Diagnostics.Debug.WriteLine(ex.GetType().Name);}}

 void Changed(Action<ScriptProject> edit,bool checkpoint=true){if(!CanEdit)throw new IOException("Tu rol permite consultar o comentar este guion, no editarlo.");workspace.Change(edit,checkpoint);if(!receiving&&liveDocument==workspace.Document?.Id)live?.Capture(Doc);saveLabel.Text="Guardando en este dispositivo…";saveTimer.Stop();saveTimer.Start();cloudTimer.Stop();cloudTimer.Start();}

 Label Text(string text,double size=16,Color? color=null,bool bold=false)=>new(){Text=text,FontSize=size,TextColor=color??Ink,FontFamily="OpenSansRegular",FontAttributes=bold?FontAttributes.Bold:FontAttributes.None,LineBreakMode=LineBreakMode.WordWrap};

 Button Button(string text,Func<Task> action,bool primary=false){var b=new Button{Text=text,TextColor=primary?Bg:Ink,BackgroundColor=primary?Accent:Raised,CornerRadius=12,MinimumHeightRequest=48,Padding=new Thickness(14,8),FontSize=14,FontFamily="OpenSansRegular"};b.Clicked+=async(_,_)=>await Run(action);return b;}

 ImageButton Icon(string image,string label,Func<Task> action){var b=new ImageButton{Source=image+".png",HeightRequest=48,WidthRequest=48,Padding=13,BackgroundColor=Colors.Transparent,CornerRadius=12};SemanticProperties.SetDescription(b,label);b.Clicked+=async(_,_)=>await Run(action);return b;}

 async Task Run(Func<Task> action){try{await action();}catch(OperationCanceledException){}catch(Exception ex){await Error(ex);}}

 Task Error(Exception ex)=>DisplayAlertAsync("Infinity Script",ex is IOException?ex.Message:ex is HttpRequestException?"No se pudo conectar. Tu copia local se conserva.":"No se completó la operación. Tu copia se conserva. "+ex.Message,"Aceptar");

 Border Panel(View view,Thickness? padding=null)=>new(){Content=view,Padding=padding??new Thickness(16),BackgroundColor=Surface,Stroke=Color.FromArgb("#343641"),StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=16}};

 static VerticalStackLayout Stack(params View[] items){var s=new VerticalStackLayout{Spacing=12};foreach(var i in items)s.Add(i);return s;}

 void Clear(string next){Flush();route=next;activeEditor=null;shell.Clear();}

 void Add(View view,int row){shell.Add(view,0,row);}

 View Header(string title,bool back=true){var grid=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},Padding=new Thickness(8,8)};grid.Add(Icon(back?"arrow_left":"library",back?"Biblioteca":"Inicio",()=>{Home();return Task.CompletedTask;}),0,0);grid.Add(Stack(Text(title,16,bold:true),Text(profile?.DisplayName??"Trabajo local · invitado",11,Muted)),1,0);grid.Add(Icon("history","Historial y comentarios",ShowHistory),2,0);var avatar=new ImageButton{Source=profile?.Picture_url,HeightRequest=40,WidthRequest=40,BackgroundColor=Raised,CornerRadius=20,Margin=new Thickness(4)};SemanticProperties.SetDescription(avatar,"Cuenta del estudio");if(string.IsNullOrEmpty(profile?.Picture_url))grid.Add(Icon("circle_user_round","Cuenta",Account),3,0);else{avatar.Clicked+=async(_,_)=>await Run(Account);grid.Add(avatar,3,0);}return grid;}

 View Scroll(View content)=>new ScrollView{Content=content};

 void Home(){if(route=="editor")_ = AutoPublish();Clear("home");Add(Header("Infinity Script",false),0);var body=Stack(Text("TU ESTUDIO, CONTIGO",11,Muted),Text("Retoma tu historia.",30,bold:true),Text("Guiones, personajes y referencias.",15,Muted));body.Padding=new Thickness(20);var docs=workspace.Documents().ToList();if(docs.Count>0){var recent=docs[0].Document;body.Add(Panel(Stack(Text("CONTINUAR ESCRIBIENDO",11,Accent),Text(recent.Title,24,bold:true),Text($"T{recent.Season} · E{recent.Episode}",13,Muted),Button("Abrir guion",()=>{Open(recent);return Task.CompletedTask;},true))));}else body.Add(Panel(Stack(Text("Un espacio para tus historias.",24,bold:true),Text("Crea un guion o abre una copia editable de Windows.",15,Muted),Button("Crear mi primer guion",NewDocument,true))));var actions=new HorizontalStackLayout{Spacing=10};actions.Add(Button("Nuevo guion",NewDocument));actions.Add(Button("Abrir archivo",Import));body.Add(actions);body.Add(Button("Proyectos del estudio · Drive",StudioProjects));body.Add(Button("Copias de recuperación",Recovery));body.Add(Text("EN ESTE DISPOSITIVO",12,Muted));body.Add(LibraryRows(docs.Select(item=>new RemoteDocument("",item.Document.Id.ToString(),"",item.Document.Title,item.Document.Season,item.Document.Episode,item.Document.Identity?.Category.ToString())),row=>{Open(docs.First(d=>d.Document.Id.ToString()==row.Document_id).Document);return Task.CompletedTask;}));body.Add(Text("APK privada · 0.1.2\nCopia local y Drive son estados distintos.",12,Muted));Add(Scroll(body),1);Add(new Grid{Padding=12,Children={Button("Cuenta y permisos",Account)}},2);}

 void Open(ScriptProject document){document=ProjectCodec.Clone(document);if(document.Identity?.ProjectId==null||document.Identity.ProjectId==Guid.Parse("c4ea7001-11f1-4111-8111-000000000001"))document.Characters=CharacterHierarchy.Sort(document.Characters.Concat(catalog).DistinctBy(c=>c.Id));if(liveDocument!=document.Id){live?.Dispose();live=null;liveDocument=null;}workspace.Open(document);sceneIndex=0;selected=document.Scenes[0].Blocks.FirstOrDefault()?.Id;reading=false;RenderEditor();if(api.Session!=null&&document.Identity?.ProjectId!=null&&workspace.Remote(document.Id)!=null)Dispatcher.Dispatch(async()=>{try{if(workspace.Document?.Id==document.Id&&live==null)await ConnectLive();}catch{saveLabel.Text="Sin conexión · copia local conservada";}});}

 async Task NewDocument(){var title=await DisplayPromptAsync("Nuevo guion","Título","Crear","Cancelar",maxLength:250);if(string.IsNullOrWhiteSpace(title))return;Open(DocumentWorkspace.New(title,catalog));Flush();}

 void RenderEditor(){if(workspace.Document==null){Home();return;}sceneIndex=Math.Clamp(sceneIndex,0,Doc.Scenes.Count-1);Clear("editor");saveLabel=new Label{TextColor=Muted,FontSize=12};var top=Header(Doc.Title);Add(top,0);var main=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};var controls=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},Padding=new Thickness(14,0)};controls.Add(Button($"Escena {sceneIndex+1:00} / {Doc.Scenes.Count:00}",Scenes),0,0);controls.Add(Icon("users_round","Fichas de personajes",Characters),1,0);controls.Add(Icon("ellipsis","Herramientas del guion",Tools),2,0);main.Add(controls,0,0);

 var blocks=new VerticalStackLayout{Spacing=22,Padding=new Thickness(24,24)};var heading=Text(ScriptText.Heading(Doc,sceneIndex),16,bold:true);heading.FontFamily="monospace";var headingTap=new TapGestureRecognizer();headingTap.Tapped+=async(_,_)=>await Run(EditHeading);heading.GestureRecognizers.Add(headingTap);blocks.Add(heading);

 if(Scene.Blocks.Count==0)blocks.Add(Button("Añadir primer bloque",AddBlock,true));

 foreach(var block in Scene.Blocks){var active=block.Id==selected&&!reading&&CanEdit;var c=Doc.Characters.FirstOrDefault(c=>c.Id==block.CharacterId);var color=c==null?Accent:Color.FromArgb(c.AccentColor);var section=new VerticalStackLayout{Spacing=6};var label=block.Kind==BlockKind.Dialogue?(c?.Name??block.SpeakerCue??"ELIGE PERSONAJE"):Names[block.Kind].ToUpperInvariant();var badge=Text(label,11,active?color:Muted,true);section.Add(badge);if(block.Kind==BlockKind.Dialogue&&!string.IsNullOrWhiteSpace(block.Parenthetical))section.Add(Text("("+block.Parenthetical.Trim('(',')')+")",14,Muted));

 if(active){var editor=new Editor{Text=block.Text,FontFamily=scriptFont,FontSize=scriptSize,TextColor=Ink,BackgroundColor=Colors.Transparent,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=120,IsSpellCheckEnabled=true,IsTextPredictionEnabled=true,Placeholder="Escribe aquí…",PlaceholderColor=Muted};activeEditor=editor;editor.Focused+=(_,_)=>workspace.Checkpoint();editor.TextChanged+=(_,e)=>{var target=Doc.Scenes.SelectMany(s=>s.Blocks).FirstOrDefault(b=>b.Id==block.Id);if(target==null||e.NewTextValue==target.Text)return;Changed(_=>{target.Text=e.NewTextValue??"";target.SourceLines=null;},false);};editor.Unfocused+=(_,_)=>{if(deferredRender){deferredRender=false;Dispatcher.Dispatch(RenderEditor);}};section.Add(editor);}else{var text=Text(string.IsNullOrEmpty(block.Text)?"Toca para escribir…":block.Text,scriptSize,Ink);text.FontFamily=scriptFont;text.LineHeight=1.4;section.Add(text);var tap=new TapGestureRecognizer();tap.Tapped+=(_,_)=>{selected=block.Id;RenderEditor();};section.GestureRecognizers.Add(tap);}

 var container=new Border{Content=section,Padding=new Thickness(active?14:0,10),StrokeThickness=0,BackgroundColor=active?Color.FromArgb("#201D29"):Colors.Transparent,StrokeShape=new RoundRectangle{CornerRadius=10}};blocks.Add(container);}

 var sceneScroll=new ScrollView{Content=blocks};main.Add(sceneScroll,0,1);

 if(Width>=700){var split=new Grid{ColumnDefinitions={new(GridLength.Star),new(new GridLength(240))}};split.Add(main,0,0);var chosen=Doc.Characters.FirstOrDefault(c=>c.Id==Scene.Blocks.FirstOrDefault(b=>b.Id==selected)?.CharacterId);var reference=Stack(Text("REFERENCIA DE ESCRITURA",11,Muted));reference.Padding=18;if(chosen!=null){reference.Add(Text(chosen.FullName,20,bold:true));foreach(var key in new[]{"voice","personality","acting"}){var f=CharacterDossier.Field(chosen,key,Doc.Season);reference.Add(Text(f.Title,15,Accent,true));reference.Add(Text(string.IsNullOrEmpty(f.Text)?"Sin datos documentados.":f.Text,14));}}else reference.Add(Text("Selecciona un diálogo para consultar a su personaje.",14,Muted));split.Add(Scroll(reference),1,0);Add(split,1);}else Add(main,1);

 var foot=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto)},Padding=new Thickness(10,4),BackgroundColor=Surface};var tools=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=4};var current=Scene.Blocks.FirstOrDefault(b=>b.Id==selected);tools.Add(Button(current==null?"Tipo":Names[current.Kind],ChangeType),0,0);tools.Add(Button(current?.Kind==BlockKind.Dialogue?"Personaje":"Añadir",current?.Kind==BlockKind.Dialogue?ChooseSpeaker:AddBlock),1,0);tools.Add(Icon("undo_2","Deshacer",()=>{workspace.Undo();RenderEditor();return Task.CompletedTask;}),2,0);tools.Add(Icon("plus","Añadir bloque",AddBlock),3,0);foot.Add(tools,0,0);saveLabel.Text=workspace.Status;saveLabel.Margin=new Thickness(8,4);foot.Add(saveLabel,0,1);Add(foot,2);}

 ScriptBlock? Active=>Scene.Blocks.FirstOrDefault(b=>b.Id==selected);

 async Task AddBlock(){var choice=await DisplayActionSheetAsync("Añadir bloque","Cancelar",null,Names.Values.ToArray());if(choice==null||choice=="Cancelar")return;var kind=Names.Single(k=>k.Value==choice).Key;var block=new ScriptBlock{Kind=kind};Changed(_=>{var index=Scene.Blocks.FindIndex(b=>b.Id==selected);Scene.Blocks.Insert(index<0?Scene.Blocks.Count:index+1,block);});selected=block.Id;if(kind==BlockKind.Transition)await Transition(block);RenderEditor();}

 async Task ChangeType(){if(Active==null){await AddBlock();return;}var choice=await DisplayActionSheetAsync("Tipo de bloque","Cancelar",null,Names.Values.ToArray());if(choice==null||choice=="Cancelar")return;Changed(_=>{Active!.Kind=Names.Single(k=>k.Value==choice).Key;Active.SourceLines=null;});if(Active!.Kind==BlockKind.Transition)await Transition(Active);RenderEditor();}

 async Task Transition(ScriptBlock block){var value=await DisplayActionSheetAsync("Corte o transición","Cancelar",null,"CORTE A:","FUNDIDO A NEGRO","ENCADENADO A:","Personalizada…");if(value=="Personalizada…")value=await DisplayPromptAsync("Transición","Texto de la transición");if(!string.IsNullOrWhiteSpace(value)&&value!="Cancelar")Changed(_=>block.Text=value);}

 async Task ChooseSpeaker(){if(Active==null)return;var characters=CharacterHierarchy.Sort(Doc.Characters);var names=characters.Select(c=>c.FullName+" · "+c.Name).ToArray();var choice=await DisplayActionSheetAsync("Personaje del diálogo","Cancelar",null,names);var index=Array.IndexOf(names,choice);if(index<0)return;Changed(_=>{Active!.CharacterId=characters[index].Id;Active.SpeakerCue=null;Active.SourceLines=null;});RenderEditor();}

 async Task EditHeading(){var heading=await DisplayPromptAsync("Encabezado de escena","Interior/exterior, lugar y momento","Guardar","Cancelar",initialValue:Scene.Heading,maxLength:1000);if(heading==null)return;Changed(_=>{Scene.Heading=heading;Scene.SourceHeading=null;});RenderEditor();}

 async Task Scenes(){Flush();var page=Sheet("Escenas");var list=Stack();foreach(var item in Doc.Scenes.Select((s,i)=>(s,i))){var index=item.i;list.Add(Button(ScriptText.Heading(Doc,index),async()=>{sceneIndex=index;selected=Doc.Scenes[index].Blocks.FirstOrDefault()?.Id;await Navigation.PopAsync();RenderEditor();}));}list.Add(Button("Nueva escena",async()=>{Changed(p=>p.Scenes.Add(new Scene{Blocks=[new(){Kind=BlockKind.Action}]}));sceneIndex=Doc.Scenes.Count-1;selected=Scene.Blocks[0].Id;await Navigation.PopAsync();RenderEditor();},true));list.Add(Button("Mover escena actual",async()=>{var position=await DisplayPromptAsync("Mover escena","Posición de destino",keyboard:Keyboard.Numeric,initialValue:(sceneIndex+1).ToString());if(int.TryParse(position,out var n)&&n>=1&&n<=Doc.Scenes.Count){Changed(p=>SceneEditing.Move(p,sceneIndex,n-1));sceneIndex=n-1;await Navigation.PopAsync();RenderEditor();}}));list.Add(Button("Fusionar con la siguiente",async()=>{if(sceneIndex+1>=Doc.Scenes.Count)return;if(await DisplayAlertAsync("Fusionar escenas","Se conservarán los bloques y el encabezado de la siguiente como acción.","Fusionar","Cancelar")){Changed(p=>SceneEditing.Merge(p,sceneIndex,sceneIndex+1,true));await Navigation.PopAsync();RenderEditor();}}));list.Add(Button("Eliminar escena actual",async()=>{if(Doc.Scenes.Count<=1){await DisplayAlertAsync("Escena necesaria","El guion debe conservar una escena.","Aceptar");return;}if(await DisplayAlertAsync("Eliminar escena","Sus bloques se quitarán. Puedes deshacer desde el editor.","Eliminar","Cancelar")){Changed(p=>SceneEditing.Remove(p,sceneIndex));sceneIndex=Math.Min(sceneIndex,Doc.Scenes.Count-1);selected=null;await Navigation.PopAsync();RenderEditor();}}));page.Body=Scroll(Padded(list));await Navigation.PushAsync(page);}

 StudioSheet Sheet(string title)=>new(title);

 View Padded(VerticalStackLayout content){content.Padding=20;return content;}

 async Task Tools(){var choice=await DisplayActionSheetAsync("Herramientas del guion","Cancelar",null,"Acotación y modalidad","Detalle del recurso","Buscar texto","Mover o eliminar bloque","Rehacer","Vista de lectura / edición","Fuente y tamaño","Datos del guion","Exportar CGS / Word / MD","Guardar en Drive","Colaboración e historial");switch(choice){case "Acotación y modalidad":await DialogueSettings();break;case "Detalle del recurso":if(Active!=null){var cue=await DisplayPromptAsync("Detalle del recurso","Soporte, rótulo o indicación","Guardar","Cancelar",initialValue:Active.Cue);if(cue!=null){Changed(_=>{Active!.Cue=cue;Active.SourceLines=null;});RenderEditor();}}break;case "Buscar texto":await Search();break;case "Mover o eliminar bloque":await BlockTools();break;case "Rehacer":workspace.Redo();RenderEditor();break;case "Vista de lectura / edición":reading=!reading;RenderEditor();break;case "Fuente y tamaño":await ViewSettings();break;case "Datos del guion":await Metadata();break;case "Exportar CGS / Word / MD":await Export();break;case "Guardar en Drive":await Publish();break;case "Colaboración e historial":await ShowHistory();break;}}

 async Task DialogueSettings(){if(Active==null||Active.Kind!=BlockKind.Dialogue)return;var block=Active;var text=await DisplayPromptAsync("Acotación","Cómo se dice o actúa este parlamento","Guardar","Cancelar",initialValue:block.Parenthetical);if(text==null)return;var modes=Enum.GetValues<VoiceMode>();string[] labels=["Presencial","Voz en off","Fuera de campo","Teléfono","Pensamiento audible","Canto","Escrito"];var mode=await DisplayActionSheetAsync("Modalidad de voz","Conservar",null,labels);Changed(_=>{block.Parenthetical=text;var i=Array.IndexOf(labels,mode);if(i>=0)block.Mode=modes[i];block.SourceLines=null;});RenderEditor();}

 async Task BlockTools(){if(Active==null)return;var block=Active;var choice=await DisplayActionSheetAsync("Bloque activo","Cancelar",null,"Subir","Bajar","Eliminar");if(choice=="Eliminar"&&!await DisplayAlertAsync("Eliminar bloque","Puedes deshacer desde el editor.","Eliminar","Cancelar"))return;Changed(_=>{var i=Scene.Blocks.IndexOf(block);if(choice=="Eliminar")Scene.Blocks.Remove(block);if(choice=="Subir"&&i>0){Scene.Blocks.RemoveAt(i);Scene.Blocks.Insert(i-1,block);}if(choice=="Bajar"&&i<Scene.Blocks.Count-1){Scene.Blocks.RemoveAt(i);Scene.Blocks.Insert(i+1,block);}});RenderEditor();}

 async Task ViewSettings(){var size=await DisplayActionSheetAsync("Tamaño de lectura","Cancelar",null,"16","18","20","24");if(double.TryParse(size,out var n))scriptSize=n;var font=await DisplayActionSheetAsync("Fuente de vista","Cancelar",null,"Monoespaciada","Sans serif");if(font=="Monoespaciada")scriptFont="monospace";if(font=="Sans serif")scriptFont="OpenSansRegular";RenderEditor();}

 async Task Metadata(){var title=await DisplayPromptAsync("Datos del guion","Título","Guardar","Cancelar",initialValue:Doc.Title,maxLength:250);if(string.IsNullOrWhiteSpace(title))return;var season=await DisplayPromptAsync("Temporada","Número","Guardar","Cancelar",initialValue:Doc.Season.ToString(),keyboard:Keyboard.Numeric);var episode=await DisplayPromptAsync("Episodio","Identificador","Guardar","Cancelar",initialValue:Doc.Episode,maxLength:50);if(!int.TryParse(season,out var n)||n<1||n>99||episode==null)return;Changed(p=>{p.Title=title;p.Season=n;p.Episode=episode;if(p.Identity!=null){p.Identity.Season=n;p.Identity.Episode=episode;}});RenderEditor();}

 async Task Search(){var query=await DisplayPromptAsync("Buscar en el guion","Texto");if(string.IsNullOrWhiteSpace(query))return;var results=Doc.Scenes.SelectMany((s,i)=>s.Blocks.Where(b=>b.Text.Contains(query,StringComparison.CurrentCultureIgnoreCase)).Select(b=>(i,b))).Take(100).ToList();if(results.Count==0){await DisplayAlertAsync("Buscar","No se encontraron coincidencias.","Aceptar");return;}var labels=results.Select((r,i)=>$"{i+1}. Escena {r.i+1} · {r.b.Text[..Math.Min(70,r.b.Text.Length)]}").ToArray();var choice=await DisplayActionSheetAsync("Coincidencias","Cancelar",null,labels);var index=Array.IndexOf(labels,choice);if(index>=0){sceneIndex=results[index].i;selected=results[index].b.Id;RenderEditor();}}

 async Task Export(){Flush();var format=await DisplayActionSheetAsync("Exportar una copia","Cancelar",null,"Editable CGS","Word DOCX","Markdown para IA");if(format==null||format=="Cancelar")return;var ext=format=="Editable CGS"?".cgs.json":format=="Word DOCX"?".docx":".md";var path=System.IO.Path.Combine(FileSystem.CacheDirectory,"Export",Doc.Id+ext);Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);if(ext==".docx")DocxWriter.Docx(Doc,Doc.Characters,path);else File.WriteAllText(path,ext==".md"?MarkdownExport.Write(Doc,Doc.Characters):ProjectCodec.Encode(Doc),Encoding.UTF8);await Share.RequestAsync(new ShareFileRequest{Title="Exportar "+Doc.Title,File=new ShareFile(path)});}

 protected override void OnAppearing(){base.OnAppearing();if(initialized&&workspace.Document!=null&&route=="editor")RenderEditor();}
 protected override bool OnBackButtonPressed(){if(route=="editor"){Home();return true;}return base.OnBackButtonPressed();}

}
