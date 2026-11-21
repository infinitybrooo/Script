using System.IO.Compression;
using CheatGuys.Script.Core;
static class ImportChecks
{
    public static void Run(Action<bool,string> check)
    {
        var folder=Path.Combine(Path.GetTempPath(),"CG-Import-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        string Word(string name,string body)
        {
            var path=Path.Combine(folder,name+".docx");using var zip=ZipFile.Open(path,ZipArchiveMode.Create);using var writer=new StreamWriter(zip.CreateEntry("word/document.xml").Open());writer.Write("<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\"><w:body>"+body+"</w:body></w:document>");return path;
        }
        string P(string text,string properties="")=>"<w:p>"+properties+"<w:r><w:t>"+text+"</w:t></w:r></w:p>";
        string Style(string name)=>$"<w:pPr><w:pStyle w:val=\"{name}\"/></w:pPr>";
        var cast=new[]{new Character {Id="akane",Name="AKANE"}};
        var plain=Word("normal",P("Informe")+P("1.01 Presupuesto")+P("Texto común"));
        check(ImportReview.Analyze(plain,cast).Project==null,"un Word común no se convierte por una numeración casual");
        var path=Word("dudas",P("INT. SALA — DÍA")+P("INVITADO")+P("Mi parlamento.")+P("Texto sin personaje","<w:pPr><w:ind w:left=\"1440\" w:right=\"2160\"/></w:pPr>"));
        var analysis=ImportReview.Analyze(path,cast);
        check(analysis.Project!.Scenes.Count==1&&analysis.Questions.Count==2,"guion sin números detecta personaje desconocido y diálogo huérfano");
        var q=analysis.Questions[1];
        try{ImportReview.Resolve(analysis.Project,q,ImportRole.Dialogue);check(false,"diálogo exige atribución explícita");}catch(InvalidOperationException){check(true,"diálogo exige atribución explícita");}
        ImportReview.Resolve(analysis.Project,q,ImportRole.Dialogue,"akane");
        check(analysis.Project.Scenes[0].Blocks.Single(b=>b.Id==q.BlockId).CharacterId=="akane","la clasificación del usuario decide la identidad del diálogo");
        ImportReview.Resolve(analysis.Project,analysis.Questions[0],ImportRole.Action);
        check(analysis.Project.Scenes[0].Blocks[0].Text.Contains("INVITADO\nMi parlamento."),"reclasificar como acción conserva el texto del encabezado y parlamento");
        var chapter=new ScriptProject {Title="Título oficial",Season=2,Episode="03",Authors="Autor oficial",
            Identity=new(){ProjectId=Guid.NewGuid(),Category=ScriptCategory.Episode,Season=2,Episode="03"},
            Characters=[new(){Id="akane",Name="AKANE",Notes="Ficha conservada"}],
            Scenes=[new(){Heading="INT. CASA — DÍA",Blocks=[new(){Text="Original"},new(){Text="Sin cambios"}]}]};
        var chapterId=chapter.Id;var sceneId=chapter.Scenes[0].Id;var blockId=chapter.Scenes[0].Blocks[0].Id;
        var unchangedId=chapter.Scenes[0].Blocks[1].Id;
        var incoming=new ScriptProject {Title="Nombre del Word",Season=4,Episode="99",SourceFileName="revision.docx",
            Characters=[new(){Id="akane",Name="AKANE",Notes="No sustituir ficha"},new(){Id="invitado",Name="INVITADO"}],
            Scenes=[new(){Heading="INT. CASA — DÍA",Blocks=[new(){Text="Texto revisado"},new(){Text="Sin cambios"},new(){Text="Nuevo párrafo"}]}]};
        var originalImport=ProjectCodec.Encode(incoming);var previous=ProjectCodec.Clone(chapter);
        WordChapterUpdate.Apply(chapter,incoming);
        check(chapter.Id==chapterId&&chapter.Identity!.ProjectId==previous.Identity!.ProjectId&&chapter.Title==previous.Title&&chapter.Season==2&&chapter.Episode=="03"&&chapter.Authors==previous.Authors,"actualizar desde Word conserva identidad, proyecto y datos del capítulo elegido");
        check(chapter.Scenes[0].Id==sceneId&&chapter.Scenes[0].Blocks[0].Id==blockId&&chapter.Scenes[0].Blocks[1].Id==unchangedId&&chapter.Scenes[0].Blocks[0].Text=="Texto revisado","actualización conserva IDs de escena y bloques reconocidos con texto nuevo");
        check(chapter.Characters.Single(c=>c.Id=="akane").Notes=="Ficha conservada"&&chapter.Characters.Any(c=>c.Id=="invitado")&&chapter.SourceFileName=="revision.docx","actualización conserva fichas e incorpora personajes y procedencia del Word");
        check(ProjectCodec.Encode(incoming)==originalImport&&previous.Scenes[0].Blocks[0].Text=="Original","actualización no modifica el Word convertido ni el respaldo anterior");
        check(SharedScript.Apply(previous,SharedScript.Elements(chapter)).Scenes[0].Blocks[0].Text=="Texto revisado","contenido importado compatible con el motor compartido existente");
        var pendingKeys=new[]{"layout"}.Concat(Enumerable.Range(0,1200).Select(i=>"block:"+i)).ToList();
        var batches=new List<string[]>();while(pendingKeys.Count>0){var batch=SharedScript.BatchKeys(pendingKeys);batches.Add(batch);pendingKeys.RemoveAll(batch.Contains);}
        check(batches.Count==3&&batches.All(b=>b.Length<=500)&&batches[^1][^1]=="layout","importaciones grandes respetan el límite compartido de 500 elementos y envían la estructura al final");
        var inserted=ProjectCodec.Clone(incoming);inserted.Scenes[0].Blocks.Insert(0,new(){Text="Al principio"});
        WordChapterUpdate.Apply(chapter,inserted);
        check(chapter.Scenes[0].Blocks[2].Id==unchangedId&&ProjectCodec.Clone(chapter).Scenes.Count==1,"insertar párrafos conserva la identidad de los párrafos intactos sin IDs duplicados");
        var technical=Word("tecnico",P("01.01 INT. SALA — DÍA")+P("RECURSO SUBJETIVO")+P("Una imagen de ensayo."));
        var tech=ImportReview.Analyze(technical,cast).Project!;
        check(!tech.Scenes[0].Blocks.Any(b=>b.Kind==BlockKind.Dialogue),"un rótulo técnico no se confunde con un personaje");
        var styled=Word("estilo-escena",P("01.01 INT. SALA — DÍA")+P("FIN DEL EPISODIO","<w:pPr><w:pStyle w:val=\"Scene\"/></w:pPr>"));
        var styledProject=ImportReview.Analyze(styled,cast).Project!;
        check(styledProject.Scenes.Count==1&&ScriptText.Lines(styledProject,cast).Last().Text=="FIN DEL EPISODIO","un cierre con estilo Scene conserva su texto sin contar otra escena ni desbordar la verificación Word");
        var ages=Word("edad-repetida",P("INT. SALA — DÍA")+P("INVITADO JOVEN")+P("Primera frase.",Style("Dialogue"))+P("INVITADO JOVEN")+P("Segunda frase.",Style("Dialogue")));var agesProject=ImportReview.Analyze(ages,cast).Project!;
        check(agesProject.Characters.Count==1&&agesProject.Scenes[0].Blocks.Count(b=>b.Kind==BlockKind.Dialogue)==2,"un personaje importado con sufijo de edad reutiliza su identidad sin duplicar IDs ni perder parlamentos");
        var extra=Word("minisodio",P("EX.01 INT. CASA — DÍA")+P("AKANE")+P("Hola.","<w:pPr><w:ind w:left=\"1440\" w:right=\"1440\"/></w:pPr>"));var extraAnalysis=ImportReview.Analyze(extra,cast);
        check(extraAnalysis.Project?.Scenes.Count==1&&extraAnalysis.Project.Scenes[0].Blocks[0].Kind==BlockKind.Dialogue&&extraAnalysis.Questions.Count==0,"minisodios EX y sangría heredada simétrica reconocen escena y diálogo conocido sin falsas dudas de formato");
        var repeated=Word("nombre-en-portada",P("AKANE")+P("Ficha de reparto")+P("INT. CASA — DÍA")+P("AKANE")+P("Hola.","<w:pPr><w:ind w:left=\"1440\" w:right=\"1440\"/></w:pPr>"));check(ImportReview.Analyze(repeated,cast).Questions.Count==0,"el nombre del personaje en portada no invalida el formato de sus parlamentos posteriores");
        var visuals=Word("visuales",P("29.01 INT. ESTUDIO — DÍA")+
            P("HUD DE AKANE — SOBREIMPRESIÓN SUBJETIVA")+P("TEXTO VISIBLE:")+P("PUNTOS",Style("VisibleText"))+
            P("TEXTO VISIBLE:")+P("CONTINUAR",Style("VisibleText"))+P("FIN DEL HUD")+
            P("AKANE",Style("Character"))+P("¿Seguimos?",Style("Dialogue"))+
            P("INSERTO DE PANTALLA — MATERIAL DE ARCHIVO")+P("TEXTO VISIBLE:")+P("ARCHIVO 29",Style("VisibleText"))+P("FIN DEL INSERTO")+
            P("RECURSO SUBJETIVO — ARCHIVO")+P("Una perspectiva distinta.",Style("Action"))+
            P("TEXTO VISIBLE:")+P("SEÑAL",Style("VisibleText"))+P("REGRESO A LA ESCENA")+
            P("HUD DE AKANE")+P("LECTURA INCOMPLETA",Style("VisibleText")));
        var visual=ImportReview.Analyze(visuals,cast);
        var blocks=visual.Project!.Scenes[0].Blocks;
        check(blocks[0].Kind==BlockKind.Hud&&blocks[0].Text=="PUNTOS\nCONTINUAR"&&
            blocks[0].SourceLines!.Count==6&&blocks[0].VisualHeader!.Contains("SUBJETIVA"),"HUD nativo conserva saltos, alcance y párrafos de origen");
        check(blocks[1].Kind==BlockKind.Dialogue&&blocks[1].CharacterId=="akane"&&
            blocks[2].Kind==BlockKind.Screen&&blocks[2].VisualHeader!.Contains("MATERIAL DE ARCHIVO"),"pantalla y HUD no absorben diálogo ni pierden material de archivo");
        check(blocks[3].Kind==BlockKind.SequenceStart&&blocks[4].Kind==BlockKind.Action&&
            blocks[5].Kind==BlockKind.Screen&&blocks[6].Kind==BlockKind.SequenceEnd,"subjetiva con varios bloques conserva límites y acción independiente");
        check(visual.Questions.Any(q=>q.BlockId==blocks[^1].Id)&&visual.Project.SourceSha256?.Length==64,"caso ambiguo conserva evidencia y huella del Word");
        var original=ProjectCodec.Clone(visual.Project);
        visual.Project.Scenes[0].DisplayNumber="29.01A";
        visual.Project.Characters.Add(cast[0]);
        blocks[0].SourceLines=null;
        blocks[0].Text+="\nLISTO";
        var wire=SharedScript.Elements(visual.Project,true);
        var reopened=SharedScript.Apply(original,wire);
        check(reopened.Scenes[0].DisplayNumber=="29.01A"&&reopened.Characters.Single().Id=="akane"&&
            ScriptText.Lines(reopened,reopened.Characters).Any(l=>l.Text=="PUNTOS\nCONTINUAR\nLISTO")&&
            ScriptText.Lines(reopened,reopened.Characters).Any(l=>l.Text.Contains("SOBREIMPRESIÓN SUBJETIVA")),
            "reapertura conserva numeración, catálogo y semántica del HUD después de editar");
        var search=new ScriptProject {Scenes=[new(){Blocks=[new(){Text="Uno uno UNO."}]}]};
        check(TextSearch.Find(search,"uno").Count==3&&TextSearch.Find(search,"uno",true).Count==1,"búsqueda controla mayúsculas y encuentra cada coincidencia");
        check(TextSearch.ReplaceAll(search,"uno","Dos")==3&&search.Scenes[0].Blocks[0].Text=="Dos Dos Dos.","reemplazo completo conserva puntuación");
        search.Scenes[0].Blocks[0].Text=string.Concat(Enumerable.Repeat("uno ",6000));check(TextSearch.ReplaceAll(search,"uno","dos")==6000,"reemplazar todas no se limita a los 5000 resultados visibles");
    }
}
