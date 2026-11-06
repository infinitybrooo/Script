using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace CheatGuys.Script;
internal sealed class ExportWindow:Window
{
    private static readonly (string Name,string Extension)[] Formats=[("Word editable · DOCX","docx"),("Documento de entrega · PDF","pdf"),("Markdown para IA · MD","md"),("Conteo de diálogos · CSV","csv")];
    internal ExportWindow(string title,Action<string,int,bool> export)
    {
        Title="Exportar · "+title;Width=520;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var panel=new StackPanel {Margin=new Thickness(28)};Content=panel;panel.Children.Add(new TextBlock {Text="Exportar guion",FontSize=26,FontWeight=FontWeights.SemiBold});panel.Children.Add(new TextBlock {Text=title,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,8,0,24),TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(new TextBlock {Text="Formato",Margin=new Thickness(0,0,0,5)});var format=new ComboBox {ItemsSource=Formats.Select(f=>f.Name),SelectedIndex=0};panel.Children.Add(format);
        panel.Children.Add(new TextBlock {Text="Alcance",Margin=new Thickness(0,6,0,5)});var scope=new ComboBox {ItemsSource=new[]{"Guion completo","Escena activa"},SelectedIndex=0};panel.Children.Add(scope);
        var hint=new TextBlock {Text="La fuente Word se conserva. Las notas editoriales quedan fuera de la entrega. La fuente de visualización no cambia la tipografía de exportación.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted"),LineHeight=20,FontSize=12,Margin=new Thickness(0,10,0,18)};panel.Children.Add(hint);
        var status=new TextBlock {TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};panel.Children.Add(status);var links=new WrapPanel {Visibility=Visibility.Collapsed};panel.Children.Add(links);string output="";
        void Link(string label,Func<string> target){var b=new Button {Content=label,Style=(Style)FindResource("QuietButton")};b.Click+=(_,_)=>Process.Start(new ProcessStartInfo(target()){UseShellExecute=true});links.Children.Add(b);}
        Link("Abrir archivo ↗",()=>output);Link("Abrir carpeta ↗",()=>Path.GetDirectoryName(output)!);
        var row=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};panel.Children.Add(row);var cancel=new Button {Content="Cerrar",IsCancel=true};row.Children.Add(cancel);var save=new Button {Content="Elegir destino y exportar…",Style=(Style)FindResource("PrimaryButton")};row.Children.Add(save);
        save.Click+=(_,_)=>
        {
            var selected=Formats[format.SelectedIndex];var dialog=new SaveFileDialog {Filter=$"{selected.Name}|*.{selected.Extension}",DefaultExt="."+selected.Extension,AddExtension=true,FileName=string.Concat(title.Select(c=>Path.GetInvalidFileNameChars().Contains(c)?'_':c))};if(dialog.ShowDialog(this)!=true)return;
            try{export(dialog.FileName,format.SelectedIndex,scope.SelectedIndex==1);output=dialog.FileName;status.Text="Exportado · "+Path.GetFileName(output);status.Foreground=(Brush)FindResource("Accent");links.Visibility=Visibility.Visible;}
            catch(Exception ex){status.Text="No se completó la exportación: "+ex.Message;status.Foreground=(Brush)FindResource("Ink");links.Visibility=Visibility.Collapsed;}
        };
    }
}
