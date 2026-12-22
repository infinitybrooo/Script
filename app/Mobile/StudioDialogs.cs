using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

// In-app dialogs share the studio's visual language, without changing system permission UI.
internal sealed class StudioDialog<T>:ContentPage
{
 readonly TaskCompletionSource<T> result=new(TaskCreationOptions.RunContinuationsAsynchronously);
 readonly T cancelled;bool closing;
 internal VerticalStackLayout Items {get;}=new(){Spacing=8};
 internal ScrollView Scroller {get;}=new();
 internal Grid Actions {get;}=new(){ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=10};
 internal StudioDialog(string title,string? message,T cancelled)
 {
  this.cancelled=cancelled;this.Paint(BackgroundColorProperty,"Background");SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);
  // Marca, título, mensaje y contenido se desplazan juntos; solo las acciones quedan fijas abajo.
  var body=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(22,28,22,18),RowSpacing=18,MaximumWidthRequest=620,HorizontalOptions=LayoutOptions.Fill};
  var content=new VerticalStackLayout{Spacing=18};
  content.Add(new Label{Text="INFINITY SCRIPT",FontSize=10,CharacterSpacing=1.2}.Paint(Label.TextColorProperty,"Accent"));
  var heading=new VerticalStackLayout{Spacing=8};heading.Add(new Label{Text=title,FontFamily="InstrumentSansSemiBold",FontSize=25});if(!string.IsNullOrWhiteSpace(message))heading.Add(new Label{Text=message,FontSize=14}.Paint(Label.TextColorProperty,"Muted"));content.Add(heading);content.Add(Items);
  Scroller.Content=content;body.Add(Scroller,0,0);body.Add(Actions,0,1);Actions.SizeChanged+=(_,_)=>ArrangeActions();StudioMotion.Attach(body);Content=body;
 }
 internal static Button Command(string title,bool primary=false)=>new Button{Text=title,FontSize=15,FontFamily="InstrumentSansSemiBold",CornerRadius=10,MinimumHeightRequest=50,Padding=new Thickness(16,12),LineBreakMode=LineBreakMode.WordWrap}.Paint(Button.TextColorProperty,primary?"OnAccent":"Ink").Paint(BackgroundColorProperty,primary?"Accent":"Raised");
 // Si una acción no cabe entera en media fila, todas se apilan a todo el ancho.
 void ArrangeActions()
 {
  var buttons=Actions.Children.OfType<Button>().ToList();if(buttons.Count<2||Actions.Width<=0)return;
  var half=(Actions.Width-Actions.ColumnSpacing)/2;
  var stack=buttons.Any(b=>((IView)b).Measure(double.PositiveInfinity,double.PositiveInfinity).Width>half);
  if(stack==(Actions.RowDefinitions.Count>1))return;
  Actions.RowDefinitions.Clear();Actions.RowSpacing=8;
  for(var i=0;i<buttons.Count;i++)
  {
   if(stack)Actions.RowDefinitions.Add(new(GridLength.Auto));
   Grid.SetRow(buttons[i],stack?i:0);Grid.SetColumn(buttons[i],stack?0:i);Grid.SetColumnSpan(buttons[i],stack?2:1);
  }
 }
 internal async Task Finish(T value){if(closing)return;closing=true;try{if(Navigation.ModalStack.LastOrDefault()==this)await Navigation.PopModalAsync();result.TrySetResult(value);}catch(Exception ex){result.TrySetException(ex);}}
 internal async Task<T> Show(INavigation navigation){await navigation.PushModalAsync(this);return await result.Task;}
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
  void Add(VerticalStackLayout list,int position){var row=StudioDialog<int>.Command(buttons[position]);row.HorizontalOptions=LayoutOptions.Fill;row.Clicked+=async(_,_)=>await dialog.Finish(position);list.Add(row);}
  if(destruction!=null){var remove=StudioDialog<int>.Command(destruction);remove.Paint(Microsoft.Maui.Controls.Button.TextColorProperty,"Error");remove.Clicked+=async(_,_)=>await dialog.Finish(DestructionChoice);dialog.Items.Add(remove);}
  var back=StudioDialog<int>.Command(cancel??"Cancelar");back.Clicked+=async(_,_)=>await dialog.Finish(-1);Grid.SetColumnSpan(back,2);dialog.Actions.Add(back);return await dialog.Show(Navigation);
 }
 async Task<string?> AskText(string title,string message,string accept="Aceptar",string cancel="Cancelar",string? placeholder=null,int maxLength=-1,Keyboard? keyboard=null,string initialValue="")
 {
  var dialog=new StudioDialog<string?>(title,message,null);var editor=new Editor{Text=initialValue,Placeholder=placeholder??"Escribe aquí…",FontSize=17,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=130,MaximumHeightRequest=380,Keyboard=keyboard??Keyboard.Default};if(maxLength>=0)editor.MaxLength=maxLength;dialog.Items.Add(new Border{Content=editor,Padding=12,StrokeShape=new RoundRectangle{CornerRadius=10}}.Paint(Border.StrokeProperty,"Control"));
  editor.Focused+=async(_,_)=>{await Task.Delay(250);await dialog.Scroller.ScrollToAsync(editor,ScrollToPosition.MakeVisible,false);};
  var back=StudioDialog<string?>.Command(cancel);back.Clicked+=async(_,_)=>await dialog.Finish(null);dialog.Actions.Add(back);var save=StudioDialog<string?>.Command(accept,true);save.Clicked+=async(_,_)=>await dialog.Finish(editor.Text??"");dialog.Actions.Add(save,1);return await dialog.Show(Navigation);
 }
 async Task<bool> Confirm(string title,string message,string accept,string cancel)
 {
  var dialog=new StudioDialog<bool>(title,message,false);var back=StudioDialog<bool>.Command(cancel);back.Clicked+=async(_,_)=>await dialog.Finish(false);dialog.Actions.Add(back);var yes=StudioDialog<bool>.Command(accept,true);yes.Clicked+=async(_,_)=>await dialog.Finish(true);dialog.Actions.Add(yes,1);return await dialog.Show(Navigation);
 }
 async Task Notice(string title,string message,string cancel)
 {
  var dialog=new StudioDialog<bool>(title,message,false);var close=StudioDialog<bool>.Command(cancel,true);close.Clicked+=async(_,_)=>await dialog.Finish(true);Grid.SetColumnSpan(close,2);dialog.Actions.Add(close);await dialog.Show(Navigation);
 }
}
