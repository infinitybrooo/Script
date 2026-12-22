using CheatGuys.Script.Core;
using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

// Tema y énfasis. Todos sus colores son recursos dinámicos: cambia sin reconstruirse y TalkBack no pierde el foco.
internal sealed class AppearancePage:ContentPage
{
    static readonly (StudioThemeMode Value,string Name,string Detail,string Icon)[] Themes=[(StudioThemeMode.System,"Sistema","Sigue el modo del teléfono","ui_monitor"),(StudioThemeMode.Dark,"Oscuro","Foco nocturno","ui_moon"),(StudioThemeMode.Light,"Claro","Fondo blanco, para la luz del día","ui_sun")];
    static readonly string[] Accents=["Lavanda","Orquídea","Turquesa","Coral","Grafito"];
    readonly List<(Grid Row,BoxView Bar,Label Name,Border Radio,BoxView Dot,Button Hit)> themes=[];
    readonly List<(Border Ring,Border Swatch,Image Check,Label Name,Button Hit)> accents=[];

    internal AppearancePage()
    {
        Title="Apariencia";SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);
        this.Paint(BackgroundColorProperty,"Background");
        var back=StudioKit.Action("Ajustes","ui_back",ActionLook.Outline);back.BorderWidth=0;back.Padding=new Thickness(8,0,12,0);back.HorizontalOptions=LayoutOptions.Start;
        SemanticProperties.SetDescription(back,"Volver a Ajustes");back.Clicked+=async(_,_)=>{if(!back.IsEnabled)return;back.IsEnabled=false;await Navigation.PopAsync();};
        var header=new Grid{Padding=new Thickness(8,4),MinimumHeightRequest=56,Children={back}}.Paint(BackgroundColorProperty,"Bar");

        var body=new VerticalStackLayout{Spacing=8,Padding=new Thickness(16,12,16,24),MaximumWidthRequest=620};
        var title=StudioKit.Text("Apariencia",28,"Ink",600);title.Margin=new Thickness(0,0,0,8);SemanticProperties.SetHeadingLevel(title,SemanticHeadingLevel.Level1);body.Add(title);

        body.Add(Section("Tema",0));
        var group=new VerticalStackLayout();
        foreach(var theme in Themes)
        {
            var row=new Grid{ColumnDefinitions={new(new GridLength(3)),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=11,Padding=new Thickness(0,0,14,0),MinimumHeightRequest=56};
            var bar=new BoxView();row.Add(bar);row.Add(StudioKit.Icon(theme.Icon,22,"Muted"),1);
            var name=StudioKit.Text(theme.Name,15,"Ink",500);
            row.Add(new VerticalStackLayout{VerticalOptions=LayoutOptions.Center,Padding=new Thickness(0,6),Children={name,StudioKit.Text(theme.Detail,12,"Muted")}},2);
            var dot=new BoxView{WidthRequest=10,HeightRequest=10,CornerRadius=5,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center};
            var radio=new Border{Content=dot,StrokeThickness=2,Padding=0,WidthRequest=22,HeightRequest=22,VerticalOptions=LayoutOptions.Center,StrokeShape=new RoundRectangle{CornerRadius=11}};
            row.Add(radio,3);
            var tap=StudioKit.Tap(row,theme.Name,()=>{StudioThemeService.Choose(theme.Value,StudioThemeService.Accent);return Task.CompletedTask;});
            themes.Add((row,bar,name,radio,dot,(Button)tap.Children[1]));group.Add(tap);group.Add(StudioKit.Divider());
        }
        body.Add(StudioKit.Box(group,"Surface","Control",10,new Thickness(0)));

        body.Add(Section("Color de énfasis",12));
        var strip=new Grid{ColumnSpacing=0};
        foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            strip.ColumnDefinitions.Add(new(GridLength.Star));
            var check=new Image{Source="ui_ok.png",WidthRequest=24,HeightRequest=24,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center};
            var swatch=new Border{Content=check,Padding=0,StrokeThickness=1,WidthRequest=48,HeightRequest=48,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,StrokeShape=new RoundRectangle{CornerRadius=24}};
            var ring=new Border{Content=swatch,Padding=0,StrokeThickness=2,WidthRequest=58,HeightRequest=58,HorizontalOptions=LayoutOptions.Center,StrokeShape=new RoundRectangle{CornerRadius=29}};
            var name=StudioKit.Text(Accents[(int)accent],12,"Muted",500);name.HorizontalTextAlignment=TextAlignment.Center;
            var tap=StudioKit.Tap(new VerticalStackLayout{Spacing=2,Children={ring,name}},Accents[(int)accent],()=>{StudioThemeService.Choose(StudioThemeService.Mode,accent);return Task.CompletedTask;});
            accents.Add((ring,swatch,check,name,(Button)tap.Children[1]));strip.Add(tap,(int)accent);
        }
        body.Add(strip);

