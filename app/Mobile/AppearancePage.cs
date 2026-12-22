using CheatGuys.Script.Core;
using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

// Tema y énfasis. Todos sus colores son recursos dinámicos: cambia sin reconstruirse y TalkBack no pierde el foco.
internal sealed class AppearancePage:ContentPage
{
    static readonly (StudioThemeMode Value,string Name,string Detail)[] Themes=[(StudioThemeMode.System,"Sistema","Sigue el modo del teléfono"),(StudioThemeMode.Dark,"Oscuro","Foco nocturno"),(StudioThemeMode.Light,"Claro","Fondo blanco, para la luz del día")];
    static readonly string[] Accents=["Lavanda","Orquídea","Turquesa","Coral","Grafito"];
    readonly List<Button> themes=[],swatches=[];

    internal AppearancePage()
    {
        Title="Apariencia";SafeAreaEdges=SafeAreaEdges.All;NavigationPage.SetHasNavigationBar(this,false);
        this.SetDynamicResource(BackgroundColorProperty,"ibs.Background");
        var body=new VerticalStackLayout{Spacing=10,Padding=new Thickness(16,8,16,24),MaximumWidthRequest=620};
        var back=Choice("‹  Volver");back.HorizontalOptions=LayoutOptions.Start;back.Clicked+=async(_,_)=>{back.IsEnabled=false;await Navigation.PopAsync();};body.Add(back);
        body.Add(Text("Apariencia",28,"Ink","InstrumentSansBold"));

        body.Add(Text("Tema",15,"Muted","InstrumentSansSemiBold"));
        foreach(var theme in Themes)
        {
            var button=Choice("");button.Clicked+=(_,_)=>StudioThemeService.Choose(theme.Value,StudioThemeService.Accent);
            themes.Add(button);body.Add(button);
        }

        body.Add(Text("Color de énfasis",15,"Muted","InstrumentSansSemiBold"));
        var row=new FlexLayout{Wrap=Microsoft.Maui.Layouts.FlexWrap.Wrap};
        foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            var swatch=new Button{WidthRequest=56,HeightRequest=56,CornerRadius=28,FontSize=20,Padding=0,BorderWidth=2};
            swatch.SetDynamicResource(Button.BorderColorProperty,"ibs.Control");
            swatch.Clicked+=(_,_)=>StudioThemeService.Choose(StudioThemeService.Mode,accent);
            swatches.Add(swatch);
            var name=Text(Accents[(int)accent],12,"Ink");name.HorizontalTextAlignment=TextAlignment.Center;AutomationProperties.SetIsInAccessibleTree(name,false);
            swatch.HorizontalOptions=LayoutOptions.Center;
            row.Add(new VerticalStackLayout{Spacing=4,Margin=new Thickness(0,0,8,8),Children={swatch,name}});
        }
        body.Add(row);

        body.Add(Text("Vista previa",15,"Muted","InstrumentSansSemiBold"));
        var action=new Border{StrokeThickness=0,Padding=12,StrokeShape=new RoundRectangle{CornerRadius=8}};action.SetDynamicResource(VisualElement.BackgroundColorProperty,"ibs.Accent");
        var actionText=Text("Actualizar",15,"OnAccent","InstrumentSansSemiBold");actionText.HorizontalTextAlignment=TextAlignment.Center;action.Content=actionText;
        var sample=new Border{Padding=12,StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=10},Content=new VerticalStackLayout{Spacing=6,Children={Text("T1 · E02",13,"Accent","InstrumentSansSemiBold"),Text("El andén vacío",16,"Ink","InstrumentSansSemiBold"),Text("Revisión",12,"Review","InstrumentSansSemiBold"),action}}};
        sample.SetDynamicResource(VisualElement.BackgroundColorProperty,"ibs.Surface");sample.SetDynamicResource(Border.StrokeProperty,"ibs.Line");body.Add(sample);
        body.Add(Text("La fuente del manuscrito y los colores de personaje no cambian con el tema.",13,"Muted"));

        StudioMotion.Attach(body);Content=new ScrollView{Content=body};
    }

    protected override void OnAppearing(){base.OnAppearing();StudioThemeService.Changed+=Mark;Mark();}
    protected override void OnDisappearing(){StudioThemeService.Changed-=Mark;base.OnDisappearing();}

    // La elección se nota por la marca y el borde, no solo por el color; TalkBack oye nombre y estado.
    void Mark()
    {
        for(var i=0;i<Themes.Length;i++)
        {
            var(value,name,detail)=Themes[i];var on=StudioThemeService.Mode==value;var button=themes[i];
            button.Text=(on?"●  ":"○  ")+name+"\n"+detail;
            button.SetDynamicResource(VisualElement.BackgroundColorProperty,on?"ibs.Selected":"ibs.Surface");
            button.SetDynamicResource(Button.BorderColorProperty,on?"ibs.Accent":"ibs.Control");
            SemanticProperties.SetDescription(button,$"Tema {name}. {detail}. {(on?"Seleccionado":"No seleccionado")}");
        }
        foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            var on=StudioThemeService.Accent==accent;var swatch=swatches[(int)accent];var palette=StudioThemeService.Preview(accent);
            swatch.BackgroundColor=Color.FromArgb(palette.Accent);swatch.TextColor=Color.FromArgb(palette.OnAccent);swatch.Text=on?"✓":"";
            SemanticProperties.SetDescription(swatch,$"Énfasis {Accents[(int)accent]}. {(on?"Seleccionado":"No seleccionado")}");
        }
    }

    static Label Text(string text,double size,string color,string font="InstrumentSans")
    {
        var label=new Label{Text=text,FontSize=size,FontFamily=font,LineBreakMode=LineBreakMode.WordWrap};
        label.SetDynamicResource(Label.TextColorProperty,"ibs."+color);return label;
    }

    static Button Choice(string text)
    {
        var button=new Button{Text=text,FontSize=15,MinimumHeightRequest=48,Padding=new Thickness(14,10),CornerRadius=10,BorderWidth=1,LineBreakMode=LineBreakMode.WordWrap};
        button.SetDynamicResource(Button.TextColorProperty,"ibs.Ink");button.SetDynamicResource(VisualElement.BackgroundColorProperty,"ibs.Surface");button.SetDynamicResource(Button.BorderColorProperty,"ibs.Control");
        return button;
    }
}
