using CheatGuys.Script.Core;
using System.Windows;
namespace CheatGuys.Script;
public partial class MainWindow {
 void ReviewOpenedDocument(DocumentSession session)
 {
     if(session.Project.Identity?.ProjectId is Guid id && Production(id)?.Mode=="api")
         _=ConnectOpenedStudio(session);
 }
 void ReviewPendingText(){try{
 var session=_session;
 if(!CanWriteDocument()){Error("Necesitas permisos de edición para clasificar este guion.");return;}
 if(_session!=session||_isClosing||_profile!=null&&_profile.Role is not ("administrator" or "editor"))return;
 var before=ProjectCodec.Clone(session.Project);var analysis=BlockPresentation.Pending(ProjectCodec.Clone(before),_characters);if(analysis.Questions.Count==0){StudioDialog.Show(this,"Este guion no tiene bloques importados ni parlamentos sin personaje.","Resolver texto");return;}
 if(new ImportReviewWindow(analysis,_characters){Owner=this}.ShowDialog()!=true)return;
 if(_session!=session||!ProjectEquivalence.SameContent(before,session.Project)){Error("El guion cambió durante la revisión. No se reemplazó ninguna versión; vuelve a abrirlo para revisar los pendientes.");return;}
 if(!ProjectEquivalence.SameContent(before,analysis.Project!))Mutate(()=>session.Project=analysis.Project!);
 }catch(Exception ex){Error("No se completó la clasificación. El texto original se conserva.",ex);}}
}
