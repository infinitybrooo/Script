using System.IO;
using System.Net.Http;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using InfinityScript.MaintenanceQa;

namespace CheatGuys.Script;

public partial class MainWindow
{
    async Task VerifyMaintenanceAccount(string folder)
    {
        Directory.CreateDirectory(folder);
        var output = Path.Combine(folder, "maintenance-qa.txt");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            var credentialFile = Environment.GetEnvironmentVariable("INFINITY_QA_SESSION_FILE")
                ?? throw new IOException("Falta el archivo de sesión de ensayo.");
            var (endpoint, session) = await Input.Read(credentialFile, timeout.Token);
            File.Delete(credentialFile);
            var storage = Path.Combine(Path.GetTempPath(), "InfinityMaintenance", Guid.NewGuid().ToString("N"));
            var store = new ProtectedTokenStore(storage);
            await store.StoreAsync("session", new StudioSession(session.Session, session.ExpiresAt,
                new StudioUser(session.User.Sub, session.User.DisplayName, session.User.Role), false));
            try
            {
                var account = new StudioAccount(storage, new HttpClientHandler {AllowAutoRedirect = false}, endpoint);
                var projects = await account.Projects(timeout.Token);
                if (projects.Any(p => p.System_key == "cheatguys"))
                    throw new IOException("El catálogo de QA contiene un proyecto del estudio.");
                await account.SignOut(timeout.Token);
                await File.WriteAllTextAsync(output, "PASS: Windows abrió una sesión temporal QA, leyó el catálogo y cerró sesión.", timeout.Token);
            }
            finally
            {
                await store.DeleteAsync<StudioSession>("session");
            }
        }
        catch (Exception error)
        {
            await File.WriteAllTextAsync(output, "FAILED: " + error.GetType().Name);
        }
        finally
        {
            UpdateLayout();
            if (ActualWidth >= 1 && ActualHeight >= 1)
            {
                var image = new RenderTargetBitmap((int)ActualWidth, (int)ActualHeight, 96, 96, PixelFormats.Pbgra32);
                image.Render(this);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image));
                using var file = File.Create(Path.Combine(folder, "maintenance-qa.png"));
                encoder.Save(file);
            }
        }
    }
}
