using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace CheatGuys.Script;
internal sealed class RecentDocumentsView:UserControl
{
    public RecentDocumentsView(IReadOnlyList<RecentScript> opened,IReadOnlyList<RecentScript> recent,string folder,Func<string,bool> open,Action create,Func<bool> browse,Func<string> chooseFolder,Action dismiss)
    {
        Background=(Brush)Application.Current.FindResource("Page");
        var grid=new Grid();grid.ColumnDefinitions.Add(new(){Width=new GridLength(225)});grid.ColumnDefinitions.Add(new());Content=grid;
        var sidebar=new DockPanel {Background=(Brush)FindResource("Panel"),LastChildFill=false};grid.Children.Add(sidebar);var brand=new StackPanel {Margin=new Thickness(26,34,24,24)};DockPanel.SetDock(brand,Dock.Top);sidebar.Children.Add(brand);
        brand.Children.Add(new Image {Source=new BitmapImage(new Uri("pack://application:,,,/Assets/cheatguys-script.png")),Width=56,Height=56,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,16)});brand.Children.Add(new TextBlock {Text="CheatGuys",FontSize=25,FontWeight=FontWeights.SemiBold});brand.Children.Add(new TextBlock {Text="SCRIPT STUDIO",FontSize=11,Foreground=(Brush)FindResource("Accent"),Margin=new Thickness(0,6,0,28)});
        Button ActionButton(string label,Action action,bool primary=false){var b=new Button {Content=label,Style=(Style)FindResource(primary?"PrimaryButton":"QuietButton"),HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,4)};b.Click+=(_,_)=>action();brand.Children.Add(b);return b;}
        ActionButton("+ Nuevo guion",()=>{create();dismiss();},true);ActionButton("Abrir archivo…",()=>{if(browse())dismiss();});ActionButton("Volver al editor",dismiss);
        var location=new TextBlock {Text=string.IsNullOrEmpty(folder)?"Guardado en este equipo":Path.GetFileName(folder.TrimEnd('\\')),TextWrapping=TextWrapping.Wrap,FontSize=12,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,10,0,0),ToolTip=folder};
        ActionButton("Carpeta de trabajo…",()=>{var chosen=chooseFolder();location.Text=string.IsNullOrEmpty(chosen)?"Guardado en este equipo":Path.GetFileName(chosen.TrimEnd('\\'));location.ToolTip=chosen;});brand.Children.Add(location);
        var content=new DockPanel {Margin=new Thickness(38,34,38,26)};Grid.SetColumn(content,1);grid.Children.Add(content);var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);content.Children.Add(top);top.Children.Add(new TextBlock {Text="Continúa tu historia.",FontSize=32,FontWeight=FontWeights.SemiBold});top.Children.Add(new TextBlock {Text="Tus guiones y proyectos, en un mismo lugar.",Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,10,0,26)});
        var footer=new TextBlock {Text="Los documentos de origen se conservan. Al convertir un Word de guion puedes elegir dónde guardar el nuevo proyecto.",Foreground=(Brush)FindResource("Muted"),FontSize=12,TextWrapping=TextWrapping.Wrap,LineHeight=19,Margin=new Thickness(0,18,0,0)};DockPanel.SetDock(footer,Dock.Bottom);content.Children.Add(footer);
        var rows=new StackPanel();content.Children.Add(new ScrollViewer {Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        void Section(string title,IEnumerable<RecentScript> items)
        {
            rows.Children.Add(new TextBlock {Text=title,FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,14,0,14)});int count=0;
            foreach(var script in items)
            {
                count++;var stack=new StackPanel {Margin=new Thickness(10,8,8,8)};stack.Children.Add(new TextBlock {Text=script.Title,FontSize=17,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});stack.Children.Add(new TextBlock {Text=$"{script.Scenes} escenas  ·  {script.Opened.LocalDateTime:dd MMM yyyy}",FontSize=12,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,8,0,0)});
                var card=new Button {Content=stack,HorizontalContentAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(0,0,0,8),Background=(Brush)FindResource("Panel"),BorderThickness=new Thickness(0),ToolTip=script.Path,IsEnabled=File.Exists(script.Path)};card.Click+=(_,_)=>{if(open(script.Path))dismiss();};rows.Children.Add(card);
            }
            if(count==0)rows.Children.Add(new TextBlock {Text="Los guiones que abras aparecerán aquí.",Foreground=(Brush)FindResource("Muted"),FontSize=13,Margin=new Thickness(0,0,0,18)});
        }
        Section("ABIERTOS",opened);Section("RECIENTES",recent.Where(r=>!opened.Any(o=>o.Path.Equals(r.Path,StringComparison.OrdinalIgnoreCase))).Take(12));
    }
}

// Optional standalone host used only by legacy visual checks.
internal sealed class HomeWindow:Window
{
    public HomeWindow(IReadOnlyList<RecentScript> opened,IReadOnlyList<RecentScript> recent,string folder,Func<string,bool> open,Action create,Func<bool> browse,Func<string> chooseFolder)
    {Title="Inicio · Infinity Brothers Script Editor";Width=1040;Height=760;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);Content=new RecentDocumentsView(opened,recent,folder,open,create,browse,chooseFolder,Close);}
}
