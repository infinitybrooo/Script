using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Util.Store;

namespace CheatGuys.Script;

public sealed class ProtectedTokenStore(string folder):IDataStore
{
    string FileFor<T>(string key)=>Path.Combine(folder,Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(typeof(T).FullName+":"+key)))+".protected");
    public Task StoreAsync<T>(string key,T value)
    {
        Directory.CreateDirectory(folder);var file=FileFor<T>(key);var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)),null,DataProtectionScope.CurrentUser);
        var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllBytes(temp,bytes);if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);}
        finally{if(File.Exists(temp))File.Delete(temp);}
        return Task.CompletedTask;
    }
    public Task<T> GetAsync<T>(string key)
    {
        var file=FileFor<T>(key);if(!File.Exists(file))return Task.FromResult(default(T)!);
        var json=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(file),null,DataProtectionScope.CurrentUser));
        return Task.FromResult(JsonSerializer.Deserialize<T>(json)!);
    }
    public Task DeleteAsync<T>(string key){var file=FileFor<T>(key);if(File.Exists(file))File.Delete(file);return Task.CompletedTask;}
    public Task ClearAsync(){if(Directory.Exists(folder))foreach(var file in Directory.EnumerateFiles(folder,"*.protected"))File.Delete(file);return Task.CompletedTask;}
}
public sealed class DriveConnection
{
    readonly string _folder;
    readonly ProtectedTokenStore _secrets;
    readonly HttpClient _http=new(){Timeout=TimeSpan.FromSeconds(60)};
    UserCredential? _credential;
    PkceGoogleAuthorizationCodeFlow? _flow;
    public bool HasConfiguration=>File.Exists(Path.Combine(_folder,"client.protected"));
    public string? Account {get;private set;}
    public DriveApi? Api {get;private set;}
    public DriveConnection(string? folder=null)
    {
        _folder=folder??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CheatGuysScript","OAuth");
        _secrets=new ProtectedTokenStore(Path.Combine(_folder,"tokens"));
    }
    public static ClientSecrets ValidateClient(string json)
    {
        using var data=JsonDocument.Parse(json);
        if(!data.RootElement.TryGetProperty("installed",out var installed))throw new InvalidDataException("Se necesita un cliente OAuth de tipo Aplicación de escritorio, no una cuenta de servicio ni un cliente web.");
        var id=installed.GetProperty("client_id").GetString();var secret=installed.GetProperty("client_secret").GetString();
        if(string.IsNullOrWhiteSpace(id)||!id.EndsWith(".apps.googleusercontent.com",StringComparison.Ordinal)||string.IsNullOrWhiteSpace(secret))throw new InvalidDataException("El JSON no contiene un cliente de escritorio válido.");
        return new ClientSecrets {ClientId=id,ClientSecret=secret};
    }
    public async Task ImportClientAsync(string path)
    {
        if(new FileInfo(path).Length>1024*1024)throw new InvalidDataException("El archivo de configuración es demasiado grande.");
        var json=await File.ReadAllTextAsync(path);ValidateClient(json);Directory.CreateDirectory(_folder);
        var bytes=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),null,DataProtectionScope.CurrentUser);
        await File.WriteAllBytesAsync(Path.Combine(_folder,"client.protected"),bytes);
        await _secrets.ClearAsync();Api=null;Account=null;_credential=null;
    }
    public async Task ConnectAsync(CancellationToken cancellationToken)
    {
        if(!HasConfiguration)throw new InvalidOperationException("Primero carga las credenciales OAuth de escritorio en formato JSON.");
        var json=Encoding.UTF8.GetString(ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(_folder,"client.protected"),cancellationToken),null,DataProtectionScope.CurrentUser));
        _flow?.Dispose();_flow=new PkceGoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer {ClientSecrets=ValidateClient(json),Scopes=["https://www.googleapis.com/auth/drive.file"],DataStore=_secrets});
        _credential=await new AuthorizationCodeInstalledApp(_flow,new LocalServerCodeReceiver()).AuthorizeAsync("user",cancellationToken);
        var api=new DriveApi(_http,async token=>await _credential.GetAccessTokenForRequestAsync(cancellationToken:token));
        var account=await api.AccountAsync(cancellationToken);Api=api;Account=account;
    }
    public async Task DisconnectAsync()
    {await _secrets.ClearAsync();Api=null;Account=null;_credential=null;_flow?.Dispose();_flow=null;}
}
