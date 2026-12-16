using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace CheatGuys.Script;

// A finite entrance, a quiet loading loop, and an explicit exit. No document or account work.
internal sealed class StudioStartupView : Grid, IDisposable
{
    readonly Storyboard entrance=new(), ambient=new();
    readonly TaskCompletionSource entranceDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly TaskCompletionSource exitDone=new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly bool motion;
    bool started,disposed,leaving;
    internal TextBlock Status {get;}
    internal Image Logo {get;}
    internal bool IsDisposed=>disposed;
    internal int ActiveStoryboards=>disposed||!started||!motion?0:2;
    internal Task EntranceCompleted=>entranceDone.Task;

    internal StudioStartupView(bool? animate=null)
    {
        motion=animate??UiMotion.Enabled;
        Background=ExteriorUi.Brush("AppBackground");
        ClipToBounds=true;
        AutomationPropertiesName(this,"Inicio de Infinity Script");
        var stage=new StackPanel{Width=400,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        var fit=new Viewbox{Child=stage,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Margin=new Thickness(30,38,30,44)};
        Children.Add(fit);
        var scene=new Grid{Width=360,Height=250,HorizontalAlignment=HorizontalAlignment.Center};
        stage.Children.Add(scene);
        var halo=new Ellipse{Width=350,Height=280,Fill=new RadialGradientBrush(ColorsOf("#655B4098"),ColorsOf("#005B4098")),Opacity=.65,IsHitTestVisible=false,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform()};
        halo.Visibility=Visibility.Collapsed;
        var ring=new Ellipse{Width=290,Height=215,Stroke=ExteriorUi.Brush("#65566E93"),StrokeThickness=1,Opacity=.34,IsHitTestVisible=false};
        ring.Visibility=Visibility.Collapsed;
        var outer=new Ellipse{Width=340,Height=250,Stroke=ExteriorUi.Brush("#3B4F4569"),StrokeThickness=1,Opacity=.28,IsHitTestVisible=false};
        outer.Visibility=Visibility.Collapsed;
        var trace=new System.Windows.Shapes.Path{Data=Geometry.Parse("M142,80 C110,25 24,25 24,80 C24,135 110,135 142,80 C174,25 260,25 260,80 C260,135 174,135 142,80"),Stroke=ExteriorUi.Brush("#BBA5ED"),StrokeThickness=2,StrokeDashArray=new DoubleCollection{400,400},Width=284,Height=160,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Opacity=0};
        scene.Children.Add(trace);
        Logo=new Image{Source=new BitmapImage(new Uri("pack://application:,,,/Assets/infinity-logo.png")),Width=284,Height=160,Stretch=Stretch.Uniform,RenderTransformOrigin=new Point(.5,.5),RenderTransform=new ScaleTransform(1,1)};
        RenderOptions.SetBitmapScalingMode(Logo,BitmapScalingMode.HighQuality);
        AutomationPropertiesName(Logo,"Logo de Infinity Brothers Studios");
        scene.Children.Add(Logo);
        var reveal=new RectangleGeometry(new Rect(0,0,284,160));
        Logo.Clip=reveal;
        var title=new TextBlock{Text="Infinity Script",FontFamily=StudioAppearance.Font,FontSize=35,FontWeight=FontWeights.Bold,Foreground=ExteriorUi.Brush("Ink"),TextAlignment=TextAlignment.Center,RenderTransform=new TranslateTransform()};
        stage.Children.Add(title);
        var studio=new TextBlock{Text="INFINITY BROTHERS STUDIOS",FontFamily=StudioAppearance.Font,FontSize=10,FontWeight=FontWeights.SemiBold,Foreground=ExteriorUi.Brush("#AB9CC9"),TextAlignment=TextAlignment.Center,Margin=new Thickness(0,10,0,0)};
        stage.Children.Add(studio);
        var tagline=new TextBlock{Text="Un espacio para tus historias.",FontFamily=StudioAppearance.Font,FontSize=15,Foreground=ExteriorUi.Brush("Muted"),TextAlignment=TextAlignment.Center,Margin=new Thickness(0,20,0,0),RenderTransform=new TranslateTransform()};
        stage.Children.Add(tagline);
        var track=new Grid{Width=200,Height=2,Margin=new Thickness(0,27,0,15),ClipToBounds=true};
        track.Children.Add(new Border{Background=ExteriorUi.Brush("#37374F"),CornerRadius=new CornerRadius(1)});
        var light=new Border{Width=80,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(1),Background=new LinearGradientBrush(ColorsOf("#00D1BAFF"),ColorsOf("#FFD1BAFF"),0),RenderTransform=new TranslateTransform()};
        track.Children.Add(light);stage.Children.Add(track);
        Status=new TextBlock{Text="Preparando tu espacio de escritura…",FontFamily=StudioAppearance.Font,FontSize=12,Foreground=ExteriorUi.Brush("Muted"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap};
        System.Windows.Automation.AutomationProperties.SetLiveSetting(Status,System.Windows.Automation.AutomationLiveSetting.Polite);
        stage.Children.Add(Status);
        var footer=new TextBlock{Text="CREADO PARA CONTAR HISTORIAS",FontFamily=StudioAppearance.Font,FontSize=9,Foreground=ExteriorUi.Brush("#78849D"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,20)};
        Children.Add(footer);
        if(motion)
        {
            trace.Opacity=1;trace.StrokeDashOffset=400;reveal.Rect=new Rect(0,0,0,160);
            Logo.Opacity=0;((ScaleTransform)Logo.RenderTransform).ScaleX=.96;((ScaleTransform)Logo.RenderTransform).ScaleY=.96;
            title.Opacity=0;tagline.Opacity=0;studio.Opacity=0;track.Opacity=0;Status.Opacity=0;halo.Opacity=0;ring.Opacity=0;outer.Opacity=0;
            var wipe=new RectAnimation(new Rect(0,0,0,160),new Rect(0,0,284,160),TimeSpan.FromMilliseconds(380)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
            wipe.BeginTime=TimeSpan.FromMilliseconds(80);
            Storyboard.SetTarget(wipe,Logo);Storyboard.SetTargetProperty(wipe,new PropertyPath("(0).(1)",UIElement.ClipProperty,RectangleGeometry.RectProperty));entrance.Children.Add(wipe);
            Add(entrance,trace,OpacityProperty,1,0,380,480);
            Add(entrance,trace,System.Windows.Shapes.Shape.StrokeDashOffsetProperty,400,0,640);
            Add(entrance,Logo,OpacityProperty,.25,1,520,40);
            Add(entrance,Logo.RenderTransform,ScaleTransform.ScaleXProperty,.96,1,480,40);
            Add(entrance,Logo.RenderTransform,ScaleTransform.ScaleYProperty,.96,1,480,40);
            Add(entrance,halo,OpacityProperty,0,.65,1000);
            Add(entrance,ring,OpacityProperty,0,.34,900,80);
            Add(entrance,outer,OpacityProperty,0,.28,1000,80);
            Add(entrance,title,OpacityProperty,0,1,240,140);
            Add(entrance,title.RenderTransform,TranslateTransform.YProperty,6,0,300,140);
            Add(entrance,studio,OpacityProperty,0,1,220,220);
            Add(entrance,tagline,OpacityProperty,0,1,220,260);
            Add(entrance,tagline.RenderTransform,TranslateTransform.YProperty,4,0,220,260);
            Add(entrance,track,OpacityProperty,0,1,180,300);
            Add(entrance,Status,OpacityProperty,0,1,180,320);
            entrance.Completed+=(_,_)=>entranceDone.TrySetResult();
            Add(ambient,halo.RenderTransform,ScaleTransform.ScaleXProperty,.96,1.04,1900,0,true);
            Add(ambient,halo.RenderTransform,ScaleTransform.ScaleYProperty,.96,1.04,1900,0,true);
            var sweep=new DoubleAnimation(-85,210,TimeSpan.FromMilliseconds(1700)){RepeatBehavior=RepeatBehavior.Forever};
            Storyboard.SetTarget(sweep,light.RenderTransform);Storyboard.SetTargetProperty(sweep,new PropertyPath(TranslateTransform.XProperty));ambient.Children.Add(sweep);
        }
        else entranceDone.TrySetResult();
        Loaded+=(_,_)=>Start();
        Unloaded+=(_,_)=>Dispose();
    }

    static Color ColorsOf(string color)=>(Color)ColorConverter.ConvertFromString(color);
    static void AutomationPropertiesName(DependencyObject view,string text)=>System.Windows.Automation.AutomationProperties.SetName(view,text);
    static void Add(Storyboard board,DependencyObject target,DependencyProperty property,double from,double to,int milliseconds,int delay=0,bool loop=false)
    {
        var animation=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){BeginTime=TimeSpan.FromMilliseconds(delay),EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
        if(loop){animation.AutoReverse=true;animation.RepeatBehavior=RepeatBehavior.Forever;}
        Storyboard.SetTarget(animation,target);Storyboard.SetTargetProperty(animation,new PropertyPath(property));board.Children.Add(animation);
    }
    void Start()
    {
        if(started||disposed)return;started=true;
        if(!motion)return;
        entrance.Begin(this,true);ambient.Begin(this,true);
    }
    internal async Task LeaveAsync()
    {
        if(leaving||disposed)return;leaving=true;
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
        BeginAnimation(OpacityProperty,null);
        entranceDone.TrySetResult();exitDone.TrySetResult();
    }
}

