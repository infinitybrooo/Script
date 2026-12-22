namespace InfinityScript.Mobile;

// Deliberately separate from StudioSheet: writing tools keep their approved host.
internal sealed class ExteriorSheet:ContentPage
{
    readonly Grid frame=new(){RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};
    readonly Grid header=new(){ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=4,Padding=new Thickness(8,4),MinimumHeightRequest=56};
    View? body,action;
    internal View Body{get=>body!;set{if(body!=null)frame.Children.Remove(body);body=value;frame.Add(value,0,1);}}
    // Acción discreta a la derecha de la cabecera (Actualizar, Más).
    internal View Action{set{if(action!=null)header.Children.Remove(action);action=value;header.Add(value,2);}}
    internal ExteriorSheet(string title)
    {
        StudioMotion.Attach(frame);Title=title;this.Paint(BackgroundColorProperty,"Background");SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);Content=frame;
        var back=new ImageButton{Source="ui_arrow_back.png",WidthRequest=48,HeightRequest=48,Padding=12,CornerRadius=8,BackgroundColor=Colors.Transparent};
        SemanticProperties.SetDescription(back,"Volver");back.Clicked+=async(_,_)=>{if(!back.IsEnabled)return;back.IsEnabled=false;try{if(Navigation.NavigationStack.Count>1)await Navigation.PopAsync();}finally{back.IsEnabled=true;}};
        header.Add(back);var name=StudioKit.Text(title,15,"Muted",600);name.VerticalOptions=LayoutOptions.Center;header.Add(name,1);frame.Add(header);
    }
}
