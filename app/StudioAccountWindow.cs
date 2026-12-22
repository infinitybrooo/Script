using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;
internal sealed class StudioAccountWindow:Window
{
    readonly StudioAccount _account;readonly StudioCatalog? _catalog;readonly IReadOnlyList<Character> _initialCast;
    IReadOnlyList<StudioProject> _localProjects;
    readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,18)},_identityCaption=new(){TextWrapping=TextWrapping.Wrap,FontSize=12},_identityName=new(){TextWrapping=TextWrapping.Wrap,FontSize=15};
    readonly TextBlock _heading=new(){FontSize=30,FontWeight=FontWeights.SemiBold},_subtitle=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12)};
    readonly TabControl _tabs=new(){BorderThickness=new Thickness(0),Background=Brushes.Transparent};
    readonly StackPanel _navigation=new();readonly WrapPanel _actions=new();readonly List<Button> _navButtons=[];
    readonly CancellationTokenSource _closed=new();bool _busy;readonly Button _signIn;
    List<RemoteStudioProject> _projects=[];List<AdminUser> _people=[];StudioDriveStatus? _drive;
    record Choice(string? Value,string Label){public override string ToString()=>Label;}
    static readonly Choice[] Roles=[new("administrator","Administrador"),new("editor","Editor"),new("commenter","Comentarista"),new("reader","Lector")];
    internal string StatusText=>_status.Text+" "+_identityCaption.Text;
    internal int AdminTabCount=>_tabs.Items.Count;
    internal TabControl Sections=>_tabs;
    internal string? InitialSection {get;set;}
    internal bool CreateProjectOnLoad {get;set;}
    public StudioAccountWindow(StudioAccount account,IReadOnlyList<StudioProject>? localProjects=null,StudioCatalog? catalog=null,IReadOnlyList<Character>? initialCast=null)
    {
        _account=account;_catalog=catalog;_initialCast=initialCast??[];_localProjects=localProjects??[];
        Title="Cuenta y administración · Infinity Brothers";Width=1220;Height=830;MinWidth=980;MinHeight=660;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var layout=new Grid();layout.ColumnDefinitions.Add(new(){Width=new GridLength(225)});layout.ColumnDefinitions.Add(new());Content=layout;
        var sidebar=new DockPanel {Margin=new Thickness(18,28,18,24)};layout.Children.Add(new Border {Child=sidebar,Background=ExteriorUi.Brush("Panel"),BorderBrush=ExteriorUi.Brush("Line"),BorderThickness=new Thickness(0,0,1,0)});
        var brand=new StackPanel();DockPanel.SetDock(brand,Dock.Top);sidebar.Children.Add(brand);var logo=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(8,0,0,26)};logo.Children.Add(ExteriorUi.Icon(Symbol.Board24,27));logo.Children.Add(new TextBlock {Text="INFINITY\nBROTHERS",FontSize=12,FontWeight=FontWeights.SemiBold,Margin=new Thickness(12,0,0,0)});brand.Children.Add(logo);Text(brand,"ESTUDIO",10,true);
        var identity=new StackPanel {Margin=new Thickness(8,24,0,0)};DockPanel.SetDock(identity,Dock.Bottom);sidebar.Children.Add(identity);_identityName.Text="Sin sesión";_identityCaption.Text="Trabajo local disponible";_identityCaption.Foreground=ExteriorUi.Brush("Muted");identity.Children.Add(_identityName);identity.Children.Add(_identityCaption);sidebar.Children.Add(_navigation);
        var main=new DockPanel {Margin=new Thickness(30,28,30,24)};Grid.SetColumn(main,1);layout.Children.Add(main);
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);main.Children.Add(header);var toolbar=new DockPanel();header.Children.Add(toolbar);DockPanel.SetDock(_actions,Dock.Right);toolbar.Children.Add(_actions);toolbar.Children.Add(_heading);header.Children.Add(_subtitle);header.Children.Add(_status);
        _signIn=Action(_actions,"Iniciar con Google",SignIn);
        Action(_actions,"Actualizar",Refresh);
        Action(_actions,"Actualizaciones",()=>{(Owner as MainWindow)?.ShowWindowsUpdates();return Task.CompletedTask;});
        var settings=ExteriorUi.Button("Opciones",Symbol.Settings24,()=>{});settings.ToolTip="Cuenta y configuración de acceso";var menu=new ContextMenu();var import=new MenuItem {Header="Configurar cliente Windows…"};import.Click+=async(_,_)=>await Run(async()=>{var pick=new OpenFileDialog {Filter="Configuración OAuth|*.json",Title="Cliente Windows · configuración protegida"};if(pick.ShowDialog(this)==true){await _account.ImportClient(pick.FileName);await Refresh();}});menu.Items.Add(import);var switchAccount=new MenuItem {Header="Usar otra cuenta Google"};switchAccount.Click+=async(_,_)=>await Run(SignIn);menu.Items.Add(switchAccount);var signOut=new MenuItem {Header="Cerrar sesión"};signOut.Click+=async(_,_)=>await Run(async()=>{await _account.SignOut(_closed.Token);await Refresh();});menu.Items.Add(signOut);settings.ContextMenu=menu;settings.Click+=(_,_)=>{menu.PlacementTarget=settings;menu.IsOpen=true;};_actions.Children.Add(settings);
        var template=new ControlTemplate(typeof(TabControl));var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetBinding(ContentPresenter.ContentProperty,new Binding("SelectedContent"){RelativeSource=new RelativeSource(RelativeSourceMode.TemplatedParent)});template.VisualTree=presenter;_tabs.Template=template;main.Children.Add(_tabs);
        _tabs.SelectionChanged+=(_,_)=>SyncNavigation();Loaded+=async(_,_)=>await Run(Refresh);Closed+=(_,_)=>_closed.Cancel();
    }
    static void Text(Panel parent,string text,int size=14,bool muted=false)=>parent.Children.Add(ExteriorUi.Text(text,size,muted));
    Button Action(Panel parent,string title,Func<Task> action)
    {
        var icon=title.StartsWith("Actualiza",StringComparison.Ordinal)?Symbol.ArrowClockwise24:title.Contains("Google")?Symbol.Cloud24:title.Contains("cuenta",StringComparison.OrdinalIgnoreCase)?Symbol.PersonAdd24:title.Contains("carpeta",StringComparison.OrdinalIgnoreCase)?Symbol.Folder24:title.Contains("Guardar")?Symbol.Checkmark24:Symbol.History24;
        var button=ExteriorUi.Button(title,icon,async()=>await Run(action));parent.Children.Add(button);return button;
    }
    static ComboBox RolePicker(string selected,bool includeAdmin=true,bool includeNone=false)
    {var choices=Roles.Where(r=>includeAdmin||r.Value!="administrator").ToList();if(includeNone)choices.Insert(0,new(null,"Sin acceso"));return new ComboBox {ItemsSource=choices,SelectedItem=choices.FirstOrDefault(r=>r.Value==selected)??choices[0],MinWidth=160,Margin=new Thickness(0,0,12,8)};}
    static string? Role(ComboBox picker)=>(picker.SelectedItem as Choice)?.Value;
    StackPanel Tab(string label)
    {
        var content=new StackPanel();var index=_tabs.Items.Count;_tabs.Items.Add(new TabItem {Header=label,Content=new ScrollViewer {Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}});
        var symbol=label switch {"Resumen"=>Symbol.Home24,"Proyectos"=>Symbol.Board24,"Colaboradores"=>Symbol.People24,"Autorizaciones"=>Symbol.PersonAdd24,"Drive del estudio"=>Symbol.Cloud24,_=>Symbol.History24};
        var button=ExteriorUi.Button(label,symbol,()=>_tabs.SelectedIndex=index);button.HorizontalAlignment=HorizontalAlignment.Stretch;button.HorizontalContentAlignment=HorizontalAlignment.Left;button.Margin=new Thickness(0,0,0,7);_navigation.Children.Add(button);_navButtons.Add(button);return content;
    }
    internal void SelectSection(string label){var index=_tabs.Items.Cast<TabItem>().ToList().FindIndex(t=>Equals(t.Header,label));_tabs.SelectedIndex=index>=0?index:_tabs.Items.Count>0?0:-1;}
    void SyncNavigation()
    {
        if(_tabs.SelectedItem is not TabItem item)return;_heading.Text=item.Header?.ToString();_subtitle.Text=_heading.Text switch {"Resumen"=>"Tu producción, tus archivos y tu equipo en un mismo lugar.","Proyectos"=>"Crea producciones y decide dónde se organiza su trabajo.","Colaboradores"=>"Las personas que pueden trabajar en el estudio.","Autorizaciones"=>"Invita a nuevas cuentas y revisa su primer acceso.","Drive del estudio"=>"La cuenta oficial y sus archivos de producción.","Actividad"=>"Cambios recientes en la administración.",_=>"Cuenta del estudio"};
        for(var i=0;i<_navButtons.Count;i++){_navButtons[i].Background=i==_tabs.SelectedIndex?new SolidColorBrush(Color.FromRgb(53,45,69)):Brushes.Transparent;_navButtons[i].FontWeight=i==_tabs.SelectedIndex?FontWeights.SemiBold:FontWeights.Normal;}
    }
    async Task Run(Func<Task> action)
    {
        if(_busy)return;_busy=true;_actions.IsEnabled=false;_tabs.IsEnabled=false;_navigation.IsEnabled=false;
        try{await action();}catch(OperationCanceledException){if(!_closed.IsCancellationRequested)_status.Text="Operación interrumpida. Puedes actualizar el estado del estudio.";}
        catch(Exception ex){if(!_closed.IsCancellationRequested)_status.Text=ex.Message;}
        finally{_busy=false;_actions.IsEnabled=true;_tabs.IsEnabled=true;_navigation.IsEnabled=true;}
    }
    async Task SignIn(){using var timeout=CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);timeout.CancelAfter(TimeSpan.FromMinutes(3));_status.Text="Elige tu cuenta en el navegador…";await _account.SignIn(timeout.Token,Returned);await Refresh();}
    async void Returned(bool retry){if(ExteriorUi.BringToFront(this,_closed.IsCancellationRequested)&&retry)await Run(SignIn);}
    internal async Task Refresh()
    {
        var selected=(_tabs.SelectedItem as TabItem)?.Header?.ToString();_tabs.Items.Clear();_navigation.Children.Clear();_navButtons.Clear();
        _signIn.Visibility=Visibility.Visible;var identity=await _account.Current(_closed.Token);if(identity!=null)_signIn.Visibility=Visibility.Collapsed;
        if(identity==null){_identityName.Text="Invitado";_identityCaption.Text="Documentos locales disponibles";_status.Text=await _account.HasClient()?"Inicia con Google para administrar el estudio.":"Configura el cliente Windows una sola vez desde Opciones e inicia con Google.";var welcome=Tab("Mi cuenta");Text(welcome,"Bienvenido al estudio",28);Text(welcome,"Crea proyectos, organiza sus carpetas y reúne al equipo de cada producción.",16,true);SelectSection("Mi cuenta");return;}
        _identityName.Text=identity.DisplayName;_identityCaption.Text=(Roles.FirstOrDefault(r=>r.Value==identity.Role)?.Label??identity.Role)+(identity.FoundersReady?"":"\nVerificación de la segunda cuenta pendiente");_status.Text="Conectado al estudio.";
        if(identity.Role!="administrator"){Text(Tab("Mi cuenta"),"Tu administrador gestiona las autorizaciones y los proyectos a los que puedes acceder.");SelectSection("Mi cuenta");return;}
        _drive=await _account.DriveStatus(_closed.Token);
        if(_catalog!=null&&_drive.Connected){try{var preferred=_localProjects.FirstOrDefault(p=>p.SystemKey=="cheatguys")?.ProjectId;var cheatguys=await _account.EnsureCheatGuys(preferred,_closed.Token);RegisterProject(cheatguys);}catch(System.IO.IOException ex){_status.Text=ex.Message;}}
        _people=await _account.Users(_closed.Token);var invitations=await _account.Invitations(_closed.Token);_projects=await _account.Projects(_closed.Token);var permissions=await _account.Permissions(_closed.Token);
        foreach(var project in _projects)RegisterProject(project);
        _closed.Token.ThrowIfCancellationRequested();RenderOverview();RenderProjects(_projects,_people,permissions);RenderUsers(_people);RenderInvitations(invitations);RenderDrive(_drive);RenderActivity(_people);SelectSection(selected=="Mi cuenta"?InitialSection??"Resumen":selected??InitialSection??"Resumen");
        if(CreateProjectOnLoad){CreateProjectOnLoad=false;await ConfigureProject();}
    }
    void RegisterProject(RemoteStudioProject p)
    {
        if(_catalog==null)return;
        try
        {
            _catalog.RegisterStudioProject(Guid.Parse(p.Id),p.Name,p.System_key,p.Drive_folder_id,p.Drive_folder_name,p.Storage_state,p.Folders??[],p.System_key=="cheatguys"?_initialCast:null);
            _localProjects=_catalog.Read();
        }
        catch(System.IO.InvalidDataException ex){_status.Text=$"{p.Name} está en el estudio. No se pudo vincular a esta biblioteca: {ex.Message}";}
    }
    async Task ConfigureProject(RemoteStudioProject? project=null)
    {
        if(_drive?.Connected!=true)
        {
            _drive=await _account.DriveStatus(_closed.Token);
            if(!_drive.Connected){SelectSection("Drive del estudio");throw new InvalidOperationException(_drive.Retryable?"Drive no respondió. Actualiza el estado e intenta de nuevo.":"Autoriza la cuenta oficial en Drive del estudio para crear las carpetas.");}
        }
        Guid? linked=null;
        var wizard=new StudioProjectWizard(_account,saved=>{RegisterProject(saved);linked=Guid.Parse(saved.Id);},project){Owner=this};
        if(wizard.ShowDialog()==true){
            if(linked is Guid id&&Owner is MainWindow main)await main.ReconcileApiProduction(id,wait:true);
            await Refresh();SelectSection("Proyectos");
        }
    }
    void RenderOverview()
    {
        var panel=Tab("Resumen");var hero=new StackPanel();Text(hero,"Tu estudio, organizado.",30);Text(hero,"Empieza por una producción. Sus personajes y sus archivos tendrán su propio espacio.",16,true);
        var actions=new WrapPanel();hero.Children.Add(actions);actions.Children.Add(ExteriorUi.Button("Nuevo proyecto del estudio",Symbol.Add24,async()=>await Run(()=>ConfigureProject()),true));actions.Children.Add(ExteriorUi.Button("Ver proyectos",Symbol.Board24,()=>SelectSection("Proyectos")));panel.Children.Add(ExteriorUi.Card(hero));
        Action(actions,"Abrir administración web",()=>{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(new Uri(StudioAccount.Endpoint,"admin").AbsoluteUri){UseShellExecute=true});return Task.CompletedTask;});
        var stats=new System.Windows.Controls.Primitives.UniformGrid {Columns=3,Margin=new Thickness(0,0,0,22)};panel.Children.Add(stats);
        void Stat(string label,string value,Symbol icon){var row=new StackPanel {Margin=new Thickness(0,0,12,0)};row.Children.Add(ExteriorUi.Icon(icon,25));Text(row,value,25);Text(row,label,13,true);stats.Children.Add(ExteriorUi.Card(row));}
        Stat("Proyectos del estudio",_projects.Count.ToString(),Symbol.Board24);Stat("Colaboradores activos",_people.Count(p=>p.Active==1).ToString(),Symbol.People24);Stat("Drive oficial",_drive?.Connected==true?"Conectado":"Sin conectar",Symbol.Cloud24);
        var featured=_projects.FirstOrDefault(p=>p.System_key=="cheatguys");if(featured!=null){Text(panel,"PRODUCCIÓN PRINCIPAL",11,true);ProjectCard(panel,featured);}
        Text(panel,"El trabajo local continúa disponible. Los proyectos vinculados publican sus guiones por la API del Drive oficial al cerrar; consulta el estado en Sincronización.",13,true);
    }
    void ProjectCard(Panel parent,RemoteStudioProject project)
    {
        var card=new StackPanel();var title=new DockPanel();var badge=ExteriorUi.Text(project.Drive_folder_id!=null?"DRIVE DEL ESTUDIO":"CARPETAS POR CONFIGURAR",10,true);DockPanel.SetDock(badge,Dock.Right);title.Children.Add(badge);title.Children.Add(ExteriorUi.Text(project.Name,23));card.Children.Add(title);
        var location=new StackPanel {Orientation=Orientation.Horizontal,Margin=new Thickness(0,7,0,12)};location.Children.Add(ExteriorUi.Icon(Symbol.Folder24));location.Children.Add(new TextBlock {Text=project.Drive_folder_name??"Elige una carpeta para este proyecto",Margin=new Thickness(12,0,0,0),TextWrapping=TextWrapping.Wrap});card.Children.Add(location);
        foreach(var folder in project.Folders??[])Text(card,StudioProjectWizard.FolderLabel(folder.Key)+"   /   "+folder.Path,13,true);
        if(project.Storage_state=="configuring")Text(card,"Configuración incompleta. Puedes retomarla sin duplicar las carpetas que ya se crearon.",13,true);
        var actions=new WrapPanel();card.Children.Add(actions);Action(actions,project.Storage_state=="configuring"?"Reanudar configuración":"Organizar carpetas",()=>ConfigureProject(project));
        if(project.Drive_folder_id is string id)Action(actions,"Abrir carpeta en Drive",()=>{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://drive.google.com/drive/folders/"+Uri.EscapeDataString(id)){UseShellExecute=true});return Task.CompletedTask;});
        parent.Children.Add(ExteriorUi.Card(card));
    }
    void RenderProjects(List<RemoteStudioProject> projects,List<AdminUser> users,List<StudioPermission> permissions)
    {
        var panel=Tab("Proyectos");panel.Children.Add(ExteriorUi.Button("Nuevo proyecto del estudio",Symbol.Add24,async()=>await Run(()=>ConfigureProject()),true));Text(panel,"Cada producción utiliza una carpeta principal independiente. Puedes reutilizar carpetas existentes o crear una estructura nueva.",14,true);
        foreach(var project in projects){
            ProjectCard(panel,project);
            Action(panel,"Etapa de capítulos nuevos · "+project.Name,async()=>{
                var current=await _account.NewChapterPolicy(project.Id,_closed.Token);
                var action=current.NewDocuments?"Desactivar":"Activar";
                var state=current.NewDocuments?"activada":"desactivada";
                if(StudioDialog.Show(this,$"{project.Name}\nLa incorporación automática a Borrador está {state}.\n¿{action} para los próximos capítulos?","Etapa de capítulos nuevos",MessageBoxButton.YesNo,MessageBoxImage.Question,destructive:true)!=MessageBoxResult.Yes)return;
                var result=await _account.SetNewChapterPolicy(project.Id,!current.NewDocuments,_closed.Token);
                _status.Text=project.Name+(result.NewDocuments?" · Nuevos capítulos en Borrador.":" · Incorporación manual de capítulos nuevos.");
            });
            var members=new StackPanel();Text(members,"Los administradores tienen acceso a esta producción.",13,true);
            foreach(var user in users.Where(u=>u.Role!="administrator")){
                var row=new WrapPanel {Margin=new Thickness(0,5,0,12)};members.Children.Add(row);row.Children.Add(new TextBlock {Text=user.Display_name,Width=200,Margin=new Thickness(0,8,12,0)});var assignment=permissions.FirstOrDefault(p=>p.Project_id==project.Id&&p.User_sub==user.Sub);var role=RolePicker(assignment?.Role??"",false,true);row.Children.Add(role);Action(row,"Guardar acceso",async()=>{await _account.SetPermission(project.Id,user.Sub,Role(role),_closed.Token);await Refresh();});
            }
            panel.Children.Add(new Expander {Header="Acceso del equipo · "+project.Name,Content=members,Margin=new Thickness(12,0,0,22)});
        }
        if(projects.Count==0)Text(panel,"Tu primera producción aparecerá aquí. Crea un proyecto y revisa sus carpetas antes de guardarlo.",16,true);
        var pending=_localProjects.Where(p=>!projects.Any(r=>r.Id==p.ProjectId.ToString())).ToList();if(pending.Count>0){Text(panel,"Proyectos que solo están en este equipo",18);foreach(var local in pending)Action(panel,"Configurar "+local.Name,()=>ConfigureProject(new RemoteStudioProject(local.ProjectId.ToString(),local.Name,"Local")));}
    }
    void RenderUsers(List<AdminUser> users)
    {
        var panel=Tab("Colaboradores");Text(panel,"Personas con acceso al estudio",22);
        Text(panel,"El rol del estudio limita lo permitido en cada proyecto. Guardar un cambio cierra las sesiones de esa cuenta para comprobar de nuevo sus permisos.",13,true);
        foreach(var user in users)
        {
            var row=new StackPanel {Margin=new Thickness(0,8,0,18)};panel.Children.Add(row);Text(row,user.Display_name+" · "+user.Email,16);
            var actions=new WrapPanel();row.Children.Add(actions);var role=RolePicker(user.Role);AutomationProperties.SetName(role,"Rol de "+user.Display_name);actions.Children.Add(role);
            var active=new CheckBox {Content="Cuenta activa",IsChecked=user.Active==1,Margin=new Thickness(0,8,16,8)};actions.Children.Add(active);
            Action(actions,"Guardar permisos",async()=>{await _account.UpdateUser(user,Role(role)??user.Role,active.IsChecked==true,_closed.Token);await Refresh();});
        }
    }
    void RenderInvitations(List<StudioInvitation> invitations)
    {
        var panel=Tab("Autorizaciones");Text(panel,"Autorizar una cuenta Google",22);
        Text(panel,"Escribe el correo exacto. La autorización dura 30 días y se acepta cuando esa persona inicia con Google. No se envía un correo ni se crea una cuenta Google.",13,true);
        Text(panel,"Correo de la cuenta Google",12);var email=new TextBox {MaxLength=254,Margin=new Thickness(0,0,0,12)};AutomationProperties.SetName(email,"Correo para autorizar");panel.Children.Add(email);
        var actions=new WrapPanel();panel.Children.Add(actions);var role=RolePicker("editor");AutomationProperties.SetName(role,"Rol de la nueva cuenta");actions.Children.Add(role);
        Action(actions,"Autorizar cuenta",async()=>{if(!System.Net.Mail.MailAddress.TryCreate(email.Text.Trim(),out var address)||address.Address!=email.Text.Trim())throw new InvalidOperationException("Escribe un correo válido.");await _account.Authorize(address.Address,Role(role)!,_closed.Token);await Refresh();});
        Text(panel,"Autorizaciones recientes",18);
        foreach(var invitation in invitations)
        {
            var row=new StackPanel {Margin=new Thickness(0,8,0,12)};panel.Children.Add(row);
            var state=invitation.Status switch {"pending"=>"Pendiente del primer inicio","accepted"=>"Aceptada","revoked"=>"Retirada","expired"=>"Vencida",_=>invitation.Status};
            Text(row,invitation.Email+" · "+(Roles.FirstOrDefault(r=>r.Value==invitation.Role)?.Label??invitation.Role),15);
            Text(row,state+" · vence "+DateTimeOffset.FromUnixTimeSeconds(invitation.Expires_at).LocalDateTime.ToString("g"),12,true);
            if(invitation.Status=="pending")Action(row,"Retirar autorización",async()=>{await _account.RevokeInvitation(invitation.Email,_closed.Token);await Refresh();});
            if(invitation.Status=="accepted")Text(row,"Gestiona su acceso desde Colaboradores.",12,true);
        }
        if(invitations.Count==0)Text(panel,"Todavía no hay autorizaciones adicionales.",13,true);
    }
    void RenderActivity(List<AdminUser> users)
    {
        var panel=Tab("Actividad");Text(panel,"Historial administrativo",22);Text(panel,"Últimas 100 operaciones. La lista no contiene credenciales ni tokens.",13,true);
        Action(panel,"Cargar actividad",async()=>{
            var entries=await _account.Activity(_closed.Token);
            while(panel.Children.Count>3)panel.Children.RemoveAt(3);
            foreach(var entry in entries){var actor=users.FirstOrDefault(u=>u.Sub==entry.Actor_sub)?.Display_name??"Administrador";var label=entry.Action switch {"user.updated"=>"Actualizó permisos de una cuenta","invitation.authorized"=>"Autorizó una cuenta","invitation.revoked"=>"Retiró una autorización","project.registered"=>"Registró un proyecto","project.permission.updated"=>"Actualizó acceso a un proyecto","project.storage.configured"=>"Organizó las carpetas de un proyecto","project.cheatguys.linked"=>"Vinculó CheatGuys!","drive.connected"=>"Vinculó Drive del estudio",_=>"Operación administrativa"};Text(panel,$"{DateTimeOffset.FromUnixTimeSeconds(entry.At).LocalDateTime:g} · {actor}\n{label}",14);}
            if(entries.Count==0)Text(panel,"Todavía no hay operaciones registradas.",13,true);
        });
    }
    void RenderDrive(StudioDriveStatus drive)
    {
        var panel=Tab("Drive del estudio");Text(panel,"Almacenamiento del estudio",22);
        Text(panel,drive.Connected?"Cuenta vinculada: "+drive.Connection?.Email:drive.Configured?"La configuración del servidor está lista. Falta autorizar la cuenta oficial de Infinity Brothers.":"Falta configurar el cliente OAuth del servidor.",14);
        Text(panel,"La cuenta del estudio almacena los archivos; cada colaborador conserva su propia identidad. Los permisos de Drive se guardan en el servidor.",13,true);
        var legacy=new CheckBox {Content="Consultar originales que ya existen en Drive (solo lectura)",IsChecked=drive.Connection?.Scope.Contains("/drive.readonly")==true,Margin=new Thickness(0,8,0,12)};panel.Children.Add(legacy);
        Text(panel,"Si activas esta opción, Google pedirá permiso para leer y descargar todos los archivos de la cuenta oficial. La consulta conserva los originales. Sin ella, solo verá los archivos compartidos con esta aplicación o creados por ella.",13,true);
        var connect=Action(panel,drive.Connected?"Revisar autorización en Google":"Autorizar cuenta oficial en Google",async()=>{var uri=await _account.AuthorizeDrive(legacy.IsChecked==true,_closed.Token);System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});_status.Text="Completa la autorización de la cuenta oficial en el navegador y pulsa Actualizar. Todavía no se ha subido ningún guion.";});connect.IsEnabled=drive.Configured;
        if(!drive.Connected)return;
        Text(panel,drive.Connection?.Scope.Contains("/drive.readonly")==true?"Consulta de originales existentes autorizada.":"Acceso limitado a archivos utilizados con esta aplicación.",13,true);
        Text(panel,"Explorar no convierte, modifica ni incorpora documentos automáticamente. La vinculación con la biblioteca y la sincronización se habilitarán después de comprobar la carpeta de destino.",13,true);
        var path=new Stack<(string Id,string Name)>();path.Push(("root","Mi unidad"));
        var navigation=new WrapPanel();panel.Children.Add(navigation);var rows=new StackPanel();panel.Children.Add(rows);
        async Task Load(string? page=null)
        {
            var current=path.Peek();var listing=await _account.DriveFiles(current.Id,page,_closed.Token);
            if(page==null){rows.Children.Clear();navigation.Children.Clear();Text(navigation,current.Name,17);if(path.Count>1)Action(navigation,"← Carpeta anterior",async()=>{path.Pop();await Load();});}
            foreach(var file in listing.Files)
            {
                if(file.MimeType=="application/vnd.google-apps.folder")Action(rows,"Carpeta · "+file.Name,async()=>{path.Push((file.Id,file.Name));await Load();});
                else Text(rows,file.Name,13);
            }
            if(listing.NextPageToken is string next){Button? more=null;more=Action(rows,"Cargar más",async()=>{await Load(next);rows.Children.Remove(more!);});}
            if(listing.Files.Count==0&&page==null)Text(rows,"No hay archivos visibles con los permisos actuales.",13,true);
        }
        Action(panel,"Explorar carpetas y documentos",async()=>await Load());
    }
}
