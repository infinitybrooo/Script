using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
internal sealed class MergeScenesWindow:Window
{
    readonly ComboBox _first=new(){Margin=new Thickness(0,8,0,15)},_last=new(){Margin=new Thickness(0,8,0,15)};
    readonly CheckBox _keep=new(){Content="Conservar los demás encabezados como acciones",IsChecked=true,Margin=new Thickness(0,8,0,18)};
    public int First=>_first.SelectedIndex;
    public int Last=>_last.SelectedIndex;
    public bool KeepHeadings=>_keep.IsChecked==true;
    public MergeScenesWindow(ScriptProject project,int active)
    {
        Title="Fusionar escenas";Width=660;Height=465;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);
        var root=new StackPanel {Margin=new Thickness(26)};Content=root;
        root.Children.Add(new TextBlock {Text="Una escena, todo su contenido",FontSize=24,FontWeight=FontWeights.SemiBold});
        root.Children.Add(new TextBlock {Text="Fusiona un intervalo consecutivo. Se conserva el encabezado de la primera escena y el orden de todos los bloques. Puedes deshacer la operación.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,12,0,18)});
        var labels=project.Scenes.Select((_,i)=>ScriptText.Heading(project,i)).ToList();
        _first.ItemsSource=labels;_last.ItemsSource=labels;_first.SelectedIndex=Math.Min(active,labels.Count-2);_last.SelectedIndex=_first.SelectedIndex+1;
        root.Children.Add(new TextBlock {Text="Desde"});root.Children.Add(_first);root.Children.Add(new TextBlock {Text="Hasta"});root.Children.Add(_last);root.Children.Add(_keep);
        var status=new TextBlock {TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Accent")};root.Children.Add(status);
        var row=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right};root.Children.Add(row);
        var cancel=new Button {Content="Cancelar"};cancel.Click+=(_,_)=>Close();row.Children.Add(cancel);
        var merge=new Button {Content="Fusionar y renumerar"};merge.Click+=(_,_)=>{if(Last<=First){status.Text="Elige un final posterior al inicio.";return;}DialogResult=true;};row.Children.Add(merge);
    }
}
internal sealed class ConflictWindow:Window
{
    public bool KeepMine {get;private set;}
    public ConflictWindow()
    {
        Title="Resolver cambios externos";Width=580;Height=360;WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;WindowTheme.Apply(this);
        var panel=new StackPanel {Margin=new Thickness(25)};Content=panel;
        panel.Children.Add(new TextBlock {Text="Hay otra versión en la carpeta",FontSize=24,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(new TextBlock {Text="Puede haber llegado desde Drive u otro editor. Elige qué conservar. No se combinarán automáticamente los textos.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,18)});
        var load=new Button {Content="Cargar la versión de la carpeta"};load.Click+=(_,_)=>{KeepMine=false;DialogResult=true;};panel.Children.Add(load);
        var copy=new Button {Content="Guardar mi versión en otro archivo"};copy.Click+=(_,_)=>{KeepMine=true;DialogResult=true;};panel.Children.Add(copy);
        panel.Children.Add(new TextBlock {Text="Antes de cargar la versión externa, tus cambios pendientes se conservan en una copia local recuperable desde Inicio.",TextWrapping=TextWrapping.Wrap,FontSize=11,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,16,0,0)});
    }
}
