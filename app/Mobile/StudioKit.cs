using Microsoft.Maui.Controls.Shapes;
namespace InfinityScript.Mobile;

internal enum ActionLook { Primary, Secondary, Outline, Danger }

// Piezas comunes de las pantallas rediseñadas. Todos los colores son recursos «ibs.*».
internal static class StudioKit
{
    internal static Label Text(string text,double size=15,string token="Ink",int weight=400)
    {
        var label=new Label{Text=text,FontSize=size,LineBreakMode=LineBreakMode.WordWrap,
            FontFamily=weight>=700?"InstrumentSansBold":weight>=600?"InstrumentSansSemiBold":weight>=500?"InstrumentSansMedium":"InstrumentSans"};
        return label.Paint(Label.TextColorProperty,token);
    }

    internal static Image Icon(string name,double size=20,string token="Ink")=>
        new Image{Source=name+".png",WidthRequest=size,HeightRequest=size,VerticalOptions=LayoutOptions.Center,HorizontalOptions=LayoutOptions.Center}.Paint(StudioPaint.TintProperty,token);

    // El icono y el texto van juntos y centrados, como en las maquetas.
    internal static Button Action(string text,string? icon=null,ActionLook look=ActionLook.Secondary,double size=15)
    {
        var ink=look==ActionLook.Primary?"OnAccent":look==ActionLook.Danger?"Error":"Ink";
        var button=new Button{Text=text,FontSize=size,FontFamily="InstrumentSansSemiBold",CornerRadius=8,MinimumHeightRequest=48,
                Padding=new Thickness(12,8),LineBreakMode=LineBreakMode.WordWrap,BorderWidth=look==ActionLook.Primary?0:1}
            .Paint(Button.TextColorProperty,ink).Paint(StudioPaint.TintProperty,ink)
            .Paint(VisualElement.BackgroundColorProperty,look==ActionLook.Primary?"Accent":look==ActionLook.Secondary?"Raised":"Transparent")
            .Paint(Button.BorderColorProperty,look==ActionLook.Danger?"Error":"Control");
        if(icon!=null){button.ImageSource=icon+".png";button.ContentLayout=new Button.ButtonContentLayout(Button.ButtonContentLayout.ImagePosition.Left,8);}
        return button;
    }

    // Toda la superficie responde; TalkBack lee la descripción una sola vez.
    internal static Grid Tap(View content,string description,Func<Task> run,string? descriptionPath=null)
    {
        var layer=new Grid();layer.Add(content);
        var hit=new Button{Text="",BackgroundColor=Colors.Transparent,CornerRadius=8,BorderWidth=0,MinimumHeightRequest=48,MinimumWidthRequest=48};
        if(descriptionPath==null)SemanticProperties.SetDescription(hit,description);
        else hit.SetBinding(SemanticProperties.DescriptionProperty,descriptionPath);
        AutomationProperties.SetIsInAccessibleTree(content,false);
        hit.Clicked+=async(_,_)=>{if(!hit.IsEnabled)return;hit.IsEnabled=false;try{await run();}finally{hit.IsEnabled=true;}};
        layer.Add(hit);return layer;
    }

    internal static Border Box(View content,string background="Surface",string stroke="Line",double radius=10,Thickness? padding=null)=>
        new Border{Content=content,StrokeThickness=1,Padding=padding??new Thickness(12),StrokeShape=new RoundRectangle{CornerRadius=radius}}
            .Paint(VisualElement.BackgroundColorProperty,background).Paint(Border.StrokeProperty,stroke);

    internal static BoxView Divider(string token="Line")=>new BoxView{HeightRequest=1,MinimumHeightRequest=1}.Paint(BoxView.ColorProperty,token);

    internal static Border Pill(string text,string? icon,string token,string? background=null,bool strong=false)
    {
        var row=new HorizontalStackLayout{Spacing=4,VerticalOptions=LayoutOptions.Center};
        if(icon!=null)row.Add(Icon(icon,14,token));
        var label=Text(text,12,token,strong?700:600);label.VerticalOptions=LayoutOptions.Center;label.LineBreakMode=LineBreakMode.NoWrap;row.Add(label);
        var pill=new Border{Content=row,Padding=new Thickness(8,3),StrokeThickness=1,MinimumHeightRequest=26,StrokeShape=new RoundRectangle{CornerRadius=13},
            HorizontalOptions=LayoutOptions.Start,VerticalOptions=LayoutOptions.Center}.Paint(Border.StrokeProperty,token);
        return background==null?pill:pill.Paint(VisualElement.BackgroundColorProperty,background);
    }

