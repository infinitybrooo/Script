using CheatGuys.Script.Core;
static class EditingChecks
{
    public static void Run(Action<bool,string> check)
    {
        var p=new ScriptProject {Scenes=Enumerable.Range(1,4).Select(i=>new Scene {Heading="LUGAR "+i,SourceHeading=$"01.{i:00} INT. LUGAR {i}",Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId="a",Text="Texto "+i}]}).ToList()};
        var original=ProjectCodec.Clone(p);var ids=p.Scenes.SelectMany(s=>s.Blocks).Select(b=>b.Id).ToArray();
        SceneEditing.Merge(p,0,2,true);
        check(p.Scenes.Count==2&&p.Scenes[0].Blocks.Where(b=>b.Kind==BlockKind.Dialogue).Select(b=>b.Id).SequenceEqual(ids.Take(3)),"fusionar intervalo mantiene orden e identidades");
        check(p.Scenes[0].Blocks.Count(b=>b.Kind==BlockKind.Action)==2,"fusión conserva encabezados secundarios como acciones");
        check(ScriptText.Heading(p,1)=="01.02 INT. LUGAR 4","numeración de importados se recalcula al fusionar");
        p.Episode="07";check(ScriptText.Heading(p,1).StartsWith("07.02"),"cambio de episodio actualiza números importados");
        p=ProjectCodec.Clone(original);SceneEditing.Remove(p,1);check(ScriptText.Heading(p,1)=="01.02 INT. LUGAR 3","eliminar escena no deja huecos");
        SceneEditing.Move(p,2,0);check(ScriptText.Heading(p,0)=="01.01 INT. LUGAR 4","mover escena no conserva un número obsoleto");
        p=ProjectCodec.Clone(original);SceneEditing.Merge(p,0,3,false);check(p.Scenes[0].Blocks.Select(b=>b.Id).SequenceEqual(ids),"fusión sin encabezados conserva solo los bloques originales");
        try{SceneEditing.Remove(p,0);check(false,"última escena protegida");}catch(InvalidOperationException){check(true,"última escena protegida");}
        p.Scenes[0].Blocks.Add(new(){Kind=BlockKind.Note,Text="NOTA PRIVADA NO EXPORTAR"});
        p.Scenes[0].Blocks[0].Text="Texto con ``` y # encabezado falso\nñ 日本語";
        var md=MarkdownExport.Write(p,[new(){Id="a",Name="AKANE",FullName="Akane",VoiceT1="Regla documentada"}]);
        check(md.Contains("````text")&&md.Contains("Texto con ``` y # encabezado falso\nñ 日本語"),"Markdown conserva Unicode y usa cercas seguras para texto literal");
        check(!md.Contains("NOTA PRIVADA"),"Markdown no revela notas editoriales");
        check(md.Contains("Regla documentada")&&md.Contains("4 intervenciones habladas"),"Markdown incorpora reglas disponibles y conteos");
        var folder=Path.Combine(Path.GetTempPath(),"CG-Linked-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);var path=Path.Combine(folder,"cap.cgs.json");
        var hash=LinkedProject.Save(path,p,null);p.Title="Local";hash=LinkedProject.Save(path,p,hash);var remote=ProjectCodec.Clone(p);remote.Title="Externo";ProjectStore.Save(path,remote);
        try{LinkedProject.Save(path,p,hash);check(false,"conflicto externo bloquea escritura");}catch(ExternalProjectChangeException){check(ProjectStore.Read(path).Title=="Externo","conflicto externo bloquea escritura");}
        check(LinkedProject.Read(path).Hash==LinkedProject.Fingerprint(path),"lectura devuelve huella del mismo contenido validado");
        try{SourceExport.ValidateDestination(Path.Combine(folder,"cap.docx"),Path.Combine(folder,"cap.docx"));check(false,"fuente original protegida como destino de conversión");}catch(InvalidDataException){check(true,"fuente original protegida como destino de conversión");}
    }
}
