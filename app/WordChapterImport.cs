using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Symbol = Wpf.Ui.Controls.SymbolRegular;

namespace CheatGuys.Script;
public partial class MainWindow
{
    Func<(bool? Mode,CatalogDocument? Chapter)>? _wordChapterChoice;
    // null = cancel, false = existing import-as-new flow, true = update selected chapter.
    bool? ChooseWordChapter(out CatalogDocument? selected, Guid? projectId = null)
    {
        selected = null;
        if(_wordChapterChoice!=null){var choice=_wordChapterChoice();selected=choice.Chapter;return choice.Mode;}
        if (_verificationMode || _chooseImportTarget != null) return false;
        var window = new Window {Owner=this, Title="Importar guion", Width=720, Height=540,
            WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window); ExteriorUi.Apply(window);
        var panel = new StackPanel {Margin=new Thickness(24)}; window.Content=panel;
        ExteriorUi.Label(panel,"¿Cómo quieres integrar este guion?",24);
        ExteriorUi.Label(panel,"El archivo original se conserva. Actualizar un capítulo mantiene su identificador y guarda una copia de recuperación.",13,true);
        bool? mode=null; CatalogDocument? picked=null;
        panel.Children.Add(ExteriorUi.Button("Capítulo nuevo · crear editable",Symbol.DocumentAdd24,()=>{mode=false;window.DialogResult=true;},true));
        ExteriorUi.Label(panel,"Actualizar un capítulo existente",17);
        var entries=Catalog.Read().Where(p=>projectId==null||p.ProjectId==projectId)
            .OrderBy(p=>p.Name).SelectMany(p=>p.Documents.OrderBy(d=>d.Season)
                .ThenBy(d=>int.TryParse(d.Episode,out var n)?n:int.MaxValue).ThenBy(d=>d.Episode)
                .Select(d=>new {Document=d,Label=$"{p.Name} · T{d.Season:00} · Cap. {d.Episode} · {d.Title}"})).ToList();
        var list=new ListBox {ItemsSource=entries,DisplayMemberPath="Label",Height=235,Margin=new Thickness(0,8,0,8)};
        panel.Children.Add(list);
        var replace=ExteriorUi.Button("Actualizar capítulo seleccionado",Symbol.ArrowSync24,()=>{
            if(list.SelectedIndex<0)return;picked=entries[list.SelectedIndex].Document;mode=true;window.DialogResult=true;
        });
        replace.IsEnabled=false;list.SelectionChanged+=(_,_)=>replace.IsEnabled=list.SelectedIndex>=0;
        panel.Children.Add(replace);panel.Children.Add(ExteriorUi.Button("Cancelar",Symbol.Dismiss24,()=>window.Close()));
        if(window.ShowDialog()!=true)return null;selected=picked;return mode;
    }

    bool ImportIntoExistingChapter(ScriptProject imported, string source, CatalogDocument entry)
    {
        SourceExport.ValidateDestination(source,entry.Location);
        if(!OpenProject(entry.Location))return false;
        var session=_session;
        if(session.Project.Id!=entry.DocumentId||session.Project.Identity?.ProjectId!=entry.ProjectId)
            throw new IOException("El capítulo seleccionado no coincide con su archivo. Actualiza la biblioteca antes de continuar.");
        if(Production(entry.ProjectId)?.Mode=="api")
        {
            SourceProgressWindow.Run(this,async token=>{
                await ConnectNativeScript(session);
                for(var i=0;i<200;i++){
                    if(_live.TryGetValue(session.Project.Id,out var connection)&&connection.Ready){
                        if(connection.Conflict)throw new IOException("Resuelve primero el conflicto del capítulo.");return true;
                    }
                    await Task.Delay(50,token);
                }
                throw new IOException("No se pudo verificar el estado compartido. No se reemplazó el capítulo.");
            },"Verificando el capítulo y su conexión compartida…");
        }
        if(!EnsureLiveConfirmed(session))return false;
        var before=ProjectCodec.Encode(session.Project);
        if(!_verificationMode&&StudioDialog.Show(this,$"¿Actualizar T{entry.Season:00} · Cap. {entry.Episode} · {entry.Title} con el contenido de {Path.GetFileName(source)}?\n\nSe conservarán su identificador y datos del capítulo. Se respaldará la versión anterior.",
            "Confirmar actualización de capítulo",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return false;
        if(ProjectCodec.Encode(session.Project)!=before)throw new IOException("El capítulo cambió mientras confirmabas. Vuelve a importar para revisar la versión actual.");
        var folder=Path.Combine(Catalog.Root,"ImportBackups",entry.DocumentId.ToString());Directory.CreateDirectory(folder);
        ProjectStore.Save(Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N")+".cgs.json"),session.Project);
        Mutate(()=>{WordChapterUpdate.Apply(session.Project,imported,_characters);_sceneIndex=0;_selected=null;});
        if(!SaveNow())return false;
        return SaveProductionCopy(session);
    }
}
