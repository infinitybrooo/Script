using System.IO;
using System.Text.Json;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public static class ProjectMediaOperations
{
 public static async Task<JsonElement> SyncExisting()
 {
  var account=new StudioAccount();var remote=await account.Projects(CancellationToken.None);var catalog=new StudioCatalog(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"InfinityBrothersScriptEditor","Library"));int covers=0,pictures=0;
  foreach(var local in catalog.Read()){
   var r=remote.FirstOrDefault(r=>r.Id==local.ProjectId.ToString());if(r==null)continue;
   if((local.CoverPending||local.CoverImageBase64!=null&&local.CoverRevision==0)&&r.Cover_revision==local.CoverRevision){var saved=await account.PutCover(local.ProjectId,local.CoverImageBase64,local.CoverRevision);if(saved.Image!=local.CoverImageBase64)throw new IOException("La carátula recibida no coincide");catalog.AcceptCover(local.ProjectId,saved.Image,saved.Version);covers++;}
   foreach(var c in local.Characters){var version=local.CharacterImageVersions.GetValueOrDefault(c.Id);var server=r.Character_images?.FirstOrDefault(i=>i.Character_id==c.Id)?.Version??0;if((local.CharacterImagesPending.Contains(c.Id)||c.ReferenceImageBase64!=null&&version==0)&&server==version){var saved=await account.PutCharacterImage(local.ProjectId,c.Id,c.ReferenceImageBase64,version);var read=await account.GetCharacterImage(local.ProjectId,c.Id);if(read.Image!=c.ReferenceImageBase64||read.Version!=saved.Version)throw new IOException("La imagen compartida no coincide");catalog.AcceptCharacterImage(local.ProjectId,c.Id,read.Image,read.Version);pictures++;}}
  }
  return JsonSerializer.SerializeToElement(new{result="PASS",covers,pictures,verified=true});
 }
}
