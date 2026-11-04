using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;
internal sealed class StudioAccountWindow:Window
{
    readonly StudioAccount _account;
    readonly IReadOnlyList<StudioProject> _localProjects;
    readonly TextBlock _status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,18)};
    readonly TabControl _tabs=new(){Margin=new Thickness(0,8,0,0)};
    readonly WrapPanel _actions=new();
    readonly CancellationTokenSource _closed=new();
    bool _busy;
    record Choice(string? Value,string Label){public override string ToString()=>Label;}
    static readonly Choice[] Roles=[new("administrator","Administrador"),new("editor","Editor"),new("commenter","Comentarista"),new("reader","Lector")];
    internal string StatusText=>_status.Text;
    internal int AdminTabCount=>_tabs.Items.Count;
    public StudioAccountWindow(StudioAccount account,IReadOnlyList<StudioProject>? localProjects=null)
    {
        _account=account;_localProjects=localProjects??[];
        Title="Cuenta y administración · Infinity Brothers";Width=1000;Height=760;MinWidth=760;MinHeight=560;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);
        var layout=new DockPanel {Margin=new Thickness(28)};Content=layout;
        var header=new StackPanel();DockPanel.SetDock(header,Dock.Top);layout.Children.Add(header);
        Text(header,"Cuenta del estudio",28);Text(header,"Servicio independiente de pruebas · los documentos locales siguen disponibles.",13,true);
        header.Children.Add(_actions);
        Action(_actions,"Configurar cliente Windows…",async()=>{var pick=new OpenFileDialog {Title="JSON OAuth de escritorio · almacenamiento protegido",Filter="Configuración OAuth|*.json"};if(pick.ShowDialog(this)==true){await _account.ImportClient(pick.FileName);await Refresh();}});
        Action(_actions,"Iniciar con Google",async()=>{using var timeout=CancellationTokenSource.CreateLinkedTokenSource(_closed.Token);timeout.CancelAfter(TimeSpan.FromMinutes(3));_status.Text="Elige tu cuenta en el navegador. Esperando autorización…";await _account.SignIn(timeout.Token);await Refresh();});
        Action(_actions,"Cerrar sesión",async()=>{await _account.SignOut(_closed.Token);await Refresh();});Action(_actions,"Actualizar",Refresh);
        header.Children.Add(_status);layout.Children.Add(_tabs);
        Loaded+=async(_,_)=>await Run(Refresh);Closed+=(_,_)=>_closed.Cancel();
    }
    static void Text(Panel parent,string text,int size=14,bool muted=false)
    {parent.Children.Add(new TextBlock {Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=(Brush)Application.Current.FindResource(muted?"Muted":"Ink"),Margin=new Thickness(0,0,0,12)});}
    Button Action(Panel parent,string title,Func<Task> action)
    {var button=new Button {Content=title,Margin=new Thickness(0,0,8,8)};button.Click+=async(_,_)=>await Run(action);parent.Children.Add(button);return button;}
    static ComboBox RolePicker(string selected,bool includeAdmin=true,bool includeNone=false)
    {var choices=Roles.Where(r=>includeAdmin||r.Value!="administrator").ToList();if(includeNone)choices.Insert(0,new(null,"Sin acceso"));return new ComboBox {ItemsSource=choices,SelectedItem=choices.FirstOrDefault(r=>r.Value==selected)??choices[0],MinWidth=160,Margin=new Thickness(0,0,12,8)};}
    static string? Role(ComboBox picker)=>(picker.SelectedItem as Choice)?.Value;
    StackPanel Tab(string label)
    {var content=new StackPanel {Margin=new Thickness(18)};_tabs.Items.Add(new TabItem {Header=label,Content=new ScrollViewer {Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled}});return content;}
    async Task Run(Func<Task> action)
    {
        if(_busy)return;_busy=true;_actions.IsEnabled=false;_tabs.IsEnabled=false;
        try{await action();}catch(OperationCanceledException){if(!_closed.IsCancellationRequested)_status.Text="Operación cancelada. Puedes volver a intentarlo.";}
        catch(Exception ex){if(!_closed.IsCancellationRequested)_status.Text=ex.Message;}
        finally{_busy=false;_actions.IsEnabled=true;_tabs.IsEnabled=true;}
    }
    internal async Task Refresh()
    {
        var selected=_tabs.SelectedIndex;_tabs.Items.Clear();
        var identity=await _account.Current(_closed.Token);
        if(identity==null){_status.Text=await _account.HasClient()?"Cliente Windows configurado. Inicia con Google para acceder a los proyectos y permisos del estudio.":"Configura el cliente Windows una sola vez y después inicia con Google. No necesitas una cuenta para escribir documentos locales.";return;}
        _status.Text=$"{identity.DisplayName} · {Roles.FirstOrDefault(r=>r.Value==identity.Role)?.Label??identity.Role}\n"+(identity.FoundersReady?"Ambas cuentas fundadoras verificadas. Las restricciones locales aún no se activan automáticamente.":"Falta verificar la segunda cuenta fundadora. Las restricciones locales permanecen desactivadas.");
        if(identity.Role!="administrator"){Text(Tab("Mi cuenta"),"Tu administrador gestiona las autorizaciones del estudio y los permisos de cada proyecto.");return;}
        var users=await _account.Users(_closed.Token);
        var invitations=await _account.Invitations(_closed.Token);
        var projects=await _account.Projects(_closed.Token);
        var permissions=await _account.Permissions(_closed.Token);
        var drive=await _account.DriveStatus(_closed.Token);
        RenderUsers(users);RenderInvitations(invitations);RenderProjects(projects,users,permissions);RenderDrive(drive);RenderActivity(users);
        _tabs.SelectedIndex=Math.Clamp(selected,0,_tabs.Items.Count-1);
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
        var panel=Tab("Autorizar cuentas");Text(panel,"Autorizar una cuenta Google",22);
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
    void RenderProjects(List<RemoteStudioProject> projects,List<AdminUser> users,List<StudioPermission> permissions)
    {
        var panel=Tab("Permisos por proyecto");Text(panel,"Acceso a las producciones",22);
        Text(panel,"Los administradores acceden a todos los proyectos registrados. Los demás colaboradores necesitan una asignación. Estos permisos protegen el servicio del estudio; la copia local sigue disponible durante las pruebas.",13,true);
        var pending=_localProjects.Where(p=>!projects.Any(r=>r.Id==p.ProjectId.ToString())).ToList();
        if(pending.Count>0)
        {
            Text(panel,"Registrar un proyecto local para administrar sus permisos",14);
            var local=new ComboBox {ItemsSource=pending,DisplayMemberPath="Name",SelectedIndex=0,Margin=new Thickness(0,0,0,12)};AutomationProperties.SetName(local,"Proyecto local para registrar");panel.Children.Add(local);
            Action(panel,"Registrar proyecto en el estudio",async()=>{if(local.SelectedItem is StudioProject p){await _account.RegisterProject(p.ProjectId,p.Name,_closed.Token);await Refresh();}});
            Text(panel,"Registra solo su identificador y nombre; no sube guiones, fichas ni carátulas a Drive.",12,true);
        }
        foreach(var project in projects)
        {
            Text(panel,project.Name,19);Text(panel,"Almacenamiento "+project.Provider+" · Drive central pendiente",12,true);
            var candidates=users.Where(u=>u.Role!="administrator").ToList();
            foreach(var user in candidates)
            {
                var row=new WrapPanel {Margin=new Thickness(0,4,0,10)};panel.Children.Add(row);
                row.Children.Add(new TextBlock {Text=user.Display_name+(user.Active==1?"":" · bloqueado"),Width=230,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,12,0)});
                var assignment=permissions.FirstOrDefault(p=>p.Project_id==project.Id&&p.User_sub==user.Sub);
                var role=RolePicker(assignment?.Role??"",false,true);AutomationProperties.SetName(role,"Acceso de "+user.Display_name+" a "+project.Name);row.Children.Add(role);
                Action(row,"Guardar acceso",async()=>{await _account.SetPermission(project.Id,user.Sub,Role(role),_closed.Token);await Refresh();});
            }
            if(candidates.Count==0)Text(panel,"Autoriza una cuenta y espera su primer inicio para asignarle acceso.",13,true);
        }
        if(projects.Count==0&&pending.Count==0)Text(panel,"Crea primero un proyecto desde Inicio. Después podrás registrarlo aquí.",13,true);
    }
    void RenderActivity(List<AdminUser> users)
    {
        var panel=Tab("Actividad");Text(panel,"Historial administrativo",22);Text(panel,"Últimas 100 operaciones. La lista no contiene credenciales ni tokens.",13,true);
        Action(panel,"Cargar actividad",async()=>{
            var entries=await _account.Activity(_closed.Token);
            while(panel.Children.Count>3)panel.Children.RemoveAt(3);
            foreach(var entry in entries){var actor=users.FirstOrDefault(u=>u.Sub==entry.Actor_sub)?.Display_name??"Administrador";var label=entry.Action switch {"user.updated"=>"Actualizó permisos de una cuenta","invitation.authorized"=>"Autorizó una cuenta","invitation.revoked"=>"Retiró una autorización","project.registered"=>"Registró un proyecto","project.permission.updated"=>"Actualizó acceso a un proyecto",_=>entry.Action};Text(panel,$"{DateTimeOffset.FromUnixTimeSeconds(entry.At).LocalDateTime:g} · {actor}\n{label}",14);}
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
