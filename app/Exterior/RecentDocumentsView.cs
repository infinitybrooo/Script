using System.IO;
using System.Windows;
using System.Windows.Controls;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;
namespace CheatGuys.Script;
internal sealed class RecentDocumentsView:UserControl
{
    internal RecentDocumentsView(IReadOnlyList<RecentScript> opened,IReadOnlyList<RecentScript> recent,string folder,Func<string,bool> open,Action create,Func<bool> browse,Func<string> chooseFolder,Action dismiss,Action? library=null)
    {
        Apply(this);var root=new DockPanel{Margin=new Thickness(28,22,28,20)};Content=root;var header=new DockPanel{Margin=new Thickness(0,0,0,20)};DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);var back=Button("Biblioteca",Symbol.ArrowLeft24,library??dismiss);DockPanel.SetDock(back,Dock.Left);header.Children.Add(back);var tools=new WrapPanel();DockPanel.SetDock(tools,Dock.Right);header.Children.Add(tools);tools.Children.Add(Button("Nuevo guion",Symbol.Add24,()=>{create();dismiss();},true));tools.Children.Add(Button("Abrir archivo",Symbol.Folder24,()=>{if(browse())dismiss();}));tools.Children.Add(Button("Volver al editor",Symbol.Document24,dismiss));
        var top=new StackPanel{Margin=new Thickness(0,0,0,16)};DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);Label(top,"Recientes",28);Label(top,"Retoma un guion abierto o encuentra tus últimos documentos.",13,true);var search=Search("Buscar un documento reciente");top.Children.Add(search);
        var bottom=new DockPanel{Margin=new Thickness(0,14,0,0)};DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);var location=Text(string.IsNullOrEmpty(folder)?"Guardado en este equipo":folder,12,true);var pick=Button("Carpeta de trabajo",Symbol.Folder24,()=>location.Text=chooseFolder());DockPanel.SetDock(pick,Dock.Right);bottom.Children.Add(pick);bottom.Children.Add(location);
        var rows=new StackPanel();root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        void Render(){rows.Children.Clear();void Section(string title,IEnumerable<RecentScript> items){Label(rows,title,12,true);var count=0;foreach(var item in items.Where(s=>(s.Title+" "+s.Path).Contains(search.Text,StringComparison.CurrentCultureIgnoreCase))){count++;var data=new StackPanel();Label(data,item.Title,16);Label(data,$"{item.Scenes} escenas · {item.Opened.LocalDateTime:dd MMM yyyy} · "+(File.Exists(item.Path)?"En este equipo":"Archivo no disponible"),12,true);var button=Button(item.Title,Symbol.Document24,()=>{if(open(item.Path))dismiss();});button.Content=data;button.ToolTip=item.Path;button.IsEnabled=File.Exists(item.Path);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.HorizontalAlignment=HorizontalAlignment.Stretch;rows.Children.Add(button);}if(count==0)Label(rows,"No hay documentos que coincidan.",13,true);}Section("ABIERTOS",opened);Section("RECIENTES",recent.Where(r=>!opened.Any(o=>o.Path.Equals(r.Path,StringComparison.OrdinalIgnoreCase))).Take(30));}
        search.TextChanged+=(_,_)=>Render();Render();
    }
}
