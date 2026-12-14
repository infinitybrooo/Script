namespace InfinityScript.Mobile;

// Deliberately separate from StudioSheet: writing tools keep their approved host.
internal sealed class ExteriorSheet:ContentPage
{
    readonly Grid frame=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};
    View? body;
    internal View Body{get=>body!;set{if(body!=null)frame.Children.Remove(body);body=value;frame.Add(value,0,1);}}
    internal ExteriorSheet(string title)
    {
        StudioMotion.Attach(frame);Title=title;BackgroundColor=Color.FromArgb("#111317");SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);Content=frame;
        var header=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=12,Padding=new Thickness(12,10),BackgroundColor=Color.FromArgb("#111317")};
        var back=new ImageButton{Source="arrow_left.png",WidthRequest=48,HeightRequest=48,Padding=14,BackgroundColor=Color.FromArgb("#24252E"),BorderColor=Color.FromArgb("#4A4753"),BorderWidth=1,CornerRadius=8};SemanticProperties.SetDescription(back,"Volver");back.Clicked+=async(_,_)=>{if(!back.IsEnabled)return;back.IsEnabled=false;try{if(Navigation.NavigationStack.Count>1)await Navigation.PopAsync();}finally{back.IsEnabled=true;}};
        header.Add(back);header.Add(new Label{Text=title,FontFamily="InstrumentSansSemiBold",FontSize=19,TextColor=Color.FromArgb("#EEEAF2"),VerticalOptions=LayoutOptions.Center},1);frame.Add(header);
    }
}
