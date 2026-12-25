using CheatGuys.Script.Core;
using System.Diagnostics;
using System.Xml.Linq;

static class ScreenplayExchangeTests
{
    public static void Run(Action<bool, string> check)
    {
        ScriptProject Parse(string text) => ProjectCodec.Clone(ScreenplayAdapters.Fountain(text,"Prueba"));
        var p=Parse("\uFEFFINT. CASA #7A#\r\n\r\n¡PUM!\r\n\r\n@nombre");
        check(p.Characters.Count==0 && p.Authors=="" && p.Scenes.Single().Blocks.Select(b=>b.Text).SequenceEqual(["¡PUM!","nombre"]),"Acciones aisladas y autor ausente");
        p=Parse("Title:\n   La luz\n   azul\nAuthors: Luz\n   Sol\nCredit: Por\nDraft date: ayer\n\nEST. CASA #7A#\n\nINT./EXT. AUTO #? #\n\nINT/EXT SOL\n\nI/E. MAR");
        check(p.Title.Contains("azul") && p.Authors.Contains("Sol") && p.Authors.Contains("Luz") && p.ImportWarnings.Count==1 && p.Scenes.Count==4 && p.Scenes[0].DisplayNumber=="7A" && p.Scenes[1].Heading.EndsWith("#? #"),"Portada completa y números válidos e inválidos");
        p=Parse("ANA (V.O.) (CONT'D)\n(bajo)\nHola\n  \nadiós\n(grita)\nVen\n\nANA (O.C.)\nSí\n\nANA (O.S.)\nVa\n\nANA (CONT.)\nNo\n\nANA (teléfono)\nSol\n\nANA (eco)\nLuz\n\nBETO ^\nVen\n\nBETO ^\nYa");
        var lines=p.Scenes.Single().Blocks;
        check(p.Characters.Count==2 && p.Characters.Last().Name=="BETO" && p.ImportWarnings.Count==1 && lines[6].SpeakerCue=="ANA (eco)" &&
            lines.Take(6).Select(b=>b.Mode).SequenceEqual([VoiceMode.VoiceOver,VoiceMode.VoiceOver,VoiceMode.OffScreen,VoiceMode.OffScreen,VoiceMode.Spoken,VoiceMode.Phone]),"Extensiones, continuación, rótulo y simultaneidad");
        check(lines[0].Text=="Hola\n\nadiós" && lines[0].Parenthetical=="bajo" && lines[1].Parenthetical=="grita","Acotaciones intermedias y pausa");
        p=Parse("!GRITO\nsigue **uno** *dos* ***tres*** _más_ \\*\n\n..puntos\n\n# Parte\n= resumen\n===\n> centro <\n~letra\n\nANA\n~canta\n\nantes [[nota\nlarga]] después\n/* fuera */");
        lines=p.Scenes.Single().Blocks;
        check(lines[0].Text=="GRITO\nsigue uno dos tres más *" && lines.Count(b=>b.Kind==BlockKind.Note)==4 && lines.Any(b=>b.Text.Contains("después")) && lines.Any(b=>b.Mode==VoiceMode.Singing) && lines.Any(b=>b.Text=="centro") && p.ImportWarnings.Count>0,"Sintaxis Fountain, notas y letra");
        string[] actions=["Ana abre la puerta.\nMira.","¡PUM!","INT. FALSO","> flecha","(gesto)","","FADE TO:"," sangría","Luz: apagada","#1","[[x]]","/* y */","~ola","@red"];
        var plain=new ScriptProject{Title="T",Scenes=[new(){Heading="INT. CASA - DÍA",Blocks=actions.Where(a=>a!="").Select(a=>new ScriptBlock{Text=a}).ToList()}]};
        var written=ScreenplayExport.Fountain(plain,[]);
        check(written.Contains("\nAna abre la puerta.\nMira.\n") && written.Contains("!¡PUM!") && written.Contains("\nLuz: apagada"),"Fountain marca solo la acción ambigua");
        check(Parse(written).Scenes.Single().Blocks is var read && read.All(b=>b.Kind==BlockKind.Action) && read.Select(b=>b.Text.Trim()).SequenceEqual(actions.Where(a=>a!="").Select(a=>a.Trim())),"Las acciones ambiguas vuelven como acción");
        var path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".fountain");
        var xml=Path.ChangeExtension(path,"fdx");
        try
        {
            try { Parse(" \n\n");check(false,"Fountain vacío aceptado"); }
            catch(InvalidDataException){check(true,"Fountain vacío rechazado");}
            check(Parse(new string('*',100000)).Scenes.Single().Blocks.Single().Text.Length==100000,"Marcadores sin cierre conservados");
            p=Parse("ANA\nHola [[indicación\nprivada]] mundo\nAdiós");
            check(p.Scenes[0].Blocks is [{Kind:BlockKind.Dialogue,Text:"Hola mundo\nAdiós"},{Kind:BlockKind.Note,Text:"indicación\nprivada"}],"Nota incrustada sin cortar el parlamento");
            p=Parse("INT. CASA\n\nANA\nHola");
            check(p.ImportWarnings.Count==0,"Importación sencilla sin avisos");
            p.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Dialogue,CharacterId="incidental:1",SpeakerCue="Guardia",Mode=VoiceMode.Phone,Text="¡Alto!"});
            p.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Action,Text="[[literal]] /*otra*/ \\* _x_ #\n> CORTE A:"});
            foreach(var file in new[]{xml,path})
            {
                File.WriteAllText(file,file==xml?ScreenplayExport.Fdx(p,[]):ScreenplayExport.Fountain(p,[]));
                var copy=ScreenplayAdapters.Read(file);
                check(copy.Characters.Last().Name=="Guardia" && copy.Scenes.Single().DisplayNumber=="01" && copy.Scenes[0].Blocks[1].Mode==VoiceMode.Phone && copy.Scenes[0].Blocks.Last().Text==p.Scenes[0].Blocks.Last().Text,"Incidental, número automático y marcas literales "+Path.GetExtension(file));
            }
            File.WriteAllText(xml,"""
                <FinalDraft><Content><Paragraph Type="Shot"><Text>Plano</Text></Paragraph>
                <Paragraph Type="General"><Text>General</Text></Paragraph><Paragraph Type="Cast List"><Text>Lista</Text></Paragraph>
                <Paragraph Type="New Act"><Text>Inicio</Text></Paragraph><Paragraph Type="End of Act"><Text>Fin</Text></Paragraph>
                <Paragraph Type="Show/Ep. Title"><Text>Serie</Text></Paragraph></Content>
                <TitlePage><Content><Paragraph><Text>Brisa</Text></Paragraph><Paragraph><Text>Written by</Text></Paragraph>
                <Paragraph><Text>Sol</Text></Paragraph></Content></TitlePage></FinalDraft>
                """);
            p=ProjectCodec.Clone(ScreenplayAdapters.Read(xml));
            check(p.Title=="Brisa" && p.Authors=="Sol" && p.Scenes.Single().Blocks.Select(b=>b.Kind).SequenceEqual([BlockKind.Camera,BlockKind.Action,BlockKind.Action,BlockKind.SequenceStart,BlockKind.SequenceEnd,BlockKind.Action]),"Portada FDX con crédito y tipos reconocidos");
            File.WriteAllBytes(xml,System.Text.Encoding.Latin1.GetBytes("<FinalDraft><Content><Paragraph Type='Action'><Text>año</Text></Paragraph></Content></FinalDraft>"));
            check(ScreenplayAdapters.Read(xml).Scenes[0].Blocks.Single().Text=="año","FDX sin declaración en Windows-1252");
            check(Parse("ANA\n(sola)").Scenes.Single().Blocks.Select(b=>b.Text).SequenceEqual(["ANA","(sola)"]),"Rótulo sin parlamento conserva también la acotación");
            File.WriteAllBytes(path,[0x61,0xf1,0x6f]);
            check(ScreenplayAdapters.Read(path).Scenes.Single().Blocks.Single().Text=="año","Fountain Windows-1252");
            File.WriteAllText(path,"ANA (V.O.)\nSí\n\nANÁ\nUno\n\nANÁ\nDos");
            var analysis=ScreenplayAdapters.Analyze(path,[new(){Id="a",Name="Ana",FullName="Aná"}]);
            p=ProjectCodec.Clone(analysis.Project!);
            check(p.Characters.Single().Id==ScreenplayAdapters.Read(path).Characters.Last().Id && p.Characters[0].Id.StartsWith("imported:") && p.Scenes[0].Blocks[0].CharacterId=="a" && analysis.Questions.Single().BlockId==p.Scenes[0].Blocks[1].Id,"Reparto exacto y duda estable del primer parlamento");
            ImportReview.Resolve(p,analysis.Questions.Single(),ImportRole.Dialogue,"a");
            check(p.Scenes[0].Blocks.All(b=>b.CharacterId=="a" && b.Text is "Sí" or "Uno" or "Dos") && !p.Characters.Any(c=>c.Id.StartsWith("imported:")),"Vincular un nombre nuevo alcanza todas sus líneas y no deja duplicado");
            File.WriteAllText(xml,"""
                <FinalDraft><Content><Paragraph Type="Scene Heading" Number="2B"><Text>EXT. SOL</Text></Paragraph>
                <Paragraph><DualDialogue><Paragraph Type="Character"><Text>ANA</Text></Paragraph>
                <Paragraph Type="Dialogue"><Text>Uno</Text><ScriptNote><Paragraph><Text>Nota</Text></Paragraph></ScriptNote></Paragraph>
                <Paragraph Type="Character"><Text>BETO</Text></Paragraph><Paragraph Type="Singing"><Text>Dos</Text></Paragraph></DualDialogue></Paragraph>
                <Paragraph Type="Character"><Text>SOLA</Text></Paragraph>
                <Paragraph Type="X"><Text>A</Text></Paragraph><Paragraph Type="X"><Text>B</Text></Paragraph></Content></FinalDraft>
                """);
            analysis=ScreenplayAdapters.Analyze(xml,[]);
            p=ProjectCodec.Clone(analysis.Project!);
            lines=p.Scenes.Single().Blocks;
            check(p.Characters.Count==2 && p.Authors=="" && p.Scenes[0].DisplayNumber=="2B" && lines[0].Text=="Uno" && lines[1].Kind==BlockKind.Note && lines[2].Mode==VoiceMode.Singing && lines[3].Text=="SOLA" && analysis.Questions.Count==2 && p.ImportWarnings.Count==2,"FDX anidado, nota separada, personaje solo y tipo desconocido agrupado");
            foreach(var invalid in new[]{"","<!DOCTYPE FinalDraft><FinalDraft><Content/></FinalDraft>","<FinalDraft><Content/></FinalDraft>"})
            {
                File.WriteAllText(xml,invalid);
                try { ScreenplayAdapters.Read(xml); check(false,"FDX inválido aceptado"); }
                catch(InvalidDataException){ check(true,"FDX vacío o inseguro rechazado"); }
            }
            p=new(){Title="Luna 🌙",Authors="Sol",Characters=[new(){Id="a",Name="Ana"}],Scenes=[new(){Heading="Pasillo",DisplayNumber="7A"}]};
            lines=p.Scenes[0].Blocks;
            foreach(var mode in Enum.GetValues<VoiceMode>())
                lines.Add(new(){Kind=BlockKind.Dialogue,CharacterId="a",Mode=mode,Text="¡Sí! 日本語 🌙\n\n*_fin_*",Parenthetical="ríe",SourceLines=[new("Dialogue","viejo")]});
            lines.Add(new(){Kind=BlockKind.Action,Text="INT. FALSO\nGRITA"});
            lines.Add(new(){Kind=BlockKind.Transition,Text="Corte"});
            check(ScreenplayExport.Losses(p).Count==0,"Sin pérdidas en bloques básicos");
            foreach(var kind in Enum.GetValues<BlockKind>().Except([BlockKind.Action,BlockKind.Dialogue,BlockKind.Transition]))
                lines.Add(new(){Kind=kind,Text="Marca"+kind});
            check(ScreenplayExport.Losses(p).Count==lines.Count-9,"Pérdidas agrupadas por tipo");
            foreach(var file in new[]{path,xml})
            {
                var output=file==xml?ScreenplayExport.Fdx(p,[]):ScreenplayExport.Fountain(p,[]);
                File.WriteAllText(file,output);
                var copy=ProjectCodec.Clone(ScreenplayAdapters.Read(file));
                var blocks=copy.Scenes.Single().Blocks;
                check(copy.Title==p.Title && copy.Authors==p.Authors && copy.Characters.Single().Name=="Ana" && copy.Scenes[0].DisplayNumber=="7A" && !output.Contains("MarcaNote") && !output.Contains("viejo") &&
                    blocks.Select(b=>(b.Kind,b.Mode,b.Text,b.Parenthetical)).Take(9).SequenceEqual(lines.Take(9).Select(b=>(b.Kind,b.Mode,b.Text,b.Parenthetical))) &&
                    lines.Skip(9).Where(b=>b.Kind!=BlockKind.Note).All(b=>blocks.Any(x=>x.Text.Contains(b.Text))),"Ida y vuelta completa "+Path.GetExtension(file));
            }
            lines[0].Text="a\u0001b";
            check(XDocument.Parse(ScreenplayExport.Fdx(p,[])).Root!.Value.Contains("ab"),"Controles XML ilegales");
            p.Scenes[0].Blocks=Enumerable.Range(0,3000).Select(i=>new ScriptBlock{Text="Acción "+i}).ToList();
            var timer=Stopwatch.StartNew();
            File.WriteAllText(xml,ScreenplayExport.Fdx(p,[]));
            check(ScreenplayAdapters.Read(xml).Scenes[0].Blocks.Count==3000 && ScreenplayAdapters.Fountain(ScreenplayExport.Fountain(p,[]),"Ensayo").Scenes[0].Blocks.Count==3000 && timer.Elapsed.TotalSeconds<2,$"3000 bloques en ambos formatos ({timer.ElapsedMilliseconds} ms)");
        }
        finally { File.Delete(path); File.Delete(xml); }
    }
}
