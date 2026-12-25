using System.Text.RegularExpressions;
namespace CheatGuys.Script.Core;
public sealed class ComplexWordDocumentException():IOException("El documento contiene tablas o imágenes y se abrirá en el visor para conservar su composición.");
public sealed record ImportQuestion(Guid BlockId,string Reason,string Scene,string OriginalText,string Before="",string After="");
public sealed record ImportAnalysis(ScriptProject? Project,List<ImportQuestion> Questions);
public enum ImportRole { Dialogue,Action,VisibleText,Parenthetical,Character,Note,Unclassified,Subjective,Hud,ObjectText,Transition,SecondaryHeading,Intercut,Montage,Flashback,ReturnToPresent,InsertShot,Sound }
public static class ImportReview
{
    public static ImportAnalysis Analyze(string path,IEnumerable<Character> characters)
    {
        var catalog=characters.ToList();var paragraphs=DocxImporter.ReadParagraphs(path);
        if(!paragraphs.Any(p=>DocxImporter.IsScene(p.Text)))return new(null,[]);
        var project=DocxImporter.Import(path,catalog);var questions=new List<ImportQuestion>();
        bool LegacyCue(int i){var next=i+1;while(next<paragraphs.Count&&(paragraphs[next].Style=="Parenthetical"||paragraphs[next].Left==2160&&paragraphs[next].Right>=2160))next++;return next<paragraphs.Count&&(paragraphs[next].Style=="Dialogue"||paragraphs[next].Left==1440&&paragraphs[next].Right is 1440 or 2160);}
        var sourceCursor=paragraphs.FindIndex(p=>DocxImporter.IsScene(p.Text));
        foreach(var scene in project.Scenes)
            foreach(var block in scene.Blocks)
            {
                var source=block.SourceLines??[];string? reason=null;
                var cueIndex=source.Count>0?paragraphs.FindIndex(Math.Max(0,sourceCursor),p=>p.Text==source[0].Text):-1;
                if(cueIndex>=0)sourceCursor=cueIndex+source.Count;
                if(block.Kind==BlockKind.Dialogue&&project.Characters.Any(c=>c.Id==block.CharacterId))reason="El personaje del parlamento no figura en el catálogo incorporado.";
                else if(block.Kind==BlockKind.Dialogue&&cueIndex>=0&&paragraphs[cueIndex].Style!="Character"&&paragraphs[cueIndex].Left!=2880&&!LegacyCue(cueIndex))reason="El encabezado parece un personaje, pero no utiliza el formato de diálogo esperado.";
                else if(block.Kind==BlockKind.Imported&&source.Any(l=>l.Style is "Character" or "Dialogue" or "Parenthetical"))reason="Texto con formato de parlamento o acotación sin una relación clara con su personaje.";
                else if(block.Kind==BlockKind.Action&&Regex.IsMatch(block.Text,@"^\s*(?:[¿¡]|[—-]\s+|\([^)]*\)\s*$)"))reason="Este texto podría ser diálogo o una acotación; confirma su función.";
                if(reason!=null)questions.Add(new(block.Id,reason,scene.Heading,string.Join('\n',source.Select(l=>l.Text))));
            }
        return new(project,questions);
    }
    internal const string NewPerson="Revisa el personaje nuevo ";
    /// <summary>Personaje que el guion importado nombra y el reparto no conoce; null en las demás dudas.</summary>
    public static Character? Newcomer(ScriptProject project,ImportQuestion question)=>!question.Reason.StartsWith(NewPerson,StringComparison.Ordinal)?null:
        project.Characters.FirstOrDefault(c=>c.Id==project.Scenes.SelectMany(s=>s.Blocks).First(b=>b.Id==question.BlockId).CharacterId);
    public static void Resolve(ScriptProject project,ImportQuestion question,ImportRole role,string? characterId=null,string? newCharacter=null)
    {
        var block=project.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==question.BlockId);
        if(role==ImportRole.Unclassified)return;
        var target=role switch
        {
            ImportRole.Transition=>BlockKind.Transition,
            ImportRole.SecondaryHeading=>BlockKind.SecondaryHeading,
            ImportRole.Intercut=>BlockKind.Intercut,
            ImportRole.Montage=>BlockKind.Montage,
            ImportRole.Flashback=>BlockKind.Flashback,
            ImportRole.ReturnToPresent=>BlockKind.ReturnToPresent,
            ImportRole.InsertShot=>BlockKind.InsertShot,
            ImportRole.Sound=>BlockKind.Sound,
            _=>(BlockKind?)null
        };
        if(target is BlockKind kind)
        {
            block.Kind=kind;
            block.SourceLines=null;
            block.CharacterId=null;
            block.SpeakerCue=null;
            return;
        }
        if(role==ImportRole.Dialogue&&string.IsNullOrWhiteSpace(characterId)&&string.IsNullOrWhiteSpace(newCharacter))throw new InvalidOperationException("Elige un personaje o escribe el nombre de uno nuevo.");
        if(role==ImportRole.Dialogue&&!string.IsNullOrWhiteSpace(newCharacter))
        {
            var c=project.Characters.FirstOrDefault(c=>c.Name.Equals(newCharacter.Trim(),StringComparison.OrdinalIgnoreCase));
            if(c==null){c=new Character {Id="local:"+Guid.NewGuid().ToString("N"),Name=newCharacter.Trim().ToUpperInvariant(),FullName=newCharacter.Trim()};project.Characters.Add(c);}characterId=c.Id;
        }
        if(role==ImportRole.Subjective&&string.IsNullOrWhiteSpace(characterId))throw new InvalidOperationException("Elige el personaje de la subjetiva.");
        if(role is ImportRole.Subjective or ImportRole.Hud or ImportRole.ObjectText or ImportRole.VisibleText){block.Kind=role switch {ImportRole.Subjective=>BlockKind.Subjective,ImportRole.Hud=>BlockKind.Hud,ImportRole.ObjectText=>BlockKind.ObjectText,_=>BlockKind.Screen};block.CharacterId=role==ImportRole.Hud?"akane":characterId;block.SourceLines=null;block.SpeakerCue=null;return;}
        var wasDialogue=block.Kind==BlockKind.Dialogue;
        // La duda es quién es ese nombre: la respuesta vale para todas sus líneas.
        if(role==ImportRole.Dialogue&&Newcomer(project,question) is {} person&&person.Id!=characterId)
        {
            foreach(var line in project.Scenes.SelectMany(s=>s.Blocks).Where(b=>b.CharacterId==person.Id))line.CharacterId=characterId;
            project.Characters.Remove(person);
            return;
        }
        block.SourceLines=null;
        if(role==ImportRole.Dialogue){block.Kind=BlockKind.Dialogue;block.CharacterId=characterId;block.SpeakerCue=null;if(!wasDialogue)block.Text=question.OriginalText;}
        else
        {
            block.Text=question.OriginalText;block.Kind=role==ImportRole.Action?BlockKind.Action:role==ImportRole.Note?BlockKind.Note:BlockKind.Imported;
            block.ExportStyle=role switch {ImportRole.VisibleText=>"VisibleText",ImportRole.Parenthetical=>"Parenthetical",ImportRole.Character=>"Character",_=>"Action"};
        }
    }
}
