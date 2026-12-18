using CheatGuys.Script.Core;
namespace InfinityScript.Client;

// Translates studio API errors into the queue's shared hold policy. Errors that
// a later attempt can fix on its own are returned unchanged and keep the backoff.
public static class DriveHolds
{
 public static Exception FromApi(StudioApiException ex)=>DriveHoldPolicy.ForApiError(ex.Status,ex.Code) switch
 {
  DriveHold.Session=>new DriveHoldException(DriveHold.Session,ex.Status==401?"session":"drive_admin",ex.Message),
  DriveHold.Person=>new DriveHoldException(DriveHold.Person,ex.Code=="document_conflict"?"conflict":"permission",ex.Message),
  _=>ex
 };
}
