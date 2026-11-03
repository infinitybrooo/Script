using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CheatGuys.Script.Core;

public sealed record DriveBackup(string Id,string Name,string? Md5,long Size,DateTimeOffset? Created)
{
    public override string ToString()=>Name;
}
public sealed class DriveApi(HttpClient http,Func<CancellationToken,Task<string>> accessToken)
{
    static void ValidId(string id)
    {if(string.IsNullOrWhiteSpace(id)||id.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='_'&&c!='-'))throw new InvalidDataException("Identificador de Drive no válido.");}
    async Task<HttpResponseMessage> Send(HttpRequestMessage request,CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await accessToken(token));
        var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,token);
        if(!response.IsSuccessStatusCode)
        {
            var status=response.StatusCode;response.Dispose();
            throw new HttpRequestException($"Google Drive respondió {(int)status}. Revisa la cuenta, permisos, cuota y conexión; el proyecto local permanece guardado.",null,status);
        }
        return response;
    }
    public async Task<string> AccountAsync(CancellationToken token)
    {
        using var request=new HttpRequestMessage(HttpMethod.Get,"https://www.googleapis.com/drive/v3/about?fields=user(displayName,emailAddress)");
        using var response=await Send(request,token);using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        return json.RootElement.GetProperty("user").TryGetProperty("emailAddress",out var email)?email.GetString()??"Cuenta conectada":"Cuenta conectada";
    }
    public async Task<DriveBackup> UploadAsync(ScriptProject project,CancellationToken token)
    {
        var bytes=Encoding.UTF8.GetBytes(ProjectCodec.Encode(project));ProjectCodec.Decode(Encoding.UTF8.GetString(bytes));
        var sha=Convert.ToHexString(SHA256.HashData(bytes));var name=$"CheatGuys-{project.Id:N}-r{project.Revision}-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{sha[..8]}.cgs.json";
        var metadata=new {name,mimeType="application/json",appProperties=new {cheatguysApp="script",projectId=project.Id.ToString("N"),sha256=sha}};
        using var content=new MultipartContent("related");content.Add(new StringContent(JsonSerializer.Serialize(metadata),Encoding.UTF8,"application/json"));
        var file=new ByteArrayContent(bytes);file.Headers.ContentType=new MediaTypeHeaderValue("application/json");content.Add(file);
        using var request=new HttpRequestMessage(HttpMethod.Post,"https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart&fields=id,name,md5Checksum,size,createdTime"){Content=content};
        using var response=await Send(request,token);using var data=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        var backup=Parse(data.RootElement);
        var localMd5=Convert.ToHexString(MD5.HashData(bytes));
        if(backup.Md5==null||!backup.Md5.Equals(localMd5,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Drive no confirmó una huella coincidente. No se marca el respaldo como verificado.");
        return backup;
    }
    public async Task<List<DriveBackup>> ListAsync(CancellationToken token)
    {
        var query="trashed = false and appProperties has { key='cheatguysApp' and value='script' }";
        using var request=new HttpRequestMessage(HttpMethod.Get,"https://www.googleapis.com/drive/v3/files?q="+Uri.EscapeDataString(query)+"&pageSize=100&orderBy=createdTime%20desc&fields=files(id,name,md5Checksum,size,createdTime)");
        using var response=await Send(request,token);using var data=JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        return data.RootElement.GetProperty("files").EnumerateArray().Select(Parse).ToList();
    }
    public async Task<ScriptProject> DownloadAsync(DriveBackup backup,CancellationToken token)
    {
        ValidId(backup.Id);if(backup.Size>50*1024*1024)throw new InvalidDataException("Respaldo demasiado grande.");
        using var request=new HttpRequestMessage(HttpMethod.Get,"https://www.googleapis.com/drive/v3/files/"+backup.Id+"?alt=media");
        using var response=await Send(request,token);using var stream=await response.Content.ReadAsStreamAsync(token);
        using var memory=new MemoryStream();var buffer=new byte[16384];int read;
        while((read=await stream.ReadAsync(buffer,token))>0){if(memory.Length+read>50*1024*1024)throw new InvalidDataException("Respaldo demasiado grande.");memory.Write(buffer,0,read);}
        var bytes=memory.ToArray();
        if(backup.Md5==null||!backup.Md5.Equals(Convert.ToHexString(MD5.HashData(bytes)),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("La copia descargada no coincide con la huella de Drive.");
        return ProjectCodec.Decode(Encoding.UTF8.GetString(bytes));
    }
    static DriveBackup Parse(JsonElement item)=>new(item.GetProperty("id").GetString()!,item.GetProperty("name").GetString()!,item.TryGetProperty("md5Checksum",out var md5)?md5.GetString():null,item.TryGetProperty("size",out var size)&&long.TryParse(size.ToString(),out var number)?number:0,item.TryGetProperty("createdTime",out var time)&&DateTimeOffset.TryParse(time.GetString(),out var date)?date:null);
}
