using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Program
{
    [STAThread] static void Main(string[] args)
    {
        if(args.Length==2){PackageExisting(args[0],args[1]);return;}
        Directory.CreateDirectory(args[0]);var frames=new List<(int Size,byte[] Bytes)>();
        foreach(var size in new[]{16,24,32,48,64,128,256})
        {
            var visual=new DrawingVisual();using(var dc=visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(size/256d,size/256d));
                dc.DrawRoundedRectangle(new LinearGradientBrush(Color.FromRgb(58,40,91),Color.FromRgb(25,23,36),70),new Pen(new SolidColorBrush(Color.FromRgb(119,91,170)),2),new Rect(3,3,250,250),55,55);
                var lavender=new LinearGradientBrush(Color.FromRgb(223,206,255),Color.FromRgb(169,130,239),80);
                dc.DrawGeometry(lavender,null,Geometry.Parse("M 56,67 Q 56,49 74,49 L 182,49 Q 200,49 200,67 L 200,151 Q 200,171 180,171 L 124,171 L 88,204 L 88,171 L 74,171 Q 56,171 56,151 Z"));
                var line=new Pen(new SolidColorBrush(Color.FromRgb(58,40,91)),11){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                dc.DrawLine(line,new Point(86,84),new Point(168,84));dc.DrawLine(line,new Point(86,110),new Point(148,110));dc.DrawLine(line,new Point(86,136),new Point(128,136));
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(241,231,255)),null,new Rect(153,139,46,45),9,9);
                dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(80,49,130)),null,Geometry.Parse("M 166,149 L 187,161 L 166,174 Z"));
                dc.Pop();
            }
            var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using var data=new MemoryStream();png.Save(data);frames.Add((size,data.ToArray()));
            if(size==256)File.WriteAllBytes(Path.Combine(args[0],"cheatguys-script.png"),data.ToArray());
        }
        using var file=File.Create(Path.Combine(args[0],"cheatguys-script.ico"));using var writer=new BinaryWriter(file);
        writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)frames.Count);var offset=6+frames.Count*16;
        foreach(var frame in frames){writer.Write((byte)(frame.Size==256?0:frame.Size));writer.Write((byte)(frame.Size==256?0:frame.Size));writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(frame.Bytes.Length);writer.Write(offset);offset+=frame.Bytes.Length;}
        foreach(var frame in frames)writer.Write(frame.Bytes);
    }
    static void PackageExisting(string input,string output)
    {
        Directory.CreateDirectory(output);var source=new BitmapImage();source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;source.UriSource=new Uri(Path.GetFullPath(input));source.EndInit();source.Freeze();
        var pixels=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);var rgba=new byte[pixels.PixelWidth*pixels.PixelHeight*4];pixels.CopyPixels(rgba,pixels.PixelWidth*4,0);var transparent=0;for(var i=3;i<rgba.Length;i+=4)if(rgba[i]==0)transparent++;
        if(transparent<rgba.Length/16)throw new IOException("El maestro necesita transparencia real y margen de seguridad.");
        byte[] Png(int size){var visual=new DrawingVisual();RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);using(var dc=visual.RenderOpen()){var scale=.92*size/Math.Max(source.PixelWidth,source.PixelHeight);var w=source.PixelWidth*scale;var h=source.PixelHeight*scale;dc.DrawImage(source,new Rect((size-w)/2,(size-h)/2,w,h));}var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using var data=new MemoryStream();png.Save(data);return data.ToArray();}
        var frames=new List<(int Size,byte[] Bytes)>();foreach(var size in new[]{16,20,24,32,40,48,64,96,128,256}){var bytes=Png(size);frames.Add((size,bytes));File.WriteAllBytes(Path.Combine(output,$"icon-{size}.png"),bytes);}
        File.WriteAllBytes(Path.Combine(output,"infinity-mark.png"),Png(512));File.WriteAllBytes(Path.Combine(output,"infinity-launcher.png"),Png(1024));File.WriteAllBytes(Path.Combine(output,"infinity-header.png"),Png(96));
        using(var file=File.Create(Path.Combine(output,"infinity-script.ico")))using(var writer=new BinaryWriter(file)){writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)frames.Count);var offset=6+frames.Count*16;foreach(var f in frames){writer.Write((byte)(f.Size==256?0:f.Size));writer.Write((byte)(f.Size==256?0:f.Size));writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(f.Bytes.Length);writer.Write(offset);offset+=f.Bytes.Length;}foreach(var f in frames)writer.Write(f.Bytes);}
        File.WriteAllText(Path.Combine(output,"icon-integrity.json"),System.Text.Json.JsonSerializer.Serialize(new{width=pixels.PixelWidth,height=pixels.PixelHeight,transparentPixels=transparent,icoSizes=frames.Select(f=>f.Size),note="Official studio logo supplied by the owner. Aspect ratio, colors and artwork preserved; transparent padding and platform sizes only."},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
    }

}
