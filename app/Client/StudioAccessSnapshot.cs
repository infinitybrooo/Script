using CheatGuys.Script.Core;
namespace InfinityScript.Client;

// Apply permissions only after both requests succeed for the same session.
// A failed refresh can be retried without signing out or granting guessed roles.
public sealed record StudioAccessSnapshot(StudioProfile Profile,IReadOnlyList<StudioProject> Projects)
{
 public bool CanEdit(Guid? project)=>SessionSafety.CanEdit(project,Profile.Role,
  project is Guid id?Projects.FirstOrDefault(p=>p.Id==id.ToString())?.Effective_role:null);
 public static async Task<StudioAccessSnapshot> Load(StudioClient api,CancellationToken token=default)
 {
  var expected=api.Session;if(!api.HasSession){api.Invalidate(expected);throw new StudioApiException(401,"Inicia sesión de nuevo.");}
  var profile=await api.Profile(token);var projects=await api.Projects(token);
  if(!ReferenceEquals(expected,api.Session)||profile.Sub!=expected!.User.Sub)throw new OperationCanceledException("La cuenta cambió durante la consulta.");
  return new(profile,projects);
 }
}
