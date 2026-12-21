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
        var window=new Window{Title="Revisiones",Width=760,Height=760,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        WindowTheme.Apply(window);ExteriorUi.Apply(window);
        var body=new StackPanel{Margin=new Thickness(24)};
        var scroll=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};window.Content=scroll;
        var scene=ActiveScene.Id;var block=Selected?.Id;
        bool resolved=false;
        var title=ExteriorUi.Search("Nombre del hito");title.MaxLength=100;
        var text=ExteriorUi.Search("Observación para el equipo");text.MaxLength=1500;
        var person=ExteriorUi.Search("Responsable opcional");person.MaxLength=100;
        var newAssignee=members==null?null:MemberChoice(null);
        var link=new CheckBox{Content="Vincular al bloque seleccionado",IsEnabled=block!=null,Margin=new Thickness(0,6,0,12)};
        void Check(){if(!current()||!window.IsVisible)throw new IOException("La cuenta o el guion cambió. Vuelve a abrir la bandeja.");}
        // Each action carries its own icon; the tray used to show the same document glyph on every button.
        Button ActionButton(string label,Symbol icon,Func<Task> action,bool primary=false)=>ExteriorUi.Button(label,icon,async()=>{
            if(!body.IsEnabled)return;
            body.IsEnabled=false;
            try{Check();await action();}
            catch(Exception ex){if(window.IsVisible)StudioDialog.Show(window,ex.Message,"Revisiones");}
            finally{body.IsEnabled=true;}
        },primary);
        // The chosen milestones, the impact panel and the scroll position survive a refresh (W-08).
        string? fromId=null,toId=null;var impactShown=false;var result=new StackPanel();
        async Task Refresh(){
            var latest=await service.Read();Check();
            var offset=scroll.VerticalOffset;
            board=latest;
            // The figures may have changed with the new data: say so instead of leaving a stale report.
            if(impactShown){impactShown=false;result.Children.Clear();var note=ExteriorUi.Text("La bandeja se actualizó. Vuelve a calcular el impacto para ver cifras al día.",14,true);AutomationProperties.SetLiveSetting(note,AutomationLiveSetting.Polite);result.Children.Add(note);}
            Render();
            _=window.Dispatcher.BeginInvoke(new Action(()=>scroll.ScrollToVerticalOffset(offset)),System.Windows.Threading.DispatcherPriority.Loaded);
        }
        string Summary()=>(board.Revisions.Count==1?"1 hito":$"{board.Revisions.Count} hitos")+" · "+(board.Pending==1?"1 pendiente":$"{board.Pending} pendientes");
        void Render(){
            body.Children.Clear();
            ExteriorUi.Label(body,_project.Title,23);
            var pending=board.Pending;
            ExteriorUi.Label(body,Summary(),14,true);
            body.Children.Add(ActionButton("Actualizar bandeja",Symbol.ArrowSync24,Refresh));
            if(board.CanName){
                ExteriorUi.Label(body,"El hito conserva el guion compartido sin publicarlo en Drive.",14,true);
                body.Children.Add(title);
                body.Children.Add(ActionButton("Crear hito",Symbol.Flag24,async()=>{
                    if(string.IsNullOrWhiteSpace(title.Text))throw new IOException("Escribe un nombre para el hito.");
                    if(!_live.TryGetValue(_project.Id,out var room)||!room.Ready||room.Socket?.Connected!=true||
                        room.Pending!=null||room.Bases.Count>0||room.Conflict||room.Rejection!=null)
                        throw new IOException("Espera la confirmación del estudio antes de crear el hito.");
                    await service.Name(board,title.Text);title.Clear();await Refresh();
                },true));
            }
            if(board.Revisions.Count>=2){
                ExteriorUi.Label(body,"Comparar hitos",19);
                ComboBox Choice(string label,string? chosen,int fallback){
                    var caption=ExteriorUi.Text(label,13,true);body.Children.Add(caption);
                    var at=chosen==null?-1:board.Revisions.FindIndex(r=>r.Id.ToString()==chosen);
                    var field=new ComboBox{ItemsSource=board.Revisions,SelectedIndex=at>=0?at:fallback,MinHeight=36,Margin=new Thickness(0,0,0,10)};
                    AutomationProperties.SetName(field,label);AutomationProperties.SetLabeledBy(field,caption);
                    body.Children.Add(field);return field;
                }
                var from=Choice("Desde",fromId,1);var to=Choice("Hasta",toId,0);
                fromId=(from.SelectedItem as NamedRevision)?.Id.ToString();toId=(to.SelectedItem as NamedRevision)?.Id.ToString();
                void Changed(){fromId=(from.SelectedItem as NamedRevision)?.Id.ToString();toId=(to.SelectedItem as NamedRevision)?.Id.ToString();impactShown=false;result.Children.Clear();}
                from.SelectionChanged+=(_,_)=>Changed();to.SelectionChanged+=(_,_)=>Changed();
                body.Children.Add(ActionButton("Calcular impacto",Symbol.DataBarVertical24,async()=>{
                    Check();
                    if(from.SelectedItem is not NamedRevision a||to.SelectedItem is not NamedRevision b)return;
                    var impact=await service.Impact(a,b);
                    Check();
                    var actors=impact.Actors;
                    var cast=_characters;
                    string Name(string key)=>cast.FirstOrDefault(c=>c.Id==key)?.Name??"Personaje "+(Array.IndexOf(actors,key)+1);
                    var labels=new List<string>{"Todo el reparto"};
                    labels.AddRange(actors.Select(Name));
                    result.Children.Clear();impactShown=true;
                    ExteriorUi.Label(result,"Impacto de producción",19);
                    var filterLabel=ExteriorUi.Text("Personaje",13,true);result.Children.Add(filterLabel);
                    var filter=new ComboBox{ItemsSource=labels,SelectedIndex=0,MinHeight=36,Margin=new Thickness(0,0,0,10)};
                    AutomationProperties.SetName(filter,"Personaje");AutomationProperties.SetLabeledBy(filter,filterLabel);
                    result.Children.Add(filter);
                    string? SelectedActor()=>filter.SelectedIndex>0?actors[filter.SelectedIndex-1]:null;
                    var summary=ExteriorUi.Text("",19);AutomationProperties.SetLiveSetting(summary,AutomationLiveSetting.Polite);
                    result.Children.Add(summary);
                    var rows=new StackPanel();
                    result.Children.Add(rows);
                    var scope=ExteriorUi.Text("",13,true);
                    // The export button says what it will export.
                    var export=ActionButton("Exportar selección a CSV",Symbol.ArrowDownload24,async()=>{
                        Check();
                        var dialog=new Microsoft.Win32.SaveFileDialog{FileName=ProductionCsv.FileName("Impacto",_project.Title),Filter="CSV|*.csv"};
                        if(dialog.ShowDialog(window)==true)await File.WriteAllBytesAsync(dialog.FileName,
                            ProductionCsv.Impact(impact,Name,SelectedActor()));
                    });
                    void RefreshImpact(){
                        var preview=impact.Preview(Name,SelectedActor());
                        summary.Text=preview.Summary;
                        rows.Children.Clear();
                        foreach(var item in preview.Items)ExteriorUi.Label(rows,item,14);
                        scope.Text="Se exportará: "+labels[filter.SelectedIndex]+".";
                    }
                    filter.SelectionChanged+=(_,_)=>RefreshImpact();
                    RefreshImpact();
                    result.Children.Add(scope);result.Children.Add(export);
                }));
                body.Children.Add(ActionButton("Ver escenas afectadas",Symbol.DocumentSearch24,async()=>{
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
                }));
                body.Children.Add(result);
            }else{
                ExteriorUi.Label(body,"Comparar hitos",19);
                if(board.Revisions.Count==1)ExteriorUi.Label(body,board.Revisions[0].ToString(),14);
                var missing=2-board.Revisions.Count;
                ExteriorUi.Label(body,(missing==1?"Falta 1 hito":"Faltan 2 hitos")+" para comparar y ver el impacto en producción. "+
                    (board.CanName?"Usa «Crear hito» para guardar el guion actual.":"Pide a quien administra el estudio que cree un hito."),14,true);
            }
            ExteriorUi.Label(body,"Observaciones por escena",19);
            if(board.CanComment){
                body.Children.Add(text);if(newAssignee!=null){var who=ExteriorUi.Text("Responsable",13,true);body.Children.Add(who);AutomationProperties.SetName(newAssignee,"Responsable");AutomationProperties.SetLabeledBy(newAssignee,who);body.Children.Add(newAssignee);}else body.Children.Add(person);body.Children.Add(link);
                body.Children.Add(ActionButton("Añadir observación",Symbol.Add24,async()=>{
                    if(string.IsNullOrWhiteSpace(text.Text))throw new IOException("Escribe una observación.");
                    if(newAssignee!=null)await service.Add(board,scene,link.IsChecked==true?block:null,text.Text,(newAssignee.SelectedItem as MemberOption)?.Member);
                    else await service.Add(board,scene,link.IsChecked==true?block:null,text.Text,person.Text);
                    text.Clear();person.Clear();if(newAssignee!=null)newAssignee.SelectedIndex=0;await Refresh();
                }));
            }
            // Filters are checkboxes, not buttons: they stay on until the person turns them off.
            var includeResolved=new CheckBox{Content="Incluir resueltas",IsChecked=resolved,Margin=new Thickness(0,6,16,6)};
            includeResolved.Click+=(_,_)=>{resolved=includeResolved.IsChecked==true;Render();};
            var filters=new WrapPanel();filters.Children.Add(includeResolved);
            if(me!=null&&members?.Any(m=>m.Sub==me)==true){
                var count=board.AssignedTo(me).Count();
                var mine=new CheckBox{Content=$"Asignadas a mí · {count}",IsChecked=mineOnly,Margin=new Thickness(0,6,16,6)};
                mine.Click+=(_,_)=>{mineOnly=mine.IsChecked==true;Render();};
                filters.Children.Add(mine);
            }
            body.Children.Add(filters);
            if(pending==0&&!resolved)ExteriorUi.Label(body,"Sin observaciones pendientes.",14,true);
            foreach(var note in board.Inbox(_project).Where(n=>(n.Open||resolved)&&(!mineOnly||n.AssigneeSub==me))){
                var card=new StackPanel();
                ExteriorUi.Label(card,note.Reference,17);
                ExteriorUi.Label(card,note.Caption,14,true);
                ExteriorUi.Label(card,note.Text,15);
                ExteriorUi.Label(card,$"{note.Author} · {DateTimeOffset.FromUnixTimeMilliseconds(note.At).LocalDateTime:dd/MM/yyyy HH:mm}",13,true);
                var actions=new WrapPanel();
                if(note.Locate(_project)>=0)actions.Children.Add(ActionButton("Ir al guion",Symbol.ArrowRight24,()=>{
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
                card.Children.Add(actions);body.Children.Add(ExteriorUi.Card(card));
            }
        }
        Render();return window;
    }
}
