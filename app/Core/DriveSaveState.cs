using System.Security.Cryptography;
using System.Text;
namespace CheatGuys.Script.Core;

public sealed record DriveSaveReceipt(string Hash,string Fingerprint,long At);
// Same policy for Windows and Android. A receipt is evidence of a completed
// server write; flushing a local file or acknowledging a socket isn't one.
public sealed class DriveSaveState
{
 public DateTimeOffset? FirstChange {get;private set;}
 public DateTimeOffset LastChange {get;private set;}
 public DateTimeOffset RetryAt {get;private set;}
 public DateTimeOffset? ConfirmedAt {get;private set;}
 public string Current {get;private set;}="";
 public string? Confirmed {get;private set;}
 public string? Error {get;private set;}
 public bool Busy {get;private set;}
 public DriveHold Hold {get;private set;}
 public string? HoldCode {get;private set;}
 int failures;
 public bool Pending=>Current!=Confirmed;
 public void MarkChanged(DateTimeOffset now)=>Observe(Guid.NewGuid().ToString("N"),now);
 public void Observe(string signature,DateTimeOffset now){if(signature==Current)return;Current=signature;LastChange=now;if(Pending)FirstChange??=now;else FirstChange=null;}
 public void Confirm(string signature,DateTimeOffset at){Confirmed=signature;ConfirmedAt=at;failures=0;RetryAt=default;Error=null;Hold=DriveHold.None;HoldCode=null;if(!Pending)FirstChange=null;}
 public bool Due(DateTimeOffset now,bool force=false)=>Pending&&!Busy&&(force||now>=RetryAt&&FirstChange!=null&&(now-LastChange>=TimeSpan.FromSeconds(5)||now-FirstChange>=TimeSpan.FromSeconds(30)));
 public void Begin(){Busy=true;Error=null;}
 public void End()=>Busy=false;
 public void Failed(string reason,DateTimeOffset now){Error=reason;Hold=DriveHold.None;HoldCode=null;RetryAt=now+TimeSpan.FromSeconds(Math.Min(60,5*(1<<Math.Min(failures++,4))));}
 // A person hold is only lifted by Release, a confirmed receipt or a manual save (Due with force).
 public void Held(DriveHold hold,string reason,DateTimeOffset now,string? code=null){if(hold==DriveHold.None){Failed(reason,now);return;}Error=reason;Hold=hold;HoldCode=code;RetryAt=hold==DriveHold.Person?DateTimeOffset.MaxValue:now.AddMinutes(10);}
 // A live conflict the other author settled (versions now match) must not keep autosave stopped.
 public void ReleaseResolvedConflict(bool conflictOpen){if(!conflictOpen&&Hold==DriveHold.Person&&HoldCode=="conflict")Release();}
 public void Release(){if(Hold==DriveHold.None)return;Hold=DriveHold.None;HoldCode=null;RetryAt=default;failures=0;}
 public string Label=>Describe(DateTimeOffset.Now);
 public string Describe(DateTimeOffset now){var stamp=ConfirmedAt?.LocalDateTime;var when=stamp?.ToString(stamp?.Date==now.LocalDateTime.Date?"HH:mm:ss":"dd/MM/yyyy HH:mm");return Busy?"Guardando en Drive…":!Pending&&ConfirmedAt!=null?(ConfirmedAt==DateTimeOffset.UnixEpoch?"✓ Guardado en Drive":$"✓ Guardado en Drive · {when}"):Error!=null?(Hold==DriveHold.Person?$"Drive pendiente · requiere tu revisión: {Error}":$"Drive pendiente · {Error}"):ConfirmedAt!=null?(ConfirmedAt==DateTimeOffset.UnixEpoch?"Cambios por guardar · copia local conservada":$"Cambios por guardar · último Drive {when}"):"Drive pendiente · copia local conservada";}

 public static string Content(ScriptProject project){var copy=ProjectCodec.Clone(project);copy.Revision=0;copy.UpdatedAt=DateTimeOffset.UnixEpoch;return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(ProjectCodec.Encode(copy)))).ToLowerInvariant();}
}
