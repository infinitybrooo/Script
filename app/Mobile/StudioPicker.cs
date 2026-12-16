namespace InfinityScript.Mobile;
internal sealed class StudioPicker:Button
{
 IList<string> items=[];int index=-1;string title="Elegir";
 public IList<string> ItemsSource{get=>items;set{items=value;Refresh();}}
 public string Title{get=>title;set{title=value;Refresh();}}
 public int SelectedIndex{get=>index;set{if(index==value)return;index=value;Refresh();SelectedIndexChanged?.Invoke(this,EventArgs.Empty);}}
 public string? SelectedItem=>index>=0&&index<items.Count?items[index]:null;
 public event EventHandler? SelectedIndexChanged;
 void Refresh()=>Text=(SelectedItem??title)+"  ⌄";
 internal StudioPicker(Func<string,string[],Task<string>> choose)
 {
  MinimumHeightRequest=48;CornerRadius=8;FontFamily="InstrumentSansMedium";BackgroundColor=Color.FromArgb(CheatGuys.Script.Core.StudioVisualTokens.Raised);TextColor=Color.FromArgb(CheatGuys.Script.Core.StudioVisualTokens.Ink);Padding=new Thickness(12,8);
  Clicked+=async(_,_)=>{if(!IsEnabled)return;IsEnabled=false;try{var value=await choose(Title,items.ToArray());var position=items.IndexOf(value);if(position>=0)SelectedIndex=position;}finally{IsEnabled=true;}};
 }
}
public partial class WorkbenchPage {Task<string> PickFilter(string title,string[] items)=>AskChoice(title,"Cancelar",null,items);}
