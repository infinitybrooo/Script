using Android.App;
using Android.Content;
using Android.Content.PM;
namespace InfinityScript.Mobile;

[Activity(NoHistory=true,LaunchMode=LaunchMode.SingleTop,Exported=true)]
[IntentFilter([Intent.ActionView],Categories=[Intent.CategoryDefault,Intent.CategoryBrowsable],DataScheme="studio.infinitybrothers.script.auth",DataHost="complete")]
public class WebAuthenticationCallbackActivity : Microsoft.Maui.Authentication.WebAuthenticatorCallbackActivity { }
