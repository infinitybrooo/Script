using CheatGuys.Script.Core;
namespace InfinityScript.Mobile;

// Etiquetas de elección que nunca se repiten. La persona elige por posición, no por texto: dos cuentas o fichas iguales siguen siendo dos opciones.
public static class ChoiceLabels
{
    public static string Count(int n,string one,string many)=>$"{n} {(n==1?one:many)}";

    public static string Role(string role)=>role switch{"administrator"=>"Administración","editor"=>"Edición",_=>"Revisión"};

    // Personas: nombre y rol; si siguen iguales, el final de la cuenta.
    public static string[] Members(IReadOnlyList<StudioMember> members,params string[] fixedOptions)=>
        Reserve(DistinctLabels.For(members,m=>m.Name,m=>m.Sub,m=>Role(m.Role)),fixedOptions,"persona");

    // Personajes: nombre completo y nombre corto; si siguen iguales, jerarquía y final de la ficha.
    public static string[] Characters(IReadOnlyList<Character> characters,params string[] fixedOptions)=>
        Reserve(DistinctLabels.For(characters,c=>c.FullName+" · "+c.Name,c=>c.Id,c=>CharacterHierarchy.Label(c).Trim(),"ficha"),fixedOptions,"ficha");

    // Proyectos, capítulos o escenas con el mismo texto: se distinguen por un final estable.
    public static string[] Unique<T>(IEnumerable<T> items,Func<T,string?> label,Func<T,string?> id,string noun)=>
        DistinctLabels.For(items,label,id,noun:noun);

    // Una opción fija («Sin responsable») conserva su texto; la persona con el mismo nombre lo cambia.
    static string[] Reserve(string[] labels,string[] fixedOptions,string suffix)
    {
        var used=new HashSet<string>(fixedOptions,StringComparer.CurrentCultureIgnoreCase);
        var result=new string[labels.Length];
        var pending=new List<int>();
        for(int i=0;i<labels.Length;i++)
            if(used.Contains(labels[i].Trim()))pending.Add(i);else result[i]=labels[i];
        foreach(var label in result.Where(l=>l!=null))used.Add(label);
        foreach(var i in pending)
        {
            var basis=labels[i]+" · "+suffix;var candidate=basis;
            for(int number=2;!used.Add(candidate);number++)candidate=$"{basis} ({number})";
            result[i]=candidate;
        }
        return result;
    }
}

public static class WorkflowCommands
{
    // Aprobar cambia la etapa y conserva los editores ya guardados; las marcas sin aplicar no viajan.
    public static WorkflowMutation Approve(WorkflowSnapshot basis,WorkflowRequest request,EditorAssignments assignments)=>
        WorkflowMutation.Create(basis,request.Target,assignments.ApprovalEditors,request:request.Id);
}
