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
   var values=live.Known.ToDictionary(p=>p.Key,p=>p.Value.Value);var review=SyncReview.Create(live.Session.Project,values,live.Originals);var choices=new Dictionary<string,bool>();var selectors=new Dictionary<string,int>();
   var window=new Window{Owner=this,Title="Comparar versiones del guion",Width=880,Height=650,Background=StudioUi.Brush("AppBackground"),Foreground=StudioUi.Brush("Ink"),WindowStartupLocation=WindowStartupLocation.CenterOwner};
   WindowTheme.Apply(window);ExteriorUi.Apply(window);var validation=new TextBlock{TextWrapping=TextWrapping.Wrap};ScriptProject? selectedResult=null;var root=new DockPanel{Margin=new Thickness(22)};window.Content=root;
   var title=new StackPanel();DockPanel.SetDock(title,Dock.Top);root.Children.Add(title);StudioUi.Label(title,live.Session.Project.Title,23);StudioUi.Label(title,$"{review.Differences.Count} diferencias · ambas versiones se respaldan antes de aplicar tu elección.",13,true);
   var progress=new TextBlock{Foreground=ExteriorUi.Brush("Accent"),Margin=new Thickness(0,8,0,4)};title.Children.Add(progress);title.Children.Add(validation);void Progress()=>progress.Text=$"{selectors.Values.Count(v=>v>0)} de {review.Differences.Count} diferencias elegidas";Progress();var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(actions,Dock.Bottom);root.Children.Add(actions);
   var cancel=new Button{Content="Cancelar",Padding=new Thickness(16,8,16,8),Margin=new Thickness(0,0,12,0)};cancel.Click+=(_,_)=>window.Close();actions.Children.Add(cancel);
   var apply=new Button{Content="Aplicar selección",Style=(Style)Application.Current.FindResource("PrimaryButton"),Padding=new Thickness(16,8,16,8)};apply.Click+=(_,_)=>{try{foreach(var entry in selectors){if(entry.Value<1)throw new IOException("Elige una versión para cada diferencia.");choices[entry.Key]=entry.Value==1;}if(!review.IsCurrent(live.Session.Project,live.Known.ToDictionary(p=>p.Key,p=>p.Value.Value)))throw new IOException("El guion cambió; cancela y abre una comparación nueva.");selectedResult=SelectiveResolution.Build(live.Session.Project,values,review,choices);window.DialogResult=true;}catch(IOException ex){validation.Text=ex.Message;}};actions.Children.Add(apply);
   var rows=new StackPanel();root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
   foreach(var diff in review.Differences){
    selectors[diff.Key]=0;var section=new StackPanel{Margin=new Thickness(0,12,0,12)};StudioUi.Label(section,diff.Label,15);
    var grid=new Grid{Margin=new Thickness(0,8,0,8)};grid.ColumnDefinitions.Add(new());grid.ColumnDefinitions.Add(new());
    for(var side=1;side<=2;side++){var local=side==1;var index=side;var content=new StackPanel();StudioUi.Label(content,local?"TU VERSIÓN":"VERSIÓN DEL ESTUDIO",11,true);content.Children.Add(new TextBox{Text=ReviewPresentation.Content(diff,local),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=240,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderThickness=new Thickness(0),Background=ExteriorUi.Brush("Panel"),Margin=new Thickness(0,6,0,12)});var choice=new RadioButton{Content=local?"Conservar local":"Conservar compartida",GroupName=diff.Key,Tag=local?"local":"shared",Padding=new Thickness(8),Foreground=ExteriorUi.Brush("Ink")};choice.Checked+=(_,_)=>{selectors[diff.Key]=index;Progress();};content.Children.Insert(1,choice);var card=new Border{Child=content,Padding=new Thickness(14),CornerRadius=new CornerRadius(10),Background=ExteriorUi.Brush("Panel"),BorderBrush=ExteriorUi.Brush("Line"),BorderThickness=new Thickness(1),Margin=new Thickness(local?0:6,0,local?6:0,0)};choice.Checked+=(_,_)=>card.BorderBrush=ExteriorUi.Brush("Accent");choice.Unchecked+=(_,_)=>card.BorderBrush=ExteriorUi.Brush("Line");Grid.SetColumn(card,side-1);grid.Children.Add(card);}
    section.Children.Add(grid);section.Children.Add(new Expander{Header="Ver base anterior",Foreground=ExteriorUi.Brush("Muted"),Content=new TextBox{Text=diff.Base??"La base no se guardó para este cambio antiguo.",IsReadOnly=true,TextWrapping=TextWrapping.Wrap,MaxHeight=180,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}});rows.Children.Add(section);
   }
   if(window.ShowDialog()!=true)return;
   if(!review.IsCurrent(live.Session.Project,live.Known.ToDictionary(p=>p.Key,p=>p.Value.Value)))throw new IOException("El guion cambió durante la revisión. Abre la comparación de nuevo antes de decidir.");
   foreach(var entry in selectors){if(entry.Value<1)throw new IOException("Elige una versión para cada diferencia.");choices[entry.Key]=entry.Value==1;}var resolved=selectedResult??throw new IOException("Falta validar la selección.");var remote=SharedScript.Apply(live.Session.Project,values);BackupLive(live);var folder=Path.Combine(Catalog.Root,"CollaborationBackups",live.Session.Project.Id.ToString());ProjectStore.Save(Path.Combine(folder,DateTime.UtcNow.Ticks+"-shared.cgs.json"),remote);
   var previousProject=live.Session.Project;var previousDirty=live.Session.Dirty;_receivingLive=true;try{live.Session.Project=resolved;live.Session.Dirty=true;if(!SaveSession(live.Session)){live.Session.Project=previousProject;live.Session.Dirty=previousDirty;throw new IOException("No se pudo guardar la selección. Los respaldos se conservan.");}live.Bases.Clear();live.Originals.Clear();foreach(var pair in SharedScript.Elements(resolved,values.ContainsKey("characters")))if(!SyncReview.Equal(pair.Value,values.GetValueOrDefault(pair.Key))){live.Bases[pair.Key]=live.Known.GetValueOrDefault(pair.Key)?.Revision??0;if(values.TryGetValue(pair.Key,out var prior))live.Originals[pair.Key]=prior;}live.Pending=null;live.Conflict=false;live.Rejection=null;live.Session.Undo.Clear();live.Session.Redo.Clear();MarkDriveChanged(live.Session);}finally{_receivingLive=false;}RenderAll();
   File.Delete(live.Session.Path+".conflict");File.Delete(PendingDriveQueue.StatePath(live.Session.Path));PendingDriveQueue.Track(live.Session.Path,live.Session.Project,_profile?.Sub);PersistLive(live);live.Status="Resolución por bloques pendiente de confirmación";RefreshDriveIndicator(live.Session);RefreshLivePanel();
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Comparación de versiones");}
 }
}