    // La etapa siempre va escrita y con su icono; el color solo refuerza.
    internal static Border Stage(string label,bool strong=false)=>label switch
    {
        "Borrador"=>Pill(label,"ui_draft","Draft",strong:strong),
        "Preliminar"=>Pill(label,"ui_preliminary","Preliminary",strong:strong),
        "Revisión"=>Pill(label,"ui_review","Review",strong:strong),
        "Final"=>Pill(label,"ui_final","Final",strong:strong),
        _=>Pill(label,null,"Muted",strong:strong)
    };

    internal static Border Banner(string icon,string token,View content)
    {
        var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)},ColumnSpacing=10};
        var mark=Icon(icon,20,token);mark.VerticalOptions=LayoutOptions.Start;row.Add(mark);row.Add(content,1);
        return Box(row,token+"Wash",token);
    }

    // Título en color de estado seguido del texto, en el mismo párrafo.
    internal static Label Lead(string lead,string token,string rest,double size=14)
    {
        var first=new Span{Text=lead+" ",FontFamily="InstrumentSansBold",FontSize=size};first.SetDynamicResource(Span.TextColorProperty,"ibs."+token);
        var second=new Span{Text=rest,FontFamily="InstrumentSans",FontSize=size};second.SetDynamicResource(Span.TextColorProperty,"ibs.Ink");
        return new Label{FormattedText=new FormattedString{Spans={first,second}},LineBreakMode=LineBreakMode.WordWrap};
    }

    // Fila de lista: texto a la izquierda, insignia y flecha a la derecha, línea inferior.
    internal static void FilterOnTyping(Entry query,Action filter)
    {
        var timer=query.Dispatcher.CreateTimer();
        timer.Interval=TimeSpan.FromMilliseconds(150);
        timer.IsRepeating=false;
        timer.Tick+=(_,_)=>filter();
        query.TextChanged+=(_,_)=>{
            timer.Stop();
            if(string.IsNullOrEmpty(query.Text))filter();
            else timer.Start();
        };
        query.Completed+=(_,_)=>{
            if(timer.IsRunning){timer.Stop();filter();}
            query.Unfocus();
        };
    }

    internal static View ListRow(View text,View? badge,double height,string description,Func<Task> open,string? descriptionPath=null)
    {
        var grid=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto),new(GridLength.Auto)},ColumnSpacing=8,Padding=new Thickness(4,8),MinimumHeightRequest=height};
        text.VerticalOptions=LayoutOptions.Center;grid.Add(text);if(badge!=null)grid.Add(badge,1);grid.Add(Icon("ui_next",20,"Muted"),2);
        return new VerticalStackLayout{Spacing=0,Children={Tap(grid,description,open,descriptionPath),Divider()}};
    }

    // El borde lo pone el recuadro: el subrayado nativo sobra.
    internal static T Borderless<T>(T input) where T:View
    {
#if ANDROID
        void Clear(){if(input.Handler?.PlatformView is Android.Views.View native)native.BackgroundTintList=Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);}
        input.HandlerChanged+=(_,_)=>Clear();input.Focused+=(_,_)=>Clear();input.Loaded+=(_,_)=>Clear();
#endif
        return input;
    }

    // Campo con borde e icono a la izquierda.
    internal static Border Search(Entry entry,View? trailing=null)
    {
        Borderless(entry);entry.FontSize=15;entry.Paint(VisualElement.BackgroundColorProperty,"Surface");entry.Paint(StudioPaint.TintProperty,"Accent");
        var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=8,MinimumHeightRequest=46};
        row.Add(Icon("ui_find",20,"Muted"));row.Add(entry,1);if(trailing!=null)row.Add(trailing,2);
        return Box(row,"Surface","Control",8,new Thickness(12,0,4,0));
    }

    // Cabecera fija mientras quepa; con texto grande o teclado se desplaza y deja sitio a la lista.
    internal static Grid HeaderAndList(View header,View list)
    {
        var top=new ScrollView{Content=header};
        var grid=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star)}};
        grid.Add(top);grid.Add(list,0,1);
        grid.SizeChanged+=(_,_)=>{if(grid.Height>0)top.MaximumHeightRequest=Math.Max(120,grid.Height-150);};
        return grid;
    }
}
