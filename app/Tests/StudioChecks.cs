using CheatGuys.Script.Core;
namespace CheatGuys.Script.Tests;
internal static class StudioChecks
{
    public static void Run(Action<bool,string> check)
    {
        var root=Path.Combine(Path.GetTempPath(),"InfinityStudio-"+Guid.NewGuid().ToString("N"));var catalog=new StudioCatalog(root);
        var a=catalog.Create("Nuevo proyecto");var b=catalog.Create("Otra producción",[new(){Id="test",Name="ANA"}]);
        check(a.ProjectId!=b.ProjectId&&catalog.Read().Count==2,"proyectos independientes con identidad permanente");
        var file=catalog.CreateDocument(a.ProjectId,"CheatSad!",ScriptCategory.Minisode,4,"14");var d=ProjectStore.Read(file);
        check(d.Identity is {Season:4,Episode:"14",Category:ScriptCategory.Minisode}&&d.Identity.ProjectId==a.ProjectId,"CheatSad T4 E14 pertenece al proyecto elegido y no se infiere CheatGuys");
        check(catalog.Project(a.ProjectId).Characters.Count==0&&catalog.Project(b.ProjectId).Characters.Count==1,"elencos de proyectos separados");
        var before=File.ReadAllText(file);bool fails(Action run){try{run();return false;}catch(InvalidDataException){return true;}}
        check(fails(()=>catalog.CreateDocument(a.ProjectId,"CheatSad!",ScriptCategory.Minisode,4,"14"))&&File.ReadAllText(file)==before,"duplicado rechazado sin sobrescritura");
        var film=ProjectStore.Read(catalog.CreateDocument(b.ProjectId,"Largometraje",ScriptCategory.Film,null,""));check(film.Identity!.Season==null&&ScriptText.Heading(film,0).StartsWith("01 ·"),"cine sin temporada ni episodio artificial");
        var did=d.Id;var sid=d.Scenes[0].Id;var bid=d.Scenes[0].Blocks[0].Id;d.Title="Renombrado";var renamed=Path.Combine(root,"rename.cgs.json");var repo=new LocalDocumentRepository();repo.Save(renamed,d,null);catalog.Update(d,renamed);
        var reopened=repo.Read(renamed).Project;check(reopened.Id==did&&reopened.Scenes[0].Id==sid&&reopened.Scenes[0].Blocks[0].Id==bid&&catalog.Project(a.ProjectId).Documents[0].Location==renamed,"renombrar y cambiar ubicación conserva DocumentId SceneId BlockId");
        foreach(var schema in new[]{1,2,3,4,5}){var legacy=new ScriptProject {SchemaVersion=schema};check(ProjectCodec.Decode(ProjectCodec.Encode(legacy)).Id==legacy.Id,"compatibilidad esquema anterior "+schema);}
        var original=Path.Combine(root,"original.fountain");File.WriteAllText(original,"Title: Ensayo\n\nINT. SALA - DÍA\n\n@ANA\n(en voz baja)\nHola.\n\n> CORTE A:\n");var hash=LinkedProject.Fingerprint(original);var parsed=ScreenplayAdapters.Read(original);
        var imported=catalog.Import(b.ProjectId,parsed,original,"Ensayo",ScriptCategory.Special,null,"");check(LinkedProject.Fingerprint(original)==hash&&ProjectStore.Read(imported).Scenes[0].Blocks.Any(x=>x.Kind==BlockKind.Dialogue&&x.Parenthetical=="en voz baja"),"Fountain importado a copia con diálogo y acotación; fuente intacta");
        check(fails(()=>catalog.Import(b.ProjectId,parsed,original,"Ensayo",ScriptCategory.Special,null,"")),"documento registrado no se duplica");
        check(fails(()=>catalog.Import(b.ProjectId,d,renamed,"Otro",ScriptCategory.Film,null,"")),"no cambia pertenencia de documento de otro proyecto");
        var fdx=Path.Combine(root,"sample.fdx");File.WriteAllText(fdx,"<FinalDraft><Content><Paragraph Type='Scene Heading'><Text>INT. CASA - DÍA</Text></Paragraph><Paragraph Type='Character'><Text>ANA</Text></Paragraph><Paragraph Type='Dialogue'><Text>Texto ñ.</Text></Paragraph><Paragraph Type='Unknown'><Text>Conservar.</Text></Paragraph></Content><Unknown /></FinalDraft>");var fdxHash=LinkedProject.Fingerprint(fdx);var result=ScreenplayAdapters.Read(fdx);
        check(result.Scenes[0].Blocks.Any(x=>x.Kind==BlockKind.Imported&&x.Text=="Conservar.")&&result.ImportWarnings.Count>0&&LinkedProject.Fingerprint(fdx)==fdxHash,"FDX conserva texto desconocido y advierte limitaciones sin modificar original");
        catalog.AddMaterial(a.ProjectId,original);check(catalog.Project(a.ProjectId).Materials.Count==1&&catalog.Project(a.ProjectId).Documents.Count==1,"material de apoyo no se convierte en guion");
        check(File.Exists(Path.Combine(root,"studio-catalog.json.bak")),"catálogo conserva respaldo previo");
        var shared=new Character{Id="test",Name="ANA NUEVA",FullName="Ana del catálogo"};
        var archive=new Character{Id="retired",Name="Retiro",FullName="Retiro"};
        var stale=new Character{Id="test",Name="VIEJA",Notes="Nota antigua"};
        var legacyProfile=new Character{Id="legacy",Name="Anterior"};
        var chapter=new ScriptProject{Identity=new(){ProjectId=b.ProjectId},Characters=[stale,legacyProfile,new(){Id="unused",Name="Sobró"}],
            Scenes=[new(){Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId="test"},new(){Kind=BlockKind.Dialogue,CharacterId="retired"},new(){Kind=BlockKind.Dialogue,CharacterId="legacy"}]}]};
        var beforeCatalogRead=ProjectCodec.Encode(chapter);
        var catalogView=CharacterReferences.ForProduction(chapter,[shared],[archive]);
        check(catalogView.Count==3&&catalogView[0].Name==shared.Name&&catalogView[0].Notes=="","la ficha compartida reemplaza por ID la vista antigua sin resucitar campos");
        check(catalogView[1].Id=="retired"&&catalogView[2].Id=="legacy"&&ProjectCodec.Encode(chapter)==beforeCatalogRead,"vínculos archivados y anteriores se resuelven sin modificar el guion");
        var newChapter=new ScriptProject{Identity=new(){ProjectId=b.ProjectId},Scenes=[new(){Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId="test"}]}]};
        check(CharacterReferences.ForProduction(newChapter,[shared],[]).Single().Name==shared.Name&&newChapter.Characters.Count==0,"un segundo guion usa la ficha sin duplicarla");
        var first=catalog.Project(b.ProjectId).Characters[0];first.Notes="Solo otra producción";catalog.SaveCharacter(b.ProjectId,first);check(catalog.Project(a.ProjectId).Characters.Count==0,"guardar ficha no contamina otro proyecto");
        catalog.AcceptProjectCharacters(b.ProjectId,[new(first.Id,1,first)]);
        catalog.StageProjectCharacter(b.ProjectId,new Character{Id=first.Id,Name="BORRADOR"},1);
        catalog.AcceptProjectCharacters(b.ProjectId,[new(first.Id,2,first,Archived:true)]);
        var archived=catalog.Project(b.ProjectId);
        check(archived.Characters.Count==0&&archived.ArchivedCharacters[first.Id].Name=="ANA"&&
            archived.CharacterDrafts[first.Id].Profile.Name=="BORRADOR","archivar oculta la ficha activa y conserva sus datos y el borrador");
        catalog.AcceptProjectCharacters(b.ProjectId,[new(first.Id,1,first)]);
        check(catalog.Project(b.ProjectId).Characters.Count==0&&catalog.RestoreCachedCharacters(b.ProjectId,[first])==0,
            "una revisión antigua o una recuperación local no vuelve a activar una ficha archivada");
        catalog.AcceptProjectCharacters(b.ProjectId,[new(first.Id,3,first)]);
        var active=catalog.Project(b.ProjectId);
        check(active.Characters.Single().Id==first.Id&&active.ArchivedCharacters.Count==0&&active.CharacterDrafts.Count==1,
            "restaurar vuelve a mostrar la ficha con su ID e historial de revisión local");
        check(fails(()=>catalog.CreateDocument(a.ProjectId,"",ScriptCategory.Episode,0,"")),"metadatos inválidos rechazados");
        var hint=ClassificationHints.Analyze("Temporada 4/Minisodio Episodio 14/cheatsad.fountain",new ScriptProject {Identity=new()});check(hint is {Season:4,Episode:"14",Category:ScriptCategory.Minisode},"ruta sugiere clasificación sin deducir ProjectId");
        var ambiguous=ClassificationHints.Analyze("Temporada 3/Temporada 4/cap.fountain",new ScriptProject {Identity=new()});check(ambiguous.Season==null&&ambiguous.Evidence.Contains("contradictorios"),"indicios ambiguos no inventan temporada");
        catalog.SetCover(a.ProjectId,Convert.ToBase64String(new byte[]{1,2,3}));check(catalog.Project(a.ProjectId).CoverImageBase64=="AQID"&&catalog.Project(b.ProjectId).CoverImageBase64==null,"carátula persiste únicamente en el proyecto seleccionado");
        check(fails(()=>catalog.SetCover(a.ProjectId,"no es base64"))&&catalog.Project(a.ProjectId).CoverImageBase64=="AQID","carátula inválida no reemplaza la guardada");
        catalog.SetCover(a.ProjectId,null);check(catalog.Project(a.ProjectId).CoverImageBase64==null&&catalog.Project(a.ProjectId).Documents.Count==1,"quitar carátula conserva documentos e identidad");
        var production=catalog.EnsureCheatGuys([new Character {Id="akane",Name="AKANE"}]);var identity=production.ProjectId;
        check(catalog.EnsureCheatGuys([]).ProjectId==identity&&catalog.Read().Count(p=>p.SystemKey=="cheatguys")==1,"CheatGuys está precreado una sola vez con identidad estable");
        var localScript=catalog.CreateDocument(identity,"Guion de prueba",ScriptCategory.Unnumbered,null,"");var originalDocumentId=ProjectStore.Read(localScript).Id;
        catalog.RegisterStudioProject(identity,"CheatGuys!","cheatguys","drive-root","CHEATGUYS!","ready",[new("scripts","05 Guiones cinematográficos","drive-scripts")]);
        var linked=catalog.Project(identity);check(linked.DriveFolderId=="drive-root"&&linked.Characters.Single().Id=="akane"&&linked.Documents.Single().DocumentId==originalDocumentId,"vincular Drive conserva personajes, documentos e identidades locales");
        check(fails(()=>catalog.RegisterStudioProject(Guid.NewGuid(),"CheatGuys!",null,"other","Otro","ready",[]))&&catalog.Project(identity).DriveFolderId=="drive-root","proyecto remoto con nombre ambiguo no sustituye la producción local");
    }
}
