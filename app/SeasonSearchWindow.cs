using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CheatGuys.Script.Core;
using Symbol=Wpf.Ui.Controls.SymbolRegular;

namespace CheatGuys.Script;
public partial class MainWindow
{
    // Season-wide text search and character continuity, served by the studio (same rules as the MCP tools).
    internal void ShowSeasonSearch(StudioProject project,Func<string,bool> open)
    {
        var window=new Window{Title="Buscar en la temporada",Width=760,Height=780,MinHeight=520,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window);ExteriorUi.Apply(window);
        // Fixed header plus a virtualized list: results never pile up as controls in one long page.
        var body=new StackPanel{Margin=new Thickness(24,24,24,0)};
        var rows=new System.Collections.ObjectModel.ObservableCollection<UIElement>();
        var list=new ItemsControl{ItemsSource=rows,Margin=new Thickness(24,0,24,16),Focusable=false,
            ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel))),
            Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ItemsControl'><ScrollViewer CanContentScroll='True' VerticalScrollBarVisibility='Auto' Focusable='False'><ItemsPresenter/></ScrollViewer></ControlTemplate>")};
        VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);ScrollViewer.SetCanContentScroll(list,true);
        var shell=new Grid();shell.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(body,0);Grid.SetRow(list,1);shell.Children.Add(body);shell.Children.Add(list);window.Content=shell;
        const string AllCharacters="Todos los personajes";
        var seasons=project.Documents.Where(d=>d.Season!=null).Select(d=>d.Season!.Value).Distinct().Order().ToList();
        ExteriorUi.Label(body,project.Name,23);
        var heading=ExteriorUi.Text("",17);body.Children.Add(heading);
        var help=ExteriorUi.Text("",13,true);body.Children.Add(help);
        // Each field is named for assistive technology and tied to its visible label.
        T Named<T>(T field,string name,UIElement? label=null)where T:UIElement{AutomationProperties.SetName(field,name);if(label!=null)AutomationProperties.SetLabeledBy(field,label);return field;}
        var mode=new ComboBox{ItemsSource=new[]{"Buscar texto","Continuidad del personaje","Estadísticas de temporada"},SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var season=new ComboBox{ItemsSource=seasons.Select(s=>"Temporada "+s).ToList(),SelectedIndex=seasons.Count-1,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var characters=new List<object>{AllCharacters};characters.AddRange(project.Characters.OrderBy(c=>c.FullName.Length>0?c.FullName:c.Name).Select(c=>new CharacterChoice(c)));
        var character=new ComboBox{ItemsSource=characters,SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var text=ExteriorUi.Search("Texto literal");text.MaxLength=200;
        var through=ExteriorUi.Search("Hasta el episodio (número)");through.MaxLength=4;
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8),Foreground=ExteriorUi.Brush("Muted")};
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);AutomationProperties.SetName(status,"Estado de la consulta");
        var modeLabel=ExteriorUi.Text("Modo",13,true);body.Children.Add(modeLabel);body.Children.Add(Named(mode,"Modo",modeLabel));
        var seasonLabel=ExteriorUi.Text("Temporada",13,true);body.Children.Add(seasonLabel);body.Children.Add(Named(season,"Temporada",seasonLabel));
        var fieldLabel=ExteriorUi.Text("Personaje",13,true);body.Children.Add(fieldLabel);body.Children.Add(Named(character,"Personaje",fieldLabel));
        body.Children.Add(text);body.Children.Add(through);
        CancellationTokenSource? pending=null;
        var gap=ExteriorUi.Search("Ausencia mínima en episodios");gap.Text="2";body.Children.Add(gap);
        var owner=_profile?.Sub;
        bool Current()=>window.IsVisible&&owner!=null&&_profile?.Sub==owner;
        window.Closed+=(_,_)=>pending?.Cancel();
        Button? run=null,cancel=null;
        void Busy(bool on){if(run!=null)run.IsEnabled=!on;if(cancel!=null)cancel.Visibility=on?Visibility.Visible:Visibility.Collapsed;}
        void Fail(string message,string retry){status.Text=message+" Pulsa «"+retry+"» para reintentar.";}
        static void Rename(Button button,string title){((TextBlock)((StackPanel)button.Content).Children[1]).Text=title;AutomationProperties.SetName(button,title);}
        string ActionName()=>mode.SelectedIndex switch{1=>"Consultar continuidad",2=>"Calcular estadísticas",_=>"Buscar"};

        void Reset(){pending?.Cancel();pending=null;rows.Clear();status.Text="";Busy(false);}
        season.SelectionChanged+=(_,_)=>Reset();character.SelectionChanged+=(_,_)=>Reset();
        gap.TextChanged+=(_,_)=>Reset();text.TextChanged+=(_,_)=>Reset();through.TextChanged+=(_,_)=>Reset();
        void Mode(){Reset();
            var m=mode.SelectedIndex;
            heading.Text=m switch{1=>"Continuidad del personaje",2=>"Estadísticas de temporada",_=>"Buscar en la temporada"};
            help.Text=m switch{1=>"Muestra en qué episodios aparece un personaje y cuánto se ausenta.",2=>"Cuenta parlamentos, palabras y escenas de cada personaje en toda la temporada.",_=>"Busca un texto literal en los guiones de la temporada."};
            fieldLabel.Text=m==2?"Ausencia mínima en episodios":"Personaje";
            gap.Visibility=m==2?Visibility.Visible:Visibility.Collapsed;character.Visibility=m==2?Visibility.Collapsed:Visibility.Visible;fieldLabel.Visibility=m==2?Visibility.Collapsed:Visibility.Visible;
            text.Visibility=m!=0?Visibility.Collapsed:Visibility.Visible;through.Visibility=m==1?Visibility.Visible:Visibility.Collapsed;
            if(run!=null)Rename(run,ActionName());}
        SeasonQuery? query=null;
        async Task Page(SeasonCursor? cursor){
            if(pending!=null)return;
            using var operation=pending=new CancellationTokenSource();
            Busy(true);status.Text="Buscando…";
            try{
                var page=await NativeAccount.SeasonSearch(project.ProjectId,query!,cursor,operation.Token);
                if(!Current()||operation.IsCancellationRequested)return;
                if(cursor==null)rows.Clear();
                if(rows.Count>0&&rows[^1] is Button{Tag:"more"} more)rows.Remove(more);
                foreach(var skipped in page.Skipped){
                    var title=project.Documents.FirstOrDefault(d=>d.DocumentId==skipped.DocumentId)?.Title??"Guion sin título";
                    rows.Add(ExteriorUi.Text($"Omitido · {title} · {skipped.Describe()}",13,true));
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
                    rows.Add(ExteriorUi.Card(card));
                }
                status.Text=rows.Count==0&&page.Next==null?"Sin resultados.":"";
                if(page.Next is {} next){
                    var nextButton=ExteriorUi.Button("Más resultados",Symbol.ArrowDown24,async()=>await Page(next));nextButton.Tag="more";rows.Add(nextButton);
                }
            }catch(OperationCanceledException){if(Current()&&!operation.IsCancellationRequested)status.Text="Consulta interrumpida.";}
            catch(Exception ex){if(Current()&&!operation.IsCancellationRequested)Fail(ex is IOException or ArgumentException?ex.Message:"No se pudo completar la búsqueda.",ActionName());}
            finally{if(pending==operation){pending=null;if(window.IsVisible)Busy(false);}}
        }
        run=ExteriorUi.Button(ActionName(),Symbol.Search24,async()=>{
            if(pending!=null)return;
            if(season.SelectedIndex<0){StudioDialog.Show(window,"Esta producción no tiene temporadas numeradas.","Buscar en la temporada");return;}
            var number=seasons[season.SelectedIndex];var id=(character.SelectedItem as CharacterChoice)?.Character.Id;
            if(!Current())return;
            if(mode.SelectedIndex==2){
                if(!int.TryParse(gap.Text,out var minimum)||minimum<1){status.Text="Indica la ausencia mínima en episodios.";return;}
                using var operation=pending=new CancellationTokenSource();
                rows.Clear();Busy(true);
                status.Text="Leyendo episodios…";
                try{
                    var report=await UsagePages.ReadAll((cursor,ct)=>NativeAccount.Usage(project.ProjectId,number,cursor,ct),operation.Token,minimum);
                    if(!operation.IsCancellationRequested&&Current()){
                        status.Text="";
                        var sections=UsagePages.Sections(report,key=>project.Documents.FirstOrDefault(d=>d.DocumentId==key)?.Title);
                        int offset=0;
                        void ShowBatch(){
                            if(!Current())return;
                            if(offset>0)rows.RemoveAt(rows.Count-1);
                            foreach(var section in sections.Skip(offset).Take(50))rows.Add(ExteriorUi.Text(section,15));
                            offset+=50;
                            if(offset<sections.Count)rows.Add(ExteriorUi.Button("Más estadísticas",Symbol.ArrowDown24,ShowBatch));
                        }
                        ShowBatch();
                    }
                }catch(OperationCanceledException){if(Current()&&!operation.IsCancellationRequested)status.Text="Consulta interrumpida.";}
                catch(Exception ex){if(Current()&&!operation.IsCancellationRequested)Fail(ex is IOException?ex.Message:"No se pudo leer la temporada.",ActionName());}
                finally{if(pending==operation){pending=null;if(window.IsVisible)Busy(false);}}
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
        },true);
        cancel=ExteriorUi.Button("Cancelar",Symbol.Dismiss24,()=>{if(pending==null)return;pending.Cancel();status.Text="Consulta cancelada.";Busy(false);});cancel.Visibility=Visibility.Collapsed;
        mode.SelectionChanged+=(_,_)=>Mode();Mode();
        var actions=new WrapPanel();actions.Children.Add(run);actions.Children.Add(cancel);body.Children.Add(actions);
        body.Children.Add(status);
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
