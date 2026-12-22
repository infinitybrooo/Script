using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;

namespace CheatGuys.Script;
internal sealed class StudioSessionExpiredException():IOException("Tu sesión terminó. Vuelve a entrar desde Cuenta del estudio; tus archivos locales siguen disponibles.");
internal sealed record StudioUser(string Sub,string DisplayName,string Role);
internal sealed record StudioSession(string Session,long ExpiresAt,StudioUser User,bool FoundersReady);
internal sealed record LoginChallenge(string ChallengeId,string Nonce,string ClientId,int ExpiresIn);
internal sealed record StudioIdentity(string Sub,string DisplayName,string Role,bool FoundersReady,string? Picture_url=null,string? Job_title=null,List<string>? Permissions=null);
internal sealed record AdminUser(string Sub,string Email,string Display_name,string Role,int Active,long Verified_at);
internal sealed record StudioInvitation(string Email,string Role,string Status,long Created_at,long Expires_at);
internal sealed record RemoteStudioProject(string Id,string Name,string Provider,string? System_key=null,string? Drive_folder_id=null,string? Drive_folder_name=null,string Storage_state="unconfigured",List<CheatGuys.Script.Core.StudioStorageFolder>? Folders=null,string? Cover_image_base64=null,long Cover_revision=0,List<CheatGuys.Script.Core.ProjectCharacterImage>? Character_images=null,string? Effective_role=null);
internal sealed record StorageChoice(string Key,string Path);
internal sealed record StorageRequest(string Id,string Name,string Mode,string ParentId,string RootName,List<StorageChoice> Folders);
internal sealed record StorageStep(string Path,string? Id,string Name,bool Exists);
internal sealed record StoragePreview(string PlanId,string ProjectId,string ProjectName,string RootName,List<StorageStep> Steps);
internal sealed record StudioPermission(string Project_id,string User_sub,string Role,string Project_name,string Display_name,string Email);
internal sealed record StudioEvent(string Actor_sub,string Action,string? Target_sub,long At);
internal sealed record StudioDriveConnection(string Email,string Scope,long Connected_at);
internal sealed record StudioDriveStatus(bool Configured,bool Connected,StudioDriveConnection? Connection,bool Retryable=false);
internal sealed record StudioDriveAuthorization(string Url);
internal sealed record StudioDriveFile(string Id,string Name,string MimeType,string? ModifiedTime,string? Version);
internal sealed record StudioDriveFiles(List<StudioDriveFile> Files,string? NextPageToken);
internal sealed record StudioApiError(string? Error);
internal sealed partial class StudioAccount
{
    // key: clave de los enlaces que atiende ServeReturn; sin ella la página no ofrece botones.
    internal static string GoogleReturnPage(string pageTitle,bool success,string? key=null)
    {
        static string Action(string path,string key,string label,string icon,bool primary)=>$"""<a class="{(primary?"primary":"ghost")}" rel="noreferrer" href="/{path}?k={Uri.EscapeDataString(key)}"><svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true"><path d="{icon}"/></svg>{label}</a>""";
        const string back="M19 12H5 M11 6l-6 6 6 6",retry="M20 11a8 8 0 0 0-14-4L4 9 M4 4v5h5 M4 13a8 8 0 0 0 14 4l2-2 M20 20v-5h-5";
        var actions=key==null?"":"<nav>"+(success?"":Action("reintentar",key,"Intentar de nuevo",retry,true))+Action("volver",key,"Volver a la app",back,success)+"</nav>";
        static string Embedded(string path)
        {
            using var input=System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/"+path))?.Stream;
            if(input==null)return "";
            using var output=new MemoryStream();
            input.CopyTo(output);
            return Convert.ToBase64String(output.ToArray());
        }
        var theme=StudioThemeService.Palette;
        var color=success?theme.Success:theme.Error;
        var shadow="#"+theme.Veil[3..]+theme.Veil[1..3];
        return $$"""
        <!doctype html>
        <html lang="es"><head>
        <meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
        <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; img-src data:; font-src data:">
        <title>{{WebUtility.HtmlEncode(pageTitle)}}</title>
        <link rel="icon" href="data:,">
        <style>
        @font-face{font-family:Instrument;src:url(data:font/ttf;base64,{{Embedded("Fonts/InstrumentSans-Regular.ttf")}})}
        @font-face{font-family:Instrument;font-weight:600;src:url(data:font/ttf;base64,{{Embedded("Fonts/InstrumentSans-SemiBold.ttf")}})}
        *{box-sizing:border-box}
        body{margin:0;min-height:100vh;display:flex;flex-direction:column;background:{{theme.Background}};color:{{theme.Ink}};font:15px Instrument,system-ui,sans-serif}
        header{display:flex;align-items:center;gap:14px;padding:0 clamp(16px,4vw,48px);height:72px;background:{{theme.Bar}};border-bottom:1px solid {{theme.Line}};font-size:17px;font-weight:600}
        img{height:42px;padding:6px 12px;background:{{theme.Surface}};border:1px solid {{theme.Line}};border-radius:8px}
        main{display:grid;flex:1;place-items:center;padding:24px}
        section{width:min(560px,100%);padding:clamp(18px,5vw,40px);text-align:center;background:{{theme.Surface}};border:1px solid {{theme.Line}};border-radius:10px;box-shadow:0 12px 40px {{shadow}}}
        svg{fill:none;stroke:currentColor;stroke-width:1.75;stroke-linecap:round;stroke-linejoin:round}
        .state{display:grid;place-items:center;margin:0 auto 20px;width:74px;height:74px;border-radius:50%;color:{{color}};border:1px solid;background:color-mix(in srgb,currentColor 14%,{{theme.Surface}})}
        p,footer{margin:0;color:{{theme.Muted}};line-height:1.6}
        strong{font-size:13px;font-weight:600;letter-spacing:.1em;color:{{theme.Muted}}}
        h1{margin:6px 0 12px;font-size:30px;line-height:1.15;font-weight:600;letter-spacing:-.02em}
        h1+p{margin-bottom:8px;color:{{theme.Ink}};font-size:16px;line-height:1.55}
        nav{display:flex;flex-wrap:wrap;justify-content:center;gap:12px;margin-top:26px}
        nav+footer{margin-top:24px}
        a{display:flex;align-items:center;justify-content:center;gap:8px;min-height:48px;padding:0 20px;border-radius:8px;text-decoration:none;transition:background-color 120ms}
        a:focus-visible{outline:2px solid {{theme.Accent}};outline-offset:2px}
        .primary{background:{{theme.Accent}};border:1px solid {{theme.Accent}};color:{{theme.OnAccent}};font-weight:600}
        .primary:hover{background:color-mix(in srgb,{{theme.Accent}} 84%,{{theme.Ink}})}
        .ghost{background:{{theme.Raised}};border:1px solid {{theme.Control}};color:{{theme.Ink}}}
        .ghost:hover{background:{{theme.Hover}}}
        @media(max-width:480px){a{width:100%} }
        footer{display:flex;align-items:center;justify-content:center;gap:8px;margin-top:26px;padding-top:18px;border-top:1px solid {{theme.Line}};font-size:14px}
        @media(prefers-reduced-motion:no-preference){
          section{animation:enter 180ms cubic-bezier(.215,.61,.355,1)}
          @keyframes enter{from{opacity:.3;transform:translateY(6px)} }
        }
        </style></head>
        <body><header><img alt="" src="data:image/png;base64,{{Embedded("infinity-logo.png")}}">Infinity Script</header>
        <main><section role="status">
        <div class="state"><svg width="36" height="36" viewBox="0 0 24 24" aria-hidden="true">
        <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/>
        <path d="{{(success?"m16 11 2 2 4-4":"m17 8 5 5 M22 8l-5 5")}}"/></svg></div>
        <strong>GOOGLE EN WINDOWS</strong>
        <h1>{{(success?"Acceso completado":"No se completó el acceso")}}</h1>
        <p>{{(success?"Ya iniciaste sesión con tu cuenta de Google.":"No pudimos confirmar tu cuenta de Google.")}}</p>
        <p>{{(success?"Vuelve a Infinity Script en Windows. La aplicación continúa automáticamente.":"Vuelve a Infinity Script en Windows para revisar el aviso e intentarlo de nuevo.")}}</p>
        {{actions}}
        <footer><svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="10"/><path d="M12 16v-5 M12 7v.5"/></svg>Puedes cerrar esta pestaña.</footer>
        </section></main></body></html>
        """;
    }

