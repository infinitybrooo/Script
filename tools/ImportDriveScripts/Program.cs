using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CheatGuys.Script.Core;

// An operator tool using the editor's real codec/importer. No credentials or network access.
if(args.Length==0)throw new ArgumentException("prepare <mounted scripts> <downloaded snapshot> <new output> <catalog> | register <output> <catalog> | verify <output>");
string Hash(string p)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)));
void Json(string path,object value){Directory.CreateDirectory(Path.GetDirectoryName(path)!);File.WriteAllText(path,JsonSerializer.Serialize(value,ProjectCodec.Options),new UTF8Encoding(false));}
List<StudioProject> ReadCatalog(string path)=>JsonSerializer.Deserialize<List<StudioProject>>(File.ReadAllText(path),ProjectCodec.Options)??throw new InvalidDataException("Catálogo vacío");
Manifest ReadManifest(string root)=>JsonSerializer.Deserialize<Manifest>(File.ReadAllText(Path.Combine(root,"INVENTARIO.json")),ProjectCodec.Options)!;
Guid StableId(string value){var bytes=SHA256.HashData(Encoding.UTF8.GetBytes("InfinityScript/DriveImport/v1/"+value))[..16];bytes[7]=(byte)((bytes[7]&15)|80);bytes[8]=(byte)((bytes[8]&63)|128);return new Guid(bytes);}
string Safe(string text)=>Regex.Replace(text,@"[^\p{L}\p{N}._! -]","_").Trim()[..Math.Min(100,Regex.Replace(text,@"[^\p{L}\p{N}._! -]","_").Trim().Length)];
void Verify(string root,Manifest m){
    foreach(var item in m.Sources)if(!File.Exists(item.Path)||Hash(item.Path)!=item.Sha256)throw new IOException("Cambió una fuente: "+item.Path);
    var ids=new HashSet<Guid>();foreach(var item in m.Documents){var p=ProjectStore.Read(Path.Combine(root,item.Editable));if(p.Id!=item.DocumentId||p.Identity?.ProjectId!=m.ProjectId||!ids.Add(p.Id)||Hash(Path.Combine(root,item.Editable))!=item.EditableSha256)throw new IOException("Identidad o contenido alterado: "+item.Editable);}
}
if(args[0] is "prepare" or "refine"){
    if(args.Length!=5)throw new ArgumentException("Faltan rutas");
    var mounted=Path.GetFullPath(args[1]);var cloud=Path.GetFullPath(args[2]);var target=Path.GetFullPath(args[3]);var catalogPath=Path.GetFullPath(args[4]);
    var refine=args[0]=="refine";
    if(File.Exists(Path.Combine(target,"REGISTRO.txt")))throw new IOException("El lote ya está registrado y cerrado; no se sobrescriben editables.");
    if(File.Exists(Path.Combine(target,"INVENTARIO.json"))){if(!refine)throw new IOException("La preparación ya existe; verifica o registra el lote.");Verify(target,ReadManifest(target));}
    if(target.StartsWith(mounted+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)||target==mounted)throw new IOException("El destino debe estar separado de los originales.");
    var project=ReadCatalog(catalogPath).Single(p=>p.SystemKey=="cheatguys");var manifest=new Manifest {ProjectId=project.ProjectId,Created=DateTimeOffset.UtcNow};
    Directory.CreateDirectory(target);
    var oldNative=Directory.GetFiles(mounted,"*.cgs.json",SearchOption.AllDirectories).Select(p=>(Path:p,Doc:ProjectStore.Read(p))).ToList();var usedNative=new HashSet<Guid>();
    var sources=Directory.GetFiles(mounted,"*.docx",SearchOption.AllDirectories).Concat(oldNative.Select(x=>x.Path)).Order(StringComparer.OrdinalIgnoreCase).ToList();
    foreach(var p in sources)manifest.Sources.Add(new(p,Hash(p)));
    var mountedByRelative=sources.Where(p=>p.EndsWith(".docx",StringComparison.OrdinalIgnoreCase)).ToDictionary(p=>Path.GetRelativePath(mounted,p),StringComparer.OrdinalIgnoreCase);
    var work=mountedByRelative.Select(p=>(Path:p.Value,Relative:p.Key,Cloud:false)).ToList();
    foreach(var p in Directory.GetFiles(cloud,"*.docx",SearchOption.AllDirectories)){
        var relative=Path.GetRelativePath(cloud,p);
        if(mountedByRelative.TryGetValue(relative,out var local)&&Hash(local)==Hash(p))continue;
        manifest.Sources.Add(new(p,Hash(p)));work.Add((p,relative,true));
    }
    var seenHash=new Dictionary<string,DocumentRow>();
    var partials=refine?new Dictionary<Guid,string>():Directory.GetFiles(target,"*.cgs.json",SearchOption.AllDirectories).ToDictionary(p=>ProjectStore.Read(p).Id);
    foreach(var source in work.OrderBy(s=>s.Cloud).ThenBy(s=>s.Relative.Contains("99 Entregas")).ThenBy(s=>s.Relative,StringComparer.OrdinalIgnoreCase)){
        var sha=Hash(source.Path);var label=(source.Cloud?"Instantánea de Drive/":"Unidad de Drive/")+source.Relative;
        if(Path.GetFileName(source.Path).StartsWith("00_",StringComparison.OrdinalIgnoreCase)){manifest.Excluded.Add(new(label,"Estándar e índice; referencia, no guion"));continue;}
        if(seenHash.TryGetValue(sha,out var same)){manifest.Aliases.Add(new(label,same.DocumentId));continue;}
        try{
            var seasonMatch=Regex.Match(source.Relative,@"Temporada\s+(\d+)",RegexOptions.IgnoreCase);var season=seasonMatch.Success?int.Parse(seasonMatch.Groups[1].Value):1;
            var episodeMatch=Regex.Match(Path.GetFileName(source.Path),@"_T\d+_E(\d+)(_EXTRA)?_",RegexOptions.IgnoreCase);var episode=episodeMatch.Success?episodeMatch.Groups[1].Value.PadLeft(2,'0')+(episodeMatch.Groups[2].Success?"-EXTRA":""):"COMPILADO";
            var previous=oldNative.Where(x=>x.Doc.SourceFileName?.Equals(Path.GetFileName(source.Path),StringComparison.OrdinalIgnoreCase)==true&&x.Doc.SourceSha256?.Equals(sha,StringComparison.OrdinalIgnoreCase)==true).ToList();
            if(previous.Count>1)throw new InvalidDataException("Más de un editable previo para la misma fuente; requiere revisión");
            var preserved=previous.Count==1;var wantedId=preserved?previous[0].Doc.Id:StableId(project.ProjectId+"/"+label);ScriptProject doc;List<ImportQuestion> questions=[];
            if(partials.TryGetValue(wantedId,out var partial)){
                doc=ProjectStore.Read(partial);if(doc.SourceSha256!=sha||doc.Identity?.ProjectId!=project.ProjectId)throw new IOException("La copia parcial no coincide con esta fuente");
                var review=Path.ChangeExtension(partial,"revision.json");if(File.Exists(review))questions=JsonSerializer.Deserialize<List<ImportQuestion>>(File.ReadAllText(review),ProjectCodec.Options)!;
            }else if(preserved)doc=ProjectCodec.Clone(previous[0].Doc);
            else{
                var analysis=ImportReview.Analyze(source.Path,project.Characters);if(analysis.Project==null){manifest.Excluded.Add(new(label,"Sin estructura de escenas reconocida; consultar en visor"));continue;}
                doc=analysis.Project;questions=analysis.Questions;doc.Id=wantedId;
                foreach(var question in questions){var block=doc.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==question.BlockId);block.Kind=BlockKind.Imported;}
                if(questions.Count>0)doc.Status=$"Importado · {questions.Count} bloques pendientes de clasificar; consultar .revision.json";
            }
            if(preserved)usedNative.Add(doc.Id);
            var category=episodeMatch.Groups[2].Success?ScriptCategory.Minisode:episodeMatch.Success?ScriptCategory.Episode:ScriptCategory.Unnumbered;
            doc.Identity=new(){ProjectId=project.ProjectId,Category=category,Season=season,Episode=episode};doc.Season=season;doc.Episode=episode;
            // Canonical names come from the file; cover-derived titles can belong to the first episode of a compilation.
            if(!episodeMatch.Success)doc.Title=Path.GetFileNameWithoutExtension(source.Path);
            var group=source.Cloud?"04 Variantes de Drive":source.Relative.Contains("99 Entregas")?"03 Versiones anteriores":episodeMatch.Success?"01 Episodios":"02 Compilados";
            var stem=$"CG-T{season:00}-{episode}__{Safe(Path.GetFileNameWithoutExtension(source.Path))}__{doc.Id:N}";
            var relative=Path.Combine($"Temporada {season:00}",group,stem+".cgs.json");var output=Path.Combine(target,relative);
            if(File.Exists(output)&&ProjectStore.Read(output).Id!=doc.Id)throw new IOException("Destino ocupado por otra identidad");
            if(refine||!File.Exists(output))ProjectStore.Save(output,doc);
            if(questions.Count>0)Json(Path.ChangeExtension(output,"revision.json"),questions);
            var row=new DocumentRow(doc.Id,label,source.Path,sha,relative,Hash(output),doc.Title,season,episode,category,doc.Scenes.Count,doc.Scenes.Sum(s=>s.Blocks.Count(b=>b.Kind==BlockKind.Dialogue)),questions.Count,preserved);
            manifest.Documents.Add(row);seenHash.Add(sha,row);
        }catch(Exception ex)when(ex is IOException or InvalidDataException or ArgumentException){manifest.Pending.Add(new(label,ex.Message));}
    }
    foreach(var prior in oldNative.Where(x=>!usedNative.Contains(x.Doc.Id))){
        var doc=ProjectCodec.Clone(prior.Doc);doc.Identity=new(){ProjectId=project.ProjectId,Category=ScriptCategory.Unnumbered,Season=doc.Season,Episode=doc.Episode};
        var relative=Path.Combine($"Temporada {doc.Season:00}","05 Editables previos y borradores",Safe(doc.Title)+"__"+doc.Id.ToString("N")+".cgs.json");var path=Path.Combine(target,relative);ProjectStore.Save(path,doc);
        manifest.Documents.Add(new(doc.Id,"Editable previo/"+Path.GetRelativePath(mounted,prior.Path),prior.Path,Hash(prior.Path),relative,Hash(path),doc.Title,doc.Season,doc.Episode,ScriptCategory.Unnumbered,doc.Scenes.Count,doc.Scenes.Sum(s=>s.Blocks.Count(b=>b.Kind==BlockKind.Dialogue)),0,true));
    }
    foreach(var p in Directory.GetFiles(mounted,"*.gdoc",SearchOption.AllDirectories))if(!work.Any(w=>Path.GetFileNameWithoutExtension(w.Path).Equals(Path.GetFileNameWithoutExtension(p),StringComparison.OrdinalIgnoreCase)))manifest.Pending.Add(new(Path.GetRelativePath(mounted,p),"Acceso .gdoc no materializable desde Drive para escritorio; no figura en la descarga actual de esta carpeta"));
    Json(Path.Combine(target,"INVENTARIO.json"),manifest);Verify(target,manifest);
    var lines=new List<string>{"# Editables de CheatGuys!","",$"Preparación: {manifest.Created:O}",$"Proyecto: {manifest.ProjectId}","",$"{manifest.Documents.Count} editables · {manifest.Aliases.Count} fuentes idénticas vinculadas · {manifest.Pending.Count} referencias pendientes.","","Los Word originales se conservan. Cada editable tiene DocumentId permanente dentro de su JSON y en el nombre del archivo. La biblioteca local apunta a estas copias. El guardado en esta carpeta usa Google Drive para escritorio; no equivale a colaboración ni a sincronización del backend.","","Los bloques dudosos conservan sus líneas originales como recurso importado. Sus motivos y BlockId aparecen en el archivo .revision.json asociado. No se aprobaron personajes ni clasificaciones por inferencia.","","## Inventario","","| Temporada | Episodio | Título | DocumentId | Escenas | Revisar |","|---|---|---|---|---:|---:|"};
    lines.AddRange(manifest.Documents.OrderBy(d=>d.Season).ThenBy(d=>d.Episode).Select(d=>$"| {d.Season} | {d.Episode} | {d.Title.Replace('|','/')} | {d.DocumentId} | {d.Scenes} | {d.Questions} |"));
    lines.AddRange(["","## Pendientes y referencias",""]);lines.AddRange(manifest.Pending.Concat(manifest.Excluded).Select(p=>$"- {p.Source}: {p.Reason}"));File.WriteAllLines(Path.Combine(target,"LEEME.md"),lines,new UTF8Encoding(false));
    Console.WriteLine($"Prepared={manifest.Documents.Count}; aliases={manifest.Aliases.Count}; pending={manifest.Pending.Count}; excluded={manifest.Excluded.Count}; review_blocks={manifest.Documents.Sum(d=>d.Questions)}; originals_unchanged={manifest.Sources.Count}");
}else if(args[0]=="register"){
    var target=Path.GetFullPath(args[1]);var catalogPath=Path.GetFullPath(args[2]);var manifest=ReadManifest(target);Verify(target,manifest);
    using var gate=new FileStream(Path.Combine(Path.GetDirectoryName(catalogPath)!,"catalog.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
    var list=ReadCatalog(catalogPath);var project=list.Single(p=>p.ProjectId==manifest.ProjectId);var added=0;
    foreach(var row in manifest.Documents){
        var location=Path.Combine(target,row.Editable);var existing=project.Documents.SingleOrDefault(d=>d.DocumentId==row.DocumentId);
        if(existing!=null){if(!Path.GetFullPath(existing.Location).Equals(location,StringComparison.OrdinalIgnoreCase))throw new IOException("Identidad ya registrada en otra ubicación");continue;}
        var doc=ProjectStore.Read(location);project.Documents.Add(new(){DocumentId=doc.Id,ProjectId=project.ProjectId,Category=row.Category,Season=row.Season,Episode=row.Episode,Title=row.Title,Location=location,Original=row.SourcePath,SourceFormat=Path.GetExtension(row.SourcePath),Revision=doc.Revision,SyncState="DriveDesktop"});added++;
    }
    var temporary=catalogPath+".import.tmp";File.WriteAllText(temporary,JsonSerializer.Serialize(list,ProjectCodec.Options),new UTF8Encoding(false));
    var backups=Path.Combine(Path.GetDirectoryName(catalogPath)!,"backups");Directory.CreateDirectory(backups);
    File.Replace(temporary,catalogPath,Path.Combine(backups,"catalogo-antes-importacion-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+".json"));
    var readback=new StudioCatalog(Path.GetDirectoryName(catalogPath)!).Project(project.ProjectId);if(readback.Documents.Count!=project.Documents.Count)throw new IOException("Falló lectura del catálogo");
    File.WriteAllText(Path.Combine(target,"REGISTRO.txt"),$"Added={added}; total={readback.Documents.Count}; cast={readback.Characters.Count}; verified={DateTimeOffset.UtcNow:O}");Console.WriteLine($"Registered={added}; total={readback.Documents.Count}; cast={readback.Characters.Count}");
}else if(args[0]=="verify"){var root=Path.GetFullPath(args[1]);var m=ReadManifest(root);Verify(root,m);Console.WriteLine($"Verified={m.Documents.Count}; originals_unchanged={m.Sources.Count}");}
else throw new ArgumentException("Modo desconocido");

sealed class Manifest {public Guid ProjectId{get;set;}public DateTimeOffset Created{get;set;}public List<SourceRow> Sources{get;set;}=[];public List<DocumentRow> Documents{get;set;}=[];public List<Alias> Aliases{get;set;}=[];public List<Issue> Pending{get;set;}=[];public List<Issue> Excluded{get;set;}=[];}
sealed record SourceRow(string Path,string Sha256);
sealed record Alias(string Source,Guid DocumentId);
sealed record Issue(string Source,string Reason);
sealed record DocumentRow(Guid DocumentId,string Source,string SourcePath,string SourceSha256,string Editable,string EditableSha256,string Title,int Season,string Episode,ScriptCategory Category,int Scenes,int Dialogues,int Questions,bool PreservedExisting);
