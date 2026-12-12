using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using CheatGuys.Script.Core;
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
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(105));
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
                _nativeAccountOverride = account;
                _apiAccountOverride = account;
                _studioCatalog = new StudioCatalog(Path.Combine(folder, "catalog"));
                _productionConfigOverride = Path.Combine(folder, "no-production.json");
                var projects = await account.Projects(timeout.Token);
                if (projects.Any(p => p.System_key == "cheatguys"))
                    throw new IOException("El catálogo de QA contiene un proyecto del estudio.");
                if (session.Journey is {} journey)
                    await ReopenMaintenanceScript(account, journey, folder, timeout.Token);
                else if (Environment.GetEnvironmentVariable("INFINITY_QA_DRIVE_PARENT") is {Length: > 0} parent)
                    await CreateMaintenanceScript(account, parent, folder, timeout.Token);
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

    async Task CreateMaintenanceScript(StudioAccount account, string parent, string folder, CancellationToken token)
    {
        var project = Guid.NewGuid();
        var name = "Infinity QA " + project.ToString("N");
        var preview = await account.PreviewStorage(new(project.ToString(), name, "new", parent, name,
            [new StorageChoice("scripts", "Guiones QA")]), token);
        var configured = await account.CommitStorage(preview.PlanId, token);
        if (configured.Id != project.ToString() || configured.Storage_state != "ready")
            throw new IOException("El proyecto QA no qued� listo.");
        var document = new ScriptProject
        {
            Title = "Guion de mantenimiento QA", Authors = "Infinity Maintenance", Season = 1, Episode = "01",
            Identity = new() {ProjectId = project, Category = ScriptCategory.Episode, Season = 1, Episode = "01"},
            Scenes = [new Scene
            {
                Heading = "INT. SALA DE PRUEBAS � D�A",
                Blocks = [new() {Kind = BlockKind.Action, Text = "Prueba Windows"}, new() {Kind = BlockKind.Action, Text = "Antes de MCP"}]
            }]
        };
        var editable = Path.Combine(folder, "qa.cgs.json");
        var word = Path.Combine(folder, "qa.docx");
        ProjectStore.Save(editable, document);
        ScriptExport.Docx(document, [], word);
        if (!OpenProject(editable, quiet: true))
            throw new IOException("El editor de Windows no abrió el guion de ensayo.");
        HideHome();
        var published = await account.PublishDocument(project, document.Id, editable, word, null, token);
        if (published.Document_id != document.Id.ToString())
            throw new IOException("La publicaci�n no conserv� el identificador del guion.");
        var ids = new Journey(project, document.Id, document.Scenes[0].Blocks[0].Id, document.Scenes[0].Blocks[1].Id);
        await File.WriteAllTextAsync(Path.Combine(folder, "journey.json"),
            JsonSerializer.Serialize(ids, new JsonSerializerOptions(JsonSerializerDefaults.Web)), token);
    }

    async Task ReopenMaintenanceScript(StudioAccount account, Journey ids, string folder, CancellationToken token)
    {
        var documents = await account.ApiDocuments(ids.ProjectId, token);
        var current = documents.Single(x => x.Document_id == ids.DocumentId.ToString());
        var bytes = await account.ApiDownload(current, "cgs", token);
        var word = await account.ApiDownload(current, "word", token);
        var document = ProjectCodec.Decode(Encoding.UTF8.GetString(bytes));
        var blocks = document.Scenes.Single().Blocks;
        if (document.Id != ids.DocumentId || document.Identity?.ProjectId != ids.ProjectId ||
            document.Episode != "01" || document.Season != 1 || blocks.Count != 2 ||
            blocks[0].Id != ids.FirstBlock || blocks[0].Text != "Cambio Android QA" ||
            blocks[1].Id != ids.SecondBlock || blocks[1].Text != "Cambio MCP QA" || word.Length == 0)
            throw new IOException("La reapertura no conserv� numeraci�n, contenido o identificadores.");
        var editable = Path.Combine(folder, "qa-verified.cgs.json");
        await File.WriteAllBytesAsync(editable, bytes, token);
        if (!OpenProject(editable, quiet: true))
            throw new IOException("El editor de Windows no abrió el guion de ensayo.");
        HideHome();
    }
}
