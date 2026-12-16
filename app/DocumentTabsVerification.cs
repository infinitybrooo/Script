using System.IO;
using System.Windows;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    void VerifyDocumentTabs(string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string name){if(!ok)throw new IOException(name);checks.Add("PASS "+name);}
        try
        {
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"catalog"));
            _productionConfigOverride=Path.Combine(folder,"no-production.json");
            foreach(var session in _sessions)session.Lock?.Dispose();_sessions.Clear();_session=new();
            _sessions.Add(_session);
            ShowEmptyStartup();
            Check(_sessions.Count==0 && DocumentTabs.Items.Count==0 && _session.Path=="","Fresh startup opens Home without writing a draft");
            var oldDraft=Path.Combine(folder,"legacy-blank.cgs.json");
            ProjectStore.Save(oldDraft,new ScriptProject{Identity=new()});
            Check(IsEmptyStartupDraft(oldDraft)&&File.Exists(oldDraft),"Legacy automatic blank stays on disk and is excluded from restore");
            var kindCount=Kinds.Count(k=>ScriptStructure.IsStructuralBlock(k.Key));
            Check(kindCount==6,"Editor dropdown exposes six structure types");
            DocumentSession Add(string name){var path=Path.Combine(folder,name+".cgs.json");ProjectStore.Save(path,new ScriptProject{Title=name});Check(OpenProject(path),"Open "+name);return _session;}
            var first=Add("Primero");var second=Add("Segundo");HideHome();
            foreach(var kind in Kinds.Select(k=>k.Key).Where(ScriptStructure.IsStructuralBlock))
            {
                InsertKind(kind);
                Check(Selected?.Kind==kind && second.Project.Scenes.Count==1,"Creating "+kind+" inserts into the active scene");
            }
            first.Project.Title="Primero guardado al cerrar";first.Dirty=true;CloseSession(first);
            Check(_sessions.Count==1&&_session==second,"Closing inactive tab preserves active document");
            Check(ProjectStore.Read(first.Path).Title==first.Project.Title,"Closing tab saves pending edits");
            second.Project.Title="Segundo guardado al cerrar";second.Dirty=true;CloseSession(second);
            Check(_sessions.Count==0&&DocumentTabs.Items.Count==0,"Closing final tab leaves zero tabs");
            Check(HomeSurface.Visibility==Visibility.Visible&&EditorSurface.Visibility==Visibility.Collapsed,"Closing final tab returns to Home");
            Check(_session.Path.Length==0&&!_session.Dirty&&_session.Lock==null,"No replacement draft or lock is created");
            Check(ProjectStore.Read(second.Path).Title==second.Project.Title,"Final tab edits remain saved");
            HideHome();CloseSession(second);
            Check(HomeSurface.Visibility==Visibility.Visible&&_sessions.Count==0,"Editor shortcut and repeated close keep empty Home safe");
            Check(OpenProject(first.Path),"Reopen saved document from empty Home");HideHome();
            Check(EditorSurface.Visibility==Visibility.Visible&&_sessions.Count==1,"Reopened document returns to editor");
            Add("Tercero");Add("Cuarto");foreach(var session in _sessions.ToArray())CloseSession(session);
            Check(_sessions.Count==0&&HomeSurface.Visibility==Visibility.Visible,"Closing all tabs returns to Home");
        }
        catch(Exception ex){checks.Add("FAILED "+ex);}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}
