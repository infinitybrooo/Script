using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
 void ReviewNativeConflict(bool useShared)
 {
  if(!_live.TryGetValue(_project.Id,out var live)||!live.Ready||live.Known.Count==0)return;
  try{
   var values=live.Known.ToDictionary(p=>p.Key,p=>p.Value.Value);var review=SyncReview.Create(live.Session.Project,values);
   var window=new Window{Owner=this,Title="Comparar versiones del guion",Width=880,Height=650,Background=StudioUi.Brush("AppBackground"),Foreground=StudioUi.Brush("Ink"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
   var root=new DockPanel{Margin=new Thickness(22)};window.Content=root;
   var title=new StackPanel();DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);StudioUi.Label(title,live.Session.Project.Title,23);StudioUi.Label(title,$"{review.Differences.Count} diferencias · ambas versiones se respaldan antes de aplicar tu elección.",13,true);
   var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
   var cancel=new Button{Content="Cancelar",Padding=new Thickness(16,8,16,8),Margin=new Thickness(0,0,12,0)};cancel.Click+=(_,_)=>window.Close();actions.Children.Add(cancel);
   var apply=new Button{Content=useShared?"Respaldar ambas y usar compartida":"Respaldar ambas y proponer local",Padding=new Thickness(16,8,16,8)};apply.Click+=(_,_)=>{window.DialogResult=true;};actions.Children.Add(apply);
   var rows=new StackPanel();root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   foreach(var diff in review.Differences){StudioUi.Label(rows,diff.Label,14);var grid=new Grid{Margin=new Thickness(0,6,0,18)};grid.ColumnDefinitions.Add(new());grid.ColumnDefinitions.Add(new());var left=new StackPanel{Margin=new Thickness(0,0,8,0)};var right=new StackPanel{Margin=new Thickness(8,0,0,0)};StudioUi.Label(left,"EN ESTE EQUIPO",11,true);StudioUi.Label(right,"COMPARTIDA EN EL ESTUDIO",11,true);left.Children.Add(new TextBox{Text=diff.Local,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=250,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});right.Children.Add(new TextBox{Text=diff.Shared,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=250,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});grid.Children.Add(left);Grid.SetColumn(right,1);grid.Children.Add(right);rows.Children.Add(grid);}
   if(window.ShowDialog()!=true)return;
   if(!review.IsCurrent(live.Session.Project,live.Known.ToDictionary(p=>p.Key,p=>p.Value.Value)))throw new IOException("El guion cambió durante la revisión. Abre la comparación de nuevo antes de decidir.");
   var remote=SharedScript.Apply(live.Session.Project,values);BackupLive(live);var folder=Path.Combine(Catalog.Root,"CollaborationBackups",live.Session.Project.Id.ToString());ProjectStore.Save(Path.Combine(folder,DateTime.UtcNow.Ticks+"-shared.cgs.json"),remote);
   if(useShared){_receivingLive=true;try{live.Session.Project=remote;live.Session.Dirty=true;if(!SaveSession(live.Session))throw new IOException("No se pudo guardar la versión elegida. Los respaldos están conservados.");live.Bases.Clear();live.Pending=null;live.Conflict=false;live.Rejection=null;live.Session.Undo.Clear();live.Session.Redo.Clear();MarkDriveChanged(live.Session);}finally{_receivingLive=false;}RenderAll();}
   else{foreach(var key in live.Bases.Keys.ToArray())live.Bases[key]=live.Known.GetValueOrDefault(key)?.Revision??0;live.Pending=null;live.Conflict=false;live.Rejection=null;}
   File.Delete(live.Session.Path+".conflict");File.Delete(PendingDriveQueue.StatePath(live.Session.Path));PendingDriveQueue.Track(live.Session.Path,live.Session.Project,_profile?.Sub);PersistLive(live);live.Status=useShared?"Versión compartida elegida · ambas respaldadas":"Propuesta local pendiente de confirmación";RefreshDriveIndicator(live.Session);RefreshLivePanel();
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Comparación de versiones");}
 }
}
