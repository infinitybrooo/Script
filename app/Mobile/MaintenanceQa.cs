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
            if (profile.Sub != "qa:maintenance")
                throw new IOException("La sesión QA pertenece a otra identidad.");
            await File.WriteAllTextAsync(System.IO.Path.Combine(FileSystem.AppDataDirectory, "maintenance-result.json"),
                JsonSerializer.Serialize(new {passed = true, projects = catalog.Count}), timeout.Token);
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
}
