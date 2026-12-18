namespace CheatGuys.Script.Core;

// Why a pending Drive publication is waiting. Only None is retried by time;
// a hold never resolves a conflict or overwrites either version by itself.
public enum DriveHold { None, Session, Person }

public sealed class DriveHoldException(DriveHold hold,string code,string message):IOException(message)
{
 public DriveHold Hold=>hold;
 public string Code=>code;
}
