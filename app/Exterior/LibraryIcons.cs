using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal static class LibraryIcons
{
    const string FileShape="M15 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7z M14 2v4a2 2 0 0 0 2 2h4";
    const string Circle="M2 12a10 10 0 1 0 20 0a10 10 0 1 0-20 0";
    static readonly Dictionary<string,string> Shapes=new()
    {
        ["Solicitud"]="M4 22V3s1-1 4-1 5 2 8 2 4-1 4-1v12s-1 1-4 1-5-2-8-2-4 1-4 1",
        ["Persona"]="M4 21a8 8 0 0 1 16 0 M7 8a5 5 0 1 0 10 0a5 5 0 1 0-10 0",
        ["Ir"]="M5 12h14 M12 5l7 7-7 7",
        ["Información"]=Circle+" M12 11v5 M12 7v.5",
        ["Aplicar"]="M3 5l2 2 4-4 M12 5h9 M3 12l2 2 4-4 M12 12h9 M3 19l2 2 4-4 M12 19h9",
        ["Hito"]="M5 21V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v16l-7-4z",
        ["Impacto"]="M5 21V11 M12 21V3 M19 21V15",
        ["Escenas"]="M2 7l10-5 10 5-10 5z M2 12l10 5 10-5 M2 17l10 5 10-5",
        ["CSV"]="M12 3v12 M6 9l6 6 6-6 M3 15v4a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-4",
        ["Inicio"]="m3 9 9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M9 22V12H15V22",
        ["Biblioteca"]="m16 6 4 14 M12 6v14 M8 8v12 M4 4v16",
        ["Gestión de etapas"]="M6 5v11 M12 5v6 M18 5v14",
        ["Sincronización"]="M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5 M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16 M8 16H3v5",
        ["Actualizar"]="M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8 M21 3v5h-5",
        ["Más"]="M4 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0 M11 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0 M18 12a1 1 0 1 0 2 0a1 1 0 1 0-2 0",
        ["Mi cuenta"]="M7 8a5 5 0 1 0 10 0a5 5 0 1 0-10 0 M20 21a8 8 0 0 0-16 0",
        ["Editor"]="m12 19-7-7 7-7 M19 12H5",
        ["Nuevo guion"]=FileShape+" M9 15h6 M12 18v-6",
        ["Abrir archivo"]="m6 14 1.5-2.9A2 2 0 0 1 9.24 10H20a2 2 0 0 1 1.94 2.5l-1.54 6a2 2 0 0 1-1.95 1.5H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h3.9a2 2 0 0 1 1.69.9l.81 1.2a2 2 0 0 0 1.67.9H18a2 2 0 0 1 2 2v2",
        ["Buscar"]="M3 11a8 8 0 1 0 16 0a8 8 0 1 0-16 0 M21 21l-4.3-4.3",
        ["Marca"]="M20 6 9 17l-5-5",
        ["Borrador"]="M21.17 6.81a1 1 0 0 0-3.99-3.99L3.84 16.17a2 2 0 0 0-.5.83l-1.32 4.35a.5 .5 0 0 0 .62 .62l4.35-1.32a2 2 0 0 0 .83-.5z",
        ["Preliminar"]=FileShape,
        ["Revisión"]="M2.06 12.35a1 1 0 0 1 0-.7 10.75 10.75 0 0 1 19.88 0 1 1 0 0 1 0 .7 10.75 10.75 0 0 1-19.88 0 M9 12a3 3 0 1 0 6 0a3 3 0 1 0-6 0",
        ["Final"]=Circle+" M9 12l2 2 4-4",
        ["Versiones por revisar"]="M15 18a3 3 0 1 0 6 0a3 3 0 1 0-6 0 M3 6a3 3 0 1 0 6 0a3 3 0 1 0-6 0 M13 6h3a2 2 0 0 1 2 2v7 M11 18H8a2 2 0 0 1-2-2V9",
        ["Guardado local · pendiente"]=Circle+" M12 6v6l4 2"
    };

    internal static Viewbox Draw(string name,int size,string color)
    {
        var path=new Path{Data=Geometry.Parse(Shapes[name]),Stroke=Brush(color),StrokeThickness=1.75,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        var canvas=new Canvas{Width=24,Height=24};
        canvas.Children.Add(path);
        return new Viewbox{Child=canvas,Width=size,Height=size,VerticalAlignment=VerticalAlignment.Center};
    }
}

internal sealed partial class StudioLibraryView
{
    static StackPanel Horizontal()=>new(){Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
    static TextBlock Caption(string value,int size=15,string color="Ink")=>new(){
        Text=value,FontSize=size,FontFamily=StudioAppearance.Font,Foreground=Brush(color),
        VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};

    static Button Command(string title,Action run,bool link=false,bool icon=false,int radius=8)
    {
        var content=Horizontal();
        if(icon)content.Children.Add(LibraryIcons.Draw(title,18,"Ink"));
        content.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(icon?8:0,0,0,0)});
        var button=new Button{Style=StudioAppearance.ButtonStyle(radius:radius),Content=content,
            Background=link?Brushes.Transparent:Brush("Surface"),BorderBrush=Brush("Control"),
            BorderThickness=new Thickness(link?0:1),Height=44,MinHeight=0,
            HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(link?0:16,0,link?0:16,0)};
        AutomationProperties.SetName(button,title);
        button.Click+=(_,_)=>{try{run();}catch(Exception ex){StudioDialog.Show(Window.GetWindow(button),ex.Message,"No se completó la operación");}};
        return button;
    }
}
