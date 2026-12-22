using CheatGuys.Script.Core;
using InfinityScript.Client;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage{
 bool syncingPictures;readonly Dictionary<string,(DateTime Written,CheatGuys.Script.Core.Character Source,CheatGuys.Script.Core.Character Shown)> legacyPictures=[];
 string PictureCache(Guid project,string id)=>System.IO.Path.Combine(FileSystem.AppDataDirectory,"ProjectPictures",project.ToString(),Uri.EscapeDataString(id)+".json");
 CheatGuys.Script.Core.Character WithLegacyPicture(Guid project,CheatGuys.Script.Core.Character character){
  // Se consulta en cada dibujo: solo se vuelve a leer el archivo que cambió.
  var path=PictureCache(project,character.Id);var written=File.GetLastWriteTimeUtc(path);
  if(legacyPictures.TryGetValue(path,out var seen)&&seen.Written==written&&ReferenceEquals(seen.Source,character))return seen.Shown;
  var picture=LocalStateFile.Read<ProjectPicture>(path);var shown=character;
  if(picture is {Pending:false}){shown=CharacterReferences.Enrich(character,character);shown.ReferenceImageBase64=picture.Image;}
  legacyPictures[path]=(written,character,shown);
  return shown;
 }
 async Task SyncCharacterImages(List<StudioProject>? projects=null){
  if(syncingPictures||!api.HasSession||workspace.Document is not {} document||document.Identity?.ProjectId is not Guid project)return;
  var session=api.Session;
  syncingPictures=true;
  try{
   var rows=(projects??await api.Projects()).FirstOrDefault(p=>p.Id==project.ToString())?.Character_images??[];
   var roster=project==Guid.Parse("c4ea7001-11f1-4111-8111-000000000001")?document.Characters.Concat(catalog).DistinctBy(c=>c.Id).Select(c=>c.Id).ToList():document.Characters.Select(c=>c.Id).ToList();
   var known=await Task.Run(()=>roster.Select(id=>(Id:id,Path:PictureCache(project,id))).Select(p=>(p.Id,p.Path,Picture:LocalStateFile.Read<ProjectPicture>(p.Path))).Where(p=>p.Picture?.Pending==true||(rows.FirstOrDefault(r=>r.Character_id==p.Id)?.Version??0)>(p.Picture?.Version??0)).ToList());
   foreach(var (id,path,picture) in known){
    if(!ReferenceEquals(api.Session,session)||workspace.Document?.Id!=document.Id)return;
    var cache=picture;var version=rows.FirstOrDefault(r=>r.Character_id==id)?.Version??0;
    if(cache?.Pending==true){cache=await api.SaveCharacterImage(project.ToString(),id,cache.Image,cache.Version);LocalStateFile.Write(path,cache);}
    else if(version>(cache?.Version??0)){cache=await api.CharacterImage(project.ToString(),id);LocalStateFile.Write(path,cache);}
   }
  }catch(Exception ex)when(ex is IOException or HttpRequestException){saveLabel.Text="Imagen compartida pendiente · copia local conservada";}
  finally{syncingPictures=false;}
 }

}
