using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace InfinityScript.MaintenanceQa;

internal sealed record QaUser(string Sub, string DisplayName, string Role);
internal sealed record QaSession(string Session, long ExpiresAt, QaUser User, string Audience, string Scope, string Profile, Journey? Journey);

internal static class Input
{
    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    internal static async Task<(Uri Endpoint, QaSession Session)> Read(string path, CancellationToken token)
    {
        if (new FileInfo(path).Length > 16 * 1024) throw new IOException("Archivo de sesión QA incompatible.");
        QaSession session;
        using (var stream = File.OpenRead(path))
            session = await JsonSerializer.DeserializeAsync<QaSession>(stream, Options, token)
                ?? throw new IOException("Falta la sesión QA.");
        if (session.Audience is null || !Regex.IsMatch(session.Audience,
            @"\Ahttps://infinity-script-maintenance-qa\.[a-z0-9-]+\.workers\.dev\z") ||
            session.Session is null || !Regex.IsMatch(session.Session, @"\A[a-f0-9]{64}\z") ||
            session.ExpiresAt <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() ||
            session is not {Scope: "qa:edit", Profile: "DEV_EDITOR", User: {Sub: "qa:maintenance-editor", Role: "editor"}})
            throw new IOException("El destino o la sesión QA no son válidos.");

        var endpoint = new Uri(session.Audience + "/");
        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
        using var health = await http.GetAsync(new Uri(endpoint, "health"), token);
        health.EnsureSuccessStatusCode();
        var status = await health.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: token);
        if (status.GetProperty("stage").GetString() != "qa")
            throw new IOException("El servidor no confirmó el aislamiento de QA.");
        return (endpoint, session);
    }
}
