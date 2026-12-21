using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using static CheatGuys.Script.ExteriorUi;
namespace CheatGuys.Script;

// Stretch the content as well as the button. A left-aligned DockPanel is measured
// at its desired width and lets a long metadata line run under its status.
internal sealed class RecentDocumentRow:Button
{
 internal TextBlock TitleText {get;}
 internal TextBlock MetadataText {get;}
 internal TextBlock StatusText {get;}
 readonly Grid layout=new(){ColumnDefinitions={new(){Width=new GridLength(1,GridUnitType.Star)},new(){Width=new GridLength(210)}},RowDefinitions={new(){Height=GridLength.Auto},new(){Height=GridLength.Auto}}};
 public RecentDocumentRow(string title,string metadata,string status,Action open)
 {
  Style=(Style)Application.Current.FindResource("QuietButton");Background=Brush("#00000000");Foreground=Brush("Ink");
  HorizontalAlignment=HorizontalAlignment.Stretch;HorizontalContentAlignment=HorizontalAlignment.Stretch;VerticalContentAlignment=VerticalAlignment.Center;
  Padding=new Thickness(12,14,12,14);Margin=new Thickness(0);MinHeight=76;
  TitleText=Text(title,15);TitleText.FontWeight=FontWeights.SemiBold;TitleText.TextWrapping=TextWrapping.NoWrap;TitleText.TextTrimming=TextTrimming.CharacterEllipsis;TitleText.ToolTip=title;
  MetadataText=Text(metadata,12,true);MetadataText.TextWrapping=TextWrapping.Wrap;MetadataText.Margin=new Thickness(0);
  var info=new StackPanel{Margin=new Thickness(0,0,24,0)};info.Children.Add(TitleText);info.Children.Add(MetadataText);layout.Children.Add(info);
  StatusText=Text(status,12,true);StatusText.VerticalAlignment=VerticalAlignment.Center;StatusText.Margin=new Thickness(0);Grid.SetColumn(StatusText,1);layout.Children.Add(StatusText);
  Content=layout;AutomationProperties.SetName(this,title);Click+=(_,_)=>{try{open();}catch(Exception ex){StudioDialog.Show(Window.GetWindow(this),ex.Message,"No se completó la operación");}};
  layout.SizeChanged+=(_,_)=>{var narrow=layout.ActualWidth<520;layout.ColumnDefinitions[1].Width=new GridLength(narrow?0:210);Grid.SetColumn(StatusText,narrow?0:1);Grid.SetRow(StatusText,narrow?1:0);StatusText.Margin=new Thickness(0,narrow?8:0,0,0);};
 }
}
