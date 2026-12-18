namespace CheatGuys.Script.Core;

// Why a pending Drive publication is waiting. Only None is retried by time;
// a hold never resolves a conflict or overwrites either version by itself.
public enum DriveHold { None, Session, Person }

public sealed class DriveHoldException(DriveHold hold,string code,string message):IOException(message)
{
 public DriveHold Hold=>hold;
 public string Code=>code;
}

// Only these API errors wait for a person; busy, pending, expired or stale
// workflow answers clear up by themselves and keep the transient backoff.
public static class DriveHoldPolicy
{
 static readonly HashSet<string> Person=["document_conflict","workflow_edit_forbidden","delivery_unresolved_content","delivery_unsupported_glyph"];
 public static DriveHold ForApiError(int status,string? code)=>
  status==401?DriveHold.Session:
  code is "drive_reauthorization_required" or "drive_not_connected"?DriveHold.Session:
  status==403||code!=null&&Person.Contains(code)?DriveHold.Person:DriveHold.None;
}
