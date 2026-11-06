namespace CheatGuys.Script.Core;

public static class SessionSafety
{
 public static bool IsCurrent(string? token,long expiresAt,long? now=null)=>token?.Length==64&&token.All(c=>c is >= 'a' and <= 'f' or >= '0' and <= '9')&&expiresAt>(now??DateTimeOffset.UtcNow.ToUnixTimeSeconds());
 public static bool CanEdit(Guid? project,string? globalRole,string? projectRole)=>project==null||globalRole=="administrator"||globalRole=="editor"&&projectRole=="editor";
 public static bool GooglePicture(string? value)=>value?.Length<=2048&&Uri.TryCreate(value,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.Port==443&&u.UserInfo.Length==0&&(u.Host=="googleusercontent.com"||u.Host.EndsWith(".googleusercontent.com",StringComparison.OrdinalIgnoreCase));
}
