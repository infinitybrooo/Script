using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace CheatGuys.Script;
internal sealed class DocumentViewerWindow:Window
{
    readonly string _source;readonly SourceConversion _cache=new();readonly CancellationTokenSource _cancel=new();
    readonly DockPanel _root=new();readonly TextBlock _status=new(){Margin=new Thickness(16,10,16,10),TextWrapping=TextWrapping.Wrap};
    WebView2? _web;string? _pdf;bool _closed;
    FlowDocument? _textDocument;
    readonly Button _export=new(){Content="Exportar copia PDF",IsEnabled=false,ToolTip="Disponible para documentos representados como PDF"};
    public bool Ready {get;private set;}public string? Failure {get;private set;}
    public TaskCompletionSource<bool> Prepared {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
    public DocumentViewerWindow(string path)
    {
        _source=Path.GetFullPath(path);Title=Path.GetFileName(path)+" · Visor de solo lectura";Width=1050;Height=800;MinWidth=700;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);Content=_root;
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);_root.Children.Add(top);
        var commands=new WrapPanel {Margin=new Thickness(12,8,12,0)};top.Children.Add(commands);
        var copyPath=new Button {Content="Copiar ruta"};copyPath.Click+=(_,_)=>Clipboard.SetText(_source);commands.Children.Add(copyPath);
        _export.Click+=(_,_)=>{if(_pdf==null)return;var dialog=new SaveFileDialog {Filter="PDF|*.pdf",FileName=Path.GetFileNameWithoutExtension(_source)+"-lectura.pdf",DefaultExt=".pdf"};if(dialog.ShowDialog(this)==true){if(Path.GetFullPath(dialog.FileName).Equals(_source,StringComparison.OrdinalIgnoreCase)){_status.Text="Elige otro destino para conservar la fuente.";return;}File.Copy(_pdf,dialog.FileName,true);}};commands.Children.Add(_export);
        var print=new Button {Content="Imprimir"};print.Click+=(_,_)=>{if(_web?.CoreWebView2!=null)_web.CoreWebView2.ShowPrintUI();else if(_textDocument!=null){var dialog=new PrintDialog();if(dialog.ShowDialog()==true){var ink=_textDocument.Foreground;var paper=_textDocument.Background;try{_textDocument.Foreground=Brushes.Black;_textDocument.Background=Brushes.White;dialog.PrintDocument(((IDocumentPaginatorSource)_textDocument).DocumentPaginator,Title);}finally{_textDocument.Foreground=ink;_textDocument.Background=paper;}}}};commands.Children.Add(print);
        var close=new Button {Content="Cerrar visor"};close.Click+=(_,_)=>Close();commands.Children.Add(close);
        top.Children.Add(new TextBlock {Text="SOLO LECTURA · "+_source,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(16,8,16,0),Foreground=(Brush)FindResource("Accent"),FontSize=11});
        _status.Text="Preparando vista. El archivo original permanece intacto.";top.Children.Add(_status);
        Loaded+=async(_,_)=>await Prepare();Closed+=(_,_)=>{_closed=true;_cancel.Cancel();_web?.Dispose();_cache.Dispose();Prepared.TrySetResult(false);};
    }
    async Task Prepare()
    {
        try
        {
            var extension=Path.GetExtension(_source).ToLowerInvariant();
            if(extension is ".txt" or ".md" or ".markdown")
            {
                if(new FileInfo(_source).Length>20*1024*1024)throw new IOException("El texto supera el límite de lectura de 20 MB.");
                var text=await File.ReadAllTextAsync(_source,_cancel.Token);if(_closed)return;
                var document=new FlowDocument(new Paragraph(new Run(text))){FontFamily=new FontFamily("Consolas"),FontSize=15,PagePadding=new Thickness(28),ColumnWidth=10000,Foreground=(Brush)FindResource("Ink"),Background=(Brush)FindResource("Page")};
                _textDocument=document;_root.Children.Add(new FlowDocumentScrollViewer {Document=document,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,IsToolBarVisible=true});
                _status.Text="Lectura de texto literal. Markdown se muestra sin ejecutar HTML ni instrucciones. El original no se modifica.";
            }
            else
            {
                _pdf=extension==".pdf"?Path.Combine(_cache.Folder,"lectura.pdf"):await _cache.ConvertAsync(_source,"pdf",_cancel.Token);
                if(extension==".pdf")File.Copy(_source,_pdf);if(_closed)return;
                _web=new WebView2();_root.Children.Add(_web);
                var env=await CoreWebView2Environment.CreateAsync(userDataFolder:Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CheatGuysScript","WebView"));if(_closed)return;
                await _web.EnsureCoreWebView2Async(env);if(_closed)return;
                var settings=_web.CoreWebView2.Settings;settings.AreDevToolsEnabled=false;settings.AreHostObjectsAllowed=false;settings.IsGeneralAutofillEnabled=false;settings.IsPasswordAutosaveEnabled=false;settings.HiddenPdfToolbarItems=CoreWebView2PdfToolbarItems.Save|CoreWebView2PdfToolbarItems.SaveAs;
                _web.CoreWebView2.NewWindowRequested+=(_,e)=>e.Handled=true;
                var url=new Uri(_pdf).AbsoluteUri;_web.CoreWebView2.NavigationStarting+=(_,e)=>{if(e.Uri!="about:blank"&&(!Uri.TryCreate(e.Uri,UriKind.Absolute,out var target)||!target.IsFile||!Path.GetFullPath(target.LocalPath).Equals(_pdf,StringComparison.OrdinalIgnoreCase)))e.Cancel=true;};
                var loaded=new TaskCompletionSource<bool>();_web.CoreWebView2.NavigationCompleted+=(_,e)=>loaded.TrySetResult(e.IsSuccess);_web.Source=new Uri(url);
                if(!await loaded.Task.WaitAsync(TimeSpan.FromSeconds(30),_cancel.Token))throw new IOException("No se pudo cargar la representación del documento.");
                _status.Text="Representación de lectura mediante LibreOffice/PDF. Tablas e imágenes se conservan según su motor; la composición puede diferir de Microsoft Word.";
                _export.IsEnabled=true;
            }
            Ready=true;Prepared.TrySetResult(true);
        }
        catch(Exception ex){if(!_closed){Failure=ex.Message;_status.Text="No se pudo abrir la vista: "+ex.Message+"\nEl visor Word necesita LibreOffice y Microsoft Edge WebView2 Runtime instalados. El archivo original permanece intacto.";}Prepared.TrySetResult(false);}
    }
    internal async Task CapturePage(string path)
    {
        if(_web?.CoreWebView2==null)throw new InvalidOperationException("No hay una página PDF cargada.");
        using var stream=File.Create(path);await _web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);
    }
}
