using Android.Content;
using Android.Runtime;
using AndroidX.Work;
namespace InfinityScript.Mobile;

// Lets Android run the Drive queue while the app is in the background and the
// network is available. The editor page owns the session, workspace and cast
// needed to build the Word pair; if Android already ended the process there is
// no page, so nothing is published until the app opens again (same as before).
// Failures are recorded by the queue itself, so the job always reports success
// and never stacks WorkManager's own retry policy on top of the queue's.
[Register("studio.infinitybrothers.script.DriveQueueWorker")]
public sealed class DriveQueueWorker(Context context,WorkerParameters parameters):Worker(context,parameters)
{
 const string Periodic="ibs-drive-queue";
 const string Soon="ibs-drive-queue-soon";

 public override Result DoWork()
 {
  try{
   if(WorkbenchPage.Running is {} page){
    using var limit=new CancellationTokenSource(TimeSpan.FromMinutes(9));
    MainThread.InvokeOnMainThreadAsync(page.BackgroundDriveSync).WaitAsync(limit.Token).GetAwaiter().GetResult();
   }
  }catch(Exception ex){/* The queue keeps its own record; an exception must never cross into Java. */System.Diagnostics.Debug.WriteLine("DriveQueueWorker: "+ex.GetType().Name);}
  return Result.InvokeSuccess();
 }

 static Constraints NetworkConstraints()=>new Constraints.Builder().SetRequiredNetworkType(NetworkType.Connected!).Build();

 public static void Schedule(Context context)
 {
  var request=new PeriodicWorkRequest.Builder(typeof(DriveQueueWorker),TimeSpan.FromMinutes(15)).SetConstraints(NetworkConstraints()).Build();
  WorkManager.GetInstance(context).EnqueueUniquePeriodicWork(Periodic,ExistingPeriodicWorkPolicy.Keep!,(PeriodicWorkRequest)request);
 }

 public static void RunSoon(Context context)
 {
  var request=new OneTimeWorkRequest.Builder(typeof(DriveQueueWorker)).SetConstraints(NetworkConstraints()).Build();
  WorkManager.GetInstance(context).EnqueueUniqueWork(Soon,ExistingWorkPolicy.Replace!,(OneTimeWorkRequest)request);
 }
}
