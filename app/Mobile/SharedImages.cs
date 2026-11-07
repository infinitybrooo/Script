using CheatGuys.Script.Core;
using InfinityScript.Client;
using StudioProject=InfinityScript.Client.StudioProject;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage{
 bool syncingPictures;
 string PictureCache(Guid project,string id)=>System.IO.Path.Combine(FileSystem.AppDataDirectory,"ProjectPictures",project.ToString(),Uri.EscapeDataString(id)+".json");
 async Task SyncCharacterImages(List<StudioProject>? projects=null){
  if(syncingPictures||!api.HasSession||workspace.Document?.Identity?.ProjectId is not Guid project)return;syncingPictures=true;
  try{var rows=(projects??await api.Projects()).FirstOrDefault(p=>p.Id==project.ToString())?.Character_images??[];
   foreach(var c in Doc.Characters){var path=PictureCache(project,c.Id);var cache=LocalStateFile.Read<ProjectPicture>(path);var version=rows.FirstOrDefault(r=>r.Character_id==c.Id)?.Version??0;
    if(cache?.Pending==true){cache=await api.SaveCharacterImage(project.ToString(),c.Id,cache.Image,cache.Version);LocalStateFile.Write(path,cache);}
    else if(version>(cache?.Version??0)){cache=await api.CharacterImage(project.ToString(),c.Id);LocalStateFile.Write(path,cache);}
    if(cache!=null&&!cache.Pending)c.ReferenceImageBase64=cache.Image;
   }
  }catch(Exception ex)when(ex is IOException or HttpRequestException){saveLabel.Text="Imagen compartida pendiente · copia local conservada";}
  finally{syncingPictures=false;}
 }
 async Task QueueCharacterImage(CheatGuys.Script.Core.Character c){if(Doc.Identity?.ProjectId is not Guid project)return;var path=PictureCache(project,c.Id);var old=LocalStateFile.Read<ProjectPicture>(path);var version=old?.Version??studioAccess?.Projects.FirstOrDefault(p=>p.Id==project.ToString())?.Character_images?.FirstOrDefault(i=>i.Character_id==c.Id)?.Version??0;LocalStateFile.Write(path,new ProjectPicture(c.ReferenceImageBase64,version,true));await SyncCharacterImages();}
}
