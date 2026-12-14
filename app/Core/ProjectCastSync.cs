namespace CheatGuys.Script.Core;

public static class ProjectCastSync
{
    public static async Task<bool> Pull(StudioCatalog catalog, Guid project,
        Func<string?,Task<ProjectCharacterPage>> list, Func<string,Task<ProjectCharacter>> read,
        Func<bool> stillCurrent)
    {
        var versions=catalog.Project(project).CharacterRevisions;
        var updates=new List<ProjectCharacter>();
        string? cursor=null;
        var cursors=new HashSet<string>();
        do {
            var page=await list(cursor);
            foreach(var row in page.Items){
                if(versions.GetValueOrDefault(row.Id)>=row.Revision)continue;
                var profile=await read(row.Id);
                if(profile.Id!=row.Id||profile.Revision<row.Revision)throw new IOException("El catálogo cambió durante la descarga.");
                updates.Add(profile);
            }
            cursor=page.Next;
            if(cursor!=null&&!cursors.Add(cursor))throw new IOException("Paginación de personajes inválida.");
        } while(cursor!=null);
        return stillCurrent()&&catalog.AcceptProjectCharacters(project,updates);
    }

    public static async Task<ProjectCharacter> Save(StudioCatalog catalog,Guid project,Character profile,long revision,
        Func<ProjectCharacterDraft,Task<ProjectCharacter>> write,Func<bool> stillCurrent)
    {
        var draft=new ProjectCharacterDraft(profile,revision);
        catalog.StageProjectCharacter(project,profile,revision);
        var saved=await write(draft);
        if(saved.Id!=profile.Id||saved.Revision!=revision+1)throw new IOException("Recibo de ficha inválido.");
        if(!stillCurrent())throw new OperationCanceledException("La cuenta cambió durante el guardado.");
        catalog.AcceptProjectCharacters(project,[saved],draft);
        return saved;
    }
}
