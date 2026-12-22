using System.Text.RegularExpressions;
using CheatGuys.Script.Core;
using Microsoft.Maui.Controls.Shapes;

namespace InfinityScript.Mobile;

// Pantalla de inicio «Cinta infinita» (maqueta aprobada, opción B), con propiedades de vista nativas y GraphicsView para el trazo.
// Entrada finita (~1,5 s), barra por fases reales y salida explícita. No impone espera mínima.
internal sealed class StudioStartupView : Grid, IDisposable
{
    // Tema y énfasis guardados; se asigna antes de construir la vista.
    internal static StudioPalette Palette{get;set;}=StudioTheme.Resolve(StudioThemeMode.Dark,StudioAccent.Lavender);
    // Fases reales del arranque en Android: preparar la biblioteca y recuperar la cuenta con su biblioteca.
    const int PhaseCount=2;
    const double EntranceMs=1500;

    readonly TaskCompletionSource entranceDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly Animation motionPolicy=new();
    readonly StudioPalette palette=Palette;
    readonly Image logo;
    readonly EllipseGeometry reveal=new(new Point(129,84),160,160);
    readonly GraphicsView giant,art,loader;
    readonly Border titleHost;
    readonly Label title,studio,tagline,counter,footer;
    readonly HorizontalStackLayout bar;
    readonly InfinityArt artDraw;
    readonly InfinityLoader loaderDraw;
    int phase=1;
    bool started,disposed,leaving;
    internal Label Status{get;}
    internal bool MotionEnabled=>motionPolicy.IsEnabled;

