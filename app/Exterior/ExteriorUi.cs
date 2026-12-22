using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;

// Exterior views only. Never merge these resources into Application.Resources.
internal static class ExteriorUi
{
    static readonly Dictionary<string,string> Colors=new(){["AppBackground"]=StudioVisualTokens.Background,["Panel"]=StudioVisualTokens.Surface,["Input"]=StudioVisualTokens.Raised,["Ink"]=StudioVisualTokens.Ink,["Muted"]=StudioVisualTokens.Muted,["Accent"]=StudioVisualTokens.Accent,["Line"]=StudioVisualTokens.Line,["ControlBorder"]="#696370",["Selected"]=StudioVisualTokens.Selected};
    // Trae al frente la ventana que espera al navegador; si ya se cerró, la principal. Indica si la ventana sigue abierta.
    internal static bool BringToFront(Window window,bool closed)
    {
        var target=closed?Application.Current?.MainWindow:window;if(target==null)return false;
        if(target.WindowState==WindowState.Minimized)target.WindowState=WindowState.Normal;target.Activate();return !closed;
    }
    // Palette keys return a live brush that StudioThemeService updates in place; anything else is a fixed color.
    internal static Brush Brush(string key)=>Array.IndexOf(StudioThemeService.Keys,key)>=0&&Application.Current?.Resources[key] is SolidColorBrush?StudioThemeService.Held(key):
        new SolidColorBrush((Color)ColorConverter.ConvertFromString(Colors.GetValueOrDefault(key,key)));
    // W-12: a window asked for more than the work area offers shrinks to fit; its content scrolls instead of leaving actions off screen.
    internal static void Fit(Window window){
        var area=SystemParameters.WorkArea;
        if(window.Height>area.Height-24){window.Height=Math.Max(300,area.Height-24);if(window.MinHeight>window.Height)window.MinHeight=window.Height;}
        if(window.Width>area.Width-24){window.Width=Math.Max(360,area.Width-24);if(window.MinWidth>window.Width)window.MinWidth=window.Width;}
    }
    internal static void Apply(FrameworkElement view){if(view is Window fitted)Fit(fitted);if(view is Control c){c.Background=Brush("AppBackground");c.Foreground=Brush("Ink");c.FontFamily=StudioAppearance.Font;c.FontSize=15;}if(view is UserControl)UiMotion.Attach(view); }
    internal static TextBlock Text(string value,int size=15,bool muted=false)=>new(){Text=value,FontSize=size,FontFamily=StudioAppearance.Font,FontWeight=size>=26?FontWeights.Bold:size>=16?FontWeights.SemiBold:FontWeights.Normal,Foreground=Brush(muted?"Muted":"Ink"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)};
    internal static void Label(Panel parent,string value,int size=15,bool muted=false)=>parent.Children.Add(Text(value,size,muted));
    internal static UIElement Icon(Symbol symbol,int size=20)=>new Wpf.Ui.Controls.SymbolIcon{Symbol=symbol,FontSize=size,Foreground=Brush("Accent"),VerticalAlignment=VerticalAlignment.Center};
    internal static UIElement ProductionIcon(int size=28)=>new Viewbox{Width=size,Height=size,Child=new Wpf.Ui.Controls.SymbolIcon{Symbol=Symbol.MoviesAndTv24,FontSize=size,Foreground=Brush("Accent")}};
    internal static Image Brand(int size=36)=>new(){Source=new BitmapImage(new Uri("pack://application:,,,/Assets/infinity-mark.png")),Width=size,Height=size,Stretch=Stretch.Uniform};
    internal static Border Card(UIElement content)=>new(){Child=content,Background=StudioAppearance.Surface(),BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(22),Margin=new Thickness(0,0,0,18)};
    internal static Button Button(string title,Symbol symbol,Action action,bool primary=false)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};var icon=Icon(symbol,19);((Wpf.Ui.Controls.SymbolIcon)icon).Foreground=Brush(primary?"OnAccent":"Accent");row.Children.Add(icon);if(title.Length>0)row.Children.Add(new TextBlock{Text=title,Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
        var b=new Button{Content=row,Style=StudioAppearance.ButtonStyle(primary),MinHeight=42,Padding=new Thickness(title.Length>0?14:10,10,14,10),Margin=new Thickness(0,0,8,6),HorizontalContentAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(b,title);b.Click+=(_,_)=>{try{action();}catch(Exception ex){StudioDialog.Show(Window.GetWindow(b),ex.Message,"No se completó la operación");}};return b;
    }
    internal static TextBox Search(string label){var field=new TextBox{ToolTip=label,Background=Brush("AppBackground"),Foreground=Brush("Ink"),BorderBrush=Brush("ControlBorder"),BorderThickness=new Thickness(1),Padding=new Thickness(10,8,10,8),MinHeight=36,VerticalContentAlignment=VerticalAlignment.Center};field.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type TextBox}'><Border x:Name='Frame' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='8'><Grid><ScrollViewer x:Name='PART_ContentHost' Margin='0'/><TextBlock x:Name='Hint' Text='{TemplateBinding ToolTip}' Foreground='{DynamicResource Muted}' Margin='10,0' VerticalAlignment='Center' IsHitTestVisible='False' Visibility='Collapsed'/></Grid></Border><ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='Hint' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='{DynamicResource Accent}'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");AutomationProperties.SetName(field,label);return field;}
    internal static Style RadioStyle()=>StudioUi.RadioStyle();
    internal static string Sync(CatalogDocument d)=>File.Exists(d.Location+".conflict")?"Versiones por revisar":File.Exists(d.Location+".pending")?"Guardado local · pendiente":File.Exists(d.Location+".api.json")?"Copia de Drive":"En este equipo";
}
internal sealed class ExteriorLibraryState
{
    internal Guid? Project;
    internal string Tab="Guiones",Search="",ProjectSearch="";
    internal int? Season;
    internal Guid? LastProject;
    internal bool WithoutSeason, AllProjects;
    internal string Stage="Todas";
    internal ScriptCategory? Category;
    internal Guid? SelectedDocument;
}
