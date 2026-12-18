using CheatGuys.Script.Core;
namespace InfinityScript.Client;

// Translates studio API errors into the queue's shared hold policy. Errors that
// a later attempt can fix on its own are returned unchanged and keep the backoff.
public static class DriveHolds
{
 public static Exception FromApi(StudioApiException ex)=>ex switch
 {
  {Status:401}=>new DriveHoldException(DriveHold.Session,"session",ex.Message),
  {Code:"drive_reauthorization_required" or "drive_not_connected"}=>new DriveHoldException(DriveHold.Session,"drive_admin",ex.Message),
  {Status:409,Code:"document_conflict"}=>new DriveHoldException(DriveHold.Person,"conflict",ex.Message),
  {Status:403}=>new DriveHoldException(DriveHold.Person,"permission",ex.Message),
  _ when WorkflowMessages.IsWorkflow(ex.Code)=>new DriveHoldException(DriveHold.Person,"permission",ex.Message),
  _=>ex
 };
}
