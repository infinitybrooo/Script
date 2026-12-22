using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
internal sealed class DriveFolderWindow:Window
{
    public DriveFolderWindow(string current,string folder,Func<Window,string> choose,Func<string> copy,Action advanced)
    {
        Title="Carpeta de Drive · CheatGuys Script";Width=740;Height=620;MinWidth=650;MinHeight=520;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new StackPanel {Margin=new Thickness(28)};Content=new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(new TextBlock {Text="Tus guiones, en tu carpeta de Drive",FontSize=25,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        root.Children.Add(new TextBlock {Text="Usa Google Drive para escritorio con tu sesión iniciada. Elige una carpeta sincronizada y guarda allí el editable. Drive sube los cambios que guarda el programa.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(0,14,0,22),LineHeight=22});
        root.Children.Add(new TextBlock {Text="EDITABLE ACTIVO",FontSize=10,Foreground=(Brush)FindResource("Accent")});
        var active=new TextBlock {Text=current,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,18)};root.Children.Add(active);
        root.Children.Add(new TextBlock {Text="CARPETA DE TRABAJO",FontSize=10,Foreground=(Brush)FindResource("Accent")});
        var location=new TextBlock {Text=string.IsNullOrWhiteSpace(folder)?"Aún no elegiste una carpeta.":folder,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)};root.Children.Add(location);
        var pick=new Button {Content="Elegir carpeta de Drive",HorizontalAlignment=HorizontalAlignment.Left};root.Children.Add(pick);pick.Click+=(_,_)=>location.Text=choose(this);
        var save=new Button {Content="Crear copia del editable activo en esa carpeta",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(3,12,0,3)};root.Children.Add(save);
        var status=new TextBlock {TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Accent"),Margin=new Thickness(0,14,0,18)};root.Children.Add(status);
        save.Click+=(_,_)=>{try{active.Text=copy();status.Text="Editable guardado. Seguirás trabajando sobre este archivo en la carpeta elegida.";}catch(Exception ex){status.Text="No se pudo crear la copia: "+ex.Message;}};
        root.Children.Add(new TextBlock {Text="El Word original se conserva. Al convertir un Word, elige una carpeta de destino; la fuente nunca se modifica. Los cambios externos del editable se detectan; si hay ediciones pendientes, se pide resolver el conflicto. El estado de subida se consulta en Google Drive para escritorio.",TextWrapping=TextWrapping.Wrap,Foreground=(Brush)FindResource("Muted"),FontSize=12,LineHeight=20,Margin=new Thickness(0,0,0,18)});
        var oauth=new Button {Content="Conexión avanzada con Google (OAuth)",HorizontalAlignment=HorizontalAlignment.Left};oauth.Click+=(_,_)=>{Close();advanced();};root.Children.Add(oauth);
    }
}
public partial class MainWindow
{
    private DriveFolderWindow CreateDriveFolderWindow()=>new(_path,_preferences.WorkFolder,owner=>
    {
        var dialog=new OpenFolderDialog {Title="Elige una carpeta sincronizada por Google Drive para escritorio"};
        if(dialog.ShowDialog(owner)==true){_preferences.WorkFolder=dialog.FolderName;SavePreferences();}return _preferences.WorkFolder;
    },CopyActiveToWorkFolder,AdvancedDrive){Owner=this};
    private string CopyActiveToWorkFolder()
    {
        if(!Directory.Exists(_preferences.WorkFolder))throw new IOException("Primero elige una carpeta disponible.");
        var target=Path.Combine(_preferences.WorkFolder,SafeFileName(_project.Title)+"-"+_project.Id.ToString("N")[..8]+".cgs.json");
        if(string.Equals(Path.GetFullPath(target),Path.GetFullPath(_path),StringComparison.OrdinalIgnoreCase)){if(!SaveNow())throw new IOException("No se pudo guardar el archivo.");return target;}
        if(File.Exists(target))throw new IOException("Ya existe una copia con ese nombre. Ábrela o usa Guardar copia para elegir otro archivo.");
        var nextLock=LockFor(target);string hash;
        try{hash=LinkedProject.Save(target,_project,null);}catch{nextLock.Dispose();throw;}
        _projectLock?.Dispose();_projectLock=nextLock;_path=target;_session.DiskHash=hash;_dirty=false;_session.ExternalConflict=false;
        _session.SaveStatus="Editable en carpeta de trabajo · "+MainWindow.ChapterLabel(_project);SaveStatus.Text=_session.SaveStatus;SaveStatus.ToolTip=target;
        Remember(_session);RefreshTabs();SaveWorkspace();UpdateConflict();return target;
    }
}
