using CheatGuys.Script.Core;
using System.Diagnostics;
using System.Text;

static class ScriptInsightsTests
{
    static ScriptBlock Say(string? id, string text, VoiceMode mode = VoiceMode.Spoken) =>
        new() { Kind = BlockKind.Dialogue, CharacterId = id, Text = text, Mode = mode };

    static bool Rejects(Action run)
    {
        try { run(); return false; }
        catch (InvalidDataException e) { return e.Message.Length > 10; }
    }

    static void Colors(Action<bool, string> check)
    {
        CharacterTiming Row(string id, int first) => new(id, id, TimeSpan.Zero, 0, 1, 1, 1, first, first, 1, 0, 0, 0);
        var many = Enumerable.Range(0, 16).Select(i => $"p{i:00}").ToList();
        foreach (var mode in new[] { StudioThemeMode.Dark, StudioThemeMode.Light })
        {
            var palette = StudioTheme.Resolve(mode, StudioTheme.DefaultAccent);
            Character[] cast = [new() { Id="propio", AccentColor="#FFB478" }, new() { Id="nuevo" }, new() { Id="malo", AccentColor="azul" }];
            CharacterTiming[] rows = [Row("nuevo",3), Row("propio",0), Row("malo",1), Row("",0)];
            var colors = CharacterPalette.Assign(rows, cast, palette);
            check(colors["propio"] is { Temporary:false } own && own.Hex==CharacterPalette.Readable("#FFB478",palette), $"El color de la ficha se conserva ({mode})");
            check(colors["nuevo"].Temporary && colors["malo"].Temporary && !colors[""].Temporary && colors[""].Hex==palette.Control
                && colors.Values.Select(c=>c.Hex).Distinct().Count()==4, $"Sin color propio: uno temporal y distinto ({mode})");
            check(cast[1].AccentColor==CharacterPalette.Unassigned && cast[2].AccentColor=="azul", $"Las fichas no cambian ({mode})");
            var grown = CharacterPalette.Assign([Row("z",9), ..rows.Reverse()], cast, palette);
            check(rows.All(r=>grown[r.Id]==colors[r.Id]), $"El orden y los personajes nuevos no cambian colores previos ({mode})");
            check(CharacterPalette.Assign(many.Select((id,i)=>Row(id,i)),[],palette).Values.Select(c=>c.Hex).Distinct().Count()==16, $"Dieciséis colores temporales distintos ({mode})");
            check(CharacterPalette.Assign(Enumerable.Range(0,40).Select(i=>Row("x"+i,i)),[],palette).Count==40, $"Un reparto enorme no falla ({mode})");
        }
        check(!CharacterPalette.IsAssigned("#bca9dc") && !CharacterPalette.IsAssigned(null) && CharacterPalette.IsAssigned("#8ABEFF"), "El lavanda inicial cuenta como sin asignar");
    }

