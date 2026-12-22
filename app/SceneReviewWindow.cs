using static CheatGuys.Script.ChapterUi;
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
    async void ShowSceneReviews()
    {
        if(_project.Identity?.ProjectId is not Guid project){StudioDialog.Show(this,"Abre un guion del estudio.","Revisiones");return;}
        var session=_session;
        var owner=_profile?.Sub;
        bool Current()=>_session==session&&owner!=null&&_profile?.Sub==owner&&session.Project.Identity?.ProjectId==project;
        try{
            var service=NativeAccount.Reviews(project,_project.Id);
            var board=await service.Read();
            // Older studios without the member list keep the free-text responsible field.
            List<StudioMember>? members=null;
            try{members=(await NativeAccount.Members(project)).Where(m=>m.CanReview).ToList();}catch(Exception ex)when(ex is IOException or System.Net.Http.HttpRequestException){}
            if(Current()&&IsVisible)ReviewWindow(service,board,Current,members,owner).ShowDialog();
        }catch(Exception ex){if(Current()&&IsVisible)StudioDialog.Show(this,ex.Message,"Revisiones");}
    }

    sealed record FormerAssignee(string Name){public override string ToString()=>Name+" (actual)";}
    sealed record MemberOption(StudioMember Member,string Label){public override string ToString()=>Label;}

    Window ReviewWindow(SceneReviews service,ReviewBoard board,Func<bool> current,List<StudioMember>? members=null,string? me=null)
    {
        const string Nobody="Sin responsable";
        bool mineOnly=false;
        // Same-name accounts get their role and an account suffix so each one can be told apart.
        var memberLabels=members==null?[]:DistinctLabels.For(members,m=>m.Name,m=>m.Sub,m=>m.Role switch{"administrator"=>"administración","editor"=>"edición","commenter"=>"comentarios",_=>m.Role});
        var memberOptions=members?.Select((m,i)=>new MemberOption(m,memberLabels[i])).ToList()??[];
        ComboBox MemberChoice(string? sub,string name=""){
            var items=new List<object>{Nobody};items.AddRange(memberOptions);
            object? selected=memberOptions.FirstOrDefault(m=>m.Member.Sub==sub);
            // Someone without access, or a 1.10 free-text name: show it, and keep it unless another choice is made.
            if(selected==null&&name.Length>0){selected=new FormerAssignee(name);items.Insert(0,selected);}
            return new ComboBox{ItemsSource=items,SelectedItem=selected??Nobody,MinHeight=36,Margin=new Thickness(0,0,0,10)};
        }
        static ReviewAssignee Chosen(ComboBox choice)=>choice.SelectedItem switch{
            MemberOption o=>ReviewAssignee.To(o.Member),FormerAssignee=>throw new IOException("Elige a otra persona o «Sin responsable»."),_=>ReviewAssignee.Nobody};
        var window=new Window{Title="Revisiones",Width=1100,Height=860,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window);ExteriorUi.Apply(window);
        var body=new DockPanel();
        var scroll=Scroll(new StackPanel());
        var milestones=Stack();
        var notes=Stack();
        var noteScroll=Scroll(notes);
        var result=Stack();
        scroll.Content=result;
        var comparison=Stack();
        var resultCard=Box(scroll);resultCard.Padding=new Thickness(16,12,16,12);
        var compareCard=Box(comparison);compareCard.Padding=new Thickness(18,16,18,16);
        var right=Place(Space(compareCard,bottom:14),Dock.Top,resultCard);
        var left=Box(Scroll(milestones));left.Padding=new Thickness(18,16,18,16);
        var observations=Box(noteScroll);observations.Padding=new Thickness(18,12,18,12);
        observations.MaxHeight=246;observations.MinHeight=123;
        var chapter=Label($"T{_project.Identity?.Season??_project.Season} · {EpisodeCode(_project.Identity?.Episode??_project.Episode)} · {_project.Title}",13,"Muted");
        var counters=Label("",13,"Muted");
        var header=Place(counters,Dock.Right,Stack(chapter,Label("Revisiones",28)));
        DockPanel.SetDock(header,Dock.Top);body.Children.Add(Space(header,bottom:14));
        DockPanel.SetDock(observations,Dock.Bottom);body.Children.Add(Space(observations,top:14));
        body.Children.Add(Pair(left,right,372,985,330));
        window.Content=ChapterUi.Page(body,407,735,985,1400);
        var createForm=Stack();var addForm=Stack();
        bool creating=false,adding=false;
        var scene=ActiveScene.Id;var block=Selected?.Id;
        bool resolved=false;
        var title=ExteriorUi.Search("Nombre del hito");title.MaxLength=100;
        var text=ExteriorUi.Search("Observación para el equipo");text.MaxLength=1500;
        var person=ExteriorUi.Search("Responsable opcional");person.MaxLength=100;
        var newAssignee=members==null?null:MemberChoice(null);
        var link=new CheckBox{Content="Vincular al bloque seleccionado",IsEnabled=block!=null,Margin=new Thickness(0,6,0,12)};
        void Check(){if(!current()||!window.IsVisible)throw new IOException("La cuenta o el guion cambió. Vuelve a abrir la bandeja.");}
        // Each action carries its own icon; the tray used to show the same document glyph on every button.
        Button ActionButton(string label,Symbol icon,Func<Task> action,bool primary=false)
        {
            var button=Btn(label,primary);
            var shape=label switch{"Actualizar bandeja"=>"Actualizar","Crear hito"=>"Hito","Calcular impacto"=>"Impacto","Ver escenas afectadas"=>"Escenas","Exportar selección a CSV"=>"CSV","Ir al guion"=>"Ir",_=>null};
            if(shape!=null)
            {
                var content=Row(LibraryIcons.Draw(shape,18,primary?"OnAccent":"Ink"));
                if(label!="Actualizar bandeja")content.Children.Add(Space(Label(label,15,primary?"OnAccent":"Ink",true),8));
                else{button.ToolTip=label;button.Width=44;button.Padding=new Thickness(0);}
                button.Content=content;
            }
            else button.Content=Row(ExteriorUi.Icon(icon,16),Space(Label(label,14,"Ink",true),6));
            AutomationProperties.SetName(button,label);
            button.Click+=async(_,_)=>{

            if(!body.IsEnabled)return;
            body.IsEnabled=false;
            try{Check();await action();}
            catch(Exception ex){if(window.IsVisible)StudioDialog.Show(window,ex.Message,"Revisiones");}
            finally{body.IsEnabled=true;}
            };
            return button;
        }
        // The chosen milestones, the impact panel and the scroll position survive a refresh (W-08).
        string? fromId=null,toId=null;var impactShown=false;
        async Task Refresh(){
            var latest=await service.Read();Check();
            var offset=scroll.VerticalOffset;var noteOffset=noteScroll.VerticalOffset;
            board=latest;
            // The figures may have changed with the new data: say so instead of leaving a stale report.
            if(impactShown){impactShown=false;result.Children.Clear();var note=ExteriorUi.Text("La bandeja se actualizó. Vuelve a calcular el impacto para ver cifras al día.",14,true);AutomationProperties.SetLiveSetting(note,AutomationLiveSetting.Polite);result.Children.Add(note);}
            Render();
            _=window.Dispatcher.BeginInvoke(new Action(()=>{scroll.ScrollToVerticalOffset(offset);noteScroll.ScrollToVerticalOffset(noteOffset);}),System.Windows.Threading.DispatcherPriority.Loaded);
        }
        string Summary()=>(board.Revisions.Count==1?"1 hito":$"{board.Revisions.Count} hitos")+" · "+(board.Pending==1?"1 pendiente":$"{board.Pending} pendientes");
        void Render(){
            milestones.Children.Clear();notes.Children.Clear();comparison.Children.Clear();
            createForm.Children.Clear();addForm.Children.Clear();
            counters.Text=Summary();
            var pending=board.Pending;
            var tools=Row(ActionButton("Actualizar bandeja",Symbol.ArrowSync24,Refresh));
            milestones.Children.Add(Place(tools,Dock.Right,Label("Hitos",20)));
            milestones.Children.Add(Space(Label((board.Revisions.Count==1?"1 hito":$"{board.Revisions.Count} hitos")+". Un hito es una versión con nombre.",14,"Muted"),top:4,bottom:12));
            if(board.CanName){
                var create=ActionButton("Crear hito",Symbol.Flag24,()=>{
                    creating=!creating;createForm.Visibility=creating?Visibility.Visible:Visibility.Collapsed;
                    if(creating)title.Focus();return Task.CompletedTask;
                },true);
                tools.Children.Add(Space(create,8));
                milestones.Children.Add(createForm);createForm.Visibility=creating?Visibility.Visible:Visibility.Collapsed;
                ExteriorUi.Label(createForm,"El hito conserva el guion compartido sin publicarlo en Drive.",14,true);
                createForm.Children.Add(title);
                createForm.Children.Add(ActionButton("Guardar hito",Symbol.Flag24,async()=>{
                    if(string.IsNullOrWhiteSpace(title.Text))throw new IOException("Escribe un nombre para el hito.");
                    if(!_live.TryGetValue(_project.Id,out var room)||!room.Ready||room.Socket?.Connected!=true||
                        room.Pending!=null||room.Bases.Count>0||room.Conflict||room.Rejection!=null)
                        throw new IOException("Espera la confirmación del estudio antes de crear el hito.");
                    await service.Name(board,title.Text);title.Clear();creating=false;await Refresh();
                },true));
            }
            foreach(var revision in board.Revisions.AsEnumerable().Reverse())
            {
                var details=Stack(Label(revision.Name,16),Space(Place(Space(LibraryIcons.Draw("Persona",13,"Muted"),right:6),Dock.Left,Label(revision.Author,13,"Muted")),top:2),
                    Label($"{DateTimeOffset.FromUnixTimeMilliseconds(revision.At).LocalDateTime:dd/MM/yyyy HH:mm}",13,"Muted"));
                var icon=LibraryIcons.Draw("Hito",18,"Accent");icon.VerticalAlignment=VerticalAlignment.Top;
                var tile=Box(Place(Space(icon,top:2,right:12),Dock.Left,details),"Raised","Raised",8);
                tile.Padding=new Thickness(11,9,11,9);tile.MinHeight=74;
                milestones.Children.Add(Space(tile,bottom:8));
            }
            comparison.Children.Add(Space(Label("Comparar",20),bottom:10));
            if(board.Revisions.Count>=2){
                var choices=new Grid();
                choices.ColumnDefinitions.Add(new());choices.ColumnDefinitions.Add(new(){Width=new(42)});choices.ColumnDefinitions.Add(new());
                var arrow=Space(LibraryIcons.Draw("Ir",18,"Muted"),top:20);Grid.SetColumn(arrow,1);choices.Children.Add(arrow);
                comparison.Children.Add(choices);
                ComboBox Choice(string label,string? chosen,int fallback){
                    var caption=Space(Label(label,13,"Muted"),bottom:4);
                    var at=chosen==null?-1:board.Revisions.FindIndex(r=>r.Id.ToString()==chosen);
                    var field=new ComboBox{ItemsSource=board.Revisions,SelectedIndex=at>=0?at:fallback,Height=44,FontSize=14,Margin=new Thickness(0),Background=ExteriorUi.Brush("Raised"),BorderBrush=ExteriorUi.Brush("Control")};
                    AutomationProperties.SetName(field,label);AutomationProperties.SetLabeledBy(field,caption);
                    // A long milestone name ends in an ellipsis instead of running under the arrow.
                    var shown=new FrameworkElementFactory(typeof(TextBlock));shown.SetBinding(TextBlock.TextProperty,new System.Windows.Data.Binding());
                    shown.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);field.ItemTemplate=new DataTemplate{VisualTree=shown};
                    var group=Stack(caption,field);Grid.SetColumn(group,label=="Desde"?0:2);choices.Children.Add(group);return field;
                }
                var from=Choice("Desde",fromId,1);var to=Choice("Hasta",toId,0);
                fromId=(from.SelectedItem as NamedRevision)?.Id.ToString();toId=(to.SelectedItem as NamedRevision)?.Id.ToString();
                void Changed(){fromId=(from.SelectedItem as NamedRevision)?.Id.ToString();toId=(to.SelectedItem as NamedRevision)?.Id.ToString();impactShown=false;result.Children.Clear();}
                from.SelectionChanged+=(_,_)=>Changed();to.SelectionChanged+=(_,_)=>Changed();
                var actions=new WrapPanel();comparison.Children.Add(Space(actions,top:12));
                var calculate=ActionButton("Calcular impacto",Symbol.DataBarVertical24,async()=>{
                    Check();
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var impact=await service.Impact(a,b);
                    Check();
                    var actors=impact.Actors;
                    var cast=_characters;
                    string Name(string key)=>cast.FirstOrDefault(c=>c.Id==key)?.Name??"Personaje "+(Array.IndexOf(actors,key)+1);
                    result.Children.Clear();impactShown=true;
                    string? selected=null;
                    var export=ActionButton("Exportar selección a CSV",Symbol.ArrowDownload24,async()=>{
                        Check();
                        var dialog=new Microsoft.Win32.SaveFileDialog{FileName=ProductionCsv.FileName("Impacto",_project.Title),Filter="CSV|*.csv"};
                        if(dialog.ShowDialog(window)==true)await File.WriteAllBytesAsync(dialog.FileName,
                            ProductionCsv.Impact(impact,Name,selected));
                    });
                    var impactHeader=Place(export,Dock.Right,Label("Impacto de producción",20));
                    impactHeader.SizeChanged+=(_,e)=>DockPanel.SetDock(export,e.NewSize.Width<520?Dock.Bottom:Dock.Right);
                    result.Children.Add(impactHeader);
                    var figures=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=3};
                    result.Children.Add(Space(figures,top:8,bottom:8));
                    var filters=new WrapPanel();filters.Children.Add(Space(Label("Personaje",14,"Muted"),right:10));
                    result.Children.Add(filters);
                    var rows=Stack();result.Children.Add(rows);
                    foreach(var id in new string?[]{null}.Concat(actors))
                    {
                        var name=id==null?"Todos":Name(id);
                        var pick=Btn(name,radius:22);pick.Tag=id;pick.MinWidth=96;pick.FontSize=14;
                        AutomationProperties.SetName(pick,name);
                        pick.Click+=(_,_)=>{selected=id;RefreshImpact();};
                        filters.Children.Add(Space(pick,right:8,bottom:8));
                    }
                    void RefreshImpact(){
                        var preview=impact.Preview(Name,selected);
                        var changes=impact.Ordered(selected).ToList();
                        var actor=selected==null?"Todos":Name(selected);
                        export.Content=Row(LibraryIcons.Draw("CSV",18,"Ink"),Space(Label("Exportar CSV · "+actor,15,"Ink",true),8));
                        export.MaxWidth=330;export.ToolTip="Se exportará: "+actor+".";
                        foreach(var pick in filters.Children.OfType<Button>())
                        {
                            var active=(string?)pick.Tag==selected;
                            pick.Background=ExteriorUi.Brush(active?"Selected":"Surface");
                            pick.BorderBrush=ExteriorUi.Brush(active?"Accent":"Control");
                            var name=AutomationProperties.GetName(pick);
                            pick.Content=active?Row(LibraryIcons.Draw("Marca",14,"Ink"),Space(Label(name,14,"Ink",true),6)):name;
                        }
                        figures.Children.Clear();
                        void Figure(int value,string unit)
                        {
                            var label=Label("",15,"Muted");
                            label.Inlines.Clear();label.Inlines.Add(new System.Windows.Documents.Run(value+" "){FontSize=24,FontWeight=FontWeights.Bold,Foreground=ExteriorUi.Brush("Ink")});
                            label.Inlines.Add(unit+(value==1?"":"s"));
                            var tile=Box(label,"Raised","Raised",8);tile.MinHeight=40;tile.Padding=new Thickness(10,0,10,0);
                            figures.Children.Add(Space(tile,right:6));
                        }
                        Figure(changes.Count,"cambio");Figure(changes.SelectMany(c=>c.Characters).Distinct().Count(),"personaje");
                        Figure(changes.SelectMany(c=>new[]{c.Before?.Scene,c.After?.Scene}).OfType<string>().Distinct().Count(),"escena");
                        rows.Children.Clear();
                        if(changes.Count is 0 or >100)rows.Children.Add(Label(preview.Summary,14,"Muted"));
                        foreach(var (change,detail) in changes.Zip(preview.Items))
                        {
                            Border Side(string title,string color,ImpactSide? side)
                            {
                                var words=side?.Block.Text;
                                var value=string.IsNullOrEmpty(words)?side?.Describe(Name)??"—":"«"+words+"»";
                                var cell=Box(Stack(Label(title,12,color,true),Label(value,14)),"Raised",color,6);
                                cell.BorderThickness=new Thickness(3,0,0,0);cell.Padding=new Thickness(10,5,8,5);cell.MinHeight=48;
                                return cell;
                            }
                            var pair=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=2};
                            pair.Children.Add(Space(Side("ANTES","Error",change.Before),right:5));pair.Children.Add(Space(Side("DESPUÉS","Success",change.After),5));
                            var who=Stack(Label(string.Join(", ",change.Characters.Select(Name)),15,"Ink",true),Label("Escena "+(change.After??change.Before)?.Number,13,"Muted"));
                            var row=Columns(who,pair,112,10);
                            row.ToolTip=detail;row.Focusable=true;AutomationProperties.SetName(row,detail);
                            rows.Children.Add(Space(row,bottom:8));
                        }
                    }
                    RefreshImpact();
                    if(actions.Children[0] is Button {Content:StackPanel panel}&&panel.Children[1] is TextBlock actionLabel)actionLabel.Text="Recalcular impacto";
                });
                actions.Children.Add(calculate);
                actions.Children.Add(Space(ActionButton("Ver escenas afectadas",Symbol.DocumentSearch24,async()=>{
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var report=await service.Compare(a,b);Check();result.Children.Clear();impactShown=true;
                    ExteriorUi.Label(result,report.Describe(),14);
                    result.Children.Add(ActionButton("Exportar lista",Symbol.ArrowDownload24,async()=>{
                        var dialog=new Microsoft.Win32.SaveFileDialog{FileName="Escenas afectadas.txt",Filter="Texto UTF-8|*.txt"};
                        if(dialog.ShowDialog(window)==true)await File.WriteAllTextAsync(dialog.FileName,report.Describe(true));
                    }));
                    if(!board.CanName)return;
                    // Restoring brings «Desde» back as a new shared revision; the studio names a milestone of the current text first.
                    ExteriorUi.Label(result,$"Restaurar desde «{a.Name}»",17);
                    var picks=report.Changes.Where(c=>c.Restorable).Select(c=>new CheckBox{Content=c.ToString(),Tag=c.SceneId,Margin=new Thickness(0,2,0,2)}).ToList();
                    foreach(var pick in picks)result.Children.Add(pick);
                    async Task Restore(IReadOnlyList<string>? scenes){
                        if(!_live.TryGetValue(_project.Id,out var room)||!room.Ready||room.Socket?.Connected!=true||
                            room.Pending!=null||room.Bases.Count>0||room.Conflict||room.Rejection!=null)
                            throw new IOException("Espera la confirmación del estudio antes de restaurar.");
                        var what=scenes==null?$"todo el guion como estaba en «{a.Name}»":$"{scenes.Count} escena(s) como estaban en «{a.Name}»";
                        if(StudioDialog.Show(window,$"Se restaurará {what}. Antes se guardará un hito con la versión actual y nadie perderá el historial.","Restaurar hito",MessageBoxButton.OKCancel,destructive:true)!=MessageBoxResult.OK)return;
                        var done=await service.Restore(board,a,scenes);Check();
                        StudioDialog.Show(window,$"Restauración registrada · {done.RestoredScenes} escena(s). Se guardó un hito previo.","Restaurar hito");
                        await Refresh();
                    }
                    if(picks.Count>0)result.Children.Add(ActionButton("Restaurar escenas seleccionadas",Symbol.ArrowCounterclockwise24,async()=>{
                        var scenes=picks.Where(p=>p.IsChecked==true).Select(p=>p.Tag!.ToString()!).ToList();
                        if(scenes.Count==0)throw new IOException("Marca al menos una escena.");
                        await Restore(scenes);
                    }));
                    result.Children.Add(ActionButton($"Restaurar todo «{a.Name}»",Symbol.ArrowCounterclockwise24,()=>Restore(null)));
                }),10));
            }else{
                var missing=2-board.Revisions.Count;
                ExteriorUi.Label(comparison,(missing==1?"Falta 1 hito":"Faltan 2 hitos")+" para comparar y ver el impacto en producción. "+
                    (board.CanName?"Usa «Crear hito» para guardar el guion actual.":"Pide a quien administra el estudio que cree un hito."),14,true);
            }
            var filters=new WrapPanel();
            var notesHeader=Place(filters,Dock.Right,Label("Observaciones",17));
            notesHeader.SizeChanged+=(_,e)=>DockPanel.SetDock(filters,e.NewSize.Width<700?Dock.Bottom:Dock.Right);
            notes.Children.Add(notesHeader);
            if(board.CanComment){
                var add=Btn("Añadir observación",link:true);
                AutomationProperties.SetName(add,"Añadir observación");
                add.Click+=(_,_)=>{adding=!adding;addForm.Visibility=adding?Visibility.Visible:Visibility.Collapsed;if(adding)text.Focus();};
                filters.Children.Add(add);notes.Children.Add(addForm);addForm.Visibility=adding?Visibility.Visible:Visibility.Collapsed;
                addForm.Children.Add(text);if(newAssignee!=null){var who=ExteriorUi.Text("Responsable",13,true);addForm.Children.Add(who);AutomationProperties.SetName(newAssignee,"Responsable");AutomationProperties.SetLabeledBy(newAssignee,who);addForm.Children.Add(newAssignee);}else addForm.Children.Add(person);addForm.Children.Add(link);
                addForm.Children.Add(ActionButton("Guardar observación",Symbol.Add24,async()=>{
                    if(string.IsNullOrWhiteSpace(text.Text))throw new IOException("Escribe una observación.");
                    if(newAssignee!=null)await service.Add(board,scene,link.IsChecked==true?block:null,text.Text,(newAssignee.SelectedItem as MemberOption)?.Member);
                    else await service.Add(board,scene,link.IsChecked==true?block:null,text.Text,person.Text);
                    adding=false;text.Clear();person.Clear();if(newAssignee!=null)newAssignee.SelectedIndex=0;await Refresh();
                }));
            }
            // Filters are checkboxes, not buttons: they stay on until the person turns them off.
            var includeResolved=new CheckBox{Content="Incluir resueltas",IsChecked=resolved,Margin=new Thickness(0,6,16,6)};
            includeResolved.Click+=(_,_)=>{resolved=includeResolved.IsChecked==true;Render();};
            includeResolved.Margin=new Thickness(0);
            includeResolved.Content=Row(LibraryIcons.Draw("Aplicar",18,"Ink"),Space(Label("Incluir resueltas",15,"Ink",true),8));
            AutomationProperties.SetName(includeResolved,"Incluir resueltas");
            includeResolved.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
                <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="CheckBox">
                  <Border x:Name="Box" Height="44" BorderThickness="1" Padding="14,0" CornerRadius="8" Background="{DynamicResource Surface}" BorderBrush="{DynamicResource Control}">
                    <ContentPresenter VerticalAlignment="Center"/>
                  </Border>
                  <ControlTemplate.Triggers>
                    <Trigger Property="IsChecked" Value="True"><Setter TargetName="Box" Property="Background" Value="{DynamicResource Selected}"/><Setter TargetName="Box" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
                    <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Box" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
                    <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Box" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
                  </ControlTemplate.Triggers>
                </ControlTemplate>
                """);
            filters.Children.Add(includeResolved);
            if(me!=null&&members?.Any(m=>m.Sub==me)==true){
                var count=board.AssignedTo(me).Count();
                var mine=new CheckBox{Content=$"Asignadas a mí · {count}",IsChecked=mineOnly,Margin=new Thickness(0,6,16,6)};
                mine.Click+=(_,_)=>{mineOnly=mine.IsChecked==true;Render();};
                filters.Children.Add(mine);
            }

            if(pending==0&&!resolved)ExteriorUi.Label(notes,"Sin observaciones pendientes.",14,true);
            foreach(var note in board.Inbox(_project).Where(n=>(n.Open||resolved)&&(!mineOnly||n.AssigneeSub==me))){
                var card=new StackPanel();
                var info=Stack(Label(note.Text,14),Label($"{note.Assignee} · {note.Author}, {DateTimeOffset.FromUnixTimeMilliseconds(note.At).LocalDateTime:dd/MM/yyyy HH:mm}",12,"Muted"));
                var status=Row(LibraryIcons.Draw(note.Open?"Guardado local · pendiente":"Final",14,note.Open?"Pending":"Success"),Space(Label(note.Open?"Pendiente":"Resuelta",13,"Muted"),6));
                var reference=Label(note.Reference,14,"Ink",true);
                var description=Place(Space(reference,right:12),Dock.Left,Place(Space(status,right:12),Dock.Left,info));
                description.SizeChanged+=(_,e)=>{
                    if(!e.WidthChanged)return;
                    var narrow=e.NewSize.Width<560;
                    DockPanel.SetDock(reference,narrow?Dock.Top:Dock.Left);
                    DockPanel.SetDock(status,narrow?Dock.Top:Dock.Left);
                    reference.Width=narrow?double.NaN:172;status.Width=narrow?double.NaN:112;
                };
                var jump=new StackPanel();
                card.Children.Add(Place(jump,Dock.Right,description));
                var actions=new WrapPanel();
                if(note.Locate(_project)>=0)jump.Children.Add(ActionButton("Ir al guion",Symbol.ArrowRight24,()=>{
                    var index=note.Locate(_project);
                    if(index<0)throw new IOException("La referencia cambió. Actualiza la bandeja.");
                    // The tray stays open if the script cannot be reached.
                    try{_sceneIndex=index;_selected=note.BlockId??ActiveScene.Blocks.FirstOrDefault()?.Id;RenderAll();}
                    catch(Exception){throw new IOException("No se pudo ir al guion. La bandeja sigue abierta.");}
                    window.Close();
                    if(_selected is Guid target)FocusBlock(target);
                    return Task.CompletedTask;
                }));
                if(board.CanComment){
                    if(members!=null){
                        var choice=MemberChoice(note.AssigneeSub,note.Assignee);AutomationProperties.SetName(choice,"Responsable de la observación");card.Children.Add(choice);
                        actions.Children.Add(ActionButton("Cambiar responsable",Symbol.Person24,async()=>{
                            await service.Update(board,note,note.Open,Chosen(choice));await Refresh();
                        }));
                        actions.Children.Add(ActionButton(note.Open?"Resolver":"Reabrir",note.Open?Symbol.Checkmark24:Symbol.ArrowUndo24,async()=>{
                            await service.Update(board,note,!note.Open,ReviewAssignee.Keep);await Refresh();
                        }));
                    }else{
                        var assignee=ExteriorUi.Search("Responsable");assignee.MaxLength=100;assignee.Text=note.Assignee;
                        card.Children.Add(assignee);
                        actions.Children.Add(ActionButton("Cambiar responsable",Symbol.Person24,async()=>{
                            await service.Update(board,note,note.Open,assignee.Text);await Refresh();
                        }));
                        actions.Children.Add(ActionButton(note.Open?"Resolver":"Reabrir",note.Open?Symbol.Checkmark24:Symbol.ArrowUndo24,async()=>{
                            await service.Update(board,note,!note.Open,note.Assignee);await Refresh();
                        }));
                    }
                }
                card.Children.Add(actions);
                notes.Children.Add(new Border{Child=card,BorderThickness=new Thickness(0,1,0,0),BorderBrush=ExteriorUi.Brush("Line"),Padding=new Thickness(0,4,0,4)});
            }
        }
        Render();return window;
    }
}
