using CheatGuys.Script.Core;

static class DialogSpecTests
{
    public static void Run(Action<bool, string> check)
    {
        var ok = DialogSpec.Ok();
        check(ok.ForKey("Escape") == DialogChoice.Ok && ok.ForKey("Enter") == DialogChoice.Ok, "diálogo OK: Esc y Enter devuelven OK");
        var oc = DialogSpec.OkCancel("Restaurar");
        check(oc.ForKey("Escape") == DialogChoice.Cancel, "diálogo Aceptar/Cancelar: Esc cancela");
        check(oc.ForKey("Enter") == DialogChoice.Ok && oc.Buttons[0].Label == "Restaurar", "diálogo Aceptar/Cancelar: Enter ejecuta la acción con su verbo");
        var yn = DialogSpec.YesNo();
        check(yn.ForKey("Escape") == DialogChoice.No && yn.ForKey("Return") == DialogChoice.Yes, "diálogo Sí/No: Esc = No, Enter = Sí");
        var safe = DialogSpec.YesNo("Eliminar", "Conservar", destructive: true);
        check(safe.ForKey("Enter") == DialogChoice.No && safe.ForKey("Escape") == DialogChoice.No, "diálogo destructivo: Enter y Esc eligen la salida segura");
        check(DialogSpec.OkCancel(destructive: true).ForKey("Enter") == DialogChoice.Cancel, "destructivo Aceptar/Cancelar: Enter cancela");
        check(yn.ForKey("A") == null && yn.ForKey("Space") == null, "otras teclas no resuelven el diálogo");
        check(yn.Buttons.Select(b => b.Choice).SequenceEqual([DialogChoice.Yes, DialogChoice.No]) && oc.Buttons.Select(b => b.Choice).SequenceEqual([DialogChoice.Ok, DialogChoice.Cancel]), "cada botón conserva su resultado lógico");
        var ync = DialogSpec.YesNoCancel();
        check(ync.Buttons.Count == 3 && ync.ForKey("Escape") == DialogChoice.Cancel && ync.ForKey("Enter") == DialogChoice.Yes, "Sí/No/Cancelar: Esc cancela, Enter = Sí");
        check(DialogSpec.YesNoCancel(destructive: true).ForKey("Enter") == DialogChoice.Cancel, "Sí/No/Cancelar destructivo: Enter cancela");
        var r = new DialogResponder();
        check(r.Resolve("t", "x", yn) == DialogChoice.No, "responder sin respuesta programada cancela");
        r.Answer = (t, _, _) => t == "a" ? DialogChoice.Yes : t == "b" ? DialogChoice.Ok : DialogChoice.Cancel;
        check(r.Resolve("a", "x", yn) == DialogChoice.Yes && r.Resolve("b", "x", yn) == DialogChoice.No && r.Resolve("c", "x", ync) == DialogChoice.Cancel, "responder devuelve Yes, descarta botones ajenos y Cancel");
        check(r.Resolve("b", "x", ok) == DialogChoice.Ok && r.Log.Count == 5 && r.Log[1] == ("a", "x", DialogChoice.Yes), "responder registra cada pregunta con su resultado");
        var empty = false; try { _ = new DialogSpec([]); } catch (ArgumentException) { empty = true; }
        check(empty, "un diálogo sin botones se rechaza");
    }
}
