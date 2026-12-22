using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

// In-app dialogs share the studio's visual language, without changing system permission UI.
// Indica a la página de debajo que solo la tapa un diálogo.
internal static class StudioDialogs{internal static bool Opening;}
internal sealed class StudioDialog<T>:ContentPage
{
 readonly TaskCompletionSource<T> result=new(TaskCreationOptions.RunContinuationsAsynchronously);
 readonly T cancelled;bool closing,stacked;
 readonly Grid body=new(),layout=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto)}};
 readonly BoxView rule=StudioKit.Divider();
 internal VerticalStackLayout Items {get;}=new(){Spacing=8};
 internal ScrollView Scroller {get;}=new();
 internal Grid Actions {get;}=new(){ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8,RowSpacing=8};
 // Con «sheet» el cuadro es una hoja inferior; con «icon» lleva el círculo del tipo de aviso.
 internal StudioDialog(string title,string? message,T cancelled,string? icon=null,string tone="Info",bool sheet=false)
 {
  this.cancelled=cancelled;this.Paint(BackgroundColorProperty,"Veil");SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);
  var content=new VerticalStackLayout{Spacing=14,Padding=sheet?new Thickness(16,0,16,8):new Thickness(20,20,20,8)};
  var heading=new VerticalStackLayout{Spacing=6};
  if(icon!=null)
  {
   var circle=StudioKit.Box(StudioKit.Icon(icon,24,tone),tone+"Halo",tone,24,new Thickness(0));
   circle.WidthRequest=circle.HeightRequest=48;circle.HorizontalOptions=LayoutOptions.Start;circle.Margin=new Thickness(0,0,0,6);heading.Add(circle);
  }
  var name=StudioKit.Text(title,22,"Ink",600);SemanticProperties.SetHeadingLevel(name,SemanticHeadingLevel.Level1);heading.Add(name);
  if(!string.IsNullOrWhiteSpace(message))heading.Add(StudioKit.Text(message,sheet?14:15,"Muted"));content.Add(heading);content.Add(Items);
  Scroller.Content=content;
  if(sheet)
  {
   var handle=new BoxView{WidthRequest=36,HeightRequest=4,CornerRadius=2,HorizontalOptions=LayoutOptions.Center,Margin=new Thickness(0,8)}.Paint(BoxView.ColorProperty,"Control");
   layout.Add(handle);
  }
  layout.Add(Scroller,0,1);
  var foot=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto)}};
  rule.IsVisible=sheet;foot.Add(rule);Actions.Padding=sheet?new Thickness(16,12,16,16):new Thickness(20,12,20,20);foot.Add(Actions,0,1);layout.Add(foot,0,2);
  var card=new Border{Content=layout,Padding=0,StrokeThickness=1,MaximumWidthRequest=620,HorizontalOptions=LayoutOptions.Fill,
   VerticalOptions=sheet?LayoutOptions.End:LayoutOptions.Center,
   StrokeShape=new RoundRectangle{CornerRadius=sheet?new CornerRadius(16,16,0,0):new CornerRadius(14)}}
   .Paint(BackgroundColorProperty,"Raised").Paint(Border.StrokeProperty,"Control");
  body.Padding=sheet?new Thickness(0,24,0,0):new Thickness(16);body.Add(card);
  // Título y contenido se desplazan juntos; las acciones quedan siempre visibles.
  void Fit()
  {
   if(body.Height<=0)return;
   var room=body.Height-body.Padding.VerticalThickness-foot.Height-(sheet?20:2);
   if(room>0&&Math.Abs(Scroller.MaximumHeightRequest-room)>.5)Scroller.MaximumHeightRequest=room;
  }
  body.SizeChanged+=(_,_)=>Fit();foot.SizeChanged+=(_,_)=>Fit();
  Actions.SizeChanged+=(_,_)=>ArrangeActions();StudioMotion.Attach(card,sheet?24:6,sheet?1:.3,240);Content=body;
 }
 // Formulario: línea sobre las acciones, como en «Nueva observación».
 internal void Form(){rule.IsVisible=true;Actions.Padding=new Thickness(16,10,16,12);var content=(VerticalStackLayout)Scroller.Content;content.Padding=new Thickness(16,16,16,8);}
 internal void Stack(){stacked=true;}
 internal static Button Command(string title,bool primary=false)=>StudioKit.Action(title,null,primary?ActionLook.Primary:ActionLook.Outline);
 internal static Button Command(string title,string icon,ActionLook look)=>StudioKit.Action(title,icon,look);
 // Si una acción no cabe entera en su columna, todas se apilan a todo el ancho.
 internal double Weight=1;
 void ArrangeActions()
 {
  var buttons=Actions.Children.OfType<Button>().ToList();if(buttons.Count<2||Actions.Width<=0)return;
  var room=Actions.Width-Actions.Padding.HorizontalThickness-Actions.ColumnSpacing;
  var stack=stacked||buttons.Select((b,i)=>((IView)b).Measure(double.PositiveInfinity,double.PositiveInfinity).Width>room*(i==1?Weight:1)/(1+Weight)).Any(x=>x);
  if(stack==(Actions.RowDefinitions.Count>1))return;
  Actions.RowDefinitions.Clear();Actions.ColumnDefinitions[1].Width=new GridLength(Weight,GridUnitType.Star);
  for(var i=0;i<buttons.Count;i++)
  {
   if(stack)Actions.RowDefinitions.Add(new(GridLength.Auto));
   Grid.SetRow(buttons[i],stack?i:0);Grid.SetColumn(buttons[i],stack?0:i);Grid.SetColumnSpan(buttons[i],stack?2:1);
  }
 }
 internal async Task Finish(T value){if(closing)return;closing=true;try{if(Navigation.ModalStack.LastOrDefault()==this)await Navigation.PopModalAsync();result.TrySetResult(value);}catch(Exception ex){result.TrySetException(ex);}}
 internal async Task<T> Show(INavigation navigation){StudioDialogs.Opening=true;try{await navigation.PushModalAsync(this);}finally{StudioDialogs.Opening=false;}return await result.Task;}
