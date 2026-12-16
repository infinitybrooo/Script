using Microsoft.Maui.Controls.Shapes;

namespace InfinityScript.Mobile;

// Shared visual rhythm with WPF, implemented with native MAUI properties.
internal sealed class StudioStartupView : Grid, IDisposable
{
    readonly TaskCompletionSource entranceDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly Animation motionPolicy=new();
    readonly Image logo;
    readonly Ellipse halo,ring;
    readonly Label title,studio,tagline;
    readonly Grid track;
    readonly Border light;
    bool started,disposed,leaving;
    internal Label Status{get;}
    internal bool MotionEnabled=>motionPolicy.IsEnabled;

    internal StudioStartupView()
    {
        ZIndex=1000;
        BackgroundColor=Color.FromArgb(CheatGuys.Script.Core.StudioVisualTokens.Background);
        var body=new VerticalStackLayout{Spacing=0,MaximumWidthRequest=400,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,Padding=new Thickness(26,24)};
        var scene=new Grid{HeightRequest=220,WidthRequest=300,HorizontalOptions=LayoutOptions.Center};
        halo=new Ellipse{WidthRequest=290,HeightRequest=230,Opacity=.65,Fill=new RadialGradientBrush{Center=new Point(.5,.5),Radius=.5,GradientStops={new GradientStop(Color.FromArgb("#655B4098"),0),new GradientStop(Colors.Transparent,1)}}};
        ring=new Ellipse{WidthRequest=270,HeightRequest=200,Stroke=Color.FromArgb("#566E93"),StrokeThickness=1,Opacity=.34};
        var outer=new Ellipse{WidthRequest=298,HeightRequest=220,Stroke=Color.FromArgb("#4F4569"),StrokeThickness=1,Opacity=.28};
        halo.IsVisible=false;ring.IsVisible=false;outer.IsVisible=false;
        logo=new Image{Source="infinity_logo.png",WidthRequest=258,HeightRequest=146,Aspect=Aspect.AspectFit,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center};
        SemanticProperties.SetDescription(logo,"Logo de Infinity Brothers Studios");scene.Add(logo);body.Add(scene);
        title=new Label{Text="Infinity Script",FontFamily="InstrumentSansBold",FontSize=35,TextColor=Color.FromArgb("#EEEAF2"),HorizontalTextAlignment=TextAlignment.Center};
        studio=new Label{Text="INFINITY BROTHERS STUDIOS",FontFamily="InstrumentSansSemiBold",FontSize=9,TextColor=Color.FromArgb("#AB9CC9"),HorizontalTextAlignment=TextAlignment.Center,Margin=new Thickness(0,10,0,0)};
        tagline=new Label{Text="Un espacio para tus historias.",FontFamily="InstrumentSans",FontSize=14,TextColor=Color.FromArgb("#B9B5C3"),HorizontalTextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,0)};
        body.Add(title);body.Add(studio);body.Add(tagline);
        track=new Grid{WidthRequest=180,HeightRequest=2,HorizontalOptions=LayoutOptions.Center,Margin=new Thickness(0,26,0,15),IsClippedToBounds=true};
        track.Add(new BoxView{Color=Color.FromArgb("#37374F")});
        light=new Border{WidthRequest=72,HorizontalOptions=LayoutOptions.Start,StrokeThickness=0,Background=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0),GradientStops={new GradientStop(Colors.Transparent,0),new GradientStop(Color.FromArgb("#C9ACFA"),1)}}};
        track.Add(light);body.Add(track);
        Status=new Label{Text="Preparando tu biblioteca…",FontFamily="InstrumentSans",FontSize=12,TextColor=Color.FromArgb("#B9B5C3"),HorizontalTextAlignment=TextAlignment.Center,LineBreakMode=LineBreakMode.WordWrap};
        body.Add(Status);Add(body);
        Add(new Label{Text="CREADO PARA CONTAR HISTORIAS",FontFamily="InstrumentSans",FontSize=8,TextColor=Color.FromArgb("#78849D"),HorizontalTextAlignment=TextAlignment.Center,VerticalOptions=LayoutOptions.End,Margin=new Thickness(0,0,0,20)});
        if(MotionEnabled){logo.Opacity=0;logo.Scale=.96;title.Opacity=0;title.TranslationY=13;studio.Opacity=0;tagline.Opacity=0;tagline.TranslationY=7;track.Opacity=0;Status.Opacity=0;halo.Opacity=0;ring.Opacity=0;}
        else entranceDone.TrySetResult();
        Loaded+=(_,_)=>Start();Unloaded+=(_,_)=>Dispose();
    }
    void Start()
    {
        if(started||disposed)return;started=true;
        if(!MotionEnabled){SetFinal();entranceDone.TrySetResult();return;}
        var enter=new Animation();
        var reveal=new RectangleGeometry{Rect=new Rect(0,0,0,146)};
        logo.Clip=reveal;
        enter.Add(.15,.76,new Animation(v=>reveal.Rect=new Rect(0,0,258*v,146),0,1,Easing.CubicOut));
        enter.Add(0,.66,new Animation(v=>logo.Opacity=v,0,1,Easing.CubicOut));
        enter.Add(0,.90,new Animation(v=>logo.Scale=v,.96,1,Easing.CubicOut));
        enter.Add(0,1,new Animation(v=>halo.Opacity=v,0,.65,Easing.CubicOut));
        enter.Add(.08,.98,new Animation(v=>ring.Opacity=v,0,.34,Easing.CubicOut));
        enter.Add(.18,.70,new Animation(v=>title.Opacity=v,0,1,Easing.CubicOut));
        enter.Add(.18,.80,new Animation(v=>title.TranslationY=v,13,0,Easing.CubicOut));
        enter.Add(.32,.80,new Animation(v=>studio.Opacity=v,0,1,Easing.CubicOut));
        enter.Add(.42,.90,new Animation(v=>tagline.Opacity=v,0,1,Easing.CubicOut));
        enter.Add(.42,.90,new Animation(v=>tagline.TranslationY=v,7,0,Easing.CubicOut));
        enter.Add(.52,.92,new Animation(v=>track.Opacity=v,0,1,Easing.CubicOut));
        enter.Add(.56,.96,new Animation(v=>Status.Opacity=v,0,1,Easing.CubicOut));
        enter.Commit(this,"StudioBrandEntrance",16,540,Easing.Linear,(_,_)=>{SetFinal();entranceDone.TrySetResult();});
        var pulse=new Animation(v=>{var scale=.98+.04*(.5-.5*Math.Cos(v*2*Math.PI));halo.Scale=scale;});
        pulse.Commit(this,"StudioBrandHalo",32,3800,Easing.Linear,repeat:()=>!disposed&&MotionEnabled);
        new Animation(v=>light.TranslationX=v,-76,185).Commit(this,"StudioBrandSweep",16,1700,Easing.Linear,repeat:()=>!disposed&&MotionEnabled);
    }
    void SetFinal(){logo.Opacity=1;logo.Scale=1;title.Opacity=1;title.TranslationY=0;studio.Opacity=1;tagline.Opacity=1;tagline.TranslationY=0;track.Opacity=1;Status.Opacity=1;halo.Opacity=.65;ring.Opacity=.34;}
    internal async Task LeaveAsync()
    {
        if(disposed||leaving)return;leaving=true;
        // Do not hold the library for a decorative minimum duration.
        if(!disposed&&MotionEnabled)await this.FadeToAsync(0,180,Easing.CubicIn);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        this.AbortAnimation("StudioBrandEntrance");this.AbortAnimation("StudioBrandHalo");this.AbortAnimation("StudioBrandSweep");
        this.CancelAnimations();entranceDone.TrySetResult();
    }
}

public partial class WorkbenchPage
{
    Label? loadingMessage;
    StudioStartupView? startupView;
    void ShowLoadingScreen()
    {
        if(startupView!=null)return;
        startupView=new StudioStartupView();
        loadingMessage=startupView.Status;
        Grid.SetRowSpan(startupView,3);shell.Add(startupView);
    }
    async Task EndLoadingScreen()
    {
        var view=startupView;if(view==null)return;
        try{await view.LeaveAsync();}
        finally{view.Dispose();shell.Children.Remove(view);startupView=null;loadingMessage=null;}
    }
}
