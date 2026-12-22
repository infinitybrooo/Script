using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage {
 async Task ResolvePendingBlocks(){if(workspace.Document==null)return;var review=BlockPresentation.Pending(Doc,DisplayCast);if(review.Questions.Count==0)return;
 if(!CanEdit){await Notice("Texto sin clasificar",$"Este guion tiene {review.Questions.Count} bloques por resolver. Necesitas permisos de edición para clasificarlos.","Aceptar");return;}
 foreach(var q in review.Questions){var choices=new[]{"Acción","Diálogo","Subjetiva","HUD de Akane","Texto en pantalla","Texto en objeto","Nota editorial","Transición","Encabezado secundario","Intercut","Montaje","Flashback","Regreso al presente","Inserto / plano detalle","Sonido","Saltar bloque"};
 var index=await AskChoiceDetail($"Resolver texto · {review.Questions.IndexOf(q)+1}/{review.Questions.Count}",$"{q.Scene}\n\nAntes · {q.Before[..Math.Min(220,q.Before.Length)]}\n\n{q.OriginalText[..Math.Min(900,q.OriginalText.Length)]}\n\nDespués · {q.After[..Math.Min(220,q.After.Length)]}","Resolver después",null,choices);if(index<0)break;if(index==choices.Length-1)continue;
 var roles=new[]{ImportRole.Action,ImportRole.Dialogue,ImportRole.Subjective,ImportRole.Hud,ImportRole.VisibleText,ImportRole.ObjectText,ImportRole.Note,ImportRole.Transition,ImportRole.SecondaryHeading,ImportRole.Intercut,ImportRole.Montage,ImportRole.Flashback,ImportRole.ReturnToPresent,ImportRole.InsertShot,ImportRole.Sound};string? character=null;
 if(index is 1 or 2){var cast=CharacterHierarchy.Sort(DossierCast);var labels=ChoiceLabels.Characters(cast);var selectedPerson=await AskChoiceIndex("Personaje del bloque","Resolver después",null,labels);if(selectedPerson<0)break;character=cast[selectedPerson].Id;}
 Changed(_=>ImportReview.Resolve(Doc,q,roles[index],character));
 }Flush();RenderEditor();
 }
}
