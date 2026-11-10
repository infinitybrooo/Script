using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow {
 async void ReviewOpenedDocument(DocumentSession session){try{
 if(session.Project.Identity?.ProjectId is Guid id&&Production(id)?.Mode=="api"){await ConnectOpenedStudio(session);for(var i=0;i<100&&(!_live.TryGetValue(session.Project.Id,out var link)||!link.Ready);i++)await Task.Delay(100);}
 if(_session!=session||_isClosing||_profile!=null&&_profile.Role is not ("administrator" or "editor"))return;
 var before=ProjectCodec.Clone(session.Project);var analysis=BlockPresentation.Pending(ProjectCodec.Clone(before),_characters);if(analysis.Questions.Count==0)return;
 if(new ImportReviewWindow(analysis,_characters){Owner=this}.ShowDialog()!=true)return;
 if(_session!=session||!ProjectEquivalence.SameContent(before,session.Project)){Error("El guion cambió durante la revisión. No se reemplazó ninguna versión; vuelve a abrirlo para revisar los pendientes.");return;}
 Mutate(()=>session.Project=analysis.Project!);
 }catch(Exception ex){Error("No se completó la clasificación. El texto original se conserva.",ex);}}
}
