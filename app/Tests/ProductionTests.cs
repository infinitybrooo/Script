using CheatGuys.Script.Core;

static class ProductionTests
{
    internal static ScriptProject Sample()
    {
        ScriptBlock Line(VoiceMode mode, string text = "Hola mundo") =>
            new() { Kind = BlockKind.Dialogue, CharacterId = "a", Mode = mode, Text = text };
        return new() { Scenes = [
            new() { Blocks = [Line(VoiceMode.Spoken), Line(VoiceMode.VoiceOver), Line(VoiceMode.AudibleThought)] },
            new() { Blocks = [Line(VoiceMode.OffScreen), Line(VoiceMode.Phone), Line(VoiceMode.Singing),
                Line(VoiceMode.Written), Line(VoiceMode.Spoken, " "), new() { Kind = BlockKind.Action, CharacterId = "a", Text = "Sale" }] }
        ] };
    }

    public static void Run(Action<bool,string> check)
    {
        var doc = Sample();
        var actor = new Character { Id = "a", Name = "Ana" };
        doc.Scenes[0].Blocks.Add(new() { Kind = BlockKind.Dialogue, CharacterId = "incidental:voz", SpeakerCue = "Voz (V.O.)", Text = "Hola" });
        var rows = ScriptStatistics.Calculate(doc, [actor]);
        check(ScriptStatistics.ForCharacter(rows, actor) == new CharacterStats("a","Ana",4,8,2,1,1,1), "Ficha por modalidad");
        check(ScriptStatistics.ForCharacter(rows, new() { Id = "A", Name = "Otra" }) == new CharacterStats("A","Otra",0,0,0,0,0,0), "Ficha ausente");
        check(ScriptStatistics.ForCharacter(rows, new() { Id = "incidental:voz" }).Name == "Voz", "Rótulo incidental");
        doc.Scenes[1].Blocks[1].Mode = VoiceMode.Written;
        check(ScriptStatistics.ForCharacter(ScriptStatistics.Calculate(doc, [actor]), actor) ==
            new CharacterStats("a","Ana",3,6,2,1,1,2), "Ficha actualizada tras cambiar teléfono a escrito");
    }
}
