using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

// In-app dialogs share the studio's visual language, without changing system permission UI.
internal sealed class StudioDialog<T>:ContentPage
{
 readonly TaskCompletionSource<T> result=new(TaskCreationOptions.RunContinuationsAsynchronously);
 readonly T cancelled;bool closing;
 internal VerticalStackLayout Items {get;}=new(){Spacing=8};
 internal Grid Actions {get;}=new(){ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=10};
 internal StudioDialog(string title,string? message,T cancelled)
 {
  this.cancelled=cancelled;BackgroundColor=Color.FromArgb("#0D0E13");SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);
  var body=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(22,28,22,18),RowSpacing=18,MaximumWidthRequest=620,HorizontalOptions=LayoutOptions.Fill};
  body.Add(new Label{Text="INFINITY SCRIPT",FontSize=10,TextColor=Color.FromArgb("#C2ACFF"),CharacterSpacing=1.2});
  var heading=new VerticalStackLayout{Spacing=8};heading.Add(new Label{Text=title,FontFamily="InstrumentSansSemiBold",FontSize=25,TextColor=Color.FromArgb("#EEEAF2")});if(!string.IsNullOrWhiteSpace(message))heading.Add(new Label{Text=message,FontSize=14,TextColor=Color.FromArgb("#B6B8C6")});body.Add(heading,0,1);
  body.Add(new ScrollView{Content=Items},0,2);body.Add(Actions,0,3);StudioMotion.Attach(body);Content=body;
 }
 internal static Button Command(string title,bool primary=false)=>new(){Text=title,FontSize=15,FontFamily="InstrumentSansSemiBold",TextColor=Color.FromArgb(primary?"#211334":"#EEEAF2"),BackgroundColor=Color.FromArgb(primary?"#C2ACFF":"#252831"),CornerRadius=10,MinimumHeightRequest=50,Padding=new Thickness(16,12)};
 internal async Task Finish(T value){if(closing)return;closing=true;try{if(Navigation.ModalStack.LastOrDefault()==this)await Navigation.PopModalAsync();result.TrySetResult(value);}catch(Exception ex){result.TrySetException(ex);}}
 internal async Task<T> Show(INavigation navigation){await navigation.PushModalAsync(this);return await result.Task;}
 protected override bool OnBackButtonPressed(){_ = Finish(cancelled);return true;}
 protected override void OnDisappearing(){base.OnDisappearing();if(!closing)result.TrySetResult(cancelled);}
}
public partial class WorkbenchPage
{
 async Task<string> AskChoice(string title,string? cancel,string? destruction,params string[] buttons)
 {
  var dialog=new StudioDialog<string>(title,null,cancel??"Cancelar");
  if(buttons.Length>8){var search=new SearchBar{Placeholder="Buscar opción",TextColor=Ink,PlaceholderColor=Muted};dialog.Items.Add(search);var results=new VerticalStackLayout{Spacing=6};dialog.Items.Add(results);void Filter(){results.Clear();foreach(var value in buttons.Where(v=>v.Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase)))Add(results,value);}search.TextChanged+=(_,_)=>Filter();Filter();}
  else foreach(var value in buttons)Add(dialog.Items,value);
  void Add(VerticalStackLayout list,string value){var row=StudioDialog<string>.Command(value);row.HorizontalOptions=LayoutOptions.Fill;row.Clicked+=async(_,_)=>await dialog.Finish(value);list.Add(row);}
  if(destruction!=null){var remove=StudioDialog<string>.Command(destruction);remove.TextColor=Color.FromArgb("#FFB4B4");remove.Clicked+=async(_,_)=>await dialog.Finish(destruction);dialog.Items.Add(remove);}
  var back=StudioDialog<string>.Command(cancel??"Cancelar");back.Clicked+=async(_,_)=>await dialog.Finish(cancel??"Cancelar");Grid.SetColumnSpan(back,2);dialog.Actions.Add(back);return await dialog.Show(Navigation);
 }
 async Task<string?> AskText(string title,string message,string accept="Aceptar",string cancel="Cancelar",string? placeholder=null,int maxLength=-1,Keyboard? keyboard=null,string initialValue="")
 {
  var dialog=new StudioDialog<string?>(title,message,null);var editor=new Editor{Text=initialValue,Placeholder=placeholder??"Escribe aquí…",FontSize=17,TextColor=Ink,PlaceholderColor=Muted,BackgroundColor=Surface,AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=130,MaximumHeightRequest=380,Keyboard=keyboard??Keyboard.Default};if(maxLength>=0)editor.MaxLength=maxLength;dialog.Items.Add(new Border{Content=editor,Padding=12,Stroke=Color.FromArgb("#737787"),StrokeShape=new RoundRectangle{CornerRadius=10}});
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
