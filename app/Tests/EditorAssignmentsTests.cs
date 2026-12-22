using CheatGuys.Script.Core;

static class EditorAssignmentsTests
{
    public static void Run(Action<bool,string> check)
    {
        StudioMember[] people = [
            new("a4821","José","Autor"), new("b4821","José","Autor"),
            new("c4821","José","Lector"), new("d"," Luz ","Autor")
        ];
        var labels = DistinctLabels.For(people, p=>p.Name, p=>p.Sub, p=>p.Role);
        check(labels.SequenceEqual(["José · Autor · cuenta …a4821","José · Autor · cuenta …b4821",
            "José · Lector"," Luz "]), "C1 tres homónimos, rol, sufijo y orden");
        var collisions = DistinctLabels.For(new[]{"Ana","Ana","Ana · cuenta …1234"}, n=>n, _=>"1234");
        check(collisions.Distinct().Count()==3 && collisions[2]=="Ana · cuenta …1234", "C1 reserva etiquetas únicas");
        var hidden = DistinctLabels.For(new string?[]{null,null,"x@example.org"}, n=>n, _=>"x@example.org", _=>"x@example.org");
        check(hidden.Distinct().Count()==3 && hidden.All(n=>!n.Contains('@')), "C1 nulos y correos");

        var names = DistinctLabels.For(new[]{"@akane","Akane @ chat","akane@example.org"}, n=>n, n=>n);
        check(names.SequenceEqual(["@akane","Akane @ chat","Sin nombre"]), "C1 conserva nombres con @ y oculta el correo completo");
        var characters = DistinctLabels.For(new[]{"a4821","b1735"}, _=>"@akane", id=>id, noun:"ficha");
        check(characters.SequenceEqual(["@akane · ficha …4821","@akane · ficha …1735"]), "C1 distingue personajes por ficha");

        WorkflowPerson[] team = [new("u1000","Ana"), new("u2000","Ana"), new("u3000","Sol")];
        string[] saved = ["x1234","u2000"];
        var changes = new EditorAssignments(team,saved,["u1000","u3000"]);
        check(changes.Options.Select(p=>p.Sub).SequenceEqual(["u1000","u2000","u3000","x1234"])
            && changes.Options.Last().Name=="Cuenta no disponible …1234", "C1 conserva la cuenta ausente");
        check(changes.ApprovalEditors.SequenceEqual(saved) && changes.ApprovalConfirmation("review")==
            "¿Aprobar el cambio a Revisión?\nSe conservan los editores Cuenta no disponible …1234 y Ana · cuenta …2000.\nLos cambios de editores sin aplicar no se guardarán.",
            "C1 aprobar conserva el orden guardado y avisa");
        check(changes.ApplyConfirmation("draft","final")==
            "¿Cambiar de Borrador a Final?\nSe agregan Ana · cuenta …1000 y Sol.\nSe quitan Cuenta no disponible …1234 y Ana · cuenta …2000.",
            "C1 aplicar muestra ambas etapas, altas y bajas");
        var same = new EditorAssignments(team,saved,saved.Reverse());
        check(same.Kept.SequenceEqual(saved) && !same.Added.Any() && !same.Removed.Any()
            && !same.ApprovalConfirmation("final").Contains("sin aplicar"), "C1 sin cambios al reordenar");
        var add = new EditorAssignments(team,["u3000"],["u3000","u1000"]);
        check(add.Added.SequenceEqual(["u1000"]) && !add.Removed.Any() && add.Kept.SequenceEqual(["u3000"])
            && add.ApplyConfirmation("draft","draft").Contains("Se agrega Ana · cuenta …1000.")
            && add.ApprovalConfirmation("review").Contains("Se conserva el editor Sol."), "C1 solo alta");
        var remove = new EditorAssignments(team,["u3000"],[]);
        check(remove.Removed.SequenceEqual(["u3000"]) && !remove.Added.Any()
            && remove.ApplyConfirmation("review","final").EndsWith("Se quita Sol.\nSin editores asignados"), "C1 solo baja");
        var known = new Dictionary<string,string>{["x1234"]="Mara Ruiz"};
        var former = new EditorAssignments(team,["x1234","y5678"],["x1234"],known);
        check(former.Options.Select(p=>p.Name).SequenceEqual(["Ana · cuenta …1000","Ana · cuenta …2000","Sol","Mara Ruiz · ya no es editor","Cuenta no disponible …5678"])
            && former.ApprovalConfirmation("final").Contains("Mara Ruiz · ya no es editor y Cuenta no disponible …5678"), "C1c cuenta existente que ya no es editora");
        var noData = new EditorAssignments(team,["x1234"],["x1234"],new Dictionary<string,string>());
        check(noData.Options.Last().Name=="Cuenta no disponible …1234", "C1c sin datos conserva Cuenta no disponible");
        var duplicated = new EditorAssignments(team,["x1234","u1000","x1234","u1000"],["u1000"]);
        check(duplicated.ApprovalEditors.SequenceEqual(["x1234","u1000"]) && duplicated.Removed.SequenceEqual(["x1234"])
            && duplicated.Options.Count(p=>p.Sub=="x1234")==1 && duplicated.Options.Last().Name=="Cuenta no disponible …1234", "C1c sub duplicado en saved se deduplica en orden");
        var empty = new EditorAssignments(null,null,null);
        var absent = new EditorAssignments([null],[null,"a1234","b1234"],["c9876",null]);
        check(absent.Options.Select(p=>p.Name).SequenceEqual(["Cuenta no disponible …a1234","Cuenta no disponible …b1234"])
            && absent.ApplyConfirmation("draft","review").Contains("Se agrega Cuenta no disponible …9876.")
            && absent.ApprovalEditors.SequenceEqual(["a1234","b1234"]), "C1 ausentes con mismo final y marca pendiente");
        check(!empty.Options.Any() && !empty.ApprovalEditors.Any()
            && empty.ApprovalConfirmation(null).EndsWith("Sin editores asignados")
            && empty.ApplyConfirmation(null,null).EndsWith("Sin editores asignados"), "C1 sin editores");
    }
}
