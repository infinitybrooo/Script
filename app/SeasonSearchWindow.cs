using static CheatGuys.Script.ChapterUi;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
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
    internal void ShowSeasonSearch(StudioProject project,Func<string,bool> open)=>SeasonWindow(project,open).ShowDialog();

    Window SeasonWindow(StudioProject project,Func<string,bool> open,SeasonPage? sample=null)
    {
        var window=new Window{Title="Buscar en la temporada",Width=1100,Height=860,MinHeight=520,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window);ExteriorUi.Apply(window);
        // Fixed header plus a virtualized list: results never pile up as controls in one long page.
        var body=new StackPanel();
        var rows=new System.Collections.ObjectModel.ObservableCollection<UIElement>();
        var list=new ItemsControl{ItemsSource=rows,Focusable=false,
            ItemsPanel=new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel))),
            Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ItemsControl'><ScrollViewer CanContentScroll='True' VerticalScrollBarVisibility='Auto' Focusable='False'><ItemsPresenter/></ScrollViewer></ControlTemplate>")};
        VirtualizingPanel.SetIsVirtualizing(list,true);VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);ScrollViewer.SetCanContentScroll(list,true);
        var shell=new Grid();shell.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});shell.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(body,0);Grid.SetRow(list,1);shell.Children.Add(body);shell.Children.Add(list);
        const string AllCharacters="Todos los personajes";
        var seasons=project.Documents.Where(d=>d.Season!=null).Select(d=>d.Season!.Value).Distinct().Order().ToList();

        var heading=Label("Buscar en la temporada",28);

        // Each field is named for assistive technology and tied to its visible label.
        T Named<T>(T field,string name,UIElement? label=null)where T:UIElement{AutomationProperties.SetName(field,name);if(label!=null)AutomationProperties.SetLabeledBy(field,label);return field;}
        int mode=0;
        var tabs=Row();
        var caption=Label("",13,"Muted");
        var season=new ComboBox{ItemsSource=seasons.Select(s=>"Temporada "+s).ToList(),SelectedIndex=seasons.Count-1,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var characters=new List<object>{AllCharacters};characters.AddRange(project.Characters.OrderBy(c=>c.FullName.Length>0?c.FullName:c.Name).Select(c=>new CharacterChoice(c)));
        var character=new ComboBox{ItemsSource=characters,SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        var text=ExteriorUi.Search("Texto literal");text.MaxLength=200;
        var through=ExteriorUi.Search("Hasta el episodio (número)");through.MaxLength=4;
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8),Foreground=ExteriorUi.Brush("Muted")};
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);AutomationProperties.SetName(status,"Estado de la consulta");
        var fieldLabel=Label("Personaje",13,"Muted");
        Named(character,"Personaje",fieldLabel);
        Named(season,"Temporada");
        var filters=new WrapPanel();
        season.Visibility=seasons.Count>1?Visibility.Visible:Visibility.Collapsed;
        character.Width=196;character.Height=44;character.Margin=new Thickness(0);
        season.Margin=new Thickness(0);season.MinWidth=140;
        var cast=Space(Stack(Space(fieldLabel,bottom:4),character),12);
        var searchLabel=Label("Texto que buscas",13,"Muted");
        var summary=Label("",17);
        var hint=Row(LibraryIcons.Draw("Información",16,"Muted"),Space(Label("Enter o doble clic también te llevan al texto.",13,"Muted"),8));
        var summaryRow=Space(Place(hint,Dock.Right,summary),top:12,bottom:12);
        int total=0;
        CancellationTokenSource? pending=null;
        var gap=ExteriorUi.Search("Ausencia mínima en episodios");gap.Text="2";
        Button? run=null,cancel=null;
        foreach(var field in new[]{text,gap,through})
        {
            field.Height=44;field.Background=ExteriorUi.Brush("Raised");field.BorderBrush=ExteriorUi.Brush("Control");
            field.Padding=new Thickness(13,0,13,0);
            field.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&run?.IsEnabled==true){e.Handled=true;run.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}};
        }
        var owner=_profile?.Sub;
        bool Current()=>window.IsVisible&&owner!=null&&_profile?.Sub==owner;
        window.Closed+=(_,_)=>pending?.Cancel();

        void Busy(bool on){if(run!=null)run.IsEnabled=!on;if(cancel!=null)cancel.Visibility=on?Visibility.Visible:Visibility.Collapsed;}
        void Fail(string message,string retry){status.Text=message+" Pulsa «"+retry+"» para reintentar.";}
        static void Rename(Button button,string title){((TextBlock)((StackPanel)button.Content).Children[1]).Text=title;AutomationProperties.SetName(button,title);}
        string ActionName()=>mode switch{1=>"Consultar continuidad",2=>"Calcular estadísticas",_=>"Buscar"};

        void Reset(){pending?.Cancel();pending=null;rows.Clear();total=0;summaryRow.Visibility=Visibility.Collapsed;status.Text="";Busy(false);}
        season.SelectionChanged+=(_,_)=>Mode();character.SelectionChanged+=(_,_)=>Reset();
        gap.TextChanged+=(_,_)=>Reset();text.TextChanged+=(_,_)=>Reset();through.TextChanged+=(_,_)=>Reset();
        void Mode(){Reset();
            var m=mode;
            var count=project.Documents.Count(d=>season.SelectedIndex>=0&&d.Season==seasons[season.SelectedIndex]);
            caption.Text=$"{project.Name} · {count} "+(count==1?"capítulo":"capítulos");
            searchLabel.Text=m switch{1=>"Hasta el episodio (número)",2=>"Ausencia mínima en episodios",_=>"Texto que buscas"};
            cast.Visibility=m==1||m==0&&characters.Count>1?Visibility.Visible:Visibility.Collapsed;
            gap.Visibility=m==2?Visibility.Visible:Visibility.Collapsed;
            foreach(Button tab in tabs.Children)
            {
                var active=(int)tab.Tag==mode;
                tab.Background=active?ExteriorUi.Brush("Selected"):Brushes.Transparent;
                tab.BorderBrush=active?ExteriorUi.Brush("Accent"):Brushes.Transparent;
                tab.FontWeight=active?FontWeights.SemiBold:FontWeights.Medium;
                tab.Foreground=ExteriorUi.Brush(active?"Ink":"Muted");
            }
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
                Results(page,cursor);
            }catch(OperationCanceledException){if(Current()&&!operation.IsCancellationRequested)status.Text="Consulta interrumpida.";}
            catch(Exception ex){if(Current()&&!operation.IsCancellationRequested)Fail(ex is IOException or ArgumentException?ex.Message:"No se pudo completar la búsqueda.",ActionName());}
            finally{if(pending==operation){pending=null;if(window.IsVisible)Busy(false);}}
        }
        void Results(SeasonPage page,SeasonCursor? cursor)
        {
                if(cursor==null){rows.Clear();total=0;}
                if(rows.Count>0&&rows[^1] is Button{Tag:"more"} more)rows.Remove(more);
                foreach(var skipped in page.Skipped){
                    var title=project.Documents.FirstOrDefault(d=>d.DocumentId==skipped.DocumentId)?.Title??"Guion sin título";
                    rows.Add(ExteriorUi.Text($"Omitido · {title} · {skipped.Describe()}",13,true));
                }
                foreach(var hit in page.Hits){
                    total++;
                    rows.Add(SeasonCard(hit,query?.Query,()=>{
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
                    summary.Text=total+(total==1?" resultado":" resultados")+(query?.Query is {} q?$" para «{q}»":"");
                    summaryRow.Visibility=Visibility.Visible;
                }
                status.Text=rows.Count==0&&page.Next==null?"Sin resultados.":"";
                if(page.Next is {} next){
                    var nextButton=ExteriorUi.Button("Más resultados",Symbol.ArrowDown24,async()=>await Page(next));nextButton.Tag="more";rows.Add(nextButton);
                }
        }
        run=ExteriorUi.Button(ActionName(),Symbol.Search24,async()=>{
            if(pending!=null)return;
            if(season.SelectedIndex<0){StudioDialog.Show(window,"Esta producción no tiene temporadas numeradas.","Buscar en la temporada");return;}
            var number=seasons[season.SelectedIndex];var id=(character.SelectedItem as CharacterChoice)?.Character.Id;
            if(!Current())return;
            if(mode==2){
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
                if(mode==0)query=SeasonQuery.Search(text.Text,number,id);
                else{
                    if(!int.TryParse(through.Text,out var episode)||episode<1)throw new ArgumentException("Indica hasta qué episodio revisar.");
                    query=SeasonQuery.Continuity(id??"",number,episode);
                }
            }catch(ArgumentException ex){StudioDialog.Show(window,ex.Message,"Buscar en la temporada");return;}
            await Page(null);
        },true);
        cancel=ExteriorUi.Button("Cancelar",Symbol.Dismiss24,()=>{if(pending==null)return;pending.Cancel();status.Text="Consulta cancelada.";Busy(false);});cancel.Visibility=Visibility.Collapsed;
        filters.HorizontalAlignment=HorizontalAlignment.Right;run.VerticalAlignment=VerticalAlignment.Bottom;run.Margin=new Thickness(12,0,0,0);run.Height=44;run.Padding=new Thickness(19,0,19,0);
        var inner=(StackPanel)run.Content;
        inner.Children.RemoveAt(0);inner.Children.Insert(0,LibraryIcons.Draw("Buscar",18,"OnAccent"));
        foreach(var title in new[]{"Texto","Continuidad","Estadísticas"})
        {
            var tab=Btn(title);tab.Style=StudioAppearance.ButtonStyle(tab:true);tab.Padding=new Thickness(6,0,6,0);
            tab.Tag=tabs.Children.Count;tab.Width=150;tab.Height=48;tab.BorderThickness=new Thickness(0,0,0,3);
            AutomationProperties.SetName(tab,title);
            tab.Click+=(_,_)=>{mode=(int)tab.Tag;Mode();};
            tabs.Children.Add(Space(tab,right:6));
        }
        Mode();
        var header=Stack(Place(season,Dock.Right,Stack(caption,heading)),Space(new Border{Child=tabs,BorderBrush=ExteriorUi.Brush("Line"),BorderThickness=new Thickness(0,0,0,1)},top:14,bottom:12));
        run.MinWidth=115;
        var fields=Stack(Space(searchLabel,bottom:4),text,through,gap);
        filters.Children.Add(cast);filters.Children.Add(run);filters.Children.Add(cancel);
        filters.VerticalAlignment=VerticalAlignment.Bottom;
        var searchRow=Place(filters,Dock.Right,fields);
        body.Children.Add(searchRow);
        searchRow.SizeChanged+=(_,e)=>
        {
            if(!e.WidthChanged)return;
            var narrow=e.NewSize.Width<680;
            DockPanel.SetDock(filters,narrow?Dock.Bottom:Dock.Right);
            DockPanel.SetDock(hint,narrow?Dock.Bottom:Dock.Right);
            filters.Margin=new Thickness(0,narrow?6:0,0,0);
            foreach(Button tab in tabs.Children)tab.Width=Math.Min(150,(e.NewSize.Width+36)/3-6);
        };
        status.Margin=new Thickness(0);
        HideEmpty(status);
        body.Children.Add(status);body.Children.Add(summaryRow);
        var panel=Box(shell);panel.Padding=new Thickness(18,16,18,16);
        window.Content=ChapterUi.Page(Place(header,Dock.Top,panel),400,410,720,580);
        if(sample!=null){text.Text="señal";query=SeasonQuery.Search(text.Text,1);Results(sample,null);}
        return window;
    }

    static Border SeasonCard(SeasonHit hit,string? query,Action open)
    {
        var caption=Label($"T{hit.Season} · {EpisodeCode(hit.Episode)} {hit.Title}",14,"Ink",true);
        caption.Inlines.Add(new Run(" · "+hit.Anchor){Foreground=ExteriorUi.Brush("Muted"),FontWeight=FontWeights.Normal});
        var line=Label("",14);
        var value=hit.Line;
        var start=0;
        while(!string.IsNullOrEmpty(query)&&value.IndexOf(query,start,StringComparison.OrdinalIgnoreCase) is int index&&index>=0)
        {
            line.Inlines.Add(new Run(value[start..index]));
            start=index+query.Length;
            line.Inlines.Add(new Run(value[index..start]){Background=ExteriorUi.Brush("Accent"),Foreground=ExteriorUi.Brush("OnAccent"),FontWeight=FontWeights.SemiBold});
        }
        line.Inlines.Add(new Run(value[start..]));
        var go=Btn("Ir al texto");
        go.MinWidth=125;go.Content=Row(Label("Ir al texto",15,"Ink",true),Space(LibraryIcons.Draw("Ir",18,"Ink"),8));
        AutomationProperties.SetName(go,"Ir al texto");
        go.Click+=(_,_)=>open();
        var info=Stack(caption,Space(line,top:4));info.VerticalAlignment=VerticalAlignment.Center;
        info.MouseLeftButtonDown+=(_,e)=>{if(e.ClickCount==2)open();};
        var card=Box(Place(Space(go,12),Dock.Right,info),"Raised","Raised",8);
        card.Padding=new Thickness(11,9,11,9);card.Margin=new Thickness(0,0,0,8);
        return card;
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