    internal StudioStartupView()
    {
        ZIndex=1000;
        IsClippedToBounds=true;
        BackgroundColor=Color.FromArgb(palette.Background);
        SemanticProperties.SetDescription(this,"Inicio de Infinity Script");
        // Infinito gigante y tenue, girando muy despacio detrás.
        giant=new GraphicsView{Drawable=new InfinityArt(palette,false),WidthRequest=620,HeightRequest=349,Opacity=.05,AnchorX=.5,AnchorY=92.0/160,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,TranslationY=-40,InputTransparent=true};
        Add(giant);
        var body=new VerticalStackLayout{Spacing=0,MaximumWidthRequest=400,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center,Padding=new Thickness(26,24)};
        var scene=new Grid{HeightRequest=146,WidthRequest=258,HorizontalOptions=LayoutOptions.Center};
        logo=new Image{Source="infinity_logo.png",WidthRequest=258,HeightRequest=146,Aspect=Aspect.AspectFit,Clip=reveal,HorizontalOptions=LayoutOptions.Center,VerticalOptions=LayoutOptions.Center};
        SemanticProperties.SetDescription(logo,"Logo de Infinity Brothers Studios");scene.Add(logo);
        // Punto de luz y tres cintas sobre el trazo del logo.
        artDraw=new InfinityArt(palette,true);
        art=new GraphicsView{Drawable=artDraw,WidthRequest=258,HeightRequest=146,InputTransparent=true};
        scene.Add(art);body.Add(scene);
        titleHost=new Border{StrokeThickness=0,BackgroundColor=Colors.Transparent,HeightRequest=44,Margin=new Thickness(0,12,0,0),Padding=0,StrokeShape=new Rectangle(),HorizontalOptions=LayoutOptions.Center};
        title=new Label{Text="Infinity Script",FontFamily="InstrumentSansBold",FontSize=35,TextColor=Color.FromArgb(palette.Ink),HorizontalTextAlignment=TextAlignment.Center,VerticalTextAlignment=TextAlignment.Center,HeightRequest=44};
        titleHost.Content=title;body.Add(titleHost);
        studio=new Label{Text="INFINITY BROTHERS STUDIOS",FontFamily="InstrumentSansSemiBold",FontSize=10,TextColor=Color.FromArgb(palette.Accent),HorizontalTextAlignment=TextAlignment.Center,Margin=new Thickness(0,6,0,0)};
        tagline=new Label{Text="Un espacio para tus historias.",FontFamily="InstrumentSans",FontSize=15,TextColor=Color.FromArgb(palette.Muted),HorizontalTextAlignment=TextAlignment.Center,Margin=new Thickness(0,12,0,0)};
        body.Add(studio);body.Add(tagline);
        // Barra por fases: un infinito pequeño en tramos, uno por fase real.
        loaderDraw=new InfinityLoader(palette,PhaseCount,MotionEnabled);
        loader=new GraphicsView{Drawable=loaderDraw,WidthRequest=128,HeightRequest=53,VerticalOptions=LayoutOptions.Center,InputTransparent=true};
        Status=new Label{Text="Preparando tu biblioteca…",FontFamily="InstrumentSansMedium",FontSize=14,TextColor=Color.FromArgb(palette.Ink),LineBreakMode=LineBreakMode.TailTruncation,MaxLines=1};
        counter=new Label{FontFamily="InstrumentSans",FontSize=12,TextColor=Color.FromArgb(palette.Muted),Margin=new Thickness(0,2,0,0)};
        var texts=new VerticalStackLayout{Spacing=0,VerticalOptions=LayoutOptions.Center,Children={Status,counter}};
        bar=new HorizontalStackLayout{Spacing=14,HorizontalOptions=LayoutOptions.Center,Margin=new Thickness(0,26,0,0),HeightRequest=56,Children={loader,texts}};
        body.Add(bar);Add(body);
        footer=new Label{Text="CREADO PARA CONTAR HISTORIAS",FontFamily="InstrumentSans",FontSize=10,TextColor=Color.FromArgb(palette.Muted),HorizontalTextAlignment=TextAlignment.Center,VerticalOptions=LayoutOptions.End,Margin=new Thickness(0,0,0,24)};
        Add(footer);
        Status.PropertyChanged+=(_,e)=>{if(e.PropertyName==Label.TextProperty.PropertyName)OnStatus();};
        UpdatePhase(false);
        if(MotionEnabled)
        {
            reveal.RadiusX=0;reveal.RadiusY=0;logo.Opacity=0;logo.Scale=.97;giant.Opacity=0;title.TranslationY=44;
            studio.Opacity=0;tagline.Opacity=0;bar.Opacity=0;footer.Opacity=0;artDraw.Time=0;
        }
        else{artDraw.Time=-1;entranceDone.TrySetResult();}
        Loaded+=(_,_)=>Start();Unloaded+=(_,_)=>Dispose();
    }
    // Las fases salen de los textos reales que publica el arranque.
    void OnStatus()
    {
        var text=Status.Text??"";
        SetPhase(text.StartsWith("Recuperando",StringComparison.Ordinal)?2:text.StartsWith("Preparando",StringComparison.Ordinal)?1:phase);
        if(started&&MotionEnabled&&!disposed){Status.Opacity=0;_=Status.FadeToAsync(1,220,Easing.CubicOut);}
        SemanticProperties.SetDescription(loader,$"{text} {Math.Min(phase,PhaseCount)} de {PhaseCount}");
    }
    internal void SetPhase(int value)
    {
        value=Math.Clamp(value,1,PhaseCount+1);
        if(disposed||value<phase)return;
        phase=value;UpdatePhase(true);
    }
    void UpdatePhase(bool animate)
    {
        var shown=Math.Min(phase,PhaseCount);
        counter.Text=$"{shown} de {PhaseCount}";
        SemanticProperties.SetDescription(loader,$"{Status.Text} {shown} de {PhaseCount}");
        loaderDraw.Phase=phase;loader.Invalidate();
        if(animate&&started&&MotionEnabled)
            new Animation(v=>{loaderDraw.Fill=v;loader.Invalidate();},0,1,Easing.CubicOut).Commit(this,"StudioBrandFill",16,240,Easing.Linear);
        else loaderDraw.Fill=1;
    }
    void Start()
    {
        if(started||disposed)return;started=true;
        if(!MotionEnabled){SetFinal();entranceDone.TrySetResult();return;}
        const double ms=EntranceMs;
        double F(double t)=>t/ms;
        var enter=new Animation();
        enter.Add(0,F(1480)/1.0,new Animation(v=>{artDraw.Time=v*1580;art.Invalidate();},0,1,Easing.Linear));
        enter.Add(F(300),F(1200),new Animation(v=>giant.Opacity=v,0,.05,Easing.CubicOut));
        enter.Add(F(900),F(1400),new Animation(v=>{reveal.RadiusX=reveal.RadiusY=160*v;logo.Opacity=v;logo.Scale=.97+.03*v;},0,1,Easing.CubicOut));
        enter.Add(F(1000),F(1360)>1?1:F(1360),new Animation(v=>title.TranslationY=44*(1-v),0,1,Easing.CubicOut));
        enter.Add(F(1060),F(1300),new Animation(v=>{studio.Opacity=v;studio.TranslationY=6*(1-v);},0,1,Easing.CubicOut));
        enter.Add(F(1120),F(1360),new Animation(v=>{tagline.Opacity=v;tagline.TranslationY=6*(1-v);},0,1,Easing.CubicOut));
        enter.Add(F(1180),F(1420),new Animation(v=>{bar.Opacity=v;bar.TranslationY=6*(1-v);},0,1,Easing.CubicOut));
        enter.Add(F(1240),F(1480),new Animation(v=>footer.Opacity=v,0,1,Easing.CubicOut));
        enter.Commit(this,"StudioBrandEntrance",16,(uint)ms,Easing.Linear,(_,_)=>{SetFinal();entranceDone.TrySetResult();});
        // Infinito gigante: una vuelta cada 150 s en sentido contrario.
        new Animation(v=>giant.Rotation=-360*v).Commit(this,"StudioBrandSpin",250,150000,Easing.Linear,repeat:()=>!disposed&&MotionEnabled);
        // Segmento que recorre el tramo en curso en bucle (1,2 s).
        new Animation(v=>{loaderDraw.Runner=v;loader.Invalidate();}).Commit(this,"StudioBrandRun",16,1200,Easing.Linear,repeat:()=>!disposed&&MotionEnabled);
    }
    void SetFinal(){artDraw.Time=-1;art.Invalidate();reveal.RadiusX=reveal.RadiusY=160;logo.Opacity=1;logo.Scale=1;giant.Opacity=.05;title.TranslationY=0;studio.Opacity=1;studio.TranslationY=0;tagline.Opacity=1;tagline.TranslationY=0;bar.Opacity=1;bar.TranslationY=0;footer.Opacity=1;}
    internal async Task LeaveAsync()
    {
        if(disposed||leaving)return;leaving=true;
        SetPhase(PhaseCount+1);
        // Do not hold the library for a decorative minimum duration.
        if(!disposed&&MotionEnabled)await this.FadeToAsync(0,180,Easing.CubicIn);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        foreach(var name in new[]{"StudioBrandEntrance","StudioBrandSpin","StudioBrandRun","StudioBrandFill"})this.AbortAnimation(name);
        this.CancelAnimations();entranceDone.TrySetResult();
    }
}

