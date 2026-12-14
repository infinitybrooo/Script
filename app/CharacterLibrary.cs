using System.IO;
using System.Text.Json;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private List<Character> _library=[];
    private string LibraryPath=>Path.Combine(_local,"character-library.json");
    private void LoadCharacterLibrary()
    {
        if(_verificationMode)return;
        try{if(File.Exists(LibraryPath))_library=JsonSerializer.Deserialize<List<Character>>(File.ReadAllText(LibraryPath),ProjectCodec.Options)??[];}
        catch(Exception ex)when(ex is IOException or JsonException){_library=[];}
    }
    private void SaveCharacter(Character character,bool shared=true)
    {
        if(!CanWriteDocument())return;
        if(_project.Identity!=null)
        {
            if(shared&&!_verificationMode&&_project.Identity.ProjectId is Guid id&&Catalog.Read().SingleOrDefault(p=>p.ProjectId==id) is {} production){
                if(production.DriveFolderId!=null&&production.SystemKey!="cheatguys"){
                    var version=production.CharacterRevisions.GetValueOrDefault(character.Id);
                    var prior=_project.Characters.FirstOrDefault(p=>p.Id==character.Id)??_characters.FirstOrDefault(p=>p.Id==character.Id);
                    var published=production.Characters.FirstOrDefault(p=>p.Id==character.Id);
                    if(version>0&&JsonSerializer.Serialize(prior,ProjectCodec.Options)!=JsonSerializer.Serialize(published,ProjectCodec.Options))
                        throw new IOException("La ficha del guion difiere de la del estudio. Abre Personajes desde la producción para comparar y editar la revisión vigente.");
                    SaveStudioCharacter(id,character,version);
                }
                else Catalog.SaveCharacter(id,character);
            }
            Mutate(()=>{_project.Characters.RemoveAll(c=>c.Id==character.Id);_project.Characters.Add(character);});SaveNow();return;
        }
        var next=_library.Where(c=>c.Id!=character.Id).Append(character).ToList();
        var validation=ProjectCodec.Clone(_project);validation.Characters.RemoveAll(c=>c.Id==character.Id);validation.Characters.Add(character);ProjectCodec.Decode(ProjectCodec.Encode(validation));
        if(System.Text.Encoding.UTF8.GetByteCount(ProjectCodec.Encode(validation))>48*1024*1024||System.Text.Encoding.UTF8.GetByteCount(JsonSerializer.Serialize(next,ProjectCodec.Options))>48*1024*1024)throw new IOException("Las referencias superan el espacio disponible. Reduce o quita imágenes antes de guardar esta ficha.");
        if(shared&&!_verificationMode){Directory.CreateDirectory(_local);var temp=LibraryPath+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(next,ProjectCodec.Options));if(File.Exists(LibraryPath))File.Replace(temp,LibraryPath,LibraryPath+".bak");else File.Move(temp,LibraryPath);}
        if(shared)_library=next;Mutate(()=>{_project.Characters.RemoveAll(c=>c.Id==character.Id);_project.Characters.Add(character);});SaveNow();
    }
    private Brush DialogueAccent(string? id)
    {
        return Readability.CharacterAccent(_characters.FirstOrDefault(c=>c.Id==id)?.AccentColor);
    }
}
