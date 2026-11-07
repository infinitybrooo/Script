namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 Label? loadingMessage;
 void ShowLoadingScreen()
 {
  var body=new VerticalStackLayout{Spacing=14,Padding=32,MaximumWidthRequest=420,VerticalOptions=LayoutOptions.Center,HorizontalOptions=LayoutOptions.Center};
  body.Add(new Image{Source="infinity_logo.png",HeightRequest=126,WidthRequest=224,Aspect=Aspect.AspectFit});
  body.Add(new Label{Text="Infinity Script",FontFamily="OpenSansSemibold",FontSize=29,TextColor=Ink,HorizontalTextAlignment=TextAlignment.Center});
  body.Add(new Label{Text="INFINITY BROTHERS STUDIOS",FontSize=10,TextColor=Muted,HorizontalTextAlignment=TextAlignment.Center});
  body.Add(new ActivityIndicator{IsRunning=true,Color=Accent,HeightRequest=30,Margin=new Thickness(0,12)});
  loadingMessage=new Label{Text="Preparando tu biblioteca…",TextColor=Muted,FontSize=13,HorizontalTextAlignment=TextAlignment.Center};body.Add(loadingMessage);
  var layer=new Grid{BackgroundColor=Bg};layer.Add(body);Grid.SetRowSpan(layer,3);shell.Add(layer);
 }
}