        body.Add(Section("Vista previa",12));
        var line=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=8,MinimumHeightRequest=48};
        line.Add(new VerticalStackLayout{Children={StudioKit.Text("T1 · E02",13,"Accent",600),StudioKit.Text("El andén vacío",16,"Ink",600)}});line.Add(StudioKit.Stage("Revisión"),1);
        var action=StudioKit.Action("Actualizar","ui_refresh",ActionLook.Primary);action.InputTransparent=true;AutomationProperties.SetIsInAccessibleTree(action,false);
        body.Add(StudioKit.Box(new VerticalStackLayout{Spacing=8,Children={line,StudioKit.Divider(),new ContentView{Padding=new Thickness(0,4,0,0),Content=action}}}));
        var note=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=8,Margin=new Thickness(0,8,0,0)};
        var info=StudioKit.Icon("ui_info",16,"Info");info.VerticalOptions=LayoutOptions.Start;note.Add(info);note.Add(StudioKit.Text("La fuente del manuscrito y los colores de personaje no cambian con el tema.",13,"Muted"),1);body.Add(note);

        StudioMotion.Attach(body);
        var frame=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};frame.Add(header);frame.Add(new ScrollView{Content=body},0,1);Content=frame;
    }

    static Label Section(string text,double top)
    {
        var label=StudioKit.Text(text,15,"Muted",600);label.Margin=new Thickness(0,top,0,0);SemanticProperties.SetHeadingLevel(label,SemanticHeadingLevel.Level2);return label;
    }

    protected override void OnAppearing(){base.OnAppearing();StudioThemeService.Changed+=Mark;Mark();}
    protected override void OnDisappearing(){StudioThemeService.Changed-=Mark;base.OnDisappearing();}

    // La elección se nota por la marca, la barra y el peso, no solo por el color; TalkBack oye nombre y estado.
    void Mark()
    {
        for(var i=0;i<Themes.Length;i++)
        {
            var(value,name,detail,_)=Themes[i];var on=StudioThemeService.Mode==value;var item=themes[i];
            item.Row.Paint(VisualElement.BackgroundColorProperty,on?"Selected":"Transparent");
            item.Bar.Paint(BoxView.ColorProperty,on?"Accent":"Transparent");
            item.Name.FontFamily=on?"InstrumentSansBold":"InstrumentSansMedium";
            item.Radio.Paint(Border.StrokeProperty,on?"Accent":"Control");item.Dot.Paint(BoxView.ColorProperty,on?"Accent":"Transparent");
            SemanticProperties.SetDescription(item.Hit,$"Tema {name}. {detail}. {(on?"Seleccionado":"No seleccionado")}");
        }
        foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            var on=StudioThemeService.Accent==accent;var item=accents[(int)accent];var palette=StudioThemeService.Preview(accent);
            item.Swatch.BackgroundColor=Color.FromArgb(palette.Accent);item.Check.IsVisible=on;StudioPaint.SetTint(item.Check,Color.FromArgb(palette.OnAccent));
            item.Swatch.Paint(Border.StrokeProperty,on?"Transparent":"Control");item.Ring.Paint(Border.StrokeProperty,on?"Ink":"Transparent");
            item.Name.FontFamily=on?"InstrumentSansBold":"InstrumentSansMedium";item.Name.Paint(Label.TextColorProperty,on?"Ink":"Muted");
            SemanticProperties.SetDescription(item.Hit,$"Énfasis {Accents[(int)accent]}. {(on?"Seleccionado":"No seleccionado")}");
        }
    }
}
