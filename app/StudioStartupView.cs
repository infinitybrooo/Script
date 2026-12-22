using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

// Pantalla de inicio «Cinta infinita» (maqueta aprobada, opción B). Entrada finita (~1,5 s), barra por fases y salida explícita.
// No toca documentos ni cuentas y no impone espera mínima.
internal sealed class StudioStartupView : Grid, IDisposable
{
    // Único punto donde luego se inyectará la preferencia de tema y énfasis del usuario.
    internal static StudioPalette Palette{get;set;}=StudioTheme.Resolve(StudioThemeMode.Dark,StudioAccent.Lavender);

    const string BigData="M142,92 C110,34 25,34 25,90 C25,146 110,146 142,92 C174,48 244,48 244,94 C244,140 174,140 142,92";
    const string MiniData="M48,20 C38,4 6,4 6,20 C6,36 38,36 48,20 C58,4 90,4 90,20 C90,36 58,36 48,20";
    const int PhaseCount=3;
    static readonly double[] PhaseStart={.02,.353,.687};
    const double PhaseLength=.29;

    readonly Storyboard entrance=new(), ambient=new();
    readonly TaskCompletionSource entranceDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly TaskCompletionSource exitDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly bool motion;
    readonly StudioPalette palette=Palette;
    readonly double miniLength,miniThickness=3;
    readonly System.Windows.Shapes.Path[] fills=new System.Windows.Shapes.Path[PhaseCount],runners=new System.Windows.Shapes.Path[PhaseCount];
    readonly TextBlock counter;
    readonly FrameworkElement bar;
    int phase=1;
    bool started,disposed,leaving;
    internal TextBlock Status {get;}
    internal Image Logo {get;}
    internal string Progress=>counter.Text;
    internal bool IsDisposed=>disposed;
    internal int ActiveStoryboards=>disposed||!started||!motion?0:2;
    internal Task EntranceCompleted=>entranceDone.Task;

    internal StudioStartupView(bool? animate=null)
    {
        motion=animate??UiMotion.Enabled;
        Background=ExteriorUi.Brush(palette.Background);
        ClipToBounds=true;
        AutomationPropertiesName(this,"Inicio de Infinity Script");
        var bigLength=Curve.Length(BigData);
        miniLength=Curve.Length(MiniData);

        // Infinito gigante y tenue, girando muy despacio detrás.
        var bigCanvas=new Canvas{Width=284,Height=160};
        var rotate=new RotateTransform(0,142,92);
        bigCanvas.Children.Add(Stroke(BigData,2.4,palette.Accent,rotate));
        var giant=new Viewbox{Child=bigCanvas,Stretch=Stretch.Uniform,MaxWidth=994,MaxHeight=560,Margin=new Thickness(0,0,0,70),Opacity=.05,IsHitTestVisible=false};
        Children.Add(giant);

        var stage=new StackPanel{Width=480,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        var fit=new Viewbox{Child=stage,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(30,38,30,44)};
        Children.Add(fit);

        var scene=new Grid{Width=420,Height=236.6,HorizontalAlignment=HorizontalAlignment.Center};
        var logoHost=new Grid();
        var reveal=new EllipseGeometry(new Point(210,136),270,270);
        logoHost.Clip=reveal;
        Logo=new Image{Source=new BitmapImage(new Uri("pack://application:,,,/Assets/infinity-logo.png")),Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.575),RenderTransform=new ScaleTransform(1,1)};
        Logo.Clip=new RectangleGeometry(new Rect(0,0,420,236.6));
        RenderOptions.SetBitmapScalingMode(Logo,BitmapScalingMode.HighQuality);
        AutomationPropertiesName(Logo,"Logo de Infinity Brothers Studios");
        logoHost.Children.Add(Logo);
        scene.Children.Add(logoHost);

        // Punto de luz y tres cintas (2, 6 y 14 px a opacidad 1, .4 y .2) sobre el trazo del logo.
        var art=new Canvas{Width=284,Height=160,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,LayoutTransform=new ScaleTransform(420.0/284,420.0/284),IsHitTestVisible=false};
        var ribbons=new List<(System.Windows.Shapes.Path path,double w,double o,int delay,double d0,double d1)>();
        foreach(var r in new[]{(w:9.47,o:.2,delay:420,dash:1.0,d0:1.0,d1:0.0),(w:4.06,o:.4,delay:310,dash:.86,d0:-1.0,d1:-.07),(w:1.35,o:1.0,delay:200,dash:1.0,d0:1.0,d1:0.0)})
        {
            var p=Stroke(BigData,r.w,palette.Accent,null);
            p.StrokeDashArray=new DoubleCollection{r.dash*bigLength/r.w,3*bigLength/r.w};p.StrokeDashOffset=r.d1*bigLength/r.w;p.Opacity=0;
            art.Children.Add(p);ribbons.Add((p,r.w,r.o,r.delay,r.d0,r.d1));
        }
        var dot=new Canvas{Width=18,Height=18,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,1),Opacity=0};
        Canvas.SetLeft(dot,133);Canvas.SetTop(dot,83);
        dot.Children.Add(new Ellipse{Width=18,Height=18,Fill=ExteriorUi.Brush(palette.Accent),Opacity=.2});
        var core=new Ellipse{Width=7,Height=7,Fill=ExteriorUi.Brush(palette.Accent)};Canvas.SetLeft(core,5.5);Canvas.SetTop(core,5.5);dot.Children.Add(core);
        art.Children.Add(dot);
        scene.Children.Add(art);
        stage.Children.Add(scene);

