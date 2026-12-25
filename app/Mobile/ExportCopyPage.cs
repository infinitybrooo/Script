using CheatGuys.Script.Core;
using InfinityScript.Client;
using Character=CheatGuys.Script.Core.Character;
using Path=System.IO.Path;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    static (string Id,string Label)[] SpeechChoices(ScriptProject project,List<Character> cast)
    {
        var names=cast.DistinctBy(c=>c.Id).ToDictionary(c=>c.Id,c=>c.Name);
        var speakers=project.Scenes.SelectMany(s=>s.Blocks).Where(b=>b.Kind==BlockKind.Dialogue)
            .GroupBy(b=>b.CharacterId??"").Select(g=>(Id:g.Key,Name:g.Key==""?"Sin asignar":
                DialoguePresentation.IncidentalName(g.First())??names.GetValueOrDefault(g.Key)??g.First().SpeakerCue??g.Key,
                Count:g.Count())).OrderBy(c=>c.Name).ToArray();
        var labels=ChoiceLabels.Unique(speakers,c=>c.Name,c=>c.Id,"personaje");
        return speakers.Select((c,i)=>(c.Id,$"{labels[i]} · {c.Count}")).ToArray();
    }

    View OptionRow(string title,bool value,Action<bool> change)
    {
        var check=new CheckBox{MinimumWidthRequest=48,MinimumHeightRequest=48,IsChecked=value}.Paint(CheckBox.ColorProperty,Accent);
        SemanticProperties.SetDescription(check,title);
        check.CheckedChanged+=(_,e)=>change(e.Value);
        var row=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star)}};
        var label=Text(title);
        label.MinimumHeightRequest=48;label.VerticalTextAlignment=TextAlignment.Center;
        var tap=new TapGestureRecognizer();
        tap.Tapped+=(_,_)=>check.IsChecked=!check.IsChecked;
        label.GestureRecognizers.Add(tap);
        row.Add(check);row.Add(label,1);
        return row;
    }

    View SelectionList<T>((T Id,string Label)[] rows,HashSet<T> selected,Action refresh)
    {
        var query=new Entry{Placeholder="Buscar",MinimumHeightRequest=48}.Paint(Entry.TextColorProperty,Ink).Paint(Entry.PlaceholderColorProperty,Muted);
        var count=Text("",14,Accent);
        var list=Stack();list.Spacing=0;
        void Count()=>count.Text=$"{selected.Count} de {rows.Length} seleccionados";
        void Show(int offset)
        {
            list.Clear();
            var matches=rows.Where(r=>r.Label.Contains(query.Text??"",StringComparison.CurrentCultureIgnoreCase)).Skip(offset).Take(21).ToArray();
            if(offset>0)list.Add(Button("Anteriores",()=>{Show(offset-20);return Task.CompletedTask;}));
            foreach(var row in matches.Take(20))
                list.Add(OptionRow(row.Label,selected.Contains(row.Id),on=>{
                    if(on)selected.Add(row.Id);else selected.Remove(row.Id);
                    Count();refresh?.Invoke();
                }));
            if(matches.Length>20)list.Add(Button("Siguientes",()=>{Show(offset+20);return Task.CompletedTask;}));
        }
        query.TextChanged+=(_,_)=>Show(0);
        Count();Show(0);
        return Stack(query,count,list);
    }

    async Task ExportCopy(bool sample=false)
    {
        var source=Doc;
        var snapshot=workspace.Snapshot();
        var cast=DisplayCast;
        var active=sceneIndex;
        var session=api.Session;
        var page=Sheet("Exportar copia");
        bool Current()=>ReferenceEquals(workspace.Document,source)&&Doc.Id==snapshot.Id&&Doc.Revision==snapshot.Revision
            &&Doc.Identity?.ProjectId==snapshot.Identity?.ProjectId&&ReferenceEquals(session,api.Session)
            &&Navigation.NavigationStack.LastOrDefault()==page;
        page.Body=Scroll(Text("Preparando opciones…"));
        await Navigation.PushAsync(page);
        var (speakers,headings)=await Task.Run(()=>(SpeechChoices(snapshot,cast),
            snapshot.Scenes.Select((_,i)=>(i,ScriptText.Heading(snapshot,i))).ToArray()));
        if(!Current())return;
        Picker Menu(string[] choices,int index)=>new Picker{ItemsSource=choices,SelectedIndex=index,MinimumHeightRequest=48}.Paint(Picker.TextColorProperty,Ink);
        var format=Menu(["Editable CGS","Word","Markdown","Final Draft (.fdx)","Fountain","CSV de conteo","CSV de líneas"],sample?6:1);
        var scope=Menu(["Guion completo","Escena activa","Escenas elegidas"],0);
        var mode=Menu(["Todo","Solo líneas de personajes"],sample?1:0);
        var scenes=new HashSet<int>();
        var people=new HashSet<string>();
        if(sample)people.UnionWith(["visual-a","visual-b"]);
        var options=new ExtractOptions();
        var total=Text("",15,Accent,true);
        var warnings=Text("",14);
        int generation=0;
        ScriptProject? ready=null;
        Action? refresh=null;
        var controls=Stack();
        var submit=Button("Compartir copia",ShareCopy,true);
        var sceneList=SelectionList(headings,scenes,()=>refresh?.Invoke());
        var peopleList=SelectionList(speakers,people,()=>refresh?.Invoke());
        var lines=Stack(peopleList,
            OptionRow("Incluir acciones",false,v=>{options=options with{Actions=v};refresh?.Invoke();}),
            OptionRow("Línea anterior como pie",false,v=>{options=options with{PreviousCue=v};refresh?.Invoke();}));
        var filters=Stack(Text("Contenido",16,Ink,true),scope,sceneList,mode,lines,
            OptionRow("Encabezados",true,v=>{options=options with{Headings=v};refresh?.Invoke();}),
            OptionRow("Acotaciones",true,v=>{options=options with{Parentheticals=v};refresh?.Invoke();}));
        var whole=Text("El editable CGS incluye siempre el guion completo.");
        controls.Add(format);controls.Add(whole);controls.Add(filters);
        var body=Stack(Text("Formato",16,Ink,true),controls,warnings);
        body.Padding=16;page.Body=Scroll(body);
        var footer=Stack(total,submit);footer.Padding=12;page.Footer=footer;
        refresh=Refresh;
        void Refresh()
        {
            var token=++generation;
            int kind=format.SelectedIndex;
            whole.IsVisible=kind==0;filters.IsVisible=kind!=0;
            sceneList.IsVisible=scope.SelectedIndex==2;
            lines.IsVisible=mode.SelectedIndex==1;
            var selection=kind==0?new ExtractOptions():options with{
                Scenes=scope.SelectedIndex switch{1=>new HashSet<int>{active},2=>new HashSet<int>(scenes),_=>null},
                CharacterIds=lines.IsVisible?new HashSet<string>(people):null,
                Headings=options.Headings||kind==6};
            ready=null;submit.IsEnabled=false;warnings.Text="";total.Text="Calculando…";
            _=Run(async()=>{
                await Task.Delay(120);
                if(token!=generation||!Current())return;
                var result=await Task.Run(()=>{
                    var n=ScriptExtract.CountSpeeches(snapshot,selection);
                    if(selection.Scenes?.Count==0||n==0&&(selection.CharacterIds!=null||kind>=5))
                        return (n,copy:(ScriptProject?)null,warning:"");
                    var copy=kind==0?snapshot:ScriptExtract.Apply(snapshot,cast,selection);
                    var warning=kind is 3 or 4?string.Join("\n",ScreenplayExport.Losses(copy)):"";
                    return (n,copy:(ScriptProject?)copy,warning);
                });
                if(token!=generation||!Current())return;
                ready=result.copy;
                total.Text=$"{result.n} {(result.n==1?"parlamento":"parlamentos")} · {ready?.Scenes.Count??0} {(ready?.Scenes.Count==1?"escena":"escenas")}";
                warnings.Text=result.warning;
                submit.IsEnabled=ready?.Scenes.Any(s=>s.Blocks.Count>0||!string.IsNullOrWhiteSpace(s.Heading))==true;
            });
        }
        async Task ShareCopy()
        {
            if(ready is not {} copy||!Current())return;
            if(!string.IsNullOrEmpty(warnings.Text)&&!await Confirm("Cambios al exportar",warnings.Text,"Compartir","Cancelar"))return;
            if(!Current()||!ReferenceEquals(copy,ready))return;
            controls.IsEnabled=false;
            try{await WriteCopy(copy);}
            finally{controls.IsEnabled=true;}
        }
        async Task WriteCopy(ScriptProject copy)
        {
            var kind=format.SelectedIndex;
            var token=generation;
            var (extension,mime)=kind switch{
                0=>(".cgs.json","application/json"),1=>(".docx","application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
                2=>(".md","text/markdown"),3=>(".fdx","application/xml"),4=>(".fountain","text/plain"),_=>(".csv","text/csv")};
            var folder=Path.Combine(FileSystem.CacheDirectory,"Export",Guid.NewGuid().ToString("N"));
            var prefix=kind switch{0=>"Editable",5=>"Conteo",6=>"Líneas",_=>"Copia"};
            if(kind!=0&&scope.SelectedIndex==1)prefix+="-Escena-"+(active+1);
            if(kind!=0&&mode.SelectedIndex==1)prefix+="-Selección";
            var name=ProductionCsv.FileName(prefix,snapshot.Title);
            var path=Path.Combine(folder,name[..^4]+extension);
            await Task.Run(()=>{
                Directory.CreateDirectory(folder);
                switch(kind)
                {
                    case 0:File.WriteAllText(path,ProjectCodec.Encode(copy));break;
                    case 1:DocxWriter.Docx(copy,cast,path);break;
                    case 2:File.WriteAllText(path,MarkdownExport.Write(copy,cast));break;
                    case 3:File.WriteAllText(path,ScreenplayExport.Fdx(copy,cast));break;
                    case 4:File.WriteAllText(path,ScreenplayExport.Fountain(copy,cast));break;
                    case 5:File.WriteAllBytes(path,StatisticsCsv.Write(copy,cast));break;
                    case 6:File.WriteAllBytes(path,ScriptExtract.LinesCsv(copy,cast));break;
                }
            });
            if(token!=generation||!Current()){File.Delete(path);return;}
            await Share.RequestAsync(new ShareFileRequest{Title="Exportar "+snapshot.Title,File=new ShareFile(path,mime)});
        }
        foreach(var menu in new[]{format,scope,mode})menu.SelectedIndexChanged+=(_,_)=>Refresh();
        Refresh();
    }
}
