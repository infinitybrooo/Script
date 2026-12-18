using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;

static class DriveChecks
{
    sealed class Handler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send):HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>send(request,token); }
    static HttpResponseMessage Json(object value)=>new(HttpStatusCode.OK){Content=new StringContent(JsonSerializer.Serialize(value),Encoding.UTF8,"application/json")};
    static async Task<bool> Reject<T>(Func<Task> run) where T:Exception
    {try{await run();return false;}catch(T){return true;}}
    public static async Task Run(Action<bool,string> check)
    {
        var project=new ScriptProject {Title="Prueba Drive ñ"};
        var bytes=Encoding.UTF8.GetBytes(ProjectCodec.Encode(project));
        var md5=Convert.ToHexString(MD5.HashData(bytes));
        var backup=new DriveBackup("backup_123","ensayo.cgs.json",md5,bytes.Length,null);
        using var http=new HttpClient(new Handler(async (request,token)=>
        {
            check(request.Headers.Authorization?.ToString()=="Bearer dummy-test-token","Drive añade autorización sin persistirla en el guion");
            if(request.Method==HttpMethod.Post)
            {
                var parts=((MultipartContent)request.Content!).ToArray();
                var metadata=JsonDocument.Parse(await parts[0].ReadAsStringAsync(token));
                check(request.RequestUri!.AbsolutePath=="/upload/drive/v3/files"&&parts.Length==2&&metadata.RootElement.GetProperty("appProperties").GetProperty("cheatguysApp").GetString()=="script","Drive crea una copia etiquetada en lugar de sobrescribir originales");
                check((await parts[1].ReadAsByteArrayAsync(token)).SequenceEqual(bytes),"respaldo sube el JSON completo sin modificarlo");
                return Json(new {id=backup.Id,name=backup.Name,md5Checksum=md5,size=bytes.Length.ToString()});
            }
            if(request.RequestUri!.AbsolutePath.EndsWith("/backup_123"))return new(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};
            var query=Uri.UnescapeDataString(request.RequestUri.Query);
            check(query.Contains("trashed = false")&&query.Contains("appProperties")&&query.Contains("pageSize=100"),"listado limitado a respaldos de la aplicación");
            return Json(new {files=new[]{new {id=backup.Id,name=backup.Name,md5Checksum=md5,size=bytes.Length.ToString()}}});
        }));
        var api=new DriveApi(http,_=>Task.FromResult("dummy-test-token"));
        check((await api.UploadAsync(project,default)).Md5==md5,"subida verifica la huella que devuelve Drive");
        check((await api.ListAsync(default)).Single().Id==backup.Id,"listado interpreta los metadatos del respaldo");
        check(ProjectCodec.Encode(await api.DownloadAsync(backup,default))==ProjectCodec.Encode(project),"restauración conserva identidad y contenido");
        check(await Reject<InvalidDataException>(async()=>await api.DownloadAsync(backup with {Md5="wrong"},default)),"restauración rechaza una descarga alterada");
        check(await Reject<InvalidDataException>(async()=>await api.DownloadAsync(backup with {Id="../invalid"},default)),"restauración rechaza identificadores inválidos antes de llamar a Drive");
        check(await Reject<InvalidDataException>(async()=>await api.DownloadAsync(backup with {Size=51L*1024*1024},default)),"restauración limita el tamaño del archivo");
        using var badHttp=new HttpClient(new Handler((_,_)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden){Content=new StringContent("secret-response-must-not-leak")})));
        var badApi=new DriveApi(badHttp,_=>Task.FromResult("dummy"));
        try{await badApi.ListAsync(default);check(false,"Drive rechaza permisos insuficientes");}
        catch(HttpRequestException ex){check(ex.StatusCode==HttpStatusCode.Forbidden&&!ex.Message.Contains("secret-response"),"error HTTP conserva el estado y omite la respuesta privada");}
        using var mismatchHttp=new HttpClient(new Handler((_,_)=>Task.FromResult(Json(new {id=backup.Id,name=backup.Name,md5Checksum="wrong",size="1"}))));
        check(await Reject<InvalidDataException>(async()=>await new DriveApi(mismatchHttp,_=>Task.FromResult("dummy")).UploadAsync(project,default)),"subida con huella incorrecta no se declara verificada");
        using var cts=new CancellationTokenSource();cts.Cancel();
        check(await Reject<OperationCanceledException>(async()=>await api.ListAsync(cts.Token)),"cancelación interrumpe una operación de Drive");

        var t0=DateTimeOffset.UtcNow;
        var held=new DriveSaveState();held.Observe("a",t0);held.Held(DriveHold.Person,"conflicto",t0);
        check(!held.Due(t0.AddDays(2))&&held.Due(t0,force:true)&&held.Describe(t0).Contains("requiere tu revisión"),"un conflicto del documento abierto espera a una persona y deja disponible el guardado manual");
        held.Release();check(held.Hold==DriveHold.None&&held.Due(t0.AddMinutes(1)),"liberar la retención vuelve a programar el guardado");
        var session=new DriveSaveState();session.Observe("b",t0);session.Held(DriveHold.Session,"inicia sesión",t0);
        check(!session.Due(t0.AddMinutes(9))&&session.Due(t0.AddMinutes(10).AddSeconds(1)),"la retención por sesión reintenta a los diez minutos");
        session.Confirm("b",t0);check(session.Hold==DriveHold.None&&!session.Pending,"un recibo confirmado elimina cualquier retención");
        var live=new DriveSaveState();live.Observe("c",t0);live.Held(DriveHold.Person,"conflicto",t0,"conflict");live.ReleaseResolvedConflict(conflictOpen:true);
        check(live.Hold==DriveHold.Person,"un conflicto aún abierto mantiene la retención");
        live.ReleaseResolvedConflict(conflictOpen:false);check(live.Hold==DriveHold.None&&live.Due(t0.AddMinutes(1)),"un conflicto en vivo resuelto por el otro autor libera la retención");
        var permission=new DriveSaveState();permission.Observe("d",t0);permission.Held(DriveHold.Person,"sin permiso",t0,"permission");permission.ReleaseResolvedConflict(conflictOpen:false);
        check(permission.Hold==DriveHold.Person,"una retención por permisos no se libera al cerrar un conflicto");
        check(DriveHoldPolicy.ForApiError(409,"workflow_publication_busy")==DriveHold.None&&DriveHoldPolicy.ForApiError(409,"document_conflict")==DriveHold.Person&&DriveHoldPolicy.ForApiError(409,"workflow_edit_forbidden")==DriveHold.Person&&DriveHoldPolicy.ForApiError(401,null)==DriveHold.Session&&DriveHoldPolicy.ForApiError(503,"drive_not_connected")==DriveHold.Session&&DriveHoldPolicy.ForApiError(503,"workflow_projection_pending")==DriveHold.None,"solo los códigos explícitos requieren a una persona");
    }
}
