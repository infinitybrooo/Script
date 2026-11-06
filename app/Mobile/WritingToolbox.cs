namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 async Task Tools()
 {
  if(workspace.Document==null)return;Flush();var page=Sheet("Herramientas");var body=new VerticalStackLayout{Spacing=18,Padding=20};var selectedGroup="ESCRIBIR";
  void Render(){body.Clear();
  body.Add(Text(Doc.Title,21,bold:true));body.Add(Text($"Escena {sceneIndex+1:00} · "+(Active==null?"Guion":Names[Active.Kind]),12,Muted));
  var tabs=new HorizontalStackLayout{Spacing=6};foreach(var item in new[]{("ESCRIBIR","Escribir"),("ORGANIZAR","Escenas"),("REVISAR Y LEER","Revisar"),("GUARDAR Y COMPARTIR","Compartir")}){var tab=Button(item.Item2,()=>{selectedGroup=item.Item1;Render();return Task.CompletedTask;},selectedGroup==item.Item1);tab.FontSize=12;tabs.Add(tab);}body.Add(new ScrollView{Content=tabs,Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never});
  void Group(string title,params (string Name,string Detail,string Icon,Func<Task> Run,bool Edit)[] commands){
   if(title!=selectedGroup)return;body.Add(Text(title,11,Muted,true));var grid=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=10,RowSpacing=10};
   for(var i=0;i<commands.Length;i++){if(i%2==0)grid.RowDefinitions.Add(new(GridLength.Auto));var command=commands[i];
    var content=new VerticalStackLayout{Spacing=7,Padding=14};content.Add(new Image{Source=command.Icon+".png",HeightRequest=22,WidthRequest=22,HorizontalOptions=LayoutOptions.Start});content.Add(Text(command.Name,14,bold:true));content.Add(Text(command.Detail,11,Muted));
    var hit=Button("",async()=>{if(Navigation.NavigationStack.LastOrDefault()!=page)return;await Navigation.PopAsync();await command.Run();});hit.BackgroundColor=Colors.Transparent;hit.IsEnabled=!command.Edit||CanEdit;SemanticProperties.SetDescription(hit,command.Name+". "+command.Detail);AutomationProperties.SetIsInAccessibleTree(content,false);
    var layer=new Grid{MinimumHeightRequest=110,Opacity=hit.IsEnabled?1:.45};layer.Add(content);layer.Add(hit);grid.Add(Panel(layer,new Thickness(0)),i%2,i/2);
   }body.Add(grid);
  }
  Task Done(Action action){action();return Task.CompletedTask;}
  Group("ESCRIBIR",("Tipo de bloque","Acción, diálogo y recursos","ellipsis",ChangeType,true),("Personaje","Quién habla en este bloque","users_round",ChooseSpeaker,true),("Acotación y voz","Intención y modalidad","edit",DialogueSettings,true),("Cortes y transiciones","Insertar una transición","split",async()=>{var b=new CheatGuys.Script.Core.ScriptBlock{Kind=CheatGuys.Script.Core.BlockKind.Transition};Changed(_=>{var index=Scene.Blocks.FindIndex(x=>x.Id==selected);Scene.Blocks.Insert(index<0?Scene.Blocks.Count:index+1,b);});selected=b.Id;await Transition(b);RenderEditor();},true));
  Group("ORGANIZAR",("Escenas","Crear, mover y fusionar","library",Scenes,false),("Mover o quitar bloque","Conservar el orden del guion","edit",BlockTools,true),("Deshacer","Recuperar el cambio anterior","undo_2",()=>Done(()=>HistoryStep(false)),true),("Rehacer","Volver al cambio deshecho","redo",()=>Done(()=>HistoryStep(true)),true));
  Group("REVISAR Y LEER",("Buscar texto","Ir a una coincidencia","search",Search,false),("Fichas de personajes","Voz, personalidad y actuación","users_round",Characters,false),(reading?"Volver a editar":"Vista de lectura","Cambiar cómo ves el guion","library",()=>Done(()=>{reading=!reading;RenderEditor();}),false),("Fuente y tamaño","Ajustar la visualización","edit",ViewSettings,false));
  Group("GUARDAR Y COMPARTIR",("Guardar en Drive","Publicar el editable y Word","cloud",Publish,false),("Exportar copia","Editable, Word o Markdown","download",Export,false),("Cambios y comentarios","Actividad del equipo","history",ShowHistory,false),("Datos del guion","Título, temporada y capítulo","edit",Metadata,true));
  if(Active!=null&&selectedGroup=="ESCRIBIR")body.Add(Button("Detalle del recurso",async()=>{await Navigation.PopAsync();var b=Active;if(b==null)return;var cue=await DisplayPromptAsync("Detalle del recurso","Soporte, rótulo o indicación","Guardar","Cancelar",initialValue:b.Cue);if(cue!=null){Changed(_=>{b.Cue=cue;b.SourceLines=null;});RenderEditor();}}));
  }Render();page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
}
