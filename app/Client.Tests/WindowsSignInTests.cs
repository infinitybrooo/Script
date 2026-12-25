using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script;

static class WindowsSignInTests
{
 const string Id="11111111-1111-4111-8111-111111111111";
 static readonly string Ticket=new('c',64),Session=new('d',64);
 // Servicio simulado y navegador inyectado: solo el receptor 127.0.0.1 es real.
 sealed class Studio:HttpMessageHandler
 {
  public readonly List<string> Paths=[];public int Port,Offline;public string? Error,Proof;public bool AckFails;
  public string Url="https://accounts.google.com/o/oauth2/v2/auth?state=fixture";
  string? proofHash;
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
  {
   var path=request.RequestUri!.AbsolutePath;Paths.Add(path);var body=await request.Content!.ReadFromJsonAsync<JsonElement>(token);
   static HttpResponseMessage Json(object value,HttpStatusCode status=HttpStatusCode.OK)=>new(status){Content=JsonContent.Create(value)};
   if(path=="/v1/mobile/start"){Port=body.GetProperty("returnToWindows").GetInt32();proofHash=body.GetProperty("proofHash").GetString();return Json(new{id=Id,url=Url,expiresIn=300});}
   Proof=body.GetProperty("proof").GetString();
   if(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Proof!))).ToLowerInvariant()!=proofHash)return Json(new{error="login_expired"},HttpStatusCode.Unauthorized);
   if(path=="/v1/mobile/ack")return AckFails?throw new HttpRequestException("sin red"):Json(new{completed=true});
   if(Offline-->0)throw new HttpRequestException("sin red");
   if(Error!=null)return Json(new{error=Error},HttpStatusCode.Forbidden);
   if(!body.TryGetProperty("ticket",out var ticket)||ticket.GetString()!=Ticket||!body.GetProperty("retainResult").GetBoolean())return Json(new{error="invalid_ticket"},HttpStatusCode.Unauthorized);
   return Json(new{session=Session,expiresAt=DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds(),user=new{sub="member",displayName="Ensayo",role="editor"},foundersReady=true});
  }
 }
 sealed record Result(Exception? Error,string Stored,List<bool> Pages,List<int> Foreign,string? Opened);
 static async Task<Result> SignIn(Studio studio,string status="complete",bool returns=true,CancellationTokenSource? cancel=null,TimeSpan? limit=null)
 {
  var stored="sesión anterior";var pages=new List<bool>();var foreign=new List<int>();string? opened=null;Task browser=Task.CompletedTask;Exception? error=null;
  async Task Browse()
  {
   using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(10)};var origin=$"http://127.0.0.1:{studio.Port}/";
   async Task<int> Get(string path){using var response=await client.GetAsync(origin+path);return (int)response.StatusCode;}
   foreign.Add(await Get("favicon.ico"));foreign.Add(await Get("?login_id=otra&status=complete&ticket="+Ticket));foreign.Add(await Get("volver?login_id="+Id+"&status=complete"));foreign.Add(await Get("?login_id="+Id+"&status=otro"));
   using(var post=await client.PostAsync(origin+"?login_id="+Id+"&status=complete",null))foreign.Add((int)post.StatusCode);
   if(returns)await Get("?login_id="+Id+"&status="+status+(status=="complete"?"&ticket="+Ticket:""));
   else cancel?.Cancel();
  }
  using var http=new HttpClient(studio){BaseAddress=new("https://studio.example.test/")};
  try
  {
   await WindowsSignIn.Run(http,url=>{opened=url;browser=Task.Run(Browse);},
    value=>{stored=value.GetProperty("session").GetString()!;return Task.CompletedTask;},
    (_,context,success)=>{pages.Add(success);context.Response.Close();return Task.FromResult(false);},
    cancel?.Token??CancellationToken.None,limit,TimeSpan.FromMilliseconds(1)).WaitAsync(TimeSpan.FromSeconds(30));
  }
  catch(Exception ex){error=ex;}
  await browser.WaitAsync(TimeSpan.FromSeconds(30));
  return new(error,stored,pages,foreign,opened);
 }
 public static async Task Run(Action<bool,string> check)
 {
  var studio=new Studio();var done=await SignIn(studio);
  check(done.Error==null&&done.Stored==Session&&done.Pages.SequenceEqual([true])&&done.Opened==studio.Url&&studio.Paths.SequenceEqual(["/v1/mobile/start","/v1/mobile/poll","/v1/mobile/ack"]),"Windows: un perfil limpio inicia con Google solo mediante el servidor, sin archivo de configuración");
  check(studio.Proof is {Length:64}&&!done.Opened!.Contains(studio.Proof),"Windows: la prueba del acceso es de 64 hex y no viaja al navegador");
  check(done.Foreign.SequenceEqual([404,404,404,404,404]),"Windows: el receptor local ignora con 404 las peticiones ajenas y sigue esperando");
  using(var closed=new HttpClient{Timeout=TimeSpan.FromSeconds(3)}){var refused=false;try{using var response=await closed.GetAsync($"http://127.0.0.1:{studio.Port}/");refused=response.StatusCode!=HttpStatusCode.OK;}catch(Exception ex)when(ex is HttpRequestException or TaskCanceledException){refused=true;}check(refused,"Windows: el receptor local se cierra al terminar");}

  foreach(var (reason,message) in new[]{("user_not_authorized","Esta cuenta no está autorizada para el estudio."),("login_cancelled","Se canceló el acceso con Google. Puedes intentarlo de nuevo."),("login_expired","El acceso caducó. Pulsa Iniciar con Google para intentarlo de nuevo.")})
  {
   var failed=await SignIn(new Studio{Error=reason},"failed");
   check(failed.Error is IOException&&failed.Error.Message==message&&failed.Stored=="sesión anterior"&&failed.Pages.SequenceEqual([false]),"Windows: "+reason+" explica el motivo y conserva la sesión anterior");
  }

  using var cancel=new CancellationTokenSource();var cancelled=await SignIn(new Studio(),returns:false,cancel:cancel);
  check(cancelled.Error is OperationCanceledException&&cancelled.Stored=="sesión anterior"&&cancelled.Pages.Count==0,"Windows: cancelar la espera conserva la sesión anterior");
  var late=await SignIn(new Studio(),returns:false,limit:TimeSpan.FromSeconds(3));
  check(late.Error is IOException&&late.Error.Message.StartsWith("El acceso caducó")&&late.Stored=="sesión anterior","Windows: el límite total del acceso se avisa como caducado");

  var unconfirmed=await SignIn(new Studio{AckFails=true});
  check(unconfirmed.Error==null&&unconfirmed.Stored==Session&&unconfirmed.Pages.SequenceEqual([true]),"Windows: un fallo al confirmar no invalida el acceso ya guardado");
  var flaky=new Studio{Offline=2};var retried=await SignIn(flaky);
  check(retried.Error==null&&retried.Stored==Session&&flaky.Paths.Count(p=>p=="/v1/mobile/poll")==3,"Windows: reintenta la entrega ante fallos transitorios de red");
  var offline=new Studio{Offline=100};var lost=await SignIn(offline);
  check(lost.Error is IOException&&lost.Stored=="sesión anterior"&&offline.Paths.Count(p=>p=="/v1/mobile/poll")==4&&lost.Pages.SequenceEqual([false]),"Windows: sin red tras varios intentos conserva la sesión anterior");

  foreach(var url in new[]{"http://accounts.google.com/o/oauth2/v2/auth","https://accounts.google.com.example.test/o/oauth2/v2/auth","https://user@accounts.google.com/o/oauth2/v2/auth","https://accounts.google.com/otra"})
  {
   using var http=new HttpClient(new Studio{Url=url}){BaseAddress=new("https://studio.example.test/")};var opened=false;Exception? error=null;
   try{await WindowsSignIn.Run(http,_=>opened=true,_=>Task.CompletedTask,(_,_,_)=>Task.FromResult(false),CancellationToken.None);}catch(IOException ex){error=ex;}
   check(error!=null&&!opened,"Windows: rechaza abrir "+url);
  }
 }
}
