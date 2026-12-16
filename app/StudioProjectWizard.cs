using System.Windows;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;
namespace CheatGuys.Script;
internal sealed class DriveFolderPickerWindow:Window
{
    readonly StudioAccount _account;readonly bool _allowRoot;
    readonly Stack<(string Id,string Name)> _path=new();readonly ListBox _list=new();
    readonly TextBlock _location=Text("Mi unidad",20),_status=Text("",13,true);
    readonly CancellationTokenSource _closed=new();readonly WrapPanel _tools=new();bool _busy;
    public string FolderId {get;private set;}="root";public string FolderName {get;private set;}="Mi unidad";
    public DriveFolderPickerWindow(StudioAccount account,bool allowRoot)
    {
        _account=account;_allowRoot=allowRoot;Title=allowRoot?"Elegir ubicación en Drive":"Elegir carpeta del proyecto";Width=800;Height=650;MinWidth=660;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new DockPanel {Margin=new Thickness(28)};Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        Label(top,"CARPETAS DEL ESTUDIO",11,true);top.Children.Add(_location);Label(top,"Abre una carpeta con doble clic. Después elige Usar esta carpeta.",13,true);top.Children.Add(_status);
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);bottom.Children.Add(_tools);
        _tools.Children.Add(Button("Carpeta anterior",Symbol.Folder24,async()=>{if(_path.Count>1){_path.Pop();await Load(_path.Peek().Id,_path.Peek().Name,false);}}));
        _tools.Children.Add(Button("Usar esta carpeta",Symbol.Checkmark24,()=>{if(!_allowRoot&&FolderId=="root"){_status.Text="Abre una carpeta propia para el proyecto.";return;}DialogResult=true;},true));
        _tools.Children.Add(Button("Cancelar",Symbol.Document24,()=>Close()));
        root.Children.Add(_list);AutomationProperties.SetName(_list,"Carpetas de Drive");_list.MouseDoubleClick+=async(_,_)=>{if(_list.SelectedItem is ListBoxItem {Tag:StudioDriveFile file})await Load(file.Id,file.Name,true);};
        Loaded+=async(_,_)=>await Load("root","Mi unidad",true);Closed+=(_,_)=>_closed.Cancel();
    }
    async Task Load(string id,string name,bool push)
    {
        if(_busy)return;_busy=true;_tools.IsEnabled=false;_list.IsEnabled=false;_status.Text="Cargando carpetas…";
        try{var files=new List<StudioDriveFile>();string? page=null;do{var result=await _account.DriveFiles(id,page,_closed.Token);files.AddRange(result.Files.Where(f=>f.MimeType=="application/vnd.google-apps.folder"));page=result.NextPageToken;}while(page!=null&&files.Count<10000);
            _list.Items.Clear();foreach(var file in files.OrderBy(f=>f.Name,StringComparer.CurrentCultureIgnoreCase)){var row=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(8)};row.Children.Add(Icon(Symbol.Folder24));row.Children.Add(new TextBlock {Text=file.Name,Margin=new Thickness(14,0,0,0),VerticalAlignment=VerticalAlignment.Center});var item=new ListBoxItem {Content=row,Tag=file};AutomationProperties.SetName(item,file.Name);_list.Items.Add(item);}
            if(push)_path.Push((id,name));FolderId=id;FolderName=name;_location.Text=string.Join("  /  ",_path.Reverse().Select(p=>p.Name));_status.Text=files.Count==0?"No hay subcarpetas visibles. Puedes elegir esta ubicación.":$"{files.Count} carpetas · solo se consulta su contenido";
        }catch(OperationCanceledException){}catch(Exception ex){_status.Text=ex.Message;}finally{_busy=false;_tools.IsEnabled=true;_list.IsEnabled=true;}
    }
}
internal sealed class StudioProjectWizard:Window
{
    readonly StudioAccount _account;readonly Action<RemoteStudioProject> _register;readonly RemoteStudioProject? _project;
    readonly string _id;readonly StackPanel _body=new();readonly TextBlock _stepTitle=Text("",26),_status=Text("",13,true);
    readonly WrapPanel _steps=new(),_buttons=new();readonly CancellationTokenSource _closed=new();
    readonly TextBox _name=new(),_rootName=new();readonly RadioButton _newRoot=new(){Content="Crear una carpeta nueva",IsChecked=true,Margin=new Thickness(0,4,0,10)},_existing=new(){Content="Usar una carpeta existente",Margin=new Thickness(0,4,0,12)};
    readonly TextBlock _destination=Text("Mi unidad",15);readonly List<FolderEditor> _folders=[];
    string _parentId="root",_parentName="Mi unidad";int _step;bool _busy;StoragePreview? _preview;
    sealed record FolderEditor(string Key,CheckBox Enabled,TextBox Path);
    public RemoteStudioProject? Result {get;private set;}
    public StudioProjectWizard(StudioAccount account,Action<RemoteStudioProject> register,RemoteStudioProject? project=null)
    {
        _account=account;_register=register;_project=project;_id=project?.Id??Guid.NewGuid().ToString();
        Title=project==null?"Nuevo proyecto del estudio":"Organizar carpetas · "+project.Name;Width=980;Height=790;MinWidth=830;MinHeight=650;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        _newRoot.Style=ExteriorUi.RadioStyle();_existing.Style=_newRoot.Style;_newRoot.GroupName="ProjectRootMode";_existing.GroupName="ProjectRootMode";
        AutomationProperties.SetName(_name,"Nombre del proyecto");AutomationProperties.SetName(_rootName,"Nombre de la carpeta principal");_name.Text=project?.Name??"";_rootName.Text=DefaultFolderName(_name.Text);_name.TextChanged+=(_,_)=>{if(_project?.Drive_folder_id==null&&_step==0)_rootName.Text=DefaultFolderName(_name.Text);};
        if(project?.Drive_folder_id is string rootId){_parentId=rootId;_parentName=project.Drive_folder_name??project.Name;_newRoot.IsChecked=false;_existing.IsChecked=true;_newRoot.IsEnabled=false;}
        if(project?.Drive_folder_id==null)
        {
            using var template=typeof(StudioProjectWizard).Assembly.GetManifestResourceStream("ProjectFolderTemplate.json")!;
            var folders=JsonSerializer.Deserialize<StorageChoice[]>(template, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            foreach(var folder in folders)AddFolder(folder.Key,folder.Path);
        }
        else foreach(var folder in project.Folders??[])AddFolder(folder.Key,folder.Path);
        var layout=new DockPanel {Margin=new Thickness(30)};Content=layout;var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);header.Children.Add(_steps);header.Children.Add(_stepTitle);
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);layout.Children.Add(footer);footer.Children.Add(_status);footer.Children.Add(_buttons);
        layout.Children.Add(new ScrollViewer {Content=_body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        Closed+=(_,_)=>_closed.Cancel();Render();if(project?.Storage_state=="configuring")Loaded+=async(_,_)=>await Run(async()=>{_preview=await _account.ResumeStorage(_id,_closed.Token);_step=2;Render();});
    }
    static string DefaultFolderName(string projectName)
    {
        var name=Regex.Replace(projectName,@"\s*[:/\\*?""<>|]+\s*"," - ").Trim();
        return name[..Math.Min(name.Length,100)].TrimEnd('.',' ');
    }
    void AddFolder(string key,string path){var input=new TextBox {Text=path,Margin=new Thickness(0,0,0,12),MinWidth=280};AutomationProperties.SetName(input,"Ruta de carpeta "+key);_folders.Add(new(key,new CheckBox {Content=FolderLabel(key),IsChecked=true,Margin=new Thickness(0,0,0,5)},input));}
    internal static string FolderLabel(string key)=>key switch {"scripts"=>"Guiones","characters"=>"Personajes","references"=>"Material de apoyo","exports"=>"Exportaciones","backups"=>"Respaldos","editorial"=>"Control editorial","locations"=>"Planos y escenarios",_=>"Carpeta adicional"};
    async Task Run(Func<Task> action){if(_busy)return;_busy=true;_buttons.IsEnabled=false;_body.IsEnabled=false;_status.Text="Preparando…";try{await action();}catch(OperationCanceledException){_status.Text="La operación se interrumpió. Actualiza el panel antes de repetir una creación.";}catch(Exception ex){_status.Text=ex.Message;}finally{_busy=false;_buttons.IsEnabled=true;_body.IsEnabled=true;}}
    void Render()
    {
        if(_closed.IsCancellationRequested)return;
        _body.Children.Clear();foreach(var control in new FrameworkElement[]{_newRoot,_existing,_destination,_rootName})if(control.Parent is Panel parent)parent.Children.Remove(control);_steps.Children.Clear();_buttons.Children.Clear();_status.Text="";
        foreach(var (label,index) in new[]{("1  Proyecto",0),("2  Carpetas",1),("3  Revisar",2)})_steps.Children.Add(new Border {Child=Text(label,12,index!=_step),Padding=new Thickness(12,5,12,0),CornerRadius=new CornerRadius(6),Background=index==_step?Brush("Panel"):Brushes.Transparent,Margin=new Thickness(0,0,12,16)});
        _stepTitle.Text=_step switch {0=>_project==null?"Una nueva producción":"Configuración del proyecto",1=>"Dónde se guarda tu producción",_=>"Revisa antes de crear"};
        if(_step==0){Label(_body,"Nombre del proyecto",13);_body.Children.Add(_name);Label(_body,"Cada proyecto tiene su propia biblioteca, personajes y carpeta oficial. El nombre del guion no determina su proyecto.",14,true);var note=new StackPanel();Label(note,"Drive del estudio",19);Label(note,"La cuenta oficial almacena las carpetas. Esta configuración no sube ni convierte los documentos existentes.",14,true);_body.Children.Add(Card(note));}
        else if(_step==1){
            var destination=new StackPanel();Label(destination,"CARPETA PRINCIPAL",11,true);destination.Children.Add(_newRoot);destination.Children.Add(_existing);
            _destination.Text=_parentName;destination.Children.Add(_destination);
            if(_project?.Drive_folder_id==null)destination.Children.Add(Button("Elegir ubicación en Drive",Symbol.Folder24,()=>{var picker=new DriveFolderPickerWindow(_account,_newRoot.IsChecked==true){Owner=this};if(picker.ShowDialog()==true){_parentId=picker.FolderId;_parentName=picker.FolderName;_destination.Text=_parentName;}}));
            if(_project?.Drive_folder_id==null){Label(destination,"Nombre de la nueva carpeta (solo si creas una)",12,true);destination.Children.Add(_rootName);}else Label(destination,"La carpeta principal ya está vinculada. Aquí puedes añadir o reutilizar subcarpetas.",13,true);_body.Children.Add(Card(destination));
            Label(_body,"Carpetas de trabajo",20);Label(_body,"Activa las que necesites y cambia sus nombres. Puedes usar rutas como Guiones/Temporada 1. Las carpetas existentes se reutilizan; desmarcar una no la borra.",13,true);
            foreach(var item in _folders){_body.Children.Add(item.Enabled);_body.Children.Add(item.Path);}
            var tools=new WrapPanel();_body.Children.Add(tools);tools.Children.Add(Button("Añadir carpeta",Symbol.Add24,()=>{AddFolder("custom-"+Guid.NewGuid().ToString("N"),"Nueva carpeta");Render();}));
            tools.Children.Add(Button("Usar subcarpetas existentes",Symbol.Folder24,async()=>await Run(async()=>{if(_existing.IsChecked!=true||_parentId=="root")throw new InvalidOperationException("Elige primero una carpeta existente del proyecto.");string? page=null;do{var result=await _account.DriveFiles(_parentId,page,_closed.Token);foreach(var f in result.Files.Where(f=>f.MimeType=="application/vnd.google-apps.folder"&&!_folders.Any(x=>x.Path.Text==f.Name)))AddFolder("custom-"+Guid.NewGuid().ToString("N"),f.Name);page=result.NextPageToken;}while(page!=null);Render();})));
        }else if(_preview!=null){
            Label(_body,_preview.ProjectName,22);Label(_body,"Drive del estudio / "+_preview.RootName,15,true);
            var create=_preview.Steps.Count(s=>!s.Exists);Label(_body,$"{_preview.Steps.Count(s=>s.Exists)} carpetas existentes · {create} por crear",15);
            foreach(var step in _preview.Steps){var row=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(step.Path.Count(c=>c=='/')*16,0,0,10)};row.Children.Add(Icon(Symbol.Folder24));row.Children.Add(new TextBlock {Text=(step.Path.Length==0?step.Name:step.Path)+"   ·   "+(step.Exists?"Se reutiliza":"Se creará"),Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap});_body.Children.Add(row);}
            Label(_body,"Se guardará esta estructura en el proyecto. No se moverán ni sobrescribirán los documentos que ya están en Drive.",13,true);
        }
        if(_step>0&&_project?.Storage_state!="configuring")_buttons.Children.Add(Button("Atrás",Symbol.ArrowLeft24,()=>{_step--;Render();}));
        _buttons.Children.Add(Button("Cancelar",Symbol.Dismiss24,Close));
        if(_step==0)_buttons.Children.Add(Button("Elegir carpetas",Symbol.Folder24,()=>{if(string.IsNullOrWhiteSpace(_name.Text)){_status.Text="Escribe un nombre para el proyecto.";return;}_step=1;Render();},true));
        else if(_step==1)_buttons.Children.Add(Button("Revisar estructura",Symbol.Board24,async()=>await Run(async()=>{var spec=new StorageRequest(_id,_name.Text.Trim(),_newRoot.IsChecked==true?"new":"existing",_parentId,_rootName.Text.Trim(),_folders.Where(f=>f.Enabled.IsChecked==true).Select(f=>new StorageChoice(f.Key,f.Path.Text)).ToList());_preview=await _account.PreviewStorage(spec,_closed.Token);_step=2;Render();}),true));
        else _buttons.Children.Add(Button(_project==null?"Crear proyecto y carpetas":"Guardar estructura",Symbol.Checkmark24,async()=>await Run(async()=>{Result=await _account.CommitStorage(_preview!.PlanId,_closed.Token,(done,total)=>_status.Text=$"Preparando carpetas · {done} de {total}");_register(Result);DialogResult=true;}),true));
    }
}
