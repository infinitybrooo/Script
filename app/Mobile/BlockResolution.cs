using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage {
 async Task ResolvePendingBlocks(){if(workspace.Document==null)return;var review=BlockPresentation.Pending(Doc,Doc.Characters);if(review.Questions.Count==0)return;
 if(!CanEdit){await Notice("Texto sin clasificar",$"Este guion tiene {review.Questions.Count} bloques por resolver. Necesitas permisos de edición para clasificarlos.","Aceptar");return;}
 foreach(var q in review.Questions){var choices=new[]{"Acción","Diálogo","Subjetiva","HUD de Akane","Texto en pantalla","Texto en objeto","Nota editorial","Transición","Encabezado secundario","Intercut","Montaje","Flashback","Regreso al presente","Inserto / plano detalle","Sonido","Saltar bloque"};
 var choice=await AskChoice($"Resolver texto · {review.Questions.IndexOf(q)+1}/{review.Questions.Count}\n{q.Scene}\n\nAntes · {q.Before[..Math.Min(220,q.Before.Length)]}\n\n{q.OriginalText[..Math.Min(900,q.OriginalText.Length)]}\n\nDespués · {q.After[..Math.Min(220,q.After.Length)]}","Resolver después",null,choices);var index=Array.IndexOf(choices,choice);if(index<0)break;if(choice=="Saltar bloque")continue;
 var roles=new[]{ImportRole.Action,ImportRole.Dialogue,ImportRole.Subjective,ImportRole.Hud,ImportRole.VisibleText,ImportRole.ObjectText,ImportRole.Note,ImportRole.Transition,ImportRole.SecondaryHeading,ImportRole.Intercut,ImportRole.Montage,ImportRole.Flashback,ImportRole.ReturnToPresent,ImportRole.InsertShot,ImportRole.Sound};string? character=null;
 if(index is 1 or 2){var cast=CharacterHierarchy.Sort(Doc.Characters);var labels=cast.Select(c=>c.FullName+" · "+c.Name).ToArray();var person=await AskChoice("Personaje del bloque","Resolver después",null,labels);var selectedPerson=Array.IndexOf(labels,person);if(selectedPerson<0)break;character=cast[selectedPerson].Id;}
 Changed(_=>ImportReview.Resolve(Doc,q,roles[index],character));
 }Flush();RenderEditor();
 }
}
