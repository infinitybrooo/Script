using System.IO;
using System.Windows;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;

namespace CheatGuys.Script;
public partial class MainWindow
{
    // Season-wide text search and character continuity, served by the studio (same rules as the MCP tools).
    internal void ShowSeasonSearch(StudioProject project,Func<string,bool> open)
    {
        var window=new Window{Title="Buscar en la temporada",Width=760,Height=780,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window);ExteriorUi.Apply(window);
        var body=new StackPanel{Margin=new Thickness(24)};
        window.Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        const string AllCharacters="Todos los personajes";
        var seasons=project.Documents.Where(d=>d.Season!=null).Select(d=>d.Season!.Value).Distinct().Order().ToList();
        ExteriorUi.Label(body,project.Name,23);
        var mode=new ComboBox{ItemsSource=new[]{"Buscar texto","Continuidad del personaje","Estadísticas de temporada"},SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var season=new ComboBox{ItemsSource=seasons.Select(s=>"Temporada "+s).ToList(),SelectedIndex=seasons.Count-1,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var characters=new List<object>{AllCharacters};characters.AddRange(project.Characters.OrderBy(c=>c.FullName.Length>0?c.FullName:c.Name).Select(c=>new CharacterChoice(c)));
        var character=new ComboBox{ItemsSource=characters,SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var text=ExteriorUi.Search("Texto literal");text.MaxLength=200;
        var through=ExteriorUi.Search("Hasta el episodio (número)");through.MaxLength=4;
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
        var results=new StackPanel();
        ExteriorUi.Label(body,"Modo",13,true);body.Children.Add(mode);
        ExteriorUi.Label(body,"Temporada",13,true);body.Children.Add(season);
        var fieldLabel=ExteriorUi.Text("Personaje",13,true);body.Children.Add(fieldLabel);body.Children.Add(character);
        body.Children.Add(text);body.Children.Add(through);
        CancellationTokenSource? pending=null;
        var gap=ExteriorUi.Search("Ausencia mínima en episodios");gap.Text="2";body.Children.Add(gap);
        var owner=_profile?.Sub;
        bool Current()=>window.IsVisible&&owner!=null&&_profile?.Sub==owner;
        window.Closed+=(_,_)=>pending?.Cancel();

        void Reset(){pending?.Cancel();results.Children.Clear();status.Text="";}
        season.SelectionChanged+=(_,_)=>Reset();character.SelectionChanged+=(_,_)=>Reset();
        gap.TextChanged+=(_,_)=>Reset();text.TextChanged+=(_,_)=>Reset();through.TextChanged+=(_,_)=>Reset();
        void Mode(){Reset();fieldLabel.Text=mode.SelectedIndex==2?"Ausencia mínima en episodios":"Personaje";gap.Visibility=mode.SelectedIndex==2?Visibility.Visible:Visibility.Collapsed;character.Visibility=mode.SelectedIndex==2?Visibility.Collapsed:Visibility.Visible;var continuity=mode.SelectedIndex==1;text.Visibility=mode.SelectedIndex!=0?Visibility.Collapsed:Visibility.Visible;through.Visibility=continuity?Visibility.Visible:Visibility.Collapsed;}
        mode.SelectionChanged+=(_,_)=>Mode();Mode();
        SeasonQuery? query=null;
        async Task Page(SeasonCursor? cursor){
            body.IsEnabled=false;
            try{
                var page=await NativeAccount.SeasonSearch(project.ProjectId,query!,cursor);
                if(!Current())return;
                if(cursor==null)results.Children.Clear();
                if(results.Children.Count>0&&results.Children[^1] is Button{Tag:"more"} more)results.Children.Remove(more);
                foreach(var skipped in page.Skipped){
                    var title=project.Documents.FirstOrDefault(d=>d.DocumentId==skipped.DocumentId)?.Title??"Guion sin título";
                    ExteriorUi.Label(results,$"Omitido · {title} · {skipped.Describe()}",13,true);
                }
                foreach(var hit in page.Hits){
                    var card=new StackPanel();
                    ExteriorUi.Label(card,hit.Caption,14,true);ExteriorUi.Label(card,hit.Line,15);
                    card.Children.Add(ExteriorUi.Button("Abrir aquí",Symbol.Open24,()=>{
                        var doc=project.Documents.FirstOrDefault(d=>d.DocumentId==hit.DocumentId);
                        if(doc==null||!File.Exists(doc.Location)){StudioDialog.Show(window,"Descarga primero este guion desde la biblioteca.","Buscar en la temporada");return;}
                        if(!open(doc.Location)){status.Text="No se abrió el guion. Los resultados siguen aquí.";return;}
                        if(string.Equals(_session?.Path,doc.Location,StringComparison.OrdinalIgnoreCase)){
                            var arrived=GoToSeasonHit(hit);
                            if(arrived!=SeasonHitResult.Found){
                                status.Text=arrived==SeasonHitResult.SceneMissing?"Esa escena ya no existe en este guion. El guion quedó abierto; puedes elegir otro resultado.":
                                    "Ese bloque ya no existe en la escena. El guion quedó abierto; puedes elegir otro resultado.";
                                return;
                            }
                        }
                        window.Close();
                    }));
                    results.Children.Add(ExteriorUi.Card(card));
                }
                status.Text=results.Children.Count==0&&page.Next==null?"Sin resultados.":"";
                if(page.Next is {} next){
                    var nextButton=ExteriorUi.Button("Más resultados",Symbol.ArrowDown24,async()=>await Page(next));nextButton.Tag="more";results.Children.Add(nextButton);
                }
            }catch(Exception ex){if(Current())StudioDialog.Show(window,ex is IOException or ArgumentException?ex.Message:"No se pudo completar la búsqueda.","Buscar en la temporada");}
            finally{body.IsEnabled=true;}
        }
        body.Children.Add(ExteriorUi.Button("Buscar",Symbol.Search24,async()=>{
            if(season.SelectedIndex<0){StudioDialog.Show(window,"Esta producción no tiene temporadas numeradas.","Buscar en la temporada");return;}
            var number=seasons[season.SelectedIndex];var id=(character.SelectedItem as CharacterChoice)?.Character.Id;
            if(!Current())return;
            if(mode.SelectedIndex==2){
                if(!int.TryParse(gap.Text,out var minimum)||minimum<1){status.Text="Indica la ausencia mínima en episodios.";return;}
                if(pending!=null)return;
                using var operation=pending=new CancellationTokenSource();
                results.Children.Clear();
                status.Text="Leyendo episodios…";
                try{
                    var report=await UsagePages.ReadAll((cursor,ct)=>NativeAccount.Usage(project.ProjectId,number,cursor,ct),operation.Token,minimum);
                    if(!operation.IsCancellationRequested&&Current()){
                        status.Text="";
                        var sections=UsagePages.Sections(report,key=>project.Documents.FirstOrDefault(d=>d.DocumentId==key)?.Title);
                        int offset=0;
                        void ShowBatch(){
                            if(!Current())return;
                            if(offset>0)results.Children.RemoveAt(results.Children.Count-1);
                            foreach(var section in sections.Skip(offset).Take(50))ExteriorUi.Label(results,section,15);
                            offset+=50;
                            if(offset<sections.Count)results.Children.Add(ExteriorUi.Button("Más estadísticas",Symbol.ArrowDown24,ShowBatch));
                        }
                        ShowBatch();
                    }
                }catch(OperationCanceledException){if(Current()&&!operation.IsCancellationRequested)status.Text="Consulta interrumpida.";}
                catch(Exception ex){if(Current()&&!operation.IsCancellationRequested)status.Text=ex is IOException?ex.Message:"No se pudo leer la temporada."; }
                finally{if(pending==operation)pending=null;}
                return;
            }
            try{
                if(mode.SelectedIndex==0)query=SeasonQuery.Search(text.Text,number,id);
                else{
                    if(!int.TryParse(through.Text,out var episode)||episode<1)throw new ArgumentException("Indica hasta qué episodio revisar.");
                    query=SeasonQuery.Continuity(id??"",number,episode);
                }
            }catch(ArgumentException ex){StudioDialog.Show(window,ex.Message,"Buscar en la temporada");return;}
            await Page(null);
        },true));
        body.Children.Add(status);body.Children.Add(results);
        window.ShowDialog();
    }

    internal enum SeasonHitResult{Found,SceneMissing,BlockMissing}

    internal SeasonHitResult GoToSeasonHit(SeasonHit hit)
    {
        if(!Guid.TryParse(hit.SceneId,out var scene))return SeasonHitResult.SceneMissing;
        var index=_project.Scenes.FindIndex(s=>s.Id==scene);if(index<0)return SeasonHitResult.SceneMissing;
        var wanted=Guid.TryParse(hit.BlockId,out var block);
        if(wanted&&!_project.Scenes[index].Blocks.Any(b=>b.Id==block))return SeasonHitResult.BlockMissing;
        _sceneIndex=index;_selected=wanted?block:_project.Scenes[index].Blocks.FirstOrDefault()?.Id;
        RenderAll();if(_selected is Guid target)FocusBlock(target);
        return SeasonHitResult.Found;
    }

    sealed record CharacterChoice(Character Character){public override string ToString()=>Character.FullName.Length>0?Character.FullName:Character.Name;}
}
