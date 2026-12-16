using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using CheatGuys.Script.Core;
using InfinityScript.MaintenanceQa;

namespace CheatGuys.Script;

public partial class MainWindow
{
    private bool _localMaintenance;

    private static (string, string, StudioCatalog, StudioAccount)? ConfigureLocalMaintenance(string[] args)
    {
        if (args is not ["--local-maintenance", var file])
            return null;

        QaSession? session;
        using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None, 4096, FileOptions.DeleteOnClose))
            session = JsonSerializer.Deserialize<QaSession>(input, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (session is not { Audience: { } audience, Scope: "qa:admin", Profile: "LOCAL_DEV",
                User: { Sub: "qa:local-admin", Role: "administrator" }, Session.Length: 64 } ||
            session.ExpiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
            !Uri.TryCreate(audience, UriKind.Absolute, out var endpoint) || endpoint.Scheme != "http" ||
            endpoint.Host != "127.0.0.1" || endpoint.Port < 1024 || endpoint.GetLeftPart(UriPartial.Authority) != audience)
            throw new IOException("La sesión de desarrollo requiere el servidor local de pruebas.");

        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
            { Timeout = TimeSpan.FromSeconds(5) };
        using var result = http.Send(new HttpRequestMessage(HttpMethod.Get, new Uri(endpoint, "/health")));
        result.EnsureSuccessStatusCode();
        using var data = result.Content.ReadAsStream();
        var health = JsonSerializer.Deserialize<JsonElement>(data);
        if (health.GetProperty("stage").GetString() != "local-maintenance")
            throw new IOException("El servidor local no confirmó el modo de desarrollo.");

        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "InfinityScriptLocalMaintenance");
        var identity = Path.Combine(root, "Identity");
        new ProtectedTokenStore(identity).StoreAsync("session", new StudioSession(session.Session, session.ExpiresAt,
            new StudioUser(session.User.Sub, session.User.DisplayName, session.User.Role), false)).GetAwaiter().GetResult();
        return (Path.Combine(root, "Prototype"), Path.Combine(root, "qa-only.json"),
            new StudioCatalog(Path.Combine(root, "Library")),
            new StudioAccount(identity, new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }, endpoint));
    }
}
