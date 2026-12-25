using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
internal sealed class ImportReviewWindow:Window
{
    readonly ImportAnalysis _analysis;readonly List<Character> _catalog;int _index;
    readonly TextBlock _heading=new(){FontSize=24,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
    readonly TextBlock _reason=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)};
    readonly TextBox _source=new(){IsReadOnly=true,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Height=180,FontFamily=new FontFamily("Consolas")};
    readonly ComboBox _role=new(){MinWidth=200},_person=new(){MinWidth=230,DisplayMemberPath="Name"};
    readonly TextBox _new=new(){ToolTip="Nombre del personaje nuevo",MinWidth=250};
    readonly TextBlock _error=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,8)};
    public ImportReviewWindow(ImportAnalysis analysis,IEnumerable<Character> catalog)
    {
        _analysis=analysis;_catalog=catalog.Concat(analysis.Project!.Characters).DistinctBy(c=>c.Id).ToList();Title="Resolver función del texto";Width=800;Height=710;MinWidth=650;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new StackPanel {Margin=new Thickness(26)};Content=new ScrollViewer {Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        root.Children.Add(_heading);root.Children.Add(_reason);root.Children.Add(_source);
        root.Children.Add(new TextBlock {Text="¿A qué corresponde este texto?",Margin=new Thickness(0,18,0,6)});
        _role.ItemsSource=new[]{"Diálogo","Acción","Texto visible","Acotación","Encabezado de personaje","Nota editorial","Conservar sin clasificar","Subjetiva","HUD de Akane","Texto en objeto","Transición","Encabezado secundario","Intercut","Montaje","Flashback","Regreso al presente","Inserto / plano detalle","Sonido"};root.Children.Add(_role);
        root.Children.Add(new TextBlock {Text="Personaje (diálogo o subjetiva)",Margin=new Thickness(0,12,0,5)});root.Children.Add(_person);
        root.Children.Add(new TextBlock {Text="O escribe un personaje nuevo",Margin=new Thickness(0,12,0,5)});root.Children.Add(_new);root.Children.Add(_error);
        var buttons=new WrapPanel {HorizontalAlignment=HorizontalAlignment.Right};root.Children.Add(buttons);
        var cancel=new Button {Content="Resolver después"};cancel.Click+=(_,_)=>{DialogResult=_index>0;};buttons.Children.Add(cancel);
        var next=new Button {Content="Confirmar y continuar"};next.Click+=(_,_)=>Apply();buttons.Children.Add(next);ShowQuestion();
    }
    void ShowQuestion()
    {
        var q=_analysis.Questions[_index];_heading.Text=$"Revisar texto {_index+1} de {_analysis.Questions.Count}";_reason.Text=q.Scene+"\n"+q.Reason;_source.Text=(q.Before.Length>0?"ANTES · "+q.Before+"\n\n":"")+q.OriginalText+(q.After.Length>0?"\n\nDESPUÉS · "+q.After:"");
        _role.SelectedIndex=-1;_person.ItemsSource=_catalog;_person.SelectedItem=null;_new.Text="";_error.Text="";
    }
    void Apply()
    {
        if(_role.SelectedIndex<0){_error.Text="Elige una clasificación para continuar.";return;}
        try
        {
            ImportReview.Resolve(_analysis.Project!,_analysis.Questions[_index],(ImportRole)_role.SelectedIndex,(_person.SelectedItem as Character)?.Id,_new.Text);
            _catalog.AddRange(_analysis.Project!.Characters.Where(c=>!_catalog.Any(x=>x.Id==c.Id)));
            if(++_index==_analysis.Questions.Count){DialogResult=true;return;}ShowQuestion();
        }
        catch(Exception ex){_error.Text=ex.Message;}
    }
}
