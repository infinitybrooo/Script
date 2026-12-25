namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task Tools()
 {
  if(workspace.Document==null)return;Flush();var page=Sheet("Herramientas");var body=new VerticalStackLayout{Spacing=18,Padding=20};var selectedGroup="ESCRIBIR";
  void Render(){body.Clear();
  body.Add(OutsideText(Doc.Title,23,false,true));body.Add(Text($"Escena {sceneIndex+1:00} · "+(Active==null?"Guion":Names[Active.Kind]),12,Muted));
  var tabs=new HorizontalStackLayout{Spacing=6};foreach(var item in new[]{("ESCRIBIR","Escribir"),("ORGANIZAR","Escenas"),("REVISAR Y LEER","Revisar"),("GUARDAR Y COMPARTIR","Compartir")}){var tab=OutsideButton(item.Item2,()=>{selectedGroup=item.Item1;Render();return Task.CompletedTask;},primary:selectedGroup==item.Item1);tab.FontSize=12;tabs.Add(tab);}body.Add(new ScrollView{Content=tabs,Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never});
  void Group(string title,params (string Name,string Detail,string Icon,Func<Task> Run,bool Edit)[] commands){
   if(title!=selectedGroup)return;body.Add(Text(title,11,Muted,true));var list=new VerticalStackLayout{Spacing=0};
   foreach(var command in commands){
    var dialogueOnly=command.Run==(Func<Task>)DialogueSettings||command.Run==(Func<Task>)ChooseVoiceMode;var detail=dialogueOnly&&Active?.Kind!=CheatGuys.Script.Core.BlockKind.Dialogue?"Selecciona un diálogo para usar esta herramienta":command.Detail;
    var row=new Grid{ColumnDefinitions={new(new GridLength(42)),new(GridLength.Star),new(new GridLength(20))},ColumnSpacing=12,Padding=new Thickness(4,16),MinimumHeightRequest=76};
    row.Add(new Image{Source=command.Icon+".png",HeightRequest=23,WidthRequest=23,VerticalOptions=LayoutOptions.Center});var labels=new VerticalStackLayout{Spacing=4,VerticalOptions=LayoutOptions.Center};labels.Add(OutsideText(command.Name,16,false,true));labels.Add(OutsideText(detail,12,true));row.Add(labels,1);row.Add(OutsideText("›",23,true),2);
    var hit=new Button{Text="",BackgroundColor=Colors.Transparent,HorizontalOptions=LayoutOptions.Fill,VerticalOptions=LayoutOptions.Fill};hit.IsEnabled=(!command.Edit||CanEdit)&&(!dialogueOnly||Active?.Kind==CheatGuys.Script.Core.BlockKind.Dialogue);SemanticProperties.SetDescription(hit,command.Name+". "+detail);AutomationProperties.SetIsInAccessibleTree(row,false);
    hit.Clicked+=async(_,_)=>{if(!hit.IsEnabled||Navigation.NavigationStack.LastOrDefault()!=page)return;hit.IsEnabled=false;try{await Navigation.PopAsync();await Run(command.Run);}finally{hit.IsEnabled=true;}};
    var layer=new Grid{Opacity=hit.IsEnabled?1:.45};layer.Add(row);layer.Add(hit);list.Add(layer);list.Add(new BoxView{HeightRequest=1}.Paint(BoxView.ColorProperty,"Line"));
   }body.Add(list);
  }
  Task Done(Action action){action();return Task.CompletedTask;}
  Group("ESCRIBIR",("Tipo de bloque","Acción, diálogo y recursos","ellipsis",ChangeType,true),("Personaje","Quién habla en este bloque","users_round",ChooseSpeaker,true),("Voz del diálogo","Presencial, O.S., V.O., teléfono y más","edit",ChooseVoiceMode,true),("Acotación","Cómo se dice el parlamento","edit",DialogueSettings,true),("Crear personaje del guion","Agregar al elenco de este documento","users_round",()=>CreateScriptCharacter(),true),("Cortes y transiciones","Insertar una transición","split",async()=>{var text=await TransitionText();if(text==null)return;var b=new CheatGuys.Script.Core.ScriptBlock{Kind=CheatGuys.Script.Core.BlockKind.Transition,Text=text};Changed(_=>{var index=Scene.Blocks.FindIndex(x=>x.Id==selected);Scene.Blocks.Insert(index<0?Scene.Blocks.Count:index+1,b);});selected=b.Id;RenderEditor();},true));
  Group("ORGANIZAR",("Escenas","Crear, mover y fusionar","library",Scenes,false),("Mover o quitar bloque","Conservar el orden del guion","edit",BlockTools,true),("Deshacer","Recuperar el cambio anterior","undo_2",()=>Done(()=>HistoryStep(false)),true),("Rehacer","Volver al cambio deshecho","redo",()=>Done(()=>HistoryStep(true)),true));
  Group("REVISAR Y LEER",("Revisar estructura","Localizar cortes, intercuts y cambios de lugar", "search",ReviewStructure,false),("Revisar entrega","Preparar Word, PDF y Markdown","search",LocalDeliveryReview,false),("Resolver texto sin clasificar","Asignar función y personaje","edit",ResolvePendingBlocks,true),("Buscar texto","Ir a una coincidencia","search",Search,false),("Fichas de personajes","Voz, personalidad y actuación","users_round",Characters,false),("Vista de lectura","Cambiar cómo ves el guion","eye",ToggleReading,false),("Fuente y tamaño","Ajustar la visualización","edit",ViewSettings,false));
  Group("GUARDAR Y COMPARTIR",("Guardar en Drive","Publicar el editable y Word","cloud",Publish,false),("Exportar copia","CGS, Word, Markdown, FDX, Fountain o CSV","download",Export,false),("Estadísticas y duración","Personajes, escenas y ritmo","history",StatisticsPage,false),("Cambios y comentarios","Actividad del equipo","history",ShowHistory,false),("Datos del guion","Título, temporada y capítulo","edit",Metadata,true));
  if(Active!=null&&selectedGroup=="ESCRIBIR")body.Add(Button("Detalle del recurso",async()=>{await Navigation.PopAsync();var b=Active;if(b==null)return;var cue=await AskText("Detalle del recurso","Soporte, rótulo o indicación","Guardar","Cancelar",initialValue:b.Cue);if(cue!=null){Changed(_=>{b.Cue=cue;b.SourceLines=null;});RenderEditor();}}));
  }Render();page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
}
