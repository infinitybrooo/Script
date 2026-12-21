using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Layouts;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    readonly Dictionary<string,string> outsideQueries=[];
    readonly Dictionary<string,int> outsideKinds=[];

    View NightLibrary(IEnumerable<RemoteDocument> source,Func<RemoteDocument,Task> open,bool local,IReadOnlyDictionary<string,string>? stages,string? cover)
    {
        var rows=EpisodeLibrary.Order(source).ToList();
        var key=WorkflowOwner+":"+(local?"local":rows.FirstOrDefault()?.Project_id??"empty");
        var seasons=rows.Select(r=>r.Season).Distinct().ToList();
        var selected=outsideSeasons.TryGetValue(key,out var saved)&&seasons.Contains(saved)?saved:seasons.FirstOrDefault();
        var root=new Grid{AutomationId="ibs_library",RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star)},ColumnDefinitions={new(GridLength.Star)},RowSpacing=14,ColumnSpacing=22,Padding=new Thickness(20,12,20,12)};
        var heading=new VerticalStackLayout{Spacing=5};
        var title=OutsideText("Temporada "+selected,35,false,true);heading.Add(title);
        var count=OutsideText("",14,true);heading.Add(count);root.Add(heading);
        var tabs=new FlexLayout{Direction=FlexDirection.Row,Wrap=FlexWrap.NoWrap,AlignItems=FlexAlignItems.Stretch};
        var navigation=new VerticalStackLayout{Spacing=14};
        Image? art=null;
        if(cover!=null)try{
            var bytes=Convert.FromBase64String(cover);
            if(bytes.Length<=750000){art=new Image{Source=ImageSource.FromStream(()=>new MemoryStream(bytes)),HeightRequest=250,Aspect=Aspect.AspectFit,IsVisible=false};navigation.Add(art);}
        }catch(FormatException){}
        navigation.Add(tabs);
        var navigator=new ScrollView{Content=navigation,Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never};
        root.Add(navigator,0,1);
        var filters=new Grid{ColumnDefinitions={new(GridLength.Star),new(new GridLength(122))},ColumnSpacing=8};
        var search=new SearchBar{Placeholder="Buscar guion",Text=outsideQueries.GetValueOrDefault(key,""),TextColor=OutsideInk,PlaceholderColor=OutsideMuted,BackgroundColor=OutsideSurface,FontFamily="InstrumentSans"};
        SemanticProperties.SetDescription(search,"Buscar título o capítulo");filters.Add(search);
        var kind=new StudioPicker(PickFilter){ItemsSource=new[]{"Todos","Episodios","Minisodios","Especiales","Sin numerar","Película"},SelectedIndex=outsideKinds.GetValueOrDefault(key,0),TextColor=OutsideInk,FontSize=14};
        SemanticProperties.SetDescription(kind,"Tipo de guion");filters.Add(kind,1);root.Add(filters,0,2);
        var list=OutsideRows([]);root.Add(list,0,3);
        var buttons=new Dictionary<int,Button>();
        void Filter(){
            outsideSeasons[key]=selected;outsideQueries[key]=search.Text??"";outsideKinds[key]=kind.SelectedIndex;
            title.Text="Temporada "+selected;
            foreach(var item in buttons){item.Value.BackgroundColor=item.Key==selected?Color.FromArgb(StudioVisualTokens.Selected):Colors.Transparent;item.Value.TextColor=item.Key==selected?OutsideAccent:OutsideMuted;}
            var matching=rows.Where(r=>r.Season==selected&&(kind.SelectedIndex==0||r.Category==((ScriptCategory)(kind.SelectedIndex-1)).ToString()||kind.SelectedIndex==1&&r.Category==null)&&(r.Title+" "+r.Episode).Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase)).ToList();
            count.Text=matching.Count+" guiones · "+(local?"En este dispositivo":"Drive del estudio");
            list.ItemsSource=matching.Select(row=>new OutsideRow(row.Title,EpisodeLibrary.Code(row),string.IsNullOrWhiteSpace(row.Episode)?"—":EpisodeLibrary.Number(row),()=>open(row),Stage:stages?.GetValueOrDefault(row.Document_id)??(local?"Local":"Etapa por consultar"))).ToList();
        }
        foreach(var season in seasons){
            var number=season;
            var button=OutsideButton("Temporada "+season,()=>{selected=number;Filter();return Task.CompletedTask;});
            button.BorderWidth=0;button.Margin=new Thickness(0,0,6,0);buttons[number]=button;tabs.Add(button);
        }
        void SearchPresentation(){var expanded=root.Width>=840||!search.IsFocused;heading.IsVisible=expanded;navigator.IsVisible=expanded;}
        search.Focused+=(_,_)=>SearchPresentation();search.Unfocused+=(_,_)=>SearchPresentation();search.SearchButtonPressed+=(_,_)=>search.Unfocus();
        search.TextChanged+=(_,_)=>Filter();kind.SelectedIndexChanged+=(_,_)=>Filter();
        root.SizeChanged+=(_,_)=>{
            var wide=root.Width>=840;
            if(root.ColumnDefinitions.Count!=(wide?2:1)){
                root.ColumnDefinitions.Clear();
                root.ColumnDefinitions.Add(new(wide?new GridLength(210):GridLength.Star));
                if(wide)root.ColumnDefinitions.Add(new(GridLength.Star));
            }
            tabs.Direction=wide?FlexDirection.Column:FlexDirection.Row;
            navigator.Orientation=wide?ScrollOrientation.Vertical:ScrollOrientation.Horizontal;
            Grid.SetRow(navigator,wide?0:1);Grid.SetRowSpan(navigator,wide?4:1);
            Grid.SetColumn(heading,wide?1:0);Grid.SetColumn(filters,wide?1:0);Grid.SetColumn(list,wide?1:0);
            if(art!=null)art.IsVisible=wide;SearchPresentation();
        };
        Filter();return root;
    }
}
