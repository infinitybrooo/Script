using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace CheatGuys.Script;

// Google se canjea en el servidor (/v1/mobile/*); Windows solo recibe el retorno en 127.0.0.1. Sin WPF para poder probarlo.
internal static class WindowsSignIn
{
    const string Unreachable="No se pudo confirmar el acceso con el servicio del estudio. Revisa la conexión e inténtalo de nuevo.";
    const string Expired="El acceso caducó. Pulsa Iniciar con Google para intentarlo de nuevo.";
    // save recibe la sesión ya validada. finish responde al navegador y devuelve true si se queda con el receptor local.
    internal static async Task Run(HttpClient http,Action<string> openBrowser,Func<JsonElement,Task> save,
        Func<HttpListener,HttpListenerContext,bool,Task<bool>> finish,CancellationToken token,TimeSpan? limit=null,TimeSpan? retryDelay=null)
    {
        using var expiry=CancellationTokenSource.CreateLinkedTokenSource(token);expiry.CancelAfter(limit??TimeSpan.FromMinutes(5));
        var probe=new TcpListener(IPAddress.Loopback,0);probe.Start();var port=((IPEndPoint)probe.LocalEndpoint).Port;probe.Stop();
        var listener=new HttpListener();var kept=false;
        try
        {
            listener.Prefixes.Add($"http://127.0.0.1:{port}/");listener.Start();
            var proof=Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            var proofHash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(proof))).ToLowerInvariant();
            var (status,start)=await Post(http,"v1/mobile/start",new{proofHash,returnToWindows=port},expiry.Token);
            if(status==HttpStatusCode.TooManyRequests)throw new IOException("Hay demasiados intentos de acceso. Espera un minuto e inténtalo de nuevo.");
            if(status!=HttpStatusCode.OK)throw new IOException("El servicio del estudio no pudo iniciar el acceso con Google.");
            var id=Text(start,"id");
            if(id==null||!Uri.TryCreate(Text(start,"url"),UriKind.Absolute,out var google)||google.Scheme!="https"||google.Host!="accounts.google.com"||google.UserInfo.Length>0||google.AbsolutePath!="/o/oauth2/v2/auth")
                throw new IOException("El servicio devolvió un destino de autorización no válido.");
            openBrowser(google.AbsoluteUri);
            HttpListenerContext context;
            while(true)
            {
                context=await listener.GetContextAsync().WaitAsync(expiry.Token);
                var query=context.Request.QueryString;
                if(context.Request.HttpMethod=="GET"&&context.Request.Url?.AbsolutePath=="/"&&query["login_id"]==id&&query["status"] is "complete" or "failed")break;
                try{context.Response.StatusCode=404;context.Response.Close();}catch(HttpListenerException){}
            }
            try
            {
                var complete=context.Request.QueryString["status"]=="complete";
                var session=await Poll(http,complete?new{id,proof,ticket=context.Request.QueryString["ticket"],retainResult=true}:new{id,proof,retainResult=true},retryDelay??TimeSpan.FromSeconds(1),expiry.Token);
                if(!complete||!Valid(session))throw new IOException("Google no completó el acceso. Inténtalo de nuevo.");
                await save(session);
                // La sesión ya está guardada; si la confirmación falla, el resultado caduca solo en el servidor.
                try{await Post(http,"v1/mobile/ack",new{id,proof},expiry.Token);}catch(Exception ex)when(ex is HttpRequestException or IOException or OperationCanceledException){}
            }
            catch{kept=await finish(listener,context,false);throw;}
            kept=await finish(listener,context,true);
        }
        catch(OperationCanceledException)when(expiry.IsCancellationRequested&&!token.IsCancellationRequested){throw new IOException(Expired);}
        finally{if(!kept)listener.Close();}
    }
    static async Task<JsonElement> Poll(HttpClient http,object body,TimeSpan delay,CancellationToken token)
    {
        for(var attempt=1;;attempt++)
        {
            try
            {
                var (status,data)=await Post(http,"v1/mobile/poll",body,token);
                if(status==HttpStatusCode.OK)return data;
                if(status!=HttpStatusCode.Accepted&&(int)status<500)throw new IOException(Text(data,"error") switch
                {
                    "user_not_authorized"=>"Esta cuenta no está autorizada para el estudio.",
                    "login_cancelled"=>"Se canceló el acceso con Google. Puedes intentarlo de nuevo.",
                    "login_expired" or "login_already_used" or "invalid_ticket"=>Expired,
                    _=>"Google no completó el acceso. Inténtalo de nuevo."
                });
            }
            catch(Exception ex)when(ex is HttpRequestException or HttpIOException||ex is OperationCanceledException&&!token.IsCancellationRequested){}
            if(attempt==4)throw new IOException(Unreachable);
            await Task.Delay(delay,token);
        }
    }
    static async Task<(HttpStatusCode Status,JsonElement Body)> Post(HttpClient http,string path,object body,CancellationToken token)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var response=await http.PostAsJsonAsync(path,body,timeout.Token);
        JsonElement value=default;
        try{value=await response.Content.ReadFromJsonAsync<JsonElement>(timeout.Token);}catch(JsonException){}
        return (response.StatusCode,value);
    }
    static string? Text(JsonElement value,string name)=>value.ValueKind==JsonValueKind.Object&&value.TryGetProperty(name,out var field)&&field.ValueKind==JsonValueKind.String?field.GetString():null;
    static bool Valid(JsonElement value)=>Text(value,"session") is {Length:64} session&&session.All(char.IsAsciiHexDigitLower)
        &&value.TryGetProperty("expiresAt",out var expires)&&expires.ValueKind==JsonValueKind.Number&&expires.TryGetInt64(out var at)&&at>DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        &&value.TryGetProperty("user",out var user)&&!string.IsNullOrEmpty(Text(user,"sub"));
}