// Trazo del infinito muestreado por longitud de arco, para dibujar tramos sin depender de rayas nativas.
internal sealed class InfinityCurve
{
    internal const string BigData="M142,92 C110,34 25,34 25,90 C25,146 110,146 142,92 C174,48 244,48 244,94 C244,140 174,140 142,92";
    internal const string MiniData="M48,20 C38,4 6,4 6,20 C6,36 38,36 48,20 C58,4 90,4 90,20 C90,36 58,36 48,20";
    readonly List<PointF> points=new();readonly List<float> along=new();
    internal float Length=>along[^1];
    internal InfinityCurve(string data)
    {
        var n=Regex.Matches(data,@"-?\d+(\.\d+)?").Select(m=>float.Parse(m.Value,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var cur=new PointF(n[0],n[1]);points.Add(cur);along.Add(0);
        for(var i=2;i+5<n.Length;i+=6)
        {
            var a=new PointF(n[i],n[i+1]);var b=new PointF(n[i+2],n[i+3]);var e=new PointF(n[i+4],n[i+5]);var start=cur;
            for(var s=1;s<=80;s++)
            {
                float t=s/80f,u=1-t;
                var p=new PointF(u*u*u*start.X+3*u*u*t*a.X+3*u*t*t*b.X+t*t*t*e.X,u*u*u*start.Y+3*u*u*t*a.Y+3*u*t*t*b.Y+t*t*t*e.Y);
                var last=points[^1];points.Add(p);along.Add(along[^1]+MathF.Sqrt((p.X-last.X)*(p.X-last.X)+(p.Y-last.Y)*(p.Y-last.Y)));
            }
            cur=e;
        }
    }
    PointF At(float distance)
    {
        var i=along.BinarySearch(distance);if(i>=0)return points[i];
        i=~i;if(i<=0)return points[0];if(i>=points.Count)return points[^1];
        var k=(distance-along[i-1])/Math.Max(.0001f,along[i]-along[i-1]);
        return new PointF(points[i-1].X+(points[i].X-points[i-1].X)*k,points[i-1].Y+(points[i].Y-points[i-1].Y)*k);
    }
    // Tramo entre dos fracciones del recorrido (0 a 1), ya escalado.
    internal PathF Slice(double from,double to,float scale)
    {
        var a=(float)Math.Clamp(from,0,1)*Length;var b=(float)Math.Clamp(to,0,1)*Length;
        var path=new PathF();var first=At(a);path.MoveTo(first.X*scale,first.Y*scale);
        for(var i=0;i<points.Count;i++)if(along[i]>a&&along[i]<b)path.LineTo(points[i].X*scale,points[i].Y*scale);
        var last=At(b);path.LineTo(last.X*scale,last.Y*scale);return path;
    }
}

// Infinito grande (estático, lo gira la vista) o cintas y punto de luz de la entrada, según el tiempo en ms.
internal sealed class InfinityArt:IDrawable
{
    static readonly InfinityCurve Curve=new(InfinityCurve.BigData);
    readonly StudioPalette palette;readonly bool ribbons;
    internal double Time{get;set;}
    internal InfinityArt(StudioPalette palette,bool ribbons){this.palette=palette;this.ribbons=ribbons;}
    static double Ease(double x){x=Math.Clamp(x,0,1);return x<.5?4*x*x*x:1-Math.Pow(-2*x+2,3)/2;}
    public void Draw(ICanvas canvas,RectF rect)
    {
        var scale=rect.Width/284f;var color=Color.FromArgb(palette.Accent);
        canvas.StrokeLineCap=LineCap.Round;canvas.StrokeLineJoin=LineJoin.Round;
        if(!ribbons){canvas.StrokeColor=color;canvas.StrokeSize=2.4f*scale;canvas.DrawPath(Curve.Slice(0,1,scale));return;}
        if(Time<0||Time>1580)return; // Al terminar la entrada solo queda el logo, como en la maqueta.
        // Tres cintas (2, 6 y 14 px de ancho a opacidad 1, .4 y .2); la de 6 px recorre el trazo en sentido contrario.
        foreach(var r in new[]{(w:9.47,o:.2,delay:420.0,span:1.0,reverse:false),(w:4.06,o:.4,delay:310.0,span:.86,reverse:true),(w:1.35,o:1.0,delay:200.0,span:1.0,reverse:false)})
        {
            var u=(Time-r.delay)/1160;if(u<=0||u>=1)continue;
            var e=Ease(u/.63);var alpha=u<=.63?r.o:r.o*(1-(u-.63)/.37);
            canvas.StrokeColor=color.WithAlpha((float)alpha);canvas.StrokeSize=(float)r.w*scale;
            if(r.reverse){var s=1+(.07-1)*e;canvas.DrawPath(Curve.Slice(s,Math.Min(1,s+r.span),scale));}
            else if(e>.002)canvas.DrawPath(Curve.Slice(0,e,scale));
        }
        // Punto que late en el cruce.
        var d=Time/560;
        if(d>0&&d<1)
        {
            var op=d<.3?d/.3:d<.6?1:1-(d-.6)/.4;
            var k=d<.3?.6+.4*(d/.3):d<.6?1+.15*((d-.3)/.3):1.15;
            canvas.FillColor=color.WithAlpha((float)(.2*op));canvas.FillCircle(142*scale,92*scale,(float)(9*k)*scale);
            canvas.FillColor=color.WithAlpha((float)op);canvas.FillCircle(142*scale,92*scale,(float)(3.5*k)*scale);
        }
    }
}

// Infinito pequeño en tramos: pista, tramos completados con el énfasis y segmento que recorre el tramo en curso.
internal sealed class InfinityLoader:IDrawable
{
    static readonly InfinityCurve Curve=new(InfinityCurve.MiniData);
    readonly StudioPalette palette;readonly int count;readonly bool motion;
    internal int Phase{get;set;}=1;
    internal double Fill{get;set;}=1;
    internal double Runner{get;set;}
    internal InfinityLoader(StudioPalette palette,int count,bool motion){this.palette=palette;this.count=count;this.motion=motion;}
    public void Draw(ICanvas canvas,RectF rect)
    {
        var scale=rect.Width/96f;var accent=Color.FromArgb(palette.Accent);
        canvas.StrokeLineCap=LineCap.Round;canvas.StrokeLineJoin=LineJoin.Round;canvas.StrokeSize=3*scale;
        var span=.96/count-.043;
        for(var i=0;i<count;i++)
        {
            var from=.02+i*.96/count;var to=from+span;
            canvas.StrokeColor=Color.FromArgb(palette.Line);canvas.DrawPath(Curve.Slice(from,to,scale));
            var filled=Phase>i+1;
            // El tramo que acaba de completarse se rellena con fundido.
            if(filled||(Phase==i+2&&Fill<1))
            {canvas.StrokeColor=accent.WithAlpha(Phase>i+2||Fill>=1?1f:(float)Fill);canvas.DrawPath(Curve.Slice(from,to,scale));}
            if(Phase!=i+1)continue;
            if(!motion){canvas.StrokeColor=accent.WithAlpha(.55f);canvas.DrawPath(Curve.Slice(from,to,scale));continue;}
            var e=Runner<.5?2*Runner*Runner:1-Math.Pow(-2*Runner+2,2)/2;
            var a=from+(span-.09)*e;var alpha=Runner<.18?Runner/.18:Runner>.82?(1-Runner)/.18:1;
            canvas.StrokeColor=accent.WithAlpha((float)alpha);canvas.DrawPath(Curve.Slice(a,a+.09,scale));
        }
    }
}

public partial class WorkbenchPage
{
    Label? loadingMessage;
    StudioStartupView? startupView;
    void ShowLoadingScreen()
    {
        if(startupView!=null)return;
        StudioStartupView.Palette=StudioThemeService.Palette;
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
