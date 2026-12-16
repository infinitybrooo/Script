using System.Text.Json;
using InfinityScript.Client;
using InfinityScript.MaintenanceQa;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    async Task LoadMaintenanceSession()
    {
        if (DeviceInfo.DeviceType != DeviceType.Virtual || !AppInfo.PackageName.EndsWith(".qa", StringComparison.Ordinal))
            throw new IOException("La sesión QA requiere un emulador aislado.");
        var path = System.IO.Path.Combine(FileSystem.AppDataDirectory, "maintenance-session.json");
        if (!File.Exists(path))
            return;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        try
        {
            var (endpoint, session) = await Input.Read(path, timeout.Token);
            api = new StudioClient(qaEndpoint: endpoint);
            api.SessionInvalidated = () => MainThread.BeginInvokeOnMainThread(SessionEnded);
            api.Session = new StudioSession(session.Session, session.ExpiresAt,
                new StudioUser(session.User.Sub, session.User.DisplayName, session.User.Role));
            profile = await api.Profile(timeout.Token);
            var catalog = await api.Projects(timeout.Token);
            if (profile.Sub != "qa:maintenance-editor")
                throw new IOException("La sesión QA pertenece a otra identidad.");
            if (session.Journey is {} journey)
                await EditMaintenanceScript(journey, timeout.Token);
            await api.Logout(timeout.Token);
            if (api.HasSession) throw new IOException("La sesión de ensayo sigue abierta.");
            await File.WriteAllTextAsync(System.IO.Path.Combine(FileSystem.AppDataDirectory, "maintenance-result.json"),
                JsonSerializer.Serialize(new {passed = true, projects = catalog.Count, journey = session.Journey != null}), timeout.Token);
        }
        catch (Exception ex)
        {
            api.Invalidate();
            await File.WriteAllTextAsync(System.IO.Path.Combine(FileSystem.AppDataDirectory, "maintenance-result.json"),
                JsonSerializer.Serialize(new {passed = false, error = ex.GetType().Name}));
        }
        finally
        {
            File.Delete(path);
        }
    }

    async Task EditMaintenanceScript(Journey journey, CancellationToken token)
    {
        await RefreshStudioAccess();
        var rows = await api.Documents(journey.ProjectId.ToString(), token);
        var row = rows.Single(x => x.Document_id == journey.DocumentId.ToString());
        if (!await OpenStudioDocument(row))
            throw new IOException("No se pudo abrir el guion de ensayo.");
        for (var i = 0; i < 50 && live?.Ready != true; i++)
            await Task.Delay(200, token);
        if (live?.Ready != true || Doc.Episode != "01" || Doc.Scenes[0].Blocks[0].Id != journey.FirstBlock)
            throw new IOException("El guion técnico no coincide con la revisión de Windows.");
        var block = Doc.Scenes[0].Blocks[0];
        Changed(_ => block.Text = "Cambio Android QA", changedBlock: block);
        Flush();
        if (!await AutoPublish(true))
            throw new IOException("Android no confirmó el editable y Word.");
        var confirmed = (await api.Documents(journey.ProjectId.ToString(), token))
            .Single(x => x.Document_id == journey.DocumentId.ToString());
        if ((await api.Download(confirmed, token)).Scenes[0].Blocks[0].Text != "Cambio Android QA")
            throw new IOException("Drive no devolvió la revisión de Android.");
    }
}
