using System.IO;
using System.Net.Http;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;

internal static class AccountPhoto
{
    internal static async Task Load(string? url, Border avatar, CancellationToken token=default)
    {
        if(!SessionSafety.GooglePicture(url))return;
        try
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            using var handler=new HttpClientHandler{AllowAutoRedirect=false};
            using var client=new HttpClient(handler);
            var current=new Uri(url!);
            for(var hop=0;hop<4;hop++)
            {
                using var response=await client.GetAsync(current,HttpCompletionOption.ResponseHeadersRead,timeout.Token);
                if((int)response.StatusCode is >=300 and <400)
                {
                    if(response.Headers.Location is not {} location)return;
                    current=new Uri(current,location);
                    if(!SessionSafety.GooglePicture(current.AbsoluteUri))return;
                    continue;
                }
                response.EnsureSuccessStatusCode();
                using var source=await response.Content.ReadAsStreamAsync(timeout.Token);
                using var bytes=new MemoryStream();var buffer=new byte[8192];int n;
                while((n=await source.ReadAsync(buffer,timeout.Token))>0){if(bytes.Length+n>512000)return;bytes.Write(buffer,0,n);}
                bytes.Position=0;
                var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=128;image.StreamSource=bytes;image.EndInit();image.Freeze();
                if(token.IsCancellationRequested)return;
                avatar.Background=new ImageBrush(image){Stretch=Stretch.UniformToFill};avatar.Child=null;
                return;
            }
        }
        catch(Exception ex) when(ex is HttpRequestException or IOException or OperationCanceledException or NotSupportedException or ArgumentException or InvalidOperationException) { /* Keep initials when the photo is unavailable. */ }
    }
}