        var titleHost=new Border{Height=64,Margin=new Thickness(0,14,0,0),ClipToBounds=true};
        var title=new TextBlock{Text="Infinity Script",FontFamily=StudioAppearance.Font,FontSize=52,FontWeight=FontWeights.Bold,Foreground=ExteriorUi.Brush(palette.Ink),TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center,RenderTransform=new TranslateTransform()};
        titleHost.Child=title;stage.Children.Add(titleHost);
        var studio=new TextBlock{Text="INFINITY BROTHERS STUDIOS",FontFamily=StudioAppearance.Font,FontSize=11,FontWeight=FontWeights.SemiBold,Foreground=ExteriorUi.Brush(palette.Accent),TextAlignment=TextAlignment.Center,Margin=new Thickness(0,6,0,0),RenderTransform=new TranslateTransform()};
        stage.Children.Add(studio);
        var tagline=new TextBlock{Text="Un espacio para tus historias.",FontFamily=StudioAppearance.Font,FontSize=16,Foreground=ExteriorUi.Brush(palette.Muted),TextAlignment=TextAlignment.Center,Margin=new Thickness(0,14,0,0),RenderTransform=new TranslateTransform()};
        stage.Children.Add(tagline);

        // Barra por fases: un infinito pequeño en tres tramos.
        var mini=new Canvas{Width=96,Height=40};
        for(var i=0;i<PhaseCount;i++)
        {
            var track=Stroke(MiniData,miniThickness,palette.Line,null);Dash(track,PhaseLength,PhaseStart[i]);mini.Children.Add(track);
            fills[i]=Stroke(MiniData,miniThickness,palette.Accent,null);Dash(fills[i],PhaseLength,PhaseStart[i]);fills[i].Opacity=0;mini.Children.Add(fills[i]);
        }
        for(var i=0;i<PhaseCount;i++){runners[i]=Stroke(MiniData,miniThickness,palette.Accent,null);Dash(runners[i],.09,PhaseStart[i]);runners[i].Opacity=0;runners[i].Visibility=Visibility.Collapsed;mini.Children.Add(runners[i]);}
        var barGrid=new Grid{Width=420,Height=56,Margin=new Thickness(0,30,0,0)};
        barGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        barGrid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        barGrid.Children.Add(new Viewbox{Child=mini,Width=128,Height=53,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center});
        var texts=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(16,0,0,0)};Grid.SetColumn(texts,1);
        Status=new TextBlock{Text="Preparando tu espacio de escritura…",FontFamily=StudioAppearance.Font,FontSize=14,FontWeight=FontWeights.Medium,Foreground=ExteriorUi.Brush(palette.Ink),TextWrapping=TextWrapping.NoWrap,TextTrimming=TextTrimming.CharacterEllipsis,Height=20};
        System.Windows.Automation.AutomationProperties.SetLiveSetting(Status,System.Windows.Automation.AutomationLiveSetting.Polite);
        counter=new TextBlock{FontFamily=StudioAppearance.Font,FontSize=12,Foreground=ExteriorUi.Brush(palette.Muted),Margin=new Thickness(0,2,0,0)};
        texts.Children.Add(Status);texts.Children.Add(counter);barGrid.Children.Add(texts);
        bar=barGrid;AutomationPropertiesName(bar,"Preparando Infinity Script");
        stage.Children.Add(bar);

        var footer=new TextBlock{Text="CREADO PARA CONTAR HISTORIAS",FontFamily=StudioAppearance.Font,FontSize=10,Foreground=ExteriorUi.Brush(palette.Muted),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,28)};
        Children.Add(footer);
        UpdatePhase(false);
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock)).AddValueChanged(Status,OnStatusText);

        if(motion)
        {
            reveal.RadiusX=0;reveal.RadiusY=0;
            Logo.Opacity=0;((ScaleTransform)Logo.RenderTransform).ScaleX=.97;((ScaleTransform)Logo.RenderTransform).ScaleY=.97;
            giant.Opacity=0;((TranslateTransform)title.RenderTransform).Y=64;
            studio.Opacity=0;tagline.Opacity=0;bar.Opacity=0;footer.Opacity=0;
            // Punto que late.
            Keys(entrance,dot,OpacityProperty,560,(0,0),(.3,1),(.6,1),(1,0));
            Keys(entrance,dot.RenderTransform,ScaleTransform.ScaleXProperty,560,(0,.6),(.3,1),(.6,1.15),(1,1.15));
            Keys(entrance,dot.RenderTransform,ScaleTransform.ScaleYProperty,560,(0,.6),(.3,1),(.6,1.15),(1,1.15));
            // Tres cintas con desfase; la de 6 px va en sentido contrario.
            foreach(var (path,w,o,delay,d0,d1) in ribbons)
            {
                var spline=new DoubleAnimationUsingKeyFrames{BeginTime=TimeSpan.FromMilliseconds(delay),Duration=TimeSpan.FromMilliseconds(1160*.63)};
                spline.KeyFrames.Add(new DiscreteDoubleKeyFrame(d0*bigLength/w,KeyTime.FromPercent(0)));
                spline.KeyFrames.Add(new SplineDoubleKeyFrame(d1*bigLength/w,KeyTime.FromPercent(1),new KeySpline(.45,0,.25,1)));
                Storyboard.SetTarget(spline,path);Storyboard.SetTargetProperty(spline,new PropertyPath(Shape.StrokeDashOffsetProperty));entrance.Children.Add(spline);
                var fade=new DoubleAnimationUsingKeyFrames{BeginTime=TimeSpan.FromMilliseconds(delay),Duration=TimeSpan.FromMilliseconds(1160)};
                fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(o,KeyTime.FromPercent(0)));
                fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(o,KeyTime.FromPercent(.63)));
                fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromPercent(1)));
                Storyboard.SetTarget(fade,path);Storyboard.SetTargetProperty(fade,new PropertyPath(OpacityProperty));entrance.Children.Add(fade);
            }
            Add(entrance,giant,OpacityProperty,0,.05,900,300);
            // Revelado del logo con máscara circular desde el cruce.
            Add(entrance,reveal,EllipseGeometry.RadiusXProperty,0,270,500,900);
            Add(entrance,reveal,EllipseGeometry.RadiusYProperty,0,270,500,900);
            Add(entrance,Logo,OpacityProperty,0,1,500,900);
            Add(entrance,Logo.RenderTransform,ScaleTransform.ScaleXProperty,.97,1,500,900);
            Add(entrance,Logo.RenderTransform,ScaleTransform.ScaleYProperty,.97,1,500,900);
            // Título y textos en cascada.
            Add(entrance,title.RenderTransform,TranslateTransform.YProperty,64,0,360,1000);
            Add(entrance,studio,OpacityProperty,0,1,240,1060);Add(entrance,studio.RenderTransform,TranslateTransform.YProperty,6,0,240,1060);
            Add(entrance,tagline,OpacityProperty,0,1,240,1120);Add(entrance,tagline.RenderTransform,TranslateTransform.YProperty,6,0,240,1120);
            Add(entrance,bar,OpacityProperty,0,1,240,1180);
            Add(entrance,footer,OpacityProperty,0,1,240,1240);
            entrance.Completed+=(_,_)=>entranceDone.TrySetResult();
            var spin=new DoubleAnimation(0,-360,TimeSpan.FromSeconds(150)){RepeatBehavior=RepeatBehavior.Forever};
            direct.Add((rotate,RotateTransform.AngleProperty,spin));
        }
        else entranceDone.TrySetResult();
        Loaded+=(_,_)=>Start();
        Unloaded+=(_,_)=>Dispose();
    }

    static void AutomationPropertiesName(DependencyObject view,string text)=>System.Windows.Automation.AutomationProperties.SetName(view,text);
    static System.Windows.Shapes.Path Stroke(string data,double thickness,string color,Transform? transform)=>new()
    {
        Data=Geometry.Parse(data),Stroke=ExteriorUi.Brush(color),StrokeThickness=thickness,StrokeLineJoin=PenLineJoin.Round,
        StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeDashCap=PenLineCap.Round,RenderTransform=transform??Transform.Identity
    };
    // Las rayas de WPF se miden en grosores de trazo; la longitud se expresa como fracción del recorrido.
    void Dash(System.Windows.Shapes.Path path,double length,double start)
    {
        path.StrokeDashArray=new DoubleCollection{length*miniLength/miniThickness,3*miniLength/miniThickness};
        path.StrokeDashOffset=-start*miniLength/miniThickness;
    }
    // Las transformaciones y geometrías sin nombre no se animan bien desde un Storyboard: se animan directamente.
    readonly List<(Animatable target,DependencyProperty property,AnimationTimeline animation)> direct=new();
    void Add(Storyboard board,DependencyObject target,DependencyProperty property,double from,double to,int milliseconds,int delay=0)
    {
        var animation=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
        Attach(board,target,property,animation);
    }
    void Attach(Storyboard board,DependencyObject target,DependencyProperty property,AnimationTimeline animation)
    {
        if(target is Animatable animatable){direct.Add((animatable,property,animation));return;}
        Storyboard.SetTarget(animation,target);Storyboard.SetTargetProperty(animation,new PropertyPath(property));board.Children.Add(animation);
    }
    void Keys(Storyboard board,DependencyObject target,DependencyProperty property,int milliseconds,params (double at,double value)[] frames)
    {
        var animation=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(milliseconds)};
        foreach(var (at,value) in frames)animation.KeyFrames.Add(new SplineDoubleKeyFrame(value,KeyTime.FromPercent(at),new KeySpline(.33,1,.68,1)));
        Attach(board,target,property,animation);
    }

    // Fase real del arranque: 1 preparando, 2 cuenta, 3 biblioteca y borradores, 4 todo listo.
    internal void SetStatus(string text){if(!disposed)Status.Text=text;}
    // La fase sigue siempre al texto de Status, se asigne desde donde se asigne.
    void OnStatusText(object? sender,EventArgs e)
    {
        if(disposed)return;
        var text=Status.Text??"";
        SetPhase(text.StartsWith("Recuperando",StringComparison.Ordinal)?2:text.StartsWith("Abriendo",StringComparison.Ordinal)?3:phase);
        if(motion&&started)Status.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(220)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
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
        System.Windows.Automation.AutomationProperties.SetHelpText(bar,$"{Status.Text} {shown} de {PhaseCount}");
        for(var i=0;i<PhaseCount;i++)
        {
            var filled=phase>i+1;
            if(animate&&motion&&started)fills[i].BeginAnimation(OpacityProperty,new DoubleAnimation(filled?1:0,TimeSpan.FromMilliseconds(240)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
            else fills[i].Opacity=filled?1:0;
            var running=phase==i+1;
            var run=runners[i];
            run.Visibility=running?Visibility.Visible:Visibility.Collapsed;
            run.BeginAnimation(OpacityProperty,null);run.BeginAnimation(Shape.StrokeDashOffsetProperty,null);
            if(!running)continue;
            if(motion&&started)StartRunner(run,i);
            else if(!motion){Dash(run,PhaseLength,PhaseStart[i]);run.Opacity=.55;}
        }
    }
    // Segmento que recorre el tramo en curso en bucle (1,2 s).
    void StartRunner(System.Windows.Shapes.Path run,int index)
    {
        var from=-PhaseStart[index]*miniLength/miniThickness;var to=-(PhaseStart[index]+.2)*miniLength/miniThickness;
        var move=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(1200)){RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}};
        var fade=new DoubleAnimationUsingKeyFrames{Duration=TimeSpan.FromMilliseconds(1200),RepeatBehavior=RepeatBehavior.Forever};
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromPercent(0)));fade.KeyFrames.Add(new LinearDoubleKeyFrame(1,KeyTime.FromPercent(.18)));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(1,KeyTime.FromPercent(.82)));fade.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromPercent(1)));
        run.BeginAnimation(Shape.StrokeDashOffsetProperty,move);run.BeginAnimation(OpacityProperty,fade);
    }
    void Start()
    {
        if(started||disposed)return;started=true;
        if(!motion)return;
        entrance.Begin(this,true);ambient.Begin(this,true);
        foreach(var (target,property,animation) in direct)target.BeginAnimation(property,animation);
        UpdatePhase(false);
    }
    internal async Task LeaveAsync()
    {
        if(leaving||disposed)return;leaving=true;
        SetPhase(PhaseCount+1);
        if(!motion||!IsVisible)return;
        // The real startup may finish during the entrance; never impose a minimum wait.
        if(disposed||!IsVisible)return;
        var fade=new DoubleAnimation(Opacity,0,TimeSpan.FromMilliseconds(180)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseIn}};
        fade.Completed+=(_,_)=>exitDone.TrySetResult();BeginAnimation(OpacityProperty,fade);
        await exitDone.Task;
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        if(motion&&started){entrance.Remove(this);ambient.Remove(this);}
        foreach(var (target,property,_) in direct)target.BeginAnimation(property,null);
        foreach(var path in fills.Concat(runners)){path.BeginAnimation(OpacityProperty,null);path.BeginAnimation(Shape.StrokeDashOffsetProperty,null);}
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock)).RemoveValueChanged(Status,OnStatusText);
        Status.BeginAnimation(OpacityProperty,null);
        BeginAnimation(OpacityProperty,null);
        entranceDone.TrySetResult();exitDone.TrySetResult();
    }

    // Longitud aproximada de un trazado de curvas cúbicas (para expresar rayas como fracción del recorrido).
    static class Curve
    {
        internal static double Length(string data)
        {
            var n=Regex.Matches(data,@"-?\d+(\.\d+)?").Select(m=>double.Parse(m.Value,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var cur=new Point(n[0],n[1]);var total=0.0;
            for(var i=2;i+5<n.Length;i+=6)
            {
                var a=new Point(n[i],n[i+1]);var b=new Point(n[i+2],n[i+3]);var e=new Point(n[i+4],n[i+5]);var last=cur;
                for(var s=1;s<=200;s++)
                {
                    var t=s/200.0;var u=1-t;
                    var p=new Point(u*u*u*cur.X+3*u*u*t*a.X+3*u*t*t*b.X+t*t*t*e.X,u*u*u*cur.Y+3*u*u*t*a.Y+3*u*t*t*b.Y+t*t*t*e.Y);
                    total+=(p-last).Length;last=p;
                }
                cur=e;
            }
            return total;
        }
    }
}
