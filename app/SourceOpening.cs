using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Microsoft.Win32;

namespace CheatGuys.Script;
public partial class MainWindow
{
    internal const string SourceFilter="Guiones y documentos|*.cgs.json;*.fdx;*.fountain;*.docx;*.docm;*.doc;*.dot;*.dotx;*.dotm;*.rtf;*.odt;*.md;*.markdown;*.txt;*.pdf|Proyecto CheatGuys|*.cgs.json|Documentos Word|*.docx;*.docm;*.doc;*.dot;*.dotx;*.dotm;*.rtf;*.odt|Markdown y texto|*.md;*.markdown;*.txt|PDF|*.pdf|FDX y Fountain|*.fdx;*.fountain|Respaldo|*.bak";
    static readonly HashSet<string> WordFormats=[".docx",".docm",".doc",".dot",".dotx",".dotm",".rtf",".odt"];
    static readonly HashSet<string> ViewFormats=[".md",".markdown",".txt",".pdf"];
    private Func<ImportAnalysis,string?>? _chooseImportTarget;
    private Func<ImportAnalysis,bool>? _reviewImport;
    private readonly List<DocumentViewerWindow> _viewers=[];
    private DocumentViewerWindow OpenViewer(string path)
    {var viewer=new DocumentViewerWindow(path){Owner=this};_viewers.Add(viewer);viewer.Closed+=(_,_)=>_viewers.Remove(viewer);viewer.Show();return viewer;}
    private string? ChooseImportTarget(ImportAnalysis analysis)
    {
        if(_chooseImportTarget!=null)return _chooseImportTarget(analysis);
        var dialog=new SaveFileDialog {Title="¿Dónde guardar el proyecto convertido? · El original se conserva",Filter="Proyecto CheatGuys|*.cgs.json",DefaultExt=".cgs.json",FileName=SafeFileName(analysis.Project!.Title)+".cgs.json",InitialDirectory=Directory.Exists(_preferences.WorkFolder)?_preferences.WorkFolder:Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),OverwritePrompt=true};
        return dialog.ShowDialog(this)==true?dialog.FileName:null;
    }
    private bool CommitImport(ImportAnalysis analysis,string source,string destination)
    {
        if(analysis.Project==null)throw new InvalidDataException("No hay un guion para convertir.");
        SourceExport.ValidateDestination(source,destination);destination=Path.GetFullPath(destination);
        if(Catalog.Read().SelectMany(p=>p.Documents).Any(d=>Path.GetFullPath(d.Location).Equals(destination,StringComparison.OrdinalIgnoreCase)))
            throw new IOException("Ese archivo pertenece a un capítulo registrado. Elige Actualizar capítulo existente para conservar su identificador.");
        var next=new DocumentSession {Project=analysis.Project,Path=destination};next.Lock=LockFor(destination);
        try{next.DiskHash=LinkedProject.Save(destination,next.Project,LinkedProject.Fingerprint(destination));}
        catch{next.Lock.Dispose();throw;}
        AttachSession(next);Remember(next);RefreshTabs();SaveStatus.Text="Proyecto convertido · "+destination+" · fuente conservada";return true;
    }
}
internal sealed class SourceProgressWindow:Window
{
    public static T Run<T>(Window owner,Func<CancellationToken,Task<T>> work,string? caption=null)
    {
        var window=new SourceProgressWindow {Owner=owner};if(caption!=null){window.Title="Drive del estudio";((TextBlock)window.Content).Text=caption;}T result=default!;Exception? failure=null;var cancel=new CancellationTokenSource();var done=false;
        window.Loaded+=async(_,_)=>{try{result=await work(cancel.Token);}catch(Exception ex){failure=ex;}finally{done=true;window.Close();}};
        window.Closing+=(_,_)=>{if(!done)cancel.Cancel();};window.ShowDialog();
        if(!done)throw new OperationCanceledException();if(failure!=null)throw failure;cancel.Dispose();return result;
    }
    SourceProgressWindow()
    {
        Title="Preparando documento";Width=470;Height=185;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);
        Content=new TextBlock {Text="Preparando una copia temporal de lectura…\nEl archivo de origen no se modifica.",Margin=new Thickness(26),TextWrapping=TextWrapping.Wrap,FontSize=16};
    }
}