    public static void Run(Action<bool, string> check)
    {
        Colors(check);
        Character[] cast = [new() { Id="a", Name="ANA", Notes="privado", ReferenceImageBase64="AAAA" },
            new() { Id="b", Name="BETO" }];
        var song = Say("a", "la la la");
        song.SpeakerCue = "ANA (CANTO)";
        var extra = Say("incidental:uno", "こんにちは世界");
        extra.SpeakerCue = "GUÍA";
        var p = new ScriptProject { Scenes = [
            new() { Blocks = [Say("a","uno dos",VoiceMode.Phone), song, Say("b","sí",VoiceMode.AudibleThought),
                Say("b","la",VoiceMode.Singing), Say("b","mensaje",VoiceMode.Written)] },
            new() { Blocks = [extra, Say("a","fin"), Say("a"," ")] }] };
        var report = ScriptTiming.Calculate(p,cast,new(60));
        var stats = ScriptStatistics.Calculate(p,cast);
        check(report.Characters.Select(c=>new CharacterStats(c.Id,c.Name,c.Speeches,c.Words,c.Scenes,c.Thoughts,c.Songs,c.Written))
            .SequenceEqual(stats), "Estadísticas idénticas con incidental y modalidad importada");
        var ana = report.Characters[0];
        check(ana is { FirstScene:0, LastScene:1, LongestWords:3, Share:0.75 } && ana.Voice.TotalSeconds==9.2, "Voz, proporción y escenas");
        check(report.Characters.Single(c=>c.Id=="b") is { FirstScene:-1, LastScene:-1 } b &&
            Math.Abs(b.Voice.TotalSeconds-3.466667)<0.001, "Canto y pensamiento sin contar mensajes como voz");
        check(report.Scenes[1].Voice.TotalSeconds==2.8 && report.Scenes[1].Heading==ScriptText.Heading(p,1)
            && report.Words==stats.Sum(c=>c.Words), "Japonés a siete caracteres por segundo sin cambiar palabras");
        p = new() { Scenes=[new() { Blocks=Enum.GetValues<BlockKind>().Where(k=>k!=BlockKind.Dialogue)
            .Select(k=>new ScriptBlock {Kind=k,Text="x"}).Append(new() {Kind=BlockKind.Transition}).ToList() }] };
        report = ScriptTiming.Calculate(p,[],new(double.NaN,-1,0));
        check(report.Scenes[0].Action.TotalSeconds==8 && report.Scenes[0].Visible.TotalSeconds==4.5 &&
            report.Low.TotalSeconds==10 && report.High.TotalSeconds==15 && report.DialogueRatio==0, "Tipos, mínimos y perfil inválido");
        var profile = ScriptTiming.Calibrate(p,[],new(Calibration:3),TimeSpan.FromSeconds(25));
        report = ScriptTiming.Calculate(p,[],profile);
        check(profile.Calibration==2 && report.Estimate.TotalSeconds==25 && report.Low.TotalSeconds==22.5 &&
            report.High.TotalSeconds==27.5, "Recalibración y rango");
        check(new[]{-1,0,1,100}.All(t=>Rejects(()=>ScriptTiming.Calibrate(p,[],new(),TimeSpan.FromSeconds(t)))) &&
            Rejects(()=>ScriptTiming.Calibrate(new(),[],new(),TimeSpan.FromSeconds(5))), "Duraciones imposibles y guion vacío");
        check(ScriptTiming.Format(TimeSpan.FromSeconds(245))=="4:05" && ScriptTiming.Format(TimeSpan.FromSeconds(3729))=="1:02:09", "Reloj");
        p.Scenes[0].Blocks = Enumerable.Range(0,35).Select(i=>new ScriptBlock { Text="x" }).ToList();
        check(ScriptTiming.Calculate(p,[]).Pages==1,"Media línea tras acción");
        p.Scenes[0].Blocks[0].Text=new string('x',61);
        check(ScriptTiming.Calculate(p,[]).Pages==2,"Ancho Courier");
        p.Scenes[0].Blocks = Enumerable.Range(0,10000).Select(i=>Say("a","uno dos tres")).ToList();
        var watch=Stopwatch.StartNew();
        report=ScriptTiming.Calculate(p,cast);
        watch.Stop();
        check(report.Words==30000 && watch.ElapsedMilliseconds<500,$"10 000 bloques en {watch.ElapsedMilliseconds} ms");

        var line=Say("a","=hola");
        line.Parenthetical="susurra";
        line.SourceLines=[new("Character","ANA"),new("Parenthetical","(susurra)"),new("Dialogue","=hola")];
        p=new() { Characters=[..cast], SceneNumberOffset=8, Identity=new() {ProjectId=Guid.NewGuid()},
            Scenes=[new() {Blocks=[Say("b","oculto")]},new() { SourceHeading="03.02 EXT. MAR - DÍA",
                Blocks=[Say("b","secreto"),new() {Text="gira"},new() {Kind=BlockKind.Note,Text="privado"},
                    line,Say("a","carta",VoiceMode.Written),Say(null,"nadie"),Say("","otro"),Say("a"," ")] }] };
        var before=ProjectCodec.Encode(p);
        var full=ScriptExtract.Apply(p,cast,new() { Scenes=new HashSet<int>{0,1,9} });
        check(full.Id==p.Id && full.Scenes[0]!=p.Scenes[0],"Clon completo");
        var options=new ExtractOptions { CharacterIds=new HashSet<string>{"a"},Parentheticals=false };
        var copy=ProjectCodec.Clone(ScriptExtract.Apply(p,cast,options));
        check(copy.Id!=p.Id && copy.Identity?.ProjectId==null && copy.Title.EndsWith(" · Líneas de ANA") &&
            copy.Characters is [{Id:"a",Notes:"",ReferenceImageBase64:null}], "Identidad y fichas reducidas");
        check(copy.Scenes is [{DisplayNumber:"10"}] && ScriptText.Heading(copy,0)==ScriptText.Heading(p,1) &&
            ScriptExtract.CountSpeeches(p,options)==2 && copy.Scenes[0].Blocks.Count==2, "Selección y numeración original");
        foreach(var export in new[]{MarkdownExport.Write(copy,copy.Characters),string.Join("\n",ScriptText.Lines(copy,cast).Select(l=>l.Text))})
            check(export.Contains("=hola") && export.Contains("carta") && !new[]{"oculto","secreto","susurra","privado","nadie"}.Any(export.Contains),"Exportación aislada");
        var csv=Encoding.UTF8.GetString(ScriptExtract.LinesCsv(copy,cast));
        check(csv.StartsWith("\uFEFFEscena",StringComparison.Ordinal) && csv.Contains("\"'=hola\""),"CSV protegido");
        copy=ScriptExtract.Apply(p,cast,options with {Actions=true,PreviousCue=true,Headings=false});
        check(copy.Scenes is [{Heading:"LÍNEAS SELECCIONADAS",Blocks:[{Text:"gira"},{Kind:BlockKind.Action,Text:"PIE · BETO: secreto"},_,_]}],"Acciones, pie y escena única");
        check(ScriptExtract.Apply(p,cast,new(){CharacterIds=new HashSet<string>{""}}).Scenes.Single().Blocks.Count==2 &&
            ProjectCodec.Encode(p)==before,"Sin asignar y origen intacto");
        var empty=new ExtractOptions { Scenes=new HashSet<int>{-1,8} };
        check(ScriptExtract.CountSpeeches(p,empty)==0 && Rejects(()=>ScriptExtract.Apply(p,cast,empty)),"Selección vacía");
        p.Identity=null;
        p.Scenes[1].SourceHeading=null;
        foreach(var number in new string?[]{null,"12-A"})
        {
            p.Scenes[1].DisplayNumber=number;
            copy=ScriptExtract.Apply(p,cast,new(){Scenes=new HashSet<int>{1,8}});
            check(ScriptText.Heading(copy,0)==ScriptText.Heading(p,1) && copy.Title.EndsWith(" · Extracto") &&
                copy.Scenes[0].Blocks.All(x=>x.Kind!=BlockKind.Note),"Número clásico o explícito");
        }

        var page = new ScriptProject { Scenes=[new() { Blocks=[new() { Text="x",
            SourceLines=[new("Dialogue",new string('x',35*50)),new("Parenthetical",new string('x',50))] }] }] };
        check(ScriptTiming.Calculate(page,[]).Pages==1, "Diálogo de 35 y acotación de 25 columnas");
        page.Scenes[0].Blocks[0].SourceLines![1]=new("Parenthetical",new string('x',51));
        check(ScriptTiming.Calculate(page,[]).Pages==2, "La acotación desborda la página");
        var mixed = new ScriptProject { Scenes=[new() { Blocks=[Say("a","hola 日本語ですかな"),
            new() { Text="uno dos tres" },new() {Kind=BlockKind.Screen,Text="uno dos tres cuatro cinco seis"}] }] };
        report=ScriptTiming.Calculate(mixed,cast,new(60,60,2));
        check(report.Scenes[0].Voice.TotalSeconds==4.8 && report.Scenes[0].Action.TotalSeconds==6 &&
            report.Scenes[0].Visible.TotalSeconds==3.6 && Math.Abs(report.DialogueRatio-1d/3)<0.000001,
            "Texto mixto, ritmo de acción, lectura y calibración de todos los componentes");
        var real=TimeSpan.FromSeconds(10);
        var adjusted=ScriptTiming.Calibrate(mixed,cast,new(),real);
        check((ScriptTiming.Calculate(mixed,cast,adjusted).Estimate-real).Duration()<=TimeSpan.FromSeconds(1),
            "La calibración reproduce una duración real");

        var group = new ScriptProject { Scenes=[new() { Blocks=[Say("a","a"),Say("b","b"),extra,Say(null,"c")] }] };
        var all = new ExtractOptions { CharacterIds=new HashSet<string>{"a","b","incidental:uno",""} };
        check(ScriptExtract.Apply(group,cast,all).Title.EndsWith(" · Líneas de ANA, BETO, GUÍA y 1 más"),
            "Título con tres nombres e indicación del resto");
        group.Scenes[0].Blocks=[Say("b","pie",VoiceMode.Phone),Say("b","mensaje",VoiceMode.Written),
            Say("a","respuesta"),Say("a","sigue")];
        copy=ScriptExtract.Apply(group,cast,options with {PreviousCue=true});
        check(copy.Scenes[0].Blocks is [{Text:"PIE · BETO: pie"},{Text:"respuesta"},{Text:"sigue"}],
            "El pie ignora mensajes escritos y no repite la voz elegida");
        check(Rejects(()=>ScriptExtract.Apply(group,cast,new(){CharacterIds=new HashSet<string>{"otro"}})),
            "Sin parlamentos del personaje elegido");
        group.Episode="capítulo de ensayo";
        check(ProjectCodec.Clone(ScriptExtract.Apply(group,cast,options)).Scenes[0].DisplayNumber=="01",
            "Un prefijo no válido conserva el ordinal sin invalidar el extracto");
        group.Scenes[0].Heading="EXT. MAR — NOCHE";
        group.Scenes[0].Blocks=[Say("a",string.Concat(Enumerable.Repeat("sí ",120))),Say("a","otra")];
        check(ScriptValidation.Technical(group,[..cast,new(){Id="c",Name="ANA"}]).Count==0,
            "120 palabras, mismo identificador y homónimo sin uso no producen avisos");
        cast[1].Name="Á na (V.O.)";
        p=new() {Scenes=[new(){Heading="I/E CASA - DÍA",Blocks=[Say("a","x"),Say("b",string.Concat(Enumerable.Repeat("sí ",121))),Say(null,"hola")]},
            new(){Heading="EST. CASA - NOCHE"}, new(){Heading="CASA - DÍA",Blocks=[new(){Text="x"}]},
            new(){Heading="INT. CASA",Blocks=[new(){Text="x"}]},new(){Heading="EXT. [LUGAR] - DÍA",Blocks=[new(){Text="x"}]}]};
        var issues=ScriptValidation.Technical(p,cast);
        check(issues.Count(i=>i.Scene==0)==2 && ScriptValidation.Check(p).Count==1,"Duplicado y parlamento largo sin repetir Check");
        check(Enumerable.Range(1,4).All(i=>issues.Count(x=>x.Scene==i)==1) && issues.Single(i=>i.Scene==1).Block==Guid.Empty,"Encabezados y escena vacía");
    }
}
