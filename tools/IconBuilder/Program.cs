using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class Program
{
    [STAThread] static void Main(string[] args)
    {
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
}
