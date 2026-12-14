using CheatGuys.Script.Core;
using System.Text.Json;

static class StudioReadinessChecks
{
    public static void Run(Action<bool,string> check)
    {
        StructureChecks(check);
        StructureCompatibility(check);
        long limit=DrivePublicationSize.MaxFileBytes;
        DrivePublicationSize.Check(limit,limit);
        check(true,"Drive accepts both files exactly at the 5 MiB boundary");
        foreach(var (cgs,word,label) in new[]{(limit+1,limit,"CGS"),(limit,limit+1,"Word")}){
            try{DrivePublicationSize.Check(cgs,word);throw new Exception("Oversized file accepted");}
            catch(IOException ex){check(ex.Message.Contains(label)&&ex.Message.Contains((limit+1).ToString("N0")),"Drive identifies oversized "+label+" and its byte count");}
        }
        var speech=new ScriptBlock{Kind=BlockKind.Dialogue,Text="Hola"};
        var screen=new ScriptBlock{Kind=BlockKind.Screen,Text="PRUEBA 💥"};
        var note=new ScriptBlock{Kind=BlockKind.Note,Text="privado 💥"};
        var doc=new ScriptProject{Scenes=[new Scene{Blocks=[speech,screen,note]}]};
        var issues=DeliveryReview.Check(doc);
        check(issues.Count==3 && issues.Single(i=>i.BlocksExport).Block==screen.Id && issues.Any(i=>i.Block==speech.Id&&!i.BlocksExport),
            "Preflight locates speaker, support and unsupported PDF glyph while excluding notes");
        var importedNote=new ScriptBlock{Kind=BlockKind.Imported,ExportStyle="Internal",SourceLines=[new("Action","Borrador 💥")]};
        var emptyUnknown=new ScriptBlock{Kind=BlockKind.Imported,ExportStyle="Desconocido",Text=""};
        var legacy=new ScriptProject{Scenes=[new Scene{Blocks=[importedNote,emptyUnknown]}]};
        var legacyIssues=DeliveryReview.Check(legacy);
        check(legacyIssues.Count==1 && legacyIssues.Single().Block==emptyUnknown.Id && legacyIssues.Single().BlocksExport,
            "Preflight omits imported editorial blocks and flags empty unresolved styles as the official export does");
        var basis=new WorkflowSnapshot(true,new("draft",1,[]),3,"hash",ProductionPolicy.Evaluate("administrator","a",null));
        var review=new DeliveryReviewSource(1,3,"hash",JsonSerializer.SerializeToElement(doc,ProjectCodec.Options));
        check(review.Check(basis).SequenceEqual(issues),"Shared and local preflight identify the same scene and block IDs");
        try{review.Check(basis with{Revision=4});throw new Exception("Stale review accepted");}
        catch(IOException){check(true,"A newer revision requires a fresh delivery review");}
        var folder=Directory.CreateTempSubdirectory("ibs-recovery-");
        string good=Path.Combine(folder.FullName,"a.cgs.json"),bad=Path.Combine(folder.FullName,"z.cgs.json");
        try{
            ProjectStore.Save(good,doc);File.WriteAllText(bad,"{");
            var rows=RecoveryCopies.List(folder.FullName).ToList();
            check(rows.Count==2&&rows[0].Error!=null&&rows[1].Title==doc.Title&&File.ReadAllText(bad)=="{",
                "A damaged recovery entry remains intact and does not hide the next readable copy");
        }finally{File.Delete(good);File.Delete(bad);folder.Delete();}
    }

    private static void StructureCompatibility(Action<bool,string> check)
    {
        var doc=new ScriptProject();
        doc.Scenes[0].Blocks=Enum.GetValues<BlockKind>().Where(ScriptStructure.IsStructuralBlock)
            .Select(kind=>new ScriptBlock{Kind=kind,Text="ENSAYO "+kind,Cue="indicación original"}).ToList();
        var legacyOptions=new JsonSerializerOptions(ProjectCodec.Options);
        legacyOptions.Converters.RemoveAt(0);
        var legacy=JsonSerializer.Deserialize<ScriptProject>(ProjectCodec.Encode(doc),legacyOptions)!;
        check(legacy.Scenes[0].Blocks.All(block=>block.Kind==BlockKind.Imported) &&
            ScriptText.Lines(legacy,legacy.Characters).SequenceEqual(ScriptText.Lines(doc,doc.Characters)),
            "Previous format opens every new structural type and exports identical text and style");
        var elements=SharedScript.Elements(doc);
        var restored=SharedScript.Apply(doc,elements);
        check(restored.Scenes[0].Blocks.Zip(doc.Scenes[0].Blocks).All(pair=>
            pair.First.Kind==pair.Second.Kind && pair.First.Id==pair.Second.Id && pair.First.Cue==pair.Second.Cue) &&
            SharedScript.Fingerprint(elements)==SharedScript.Fingerprint(SharedScript.Elements(restored)),
            "Shared editor restores structure, IDs, cue and fingerprint after a compatible round trip");
    }

    private static void StructureChecks(Action<bool,string> check)
    {
        var cut = new ScriptBlock { Kind = BlockKind.Imported, Text = "CORTE A:",
            SourceLines = [new("Transition", "CORTE A:")] };
        var sequence = new ScriptBlock { Text = "FLASHBACK 1 · IZUMI" };
        var intercut = new ScriptBlock { Text = "INTERCORTE CON EL ACCESO. Kenji espera." };
        var location = new ScriptBlock { Text = "PASILLO — CONTINUO" };
        var insert = new ScriptBlock { Text = "PRIMER PLANO DE LA PANTALLA" };
        var ordinary = new ScriptBlock { Text = "KENJI CIERRA LA PUERTA." };
        var quoted = new ScriptBlock { Kind = BlockKind.Dialogue, Text = "CORTE A:" };
        var doc = new ScriptProject { Scenes = [new() { Blocks = [cut,sequence,intercut,location,insert,ordinary,quoted] },new()] };
        var findings=ScriptStructure.Check(doc,0);
        check(findings.Select(f=>f.BlockId).SequenceEqual(new[]{cut.Id,sequence.Id,intercut.Id,location.Id,insert.Id}) &&
            ScriptStructure.Check(doc,1).Count==0,"Review locates structural cues without treating dialogue or a capitalized action as a cut");
        var exportBefore=ScriptText.Lines(doc,doc.Characters);
        check(ScriptStructure.ConvertCut(cut) && cut.Kind==BlockKind.Transition &&
            exportBefore.SequenceEqual(ScriptText.Lines(doc,doc.Characters)),
            "Confirmed conversion preserves the printable manuscript, and only explicit cuts can convert");
    }
}