    // Separate staging API; no route or credential of the public CheatGuys site.
    internal static readonly Uri Endpoint=new("https://infinity-script-api-staging.ramonhern11.workers.dev/");
    const string ExpectedClient="942199313029-2aprtaacn915sgmqebu03dcu89gj10kb.apps.googleusercontent.com";
    readonly HttpClient _http;
    readonly ProtectedTokenStore _store;
    internal StudioAccount(string? folder=null,HttpMessageHandler? handler=null,Uri? testEndpoint=null)
    {_http=new HttpClient(handler??new HttpClientHandler()){BaseAddress=testEndpoint??Endpoint,Timeout=TimeSpan.FromMinutes(3)};_store=new(folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","Identity"));}
    StudioSession? _session;
    static readonly JsonSerializerOptions JsonOptions=new(){PropertyNameCaseInsensitive=true};
    internal async Task<bool> HasClient()=>await _store.GetAsync<ClientSecrets>("identity-client") is not null;
    public async Task ImportClient(string path)
    {
        if(new FileInfo(path).Length>1024*1024)throw new IOException("Archivo de configuración demasiado grande.");
        var client=DriveConnection.ValidateClient(await File.ReadAllTextAsync(path));
        if(client.ClientId!=ExpectedClient)throw new IOException("La configuración no corresponde al cliente Windows del editor.");
        await _store.StoreAsync("identity-client",client);
    }
    async Task<StudioSession?> Session()
    {
        _session??=await _store.GetAsync<StudioSession>("session");
        if(_session!=null&&_session.ExpiresAt<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()){await _store.DeleteAsync<StudioSession>("session");_session=null;}
        return _session;
    }
    async Task<T> Request<T>(HttpMethod method,string path,object? body,CancellationToken token,bool authenticated=true)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(path.Contains("project-storage/")?180:30));token=timeout.Token;
        using var request=new HttpRequestMessage(method,path);
        StudioSession? usedSession=null;if(authenticated){usedSession=await Session()??throw new StudioSessionExpiredException();request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",usedSession.Session);}
        if(body!=null)request.Content=JsonContent.Create(body);
        using var response=await _http.SendAsync(request,token);
        if(authenticated&&!ReferenceEquals(usedSession,_session))throw new OperationCanceledException("La cuenta cambió durante la solicitud.");
        if(!response.IsSuccessStatusCode)
        {
            if(response.StatusCode==HttpStatusCode.Unauthorized&&authenticated){_session=null;await _store.DeleteAsync<StudioSession>("session");throw new StudioSessionExpiredException();}
            string? reason=null;
            try{reason=(await response.Content.ReadFromJsonAsync<StudioApiError>(JsonOptions,token))?.Error;}catch(Exception ex)when(ex is JsonException or NotSupportedException){}
            if((path.EndsWith("/season/usage")||path.EndsWith("/assignments?mine=1"))&&(response.StatusCode==HttpStatusCode.NotFound||response.StatusCode==HttpStatusCode.Forbidden)||
               path.EndsWith("/workflow/reviews")&&reason=="invalid_review_action")
                throw new WorkflowApiException((int)response.StatusCode,reason??"");
            if(CheatGuys.Script.Core.WorkflowMessages.IsWorkflow(reason))throw new WorkflowApiException((int)response.StatusCode,reason!);
            var detail=reason switch {
                "character_archived"=>"La ficha está archivada en la producción. Tu borrador local está conservado.",
                "character_revision_changed"=>"La ficha cambió en el estudio. El borrador local está conservado. Abre de nuevo la ficha y compara las versiones.",
                "drive_reauthorization_required"=>"Google requiere renovar el acceso a Drive. En Drive del estudio, elige Revisar autorización en Google.",
                "drive_not_connected"=>"Vincula primero la cuenta oficial desde Drive del estudio.",
                "drive_not_configured"=>"La conexión de Drive todavía no está configurada en el servidor.",
                "drive_unavailable"=>"No se pudo consultar Drive. Comprueba la conexión y los permisos de la cuenta oficial.",
                "account_already_registered"=>"La cuenta ya está registrada o es fundadora. Gestiona su acceso desde Colaboradores.",
                "project_already_registered"=>"Este proyecto ya está registrado. Actualiza la lista de permisos.",
                "manage_registered_user"=>"La autorización ya fue aceptada. Gestiona esta cuenta desde Colaboradores.",
                "administrator_has_all_projects"=>"Los administradores ya tienen acceso a todos los proyectos registrados.",
                "cheatguys_folder_not_found"=>"No se encontró la carpeta CHEATGUYS! en Mi unidad. Selecciona su carpeta existente al configurar el proyecto.",
                "project_root_immutable"=>"Este proyecto ya tiene una carpeta principal. Puedes añadir destinos sin mover sus archivos; conserva esa raíz.",
                "folder_already_linked"=>"Esta carpeta ya pertenece a otro proyecto del estudio. Elige una carpeta independiente.",
                "project_name_taken"=>"Ya existe un proyecto del estudio con ese nombre. Abre su registro o elige otro nombre.",
                "choose_existing_folder"=>"Ya existe una carpeta con ese nombre. Elige Usar carpeta existente para revisarla y vincularla.",
                "duplicate_drive_folders"=>"Hay varias carpetas con el mismo nombre. Selecciona la carpeta exacta desde el explorador de Drive.",
                "storage_plan_expired"=>"La revisión de carpetas ha caducado. Vuelve a Revisar antes de guardar.",
                "storage_preview_changed"=>"Las carpetas cambiaron desde la revisión. Revisa de nuevo la estructura; no se sobrescribieron archivos.",
                "project_storage_busy"=>"Otro proceso está preparando este proyecto. Espera un momento y actualiza para continuar.",
                "drive_folder_write_denied"=>"Google no permite crear carpetas en ese destino. Revisa los permisos de la cuenta oficial o elige otro destino.",
                "invalid_folder_name" or "invalid_storage_spec" or "folder_depth_exceeded" or "ambiguous_folder_case"=>"Revisa los nombres y las rutas de las carpetas. Usa nombres distintos, sin segmentos vacíos ni puntos de navegación.",
                _=>null};
            if(detail!=null)throw new IOException(detail);
            throw new IOException(response.StatusCode switch {HttpStatusCode.Unauthorized=>"La sesión caducó o la identidad no pudo verificarse. Vuelve a iniciar con Google.",HttpStatusCode.Forbidden=>"Esta cuenta no está autorizada para esta operación.",HttpStatusCode.NotFound=>"El usuario, proyecto o autorización ya no está disponible. Actualiza la lista.",HttpStatusCode.BadRequest=>"Revisa el correo, el proyecto y el rol seleccionados.",HttpStatusCode.Conflict=>"No se pudo aplicar: la cuenta o el proyecto ya están registrados, o el cambio afecta a un administrador protegido. Actualiza la lista y revisa la selección.",HttpStatusCode.ServiceUnavailable=>"El servicio de identidad aún no está configurado.",_=>"No se completó la operación con el servicio del estudio."});
        }
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions,token)??throw new IOException("Respuesta del estudio no válida.");
    }
    internal async Task<StudioIdentity?> Current(CancellationToken token)
    {if(await Session()==null)return null;try{return await Request<StudioIdentity>(HttpMethod.Get,"v1/me",null,token);}catch(StudioSessionExpiredException){return null;}}
    CancellationTokenSource? _returnPage;
    // Atiende los botones de la página de retorno: 204 deja la página quieta y el aviso llega a la ventana que inició el acceso.
    internal static async Task ServeReturn(HttpListener listener,string key,bool canRetry,Func<bool,Task> returned,CancellationToken token)
    {
        using var stop=token.Register(listener.Close);
        try
        {
            while(true)
            {
                var context=await listener.GetContextAsync();var path=context.Request.Url?.AbsolutePath;
                var retry=canRetry&&path=="/reintentar";var valid=context.Request.HttpMethod=="GET"&&context.Request.QueryString["k"]==key&&(retry||path=="/volver");
                context.Response.StatusCode=valid?204:404;context.Response.Headers["Cache-Control"]="no-store";context.Response.Close();
                if(!valid)continue;
                await returned(retry);if(retry)return;
            }
        }
        catch(Exception ex)when(ex is HttpListenerException or ObjectDisposedException or InvalidOperationException){}
        finally{listener.Close();}
    }
    // onReturn(true) pide repetir el acceso; onReturn(false), traer la aplicación al frente.
    internal async Task SignIn(CancellationToken token,Action<bool>? onReturn=null)
    {
        _returnPage?.Cancel();_returnPage=null;
        var client=await _store.GetAsync<ClientSecrets>("identity-client");if(client==null)throw new IOException("Primero importa el JSON del cliente OAuth Windows. Se protege para tu usuario y queda fuera de los guiones.");
        var challenge=await Request<LoginChallenge>(HttpMethod.Post,"v1/auth/challenge",new{},token,false);
        if(challenge.ClientId!=ExpectedClient||client.ClientId!=challenge.ClientId)throw new IOException("Configuración de identidad no coincidente.");
        var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();var port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
        var redirect=$"http://127.0.0.1:{port}/";var listener=new HttpListener();var serving=false;
        try{
        listener.Prefixes.Add(redirect);listener.Start();
        using var cancel=token.Register(()=>listener.Stop());
        static string B64(byte[] b)=>Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');
        var verifier=B64(RandomNumberGenerator.GetBytes(32));var state=B64(RandomNumberGenerator.GetBytes(32));
        var values=new Dictionary<string,string>{{"client_id",client.ClientId},{"redirect_uri",redirect},{"response_type","code"},{"scope","openid email profile"},{"state",state},{"nonce",challenge.Nonce},{"code_challenge",B64(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)))},{"code_challenge_method","S256"},{"prompt","select_account"}};
        var authorize="https://accounts.google.com/o/oauth2/v2/auth?"+string.Join("&",values.Select(p=>Uri.EscapeDataString(p.Key)+"="+Uri.EscapeDataString(p.Value)));
        var browser=new OAuthBrowserWindow(authorize);
        HttpListenerContext context;
        try{context=await listener.GetContextAsync().WaitAsync(token);}catch(HttpListenerException)when(token.IsCancellationRequested){throw new OperationCanceledException(token);}
        var accepted=context.Request.QueryString["state"]==state&&context.Request.QueryString["error"]==null;
        var code=context.Request.QueryString["code"];
        var pageTitle="Infinity Script · Acceso "+Guid.NewGuid().ToString("N");
        async Task FinishPage(bool success){
            var key=onReturn==null?null:B64(RandomNumberGenerator.GetBytes(32));
            var html=Encoding.UTF8.GetBytes(GoogleReturnPage(pageTitle,success,key));
            context.Response.ContentType="text/html; charset=utf-8";context.Response.StatusCode=success?200:400;context.Response.Headers["Cache-Control"]="no-store";context.Response.ContentLength64=html.Length;await context.Response.OutputStream.WriteAsync(html);context.Response.Close();
            if(key!=null){
                var lifetime=_returnPage=new CancellationTokenSource(TimeSpan.FromMinutes(30));serving=true;
                _=ServeReturn(listener,key,!success,async retry=>{await browser.CloseVerified(pageTitle);onReturn!(retry);},lifetime.Token);
            }
            if(success)await browser.CloseVerified(pageTitle);
        }
        try{
        if(!accepted||string.IsNullOrEmpty(code))throw new IOException("Se canceló el acceso o el retorno no es válido.");
        using var exchange=new HttpRequestMessage(HttpMethod.Post,"https://oauth2.googleapis.com/token"){Content=new FormUrlEncodedContent(new Dictionary<string,string>{{"code",code},{"client_id",client.ClientId},{"client_secret",client.ClientSecret},{"redirect_uri",redirect},{"grant_type","authorization_code"},{"code_verifier",verifier}})};
        using var result=await _http.SendAsync(exchange,token);if(!result.IsSuccessStatusCode)throw new IOException("Google no completó la autorización. Comprueba el cliente OAuth y la cuenta elegida.");
        using var identity=JsonDocument.Parse(await result.Content.ReadAsStringAsync(token));var idToken=identity.RootElement.GetProperty("id_token").GetString()!;
        var sessionResult=await Request<StudioSession>(HttpMethod.Post,"v1/session",new {idToken,challengeId=challenge.ChallengeId,nonce=challenge.Nonce},token,false);
        await _store.StoreAsync("session",sessionResult);_session=sessionResult;
        }catch{await FinishPage(false);throw;}
        await FinishPage(true);
        }finally{if(!serving)listener.Close();}
    }
    internal async Task SignOut(CancellationToken token)
    {try{if(await Session()!=null)await Request<JsonElement>(HttpMethod.Post,"v1/logout",new{},token);}finally{_session=null;await _store.DeleteAsync<StudioSession>("session");}}
    internal Task<List<AdminUser>> Users(CancellationToken token)=>Request<List<AdminUser>>(HttpMethod.Get,"v1/admin/users",null,token);
    internal Task<JsonElement> UpdateUser(AdminUser user,string role,bool active,CancellationToken token)=>Request<JsonElement>(HttpMethod.Patch,"v1/admin/user",new {sub=user.Sub,role,active},token);
    internal Task<JsonElement> Events(CancellationToken token)=>Request<JsonElement>(HttpMethod.Get,"v1/admin/events",null,token);
    internal Task<List<StudioEvent>> Activity(CancellationToken token)=>Request<List<StudioEvent>>(HttpMethod.Get,"v1/admin/events",null,token);
    internal Task<List<StudioInvitation>> Invitations(CancellationToken token)=>Request<List<StudioInvitation>>(HttpMethod.Get,"v1/admin/invitations",null,token);
    internal Task<JsonElement> Authorize(string email,string role,CancellationToken token)=>Request<JsonElement>(HttpMethod.Post,"v1/admin/invitations",new {email,role},token);
    internal Task<JsonElement> RevokeInvitation(string email,CancellationToken token)=>Request<JsonElement>(HttpMethod.Patch,"v1/admin/invitation",new {email},token);
    internal Task<List<RemoteStudioProject>> Projects(CancellationToken token)=>Request<List<RemoteStudioProject>>(HttpMethod.Get,"v1/projects",null,token);
    internal Task<RemoteStudioProject> EnsureCheatGuys(Guid? preferredId,CancellationToken token)=>Request<RemoteStudioProject>(HttpMethod.Post,"v1/admin/projects/ensure-cheatguys",new {preferredId=preferredId?.ToString()},token);
    internal Task<StoragePreview> PreviewStorage(StorageRequest spec,CancellationToken token)=>Request<StoragePreview>(HttpMethod.Post,"v1/admin/project-storage/preview",spec,token);
    internal async Task<RemoteStudioProject> CommitStorage(string planId,CancellationToken token,Action<int,int>? progress=null)
    {
        for(var attempt=0;attempt<32;attempt++){var result=await Request<JsonElement>(HttpMethod.Post,"v1/admin/project-storage/commit",new {planId},token);if(result.TryGetProperty("pending",out var pending)&&pending.GetBoolean()){progress?.Invoke(result.GetProperty("completed").GetInt32(),result.GetProperty("total").GetInt32());await Task.Delay(100,token);continue;}return result.Deserialize<RemoteStudioProject>(JsonOptions)??throw new IOException("Respuesta de proyecto inválida.");}throw new IOException("La configuración sigue pendiente. Actualiza el estudio y elige Reanudar configuración.");
    }
    internal Task<StoragePreview> ResumeStorage(string projectId,CancellationToken token)=>Request<StoragePreview>(HttpMethod.Post,"v1/admin/project-storage/resume",new {projectId},token);
    internal Task<JsonElement> RegisterProject(Guid id,string name,CancellationToken token)=>Request<JsonElement>(HttpMethod.Post,"v1/admin/projects",new {id=id.ToString(),name},token);
    internal Task<List<StudioPermission>> Permissions(CancellationToken token)=>Request<List<StudioPermission>>(HttpMethod.Get,"v1/admin/permissions",null,token);
    internal Task<JsonElement> SetPermission(string projectId,string sub,string? role,CancellationToken token)=>Request<JsonElement>(HttpMethod.Patch,"v1/admin/permission",new {projectId,sub,role},token);
    internal Task<StudioDriveStatus> DriveStatus(CancellationToken token)=>Request<StudioDriveStatus>(HttpMethod.Get,"v1/admin/drive/status",null,token);
    internal async Task<Uri> AuthorizeDrive(bool legacyRead,CancellationToken token)
    {
        var value=await Request<StudioDriveAuthorization>(HttpMethod.Post,"v1/admin/drive/authorize",new {legacyRead},token);
        if(!Uri.TryCreate(value.Url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="accounts.google.com"||uri.AbsolutePath!="/o/oauth2/v2/auth")throw new IOException("El servicio devolvió un destino de autorización no válido.");return uri;
    }
    internal Task<StudioDriveFiles> DriveFiles(string parent,string? page,CancellationToken token)=>Request<StudioDriveFiles>(HttpMethod.Get,"v1/admin/drive/files?parent="+Uri.EscapeDataString(parent)+(page==null?"":"&pageToken="+Uri.EscapeDataString(page)),null,token);
}
