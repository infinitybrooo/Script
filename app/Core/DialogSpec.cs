namespace CheatGuys.Script.Core;

public enum DialogChoice { Ok, Cancel, Yes, No }
public enum DialogKind { Info, Confirm, Warning, Error }

/// <summary>Reglas puras de un diálogo propio: botones con verbo, Enter seguro y Esc = cancelar.</summary>
public sealed record DialogButton(DialogChoice Choice, string Label);

public sealed class DialogSpec
{
    public IReadOnlyList<DialogButton> Buttons { get; }
    public DialogChoice Default { get; }
    public DialogChoice Cancel { get; }

    public DialogSpec(IReadOnlyList<DialogButton> buttons, bool destructive = false)
    {
        if (buttons.Count == 0) throw new ArgumentException("Un diálogo necesita al menos un botón.", nameof(buttons));
        Buttons = buttons;
        var negative = buttons.FirstOrDefault(b => b.Choice == DialogChoice.Cancel) ?? buttons.FirstOrDefault(b => b.Choice == DialogChoice.No);
        Cancel = negative?.Choice ?? buttons[0].Choice;
        Default = destructive && negative != null ? negative.Choice : buttons[0].Choice;
    }

    public static DialogSpec Ok(string verb = "Aceptar") => new([new(DialogChoice.Ok, verb)]);
    public static DialogSpec OkCancel(string ok = "Aceptar", string cancel = "Cancelar", bool destructive = false) => new([new(DialogChoice.Ok, ok), new(DialogChoice.Cancel, cancel)], destructive);
    public static DialogSpec YesNoCancel(string yes = "Sí", string no = "No", string cancel = "Cancelar", bool destructive = false) => new([new(DialogChoice.Yes, yes), new(DialogChoice.No, no), new(DialogChoice.Cancel, cancel)], destructive);
    public static DialogSpec YesNo(string yes = "Sí", string no = "No", bool destructive = false) => new([new(DialogChoice.Yes, yes), new(DialogChoice.No, no)], destructive);

    /// <summary>Resultado de una tecla: Esc cancela, Enter ejecuta la acción por defecto; otras teclas no hacen nada.</summary>
    public DialogChoice? ForKey(string key) => key switch { "Escape" => Cancel, "Return" or "Enter" => Default, _ => null };
}

/// <summary>Respuesta programada de diálogos en modo verificación: sin ventana, con registro de lo preguntado.</summary>
public sealed class DialogResponder
{
    public Func<string, string, DialogSpec, DialogChoice?>? Answer { get; set; }
    public List<(string Title, string Text, DialogChoice Choice)> Log { get; } = [];

    public DialogChoice Resolve(string title, string text, DialogSpec spec)
    {
        var choice = Answer?.Invoke(title, text, spec) ?? spec.Cancel;
        if (!spec.Buttons.Any(b => b.Choice == choice)) choice = spec.Cancel;
        Log.Add((title, text, choice));
        return choice;
    }
}
