namespace CheatGuys.Script.Core;

public sealed class EditorAssignments
{
    readonly Dictionary<string,string> names;
    public WorkflowPerson[] Options { get; }
    public string[] ApprovalEditors { get; }
    public string[] Added { get; }
    public string[] Removed { get; }
    public string[] Kept { get; }

    public EditorAssignments(IEnumerable<WorkflowPerson?>? team,IEnumerable<string?>? saved,IEnumerable<string?>? selected)
    {
        ApprovalEditors=(saved??[]).OfType<string>().ToArray();
        var chosen=(selected??[]).OfType<string>().ToArray();
        Added=chosen.Except(ApprovalEditors).ToArray();
        Removed=ApprovalEditors.Except(chosen).ToArray();
        Kept=ApprovalEditors.Intersect(chosen).ToArray();

        var people=(team??[]).OfType<WorkflowPerson>().Where(p=>p.Sub!=null).DistinctBy(p=>p.Sub).ToArray();
        var available=people.Select(p=>p.Sub).ToHashSet();
        var savedMissing=ApprovalEditors.Except(available).ToArray();
        var missing=savedMissing.Concat(Added.Except(available)).ToArray();
        var suffixes=DistinctLabels.Suffixes(missing);
        var all=people.Concat(missing.Select((sub,i)=>new WorkflowPerson(sub,"Cuenta no disponible "+suffixes[i]))).ToArray();
        var labels=DistinctLabels.For(all,p=>p.Name,p=>p.Sub);
        var labeled=all.Select((p,i)=>p with {Name=labels[i]}).ToArray();
        Options=labeled[..(people.Length+savedMissing.Length)];
        names=labeled.ToDictionary(p=>p.Sub,p=>p.Name);
    }

    string ListNames(string[] ids)=>ids.Length==1?names[ids[0]]:
        string.Join(", ",ids.SkipLast(1).Select(id=>names[id]))+" y "+names[ids[^1]];

    const string Empty="Sin editores asignados";
    public string ApprovalConfirmation(string? target)
    {
        var text=$"¿Aprobar el cambio a {WorkflowState.LabelFor(target)}?\n";
        text+=ApprovalEditors.Length switch
        {
            0=>Empty,
            1=>"Se conserva el editor "+ListNames(ApprovalEditors)+".",
            _=>"Se conservan los editores "+ListNames(ApprovalEditors)+"."
        };
        if(Added.Length>0 || Removed.Length>0) text+="\nLos cambios de editores sin aplicar no se guardarán.";
        return text;
    }

    public string ApplyConfirmation(string? previous,string? target)
    {
        var text=previous==target?$"¿Aplicar asignaciones en {WorkflowState.LabelFor(target)}?":
            $"¿Cambiar de {WorkflowState.LabelFor(previous)} a {WorkflowState.LabelFor(target)}?";
        if(Added.Length>0) text+=(Added.Length==1?"\nSe agrega ":"\nSe agregan ")+ListNames(Added)+".";
        if(Removed.Length>0) text+=(Removed.Length==1?"\nSe quita ":"\nSe quitan ")+ListNames(Removed)+".";
        if(Kept.Length+Added.Length==0) text+="\n"+Empty;
        else if(Added.Length+Removed.Length==0) text+="\nSin cambios de editores.";
        return text;
    }
}