#if ANDROID
 protected override void OnAppearing(){base.OnAppearing();Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100),()=>StudioThemeService.PaintBars(Platform.CurrentActivity));}
#endif
 protected override bool OnBackButtonPressed(){_ = Finish(cancelled);return true;}
 protected override void OnDisappearing(){base.OnDisappearing();if(!closing)result.TrySetResult(cancelled);}
}
public partial class WorkbenchPage
{
 async Task<string> AskChoice(string title,string? cancel,string? destruction,params string[] buttons)
 {
  var index=await AskChoiceIndex(title,cancel,destruction,buttons);
  return index>=0?buttons[index]:index==DestructionChoice?destruction!:cancel??"Cancelar";
 }
 const int DestructionChoice=-2;
 // Devuelve la posición elegida (-1 si se cancela), así dos opciones con el mismo texto no se confunden.
 Task<int> AskChoiceIndex(string title,string? cancel,string? destruction,params string[] buttons)=>AskChoiceDetail(title,null,cancel,destruction,buttons);
 // Igual, con un texto largo en el cuerpo desplazable en lugar de un título enorme.
 async Task<int> AskChoiceDetail(string title,string? message,string? cancel,string? destruction,string[] buttons)
 {
  var dialog=new StudioDialog<int>(title,message,-1);
  if(buttons.Length>8){var search=new SearchBar{Placeholder="Buscar opción"};dialog.Items.Add(search);var results=new VerticalStackLayout{Spacing=6};dialog.Items.Add(results);void Filter(){results.Clear();for(int i=0;i<buttons.Length;i++)if(buttons[i].Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase))Add(results,i);}search.TextChanged+=(_,_)=>Filter();Filter();}
  else for(int i=0;i<buttons.Length;i++)Add(dialog.Items,i);
  void Add(VerticalStackLayout list,int position){var row=StudioDialog<int>.Command(buttons[position]);row.HorizontalOptions=LayoutOptions.Fill;row.Paint(BackgroundColorProperty,"Surface");row.Clicked+=async(_,_)=>await dialog.Finish(position);list.Add(row);}
  if(destruction!=null){var remove=StudioDialog<int>.Command(destruction,"ui_trash",ActionLook.Danger);remove.Clicked+=async(_,_)=>await dialog.Finish(DestructionChoice);dialog.Items.Add(remove);}
  var back=StudioDialog<int>.Command(cancel??"Cancelar","ui_close",ActionLook.Outline);back.Clicked+=async(_,_)=>await dialog.Finish(-1);Grid.SetColumnSpan(back,2);dialog.Actions.Add(back);return await dialog.Show(Navigation);
 }
 async Task<string?> AskText(string title,string message,string accept="Aceptar",string cancel="Cancelar",string? placeholder=null,int maxLength=-1,Keyboard? keyboard=null,string initialValue="")
 {
  var dialog=new StudioDialog<string?>(title,message,null);var editor=new Editor{Text=initialValue,Placeholder=placeholder??"Escribe aquí…",FontSize=17,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=130,MaximumHeightRequest=380,Keyboard=keyboard??Keyboard.Default};if(maxLength>=0)editor.MaxLength=maxLength;dialog.Items.Add(new Border{Content=StudioKit.Borderless(editor),Padding=new Thickness(8,4),StrokeShape=new RoundRectangle{CornerRadius=8}}.Paint(Border.StrokeProperty,"Control").Paint(BackgroundColorProperty,"Surface"));
  editor.Focused+=async(_,_)=>{await Task.Delay(250);await dialog.Scroller.ScrollToAsync(editor,ScrollToPosition.MakeVisible,false);};
  var back=StudioDialog<string?>.Command(cancel,"ui_close",ActionLook.Outline);back.Clicked+=async(_,_)=>await dialog.Finish(null);dialog.Actions.Add(back);var save=StudioDialog<string?>.Command(accept,"ui_ok",ActionLook.Primary);save.Clicked+=async(_,_)=>await dialog.Finish(editor.Text??"");dialog.Actions.Add(save,1);return await dialog.Show(Navigation);
 }
 // Lo destructivo va en color de error y la acción segura es la principal.
 async Task<bool> Confirm(string title,string message,string accept,string cancel,bool destructive=false)
 {
  var dialog=new StudioDialog<bool>(title,message,false,destructive?"ui_trash":"ui_info",destructive?"Error":"Info");dialog.Stack();
  var back=StudioDialog<bool>.Command(cancel,destructive?"ui_draft":"ui_close",destructive?ActionLook.Primary:ActionLook.Outline);back.Clicked+=async(_,_)=>await dialog.Finish(false);
  var yes=StudioDialog<bool>.Command(accept,destructive?"ui_trash":"ui_ok",destructive?ActionLook.Danger:ActionLook.Primary);yes.Clicked+=async(_,_)=>await dialog.Finish(true);
  dialog.Actions.Add(destructive?back:yes);dialog.Actions.Add(destructive?yes:back);return await dialog.Show(Navigation);
 }
 async Task Notice(string title,string message,string cancel,bool error=false,string? detail=null)
 {
  var dialog=new StudioDialog<bool>(title,message,false,error?"ui_warning":"ui_info",error?"Error":"Info");
  if(!string.IsNullOrWhiteSpace(detail))dialog.Items.Add(StudioKit.Box(new VerticalStackLayout{Spacing=2,Children={StudioKit.Text("Detalle",12,"Error",700),StudioKit.Text(detail,12,"Muted")}},"Surface","Line",8,new Thickness(12,10)));
  var close=StudioDialog<bool>.Command(cancel,"ui_ok",ActionLook.Primary);close.Clicked+=async(_,_)=>await dialog.Finish(true);Grid.SetColumnSpan(close,2);dialog.Actions.Add(close);await dialog.Show(Navigation);
 }
}
