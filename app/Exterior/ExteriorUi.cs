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
    static readonly Dictionary<string,string> Colors=new(){["AppBackground"]="#141519",["Panel"]="#1C1E24",["Input"]="#252831",["Ink"]="#F1F0F5",["Muted"]="#B6B8C6",["Accent"]="#C2ACFF",["Line"]="#3C3F4D",["ControlBorder"]="#737787",["Selected"]="#332B47"};
    internal static Brush Brush(string key)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(Colors.GetValueOrDefault(key,key)));
    internal static void Apply(FrameworkElement view){if(view is Control c){c.Background=Brush("AppBackground");c.Foreground=Brush("Ink");c.FontFamily=new FontFamily("Segoe UI");c.FontSize=14;}if(view is UserControl)UiMotion.Attach(view); }
    internal static TextBlock Text(string value,int size=14,bool muted=false)=>new(){Text=value,FontSize=size,FontWeight=size>=17?FontWeights.SemiBold:FontWeights.Normal,Foreground=Brush(muted?"Muted":"Ink"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,6)};
    internal static void Label(Panel parent,string value,int size=14,bool muted=false)=>parent.Children.Add(Text(value,size,muted));
    internal static UIElement Icon(Symbol symbol,int size=20)=>new Wpf.Ui.Controls.SymbolIcon{Symbol=symbol,FontSize=size,Foreground=Brush("Accent"),VerticalAlignment=VerticalAlignment.Center};
    internal static UIElement ProductionIcon(int size=28)=>new Viewbox{Width=size,Height=size,Child=new System.Windows.Shapes.Path{Data=Geometry.Parse("M3 10h18v10H3ZM3 6l17-4 1 5-17 4Z M8 5l4 4m3-6 4 4"),Stroke=Brush("Accent"),StrokeThickness=1.8,StrokeLineJoin=PenLineJoin.Round,Width=24,Height=24,Stretch=Stretch.Uniform}};
    internal static Image Brand(int size=36)=>new(){Source=new BitmapImage(new Uri("pack://application:,,,/Assets/infinity-mark.png")),Width=size,Height=size,Stretch=Stretch.Uniform};
    internal static Border Card(UIElement content)=>new(){Child=content,Background=Brush("Panel"),BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(18),Margin=new Thickness(0,0,0,14)};
    internal static Button Button(string title,Symbol symbol,Action action,bool primary=false)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};var icon=Icon(symbol,18);if(primary)((Wpf.Ui.Controls.SymbolIcon)icon).Foreground=Brush("#211334");row.Children.Add(icon);row.Children.Add(new TextBlock{Text=title,Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});
        var b=new Button{Content=row,Style=(Style)Application.Current.FindResource("QuietButton"),Foreground=Brush(primary?"#211334":"Ink"),Background=Brush(primary?"Accent":"#00000000"),MinHeight=36,Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,0,6,4),HorizontalContentAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(b,title);b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(Window.GetWindow(b),ex.Message,"No se completó la operación");}};return b;
    }
    internal static TextBox Search(string label){var field=new TextBox{ToolTip=label,Background=Brush("AppBackground"),Foreground=Brush("Ink"),BorderBrush=Brush("ControlBorder"),BorderThickness=new Thickness(1),Padding=new Thickness(10,8,10,8),MinHeight=36,VerticalContentAlignment=VerticalAlignment.Center};field.Template=(ControlTemplate)XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='{x:Type TextBox}'><Border x:Name='Frame' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='{TemplateBinding BorderThickness}' CornerRadius='7'><Grid><ScrollViewer x:Name='PART_ContentHost' Margin='0'/><TextBlock x:Name='Hint' Text='{TemplateBinding ToolTip}' Foreground='#B6B8C6' Margin='10,0' VerticalAlignment='Center' IsHitTestVisible='False' Visibility='Collapsed'/></Grid></Border><ControlTemplate.Triggers><Trigger Property='Text' Value=''><Setter TargetName='Hint' Property='Visibility' Value='Visible'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Frame' Property='BorderBrush' Value='#C2ACFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");AutomationProperties.SetName(field,label);return field;}
    internal static Style RadioStyle()=>StudioUi.RadioStyle();
    internal static string Sync(CatalogDocument d)=>File.Exists(d.Location+".conflict")?"Versiones por revisar":File.Exists(d.Location+".pending")?"Guardado local · pendiente":File.Exists(d.Location+".api.json")?"Confirmado en Drive por API":"En este equipo";
}
internal sealed class ExteriorLibraryState
{
    internal Guid? Project;
    internal string Tab="Guiones",Search="",ProjectSearch="";
    internal int? Season;
    internal ScriptCategory? Category;
    internal Guid? SelectedDocument;
}
