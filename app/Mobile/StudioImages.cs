using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace InfinityScript.Mobile;

// Imágenes guardadas en Base64: se descodifican y reducen fuera de la interfaz y quedan en una caché acotada.
// Los datos originales no cambian. Se llama siempre desde la interfaz.
internal static class StudioImages
{
    const int CacheLimit=8*1024*1024;
    static readonly ConditionalWeakTable<string,string> hashes=new();
    static readonly ConditionalWeakTable<Image,object> requests=new();
    static readonly Dictionary<string,LinkedListNode<(string Key,byte[]? Bytes)>> cache=[];
    static readonly LinkedList<(string Key,byte[]? Bytes)> recent=new();
    static readonly SemaphoreSlim decoding=new(2);
    static int cached;

    // width y height son el hueco en unidades de pantalla; el control ya debe reservarlo.
    // done recibe false si no hay imagen, está dañada o supera maxBytes.
    internal static async void Show(Image image,string? data,double width,double height,Action<bool>? done=null,int maxBytes=int.MaxValue)
    {
        // Cada petición anula la anterior del mismo control: una fila reciclada no muestra la imagen de otra.
        var request=new object();requests.AddOrUpdate(image,request);
        bool Current()=>requests.TryGetValue(image,out var latest)&&ReferenceEquals(latest,request);
        try
        {
            image.Source=null;
            if(data==null){done?.Invoke(false);return;}
            var density=DeviceDisplay.Current.MainDisplayInfo.Density;
            int w=(int)Math.Ceiling(width*density),h=(int)Math.Ceiling(height*density);
            var fill=image.Aspect==Aspect.AspectFill;
            var suffix=$":{w}x{h}:{fill}:{maxBytes}";
            if(!hashes.TryGetValue(data,out var hash))
            {
                hash=await Task.Run(()=>Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(data.AsSpan()))));
                hashes.AddOrUpdate(data,hash);
                if(!Current())return;
            }
            var key=hash+suffix;
            byte[]? bytes;
            if(cache.TryGetValue(key,out var found)){recent.Remove(found);recent.AddFirst(found);bytes=found.Value.Bytes;}
            else
            {
                await decoding.WaitAsync();
                try
                {
                    if(!Current())return;
                    bytes=await Task.Run(()=>Reduce(data,w,h,fill,maxBytes));
                }
                finally{decoding.Release();}
                Remember(key,bytes);
                if(!Current())return;
            }
            if(bytes!=null)image.Source=ImageSource.FromStream(()=>new MemoryStream(bytes,false));
            done?.Invoke(bytes!=null);
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("Imagen: "+ex.GetType().Name);
            if(Current())done?.Invoke(false);
        }
    }

    static void Remember(string key,byte[]? bytes)
    {
        var size=bytes?.Length??0;
        if(cache.ContainsKey(key)||size>CacheLimit)return;
        cache[key]=recent.AddFirst((key,bytes));cached+=size;
        while((cached>CacheLimit||cache.Count>256)&&recent.Last is {} oldest)
        {
            recent.RemoveLast();cache.Remove(oldest.Value.Key);cached-=oldest.Value.Bytes?.Length??0;
        }
    }

    // Devuelve null si los datos no son una imagen admitida.
    static byte[]? Reduce(string data,int width,int height,bool fill,int maxBytes)
    {
        byte[] original;
        try{original=Convert.FromBase64String(data);}catch(FormatException){return null;}
        if(original.Length>maxBytes)return null;
        var bounds=new Android.Graphics.BitmapFactory.Options{InJustDecodeBounds=true};
        Android.Graphics.BitmapFactory.DecodeByteArray(original,0,original.Length,bounds);
        if(bounds.OutWidth<=0||bounds.OutHeight<=0)return null;
        var orientation=1;
        try{using var stream=new MemoryStream(original,false);using var exif=new Android.Media.ExifInterface(stream);orientation=exif.GetAttributeInt(Android.Media.ExifInterface.TagOrientation,1);}
        catch(Java.IO.IOException){}
        var turned=orientation is >=5 and <=8;
        double horizontal=(double)width/(turned?bounds.OutHeight:bounds.OutWidth),vertical=(double)height/(turned?bounds.OutWidth:bounds.OutHeight);
        var scale=fill?Math.Max(horizontal,vertical):Math.Min(horizontal,vertical);
        var sample=1;while(sample*2*scale<=1)sample*=2;
        // Si ya es pequeña se entrega tal cual.
        if(sample==1)return original;
        var bitmap=Android.Graphics.BitmapFactory.DecodeByteArray(original,0,original.Length,new(){InSampleSize=sample});
        if(bitmap==null)return null;
        try
        {
            // Al recomprimir se pierde la orientación EXIF, así que se aplica a los píxeles.
            if(orientation is >=2 and <=8)
            {
                using var matrix=new Android.Graphics.Matrix();
                matrix.SetRotate(orientation switch{3 or 4=>180,5 or 6=>90,7 or 8=>-90,_=>0});
                if(orientation is 2 or 4 or 5 or 7)matrix.PostScale(-1,1);
                var upright=Android.Graphics.Bitmap.CreateBitmap(bitmap,0,0,bitmap.Width,bitmap.Height,matrix,true)!;
                if(!ReferenceEquals(upright,bitmap)){bitmap.Recycle();bitmap.Dispose();bitmap=upright;}
            }
            using var result=new MemoryStream();
            bitmap.Compress(bitmap.HasAlpha?Android.Graphics.Bitmap.CompressFormat.Png!:Android.Graphics.Bitmap.CompressFormat.Jpeg!,90,result);
            return result.ToArray();
        }
        finally{bitmap.Recycle();bitmap.Dispose();}
    }
}
