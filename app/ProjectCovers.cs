using System.IO;
using System.Net.Http;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed record ProjectCover(string? Image,long Version);
internal sealed partial class StudioAccount
{
 internal Task<ProjectCover> GetCharacterImage(Guid id,string character)=>Request<ProjectCover>(HttpMethod.Get,$"v1/projects/{id}/characters/{Uri.EscapeDataString(character)}/image",null,CancellationToken.None);
 internal Task<ProjectCover> PutCharacterImage(Guid id,string character,string? image,long version)=>Request<ProjectCover>(HttpMethod.Put,$"v1/projects/{id}/characters/{Uri.EscapeDataString(character)}/image",new{image,version},CancellationToken.None);
 internal Task<ProjectCover> PutCover(Guid id,string? image,long version)=>Request<ProjectCover>(HttpMethod.Put,$"v1/projects/{id}/cover",new{image,version},CancellationToken.None);
}
public partial class MainWindow
{
 void ApplySharedPicture(Guid project,string id,string? image){foreach(var session in _sessions.Where(s=>s.Project.Identity?.ProjectId==project))foreach(var c in session.Project.Characters.Where(c=>c.Id==id))c.ReferenceImageBase64=image;}
 bool syncingCovers;DateTimeOffset nextCoverSync;
 internal async Task SyncProjectCovers(Guid? edited=null)
 {
  if(_verificationMode||syncingCovers)return;syncingCovers=true;
  try{
   var account=_apiAccountOverride??_identityAccount;var remote=await account.Projects(CancellationToken.None);var changed=false;
   foreach(var r in remote){var id=Guid.Parse(r.Id);var p=Catalog.Read().FirstOrDefault(p=>p.ProjectId==id);if(p==null)continue;
    foreach(var c in p.Characters.Where(c=>!p.CharacterRevisions.ContainsKey(c.Id))){var v=p.CharacterImageVersions.GetValueOrDefault(c.Id);var remoteVersion=r.Character_images?.FirstOrDefault(i=>i.Character_id==c.Id)?.Version??0;
     if(p.CharacterImagesPending.Contains(c.Id)||c.ReferenceImageBase64!=null&&v==0&&remoteVersion==0){if(v!=remoteVersion){_apiNotice="Imagen pendiente: otra sesión la cambió";continue;}var saved=await account.PutCharacterImage(id,c.Id,c.ReferenceImageBase64,v);if(Catalog.Project(id).Characters.FirstOrDefault(x=>x.Id==c.Id)?.ReferenceImageBase64==c.ReferenceImageBase64){Catalog.AcceptCharacterImage(id,c.Id,saved.Image,saved.Version);ApplySharedPicture(id,c.Id,saved.Image);changed=true;}}
     else if(remoteVersion>v){var saved=await account.GetCharacterImage(id,c.Id);if(Catalog.Project(id).CharacterImagesPending.Contains(c.Id))continue;Catalog.AcceptCharacterImage(id,c.Id,saved.Image,saved.Version);ApplySharedPicture(id,c.Id,saved.Image);changed=true;}
    }

    if(p.CoverPending||p.CoverImageBase64!=null&&p.CoverRevision==0&&r.Cover_revision==0){
     if(edited!=id&&r.Cover_revision!=p.CoverRevision){_apiNotice="Carátula pendiente: otra sesión la cambió. Vuelve a elegir la imagen para publicarla.";continue;}
     var image=p.CoverImageBase64;var saved=await account.PutCover(id,image,edited==id?r.Cover_revision:p.CoverRevision);
     var latest=Catalog.Project(id);if(latest.CoverImageBase64==image){Catalog.AcceptCover(id,saved.Image,saved.Version);changed=true;}
    }else if(r.Cover_revision>p.CoverRevision&&!Catalog.Project(id).CoverPending){Catalog.AcceptCover(id,r.Cover_image_base64,r.Cover_revision);changed=true;}
   }
   if(changed&&HomeSurface.Content is StudioLibraryView home)home.RefreshCovers();
  }catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){_apiNotice="Carátulas pendientes de sincronizar · copia local conservada";}
  finally{syncingCovers=false;nextCoverSync=DateTimeOffset.UtcNow.AddSeconds(30);}
 }
}
