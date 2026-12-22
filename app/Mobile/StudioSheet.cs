namespace InfinityScript.Mobile;

// Keep the native NavigationPage bar hidden on every page. Toggling that bar
// invalidates Android window insets on the older API levels we support.
internal sealed class StudioSheet : ContentPage
{
 readonly Grid frame=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)}};
 View? body;
 public View Body
 {
  get=>body??throw new InvalidOperationException("No page content assigned.");
  set{if(body!=null)frame.Children.Remove(body);body=value;frame.Add(value,0,1);}
 }
 View? footer;public View Footer{set{if(footer!=null)frame.Children.Remove(footer);footer=value;frame.Add(value,0,2);}}
 public StudioSheet(string title)
 {
  Title=title;this.Paint(BackgroundColorProperty,"Background");SafeAreaEdges=SafeAreaEdges.All;
  NavigationPage.SetHasNavigationBar(this,false);
  var header=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(8,6),ColumnSpacing=8};
  var back=new ImageButton{Source="arrow_left.png",WidthRequest=48,HeightRequest=48,Padding=13,BackgroundColor=Colors.Transparent}.Paint(StudioPaint.TintProperty,"Ink");
  SemanticProperties.SetDescription(back,"Volver");
  back.Clicked+=async(_,_)=>{if(!back.IsEnabled)return;back.IsEnabled=false;try{if(Navigation.NavigationStack.Count>1)await Navigation.PopAsync();}finally{back.IsEnabled=true;}};
  header.Add(back,0,0);header.Add(new Label{Text=title,FontFamily="InstrumentSansSemiBold",FontSize=20,VerticalOptions=LayoutOptions.Center},1,0);
  StudioMotion.Attach(frame);  frame.Add(header,0,0);base.Content=frame;
 }
}
