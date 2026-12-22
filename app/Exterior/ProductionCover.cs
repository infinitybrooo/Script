using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using CheatGuys.Script.Core;
using Microsoft.Win32;
namespace CheatGuys.Script;

// Carátula de una producción. El selector de Windows carga complementos ajenos (OneDrive, Google Drive, Adobe…) que
// pueden quedarse esperando, y la imagen puede estar en la nube: nada de eso se ejecuta en el hilo de la interfaz.
internal sealed partial class StudioLibraryView
{
    internal Func<Task<string?>> PickCover = PickCoverFile;
    internal TimeSpan CoverReadLimit = TimeSpan.FromSeconds(60);
    bool _choosingCover;

    static Task<string?> PickCoverFile()
    {
        var result = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var pick = new OpenFileDialog { Title = "Carátula del proyecto", Filter = "Imágenes|*.png;*.jpg;*.jpeg;*.bmp" };
                result.TrySetResult(pick.ShowDialog() == true ? pick.FileName : null);
            }
            catch (Exception ex) { result.TrySetException(ex); }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true, Name = "Selector de carátula" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        return result.Task;
    }

    static string EncodeCover(string path)
    {
        if (new FileInfo(path).Length > 20 * 1024 * 1024) throw new IOException("Usa una imagen de hasta 20 MB.");
        using var source = new MemoryStream(File.ReadAllBytes(path));
        var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 640; image.StreamSource = source; image.EndInit();
        var encoder = new JpegBitmapEncoder { QualityLevel = 85 }; encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream = new MemoryStream(); encoder.Save(stream); return Convert.ToBase64String(stream.ToArray());
    }

    async void ProjectMenu(StudioProject p)
    {
        if (_owner is MainWindow access && !access.CanShowStudioProject(p.ProjectId) && !await access.RequireStudioProjectAsync(p.ProjectId)) return;
        var menu = new ContextMenu();
        var change = new MenuItem { Header = "Cambiar carátula…" }; change.Click += async (_, _) => await ChangeCover(p.ProjectId); menu.Items.Add(change);
        if (p.CoverImageBase64 != null) { var remove = new MenuItem { Header = "Quitar carátula" }; remove.Click += async (_, _) => await UpdateCover(p.ProjectId, () => Task.FromResult<(bool, string?)>((true, null))); menu.Items.Add(remove); }
        menu.IsOpen = true;
    }

    internal Task ChangeCover(Guid id) => UpdateCover(id, async () =>
    {
        _notice.Text = "Elige la imagen en la ventana de Windows.";
        var path = await PickCover(); if (path == null) return (false, null);
        _notice.Text = "Preparando la carátula…";
        return (true, await Task.Run(() => EncodeCover(path)).WaitAsync(CoverReadLimit));
    });

    async Task UpdateCover(Guid id, Func<Task<(bool Apply, string? Image)>> choose)
    {
        if (_choosingCover) { _notice.Text = "Ya hay una ventana abierta para elegir carátula."; return; }
        _choosingCover = true;
        try
        {
            if (_owner is MainWindow access && !await access.RequireStudioProjectAsync(id)) return;
            var (apply, image) = await choose(); _notice.Text = ""; if (!apply) return;
            _catalog.SetCover(id, image);
            // La persona pudo entrar en una producción mientras elegía: se conserva la pantalla en la que está.
            RefreshCovers();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or FormatException or InvalidDataException or ArgumentException or OverflowException or System.Runtime.InteropServices.COMException or TimeoutException)
        {
            _notice.Text = ex is TimeoutException ? "La imagen tarda demasiado en abrirse. Si está en la nube, descárgala al equipo e inténtalo de nuevo."
                : ex is IOException or InvalidDataException or UnauthorizedAccessException ? ex.Message : "No se pudo leer esa imagen. Prueba con otro archivo PNG o JPG.";
            return;
        }
        finally { _choosingCover = false; }
        if (_owner is MainWindow main) await main.SyncProjectCovers(id);
    }
}
