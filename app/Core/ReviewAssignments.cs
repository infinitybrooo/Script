namespace CheatGuys.Script.Core;

// A studio account that can be responsible for a scene note (same roles as project_permissions).
public sealed record StudioMember(string Sub,string Name,string Role)
{
    // The studio only accepts as responsible an account that can comment.
    public bool CanReview=>Role!="reader";
    public override string ToString()=>Name;
}

// What an update does with the note's responsible account: keep it, clear it or give it to someone.
public sealed record ReviewAssignee(bool Unchanged,StudioMember? Member)
{
    public static readonly ReviewAssignee Keep=new(true,null);
    public static readonly ReviewAssignee Nobody=new(false,null);
    public static ReviewAssignee To(StudioMember member)=>new(false,member);
}

public sealed record AssignedNote(Guid DocumentId,Guid NoteId,string Anchor,string Text,string Status,long UpdatedAt);

// Open notes assigned to the signed-in account across a production, with a count per episode.
public sealed record AssignmentPage(List<AssignedNote> Items,Dictionary<Guid,int> ByDocument)
{
    public int Count(Guid document)=>ByDocument.GetValueOrDefault(document);
    public string Label(string stage,Guid document)=>Decorate(stage,Count(document));
    public static string Decorate(string stage,int count)=>count<=0?stage:stage+" · "+(count==1?"1 asignada a ti":$"{count} asignadas a ti");
}
