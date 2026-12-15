using CheatGuys.Script.Core;
using InfinityScript.Client;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage{
 bool syncingPictures;
 string PictureCache(Guid project,string id)=>System.IO.Path.Combine(FileSystem.AppDataDirectory,"ProjectPictures",project.ToString(),Uri.EscapeDataString(id)+".json");
 CheatGuys.Script.Core.Character WithLegacyPicture(Guid project,CheatGuys.Script.Core.Character character){
  var picture=LocalStateFile.Read<ProjectPicture>(PictureCache(project,character.Id));
  if(picture is not {Pending:false})return character;
  var copy=CharacterReferences.Enrich(character,character);
  copy.ReferenceImageBase64=picture.Image;
  return copy;
 }
 async Task SyncCharacterImages(List<StudioProject>? projects=null){
  if(syncingPictures||!api.HasSession||workspace.Document is not {} document||document.Identity?.ProjectId is not Guid project)return;
  var session=api.Session;
  syncingPictures=true;
  try{
   var rows=(projects??await api.Projects()).FirstOrDefault(p=>p.Id==project.ToString())?.Character_images??[];
   var roster=project==Guid.Parse("c4ea7001-11f1-4111-8111-000000000001")?document.Characters.Concat(catalog).DistinctBy(c=>c.Id):document.Characters;
   foreach(var c in roster){
    if(!ReferenceEquals(api.Session,session)||workspace.Document?.Id!=document.Id)return;
var path=PictureCache(project,c.Id);var cache=LocalStateFile.Read<ProjectPicture>(path);var version=rows.FirstOrDefault(r=>r.Character_id==c.Id)?.Version??0;
    if(cache?.Pending==true){cache=await api.SaveCharacterImage(project.ToString(),c.Id,cache.Image,cache.Version);LocalStateFile.Write(path,cache);}
    else if(version>(cache?.Version??0)){cache=await api.CharacterImage(project.ToString(),c.Id);LocalStateFile.Write(path,cache);}
   }
  }catch(Exception ex)when(ex is IOException or HttpRequestException){saveLabel.Text="Imagen compartida pendiente · copia local conservada";}
  finally{syncingPictures=false;}
 }

}
