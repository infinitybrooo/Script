
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
using CheatGuys.Script.Core;


namespace CheatGuys.Script;

internal sealed record NumberingDocument(string Document_id,string Hash,string Title,int Season,string? Episode,string? Category);

internal sealed partial class StudioAccount
{
    internal Task<List<NumberingDocument>> NumberingDocuments(Guid project,CancellationToken token) =>
        Request<List<NumberingDocument>>(HttpMethod.Get,$"v1/projects/{project}/documents",null,token);

    internal Task<JsonElement> EpisodeNumbering(Guid project,string action,object body,CancellationToken token) =>
        Request<JsonElement>(HttpMethod.Post,$"v1/projects/{project}/episode-numbering/{action}",body,token);
}

public partial class MainWindow
{
    internal bool CanReorganizeEpisodes(StudioProject project) =>
        _profile?.Role=="administrator" && !string.IsNullOrWhiteSpace(project.DriveFolderId);

    internal async void ReorganizeEpisodes(StudioProject project,int season,Action refresh)
    {
        var window=new EpisodeNumberWindow(this,NativeAccount,project.ProjectId,season);
        window.ShowDialog();
        if(window.CreateProvisional)
        {
            if(!RequireStudioProject(project.ProjectId))return;
            var suggestion=new ScriptProject {Season=season,Episode=window.SuggestedProvisional,Identity=new(){Season=season,Category=ScriptCategory.Episode,Episode=window.SuggestedProvisional}};
            var metadata=new LibraryMetadataWindow(project.Name,suggestion){Owner=this};
            if(metadata.ShowDialog()==true)try
            {
                if(metadata.Season!=season||metadata.Category!=ScriptCategory.Episode||!System.Text.RegularExpressions.Regex.IsMatch(metadata.Episode,@"^\d+[A-Za-z]+$"))
                    throw new InvalidDataException("Usa una numeración provisional como 06A dentro de esta temporada.");
                if(Catalog.Project(project.ProjectId).Documents.Any(d=>d.Season==season&&d.Category==ScriptCategory.Episode&&d.Episode.Equals(metadata.Episode,StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidDataException("Ese número provisional ya existe.");
                var path=Catalog.CreateDocument(project.ProjectId,metadata.DocumentTitle,metadata.Category,season,metadata.Episode.ToUpperInvariant());
                OpenProject(path);
            }
            catch(IOException ex){Error("No se pudo crear el episodio provisional.",ex);}
            return;
        }
        if(!window.CatalogChanged)return;
        await ReconcileApiProduction();
        refresh();
    }
}

internal sealed class EpisodeNumberWindow : Window
{
    sealed class Chapter
    {
        public string Id {get;init;}="";
        public string Title {get;init;}="";
        public string Category {get;init;}="";
        public string Before {get;init;}="";
        public string After {get;set;}="";
        public string Hash {get;init;}="";
    }
    readonly StudioAccount account;
    readonly Guid project;
    readonly int season;
    readonly DataGrid grid=new(){AutoGenerateColumns=false,CanUserAddRows=false,CanUserDeleteRows=false,MinHeight=170};
    readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
    readonly TextBox review=new(){IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MinHeight=120,MaxHeight=240};
    readonly ComboBox operations=new(){MinWidth=380,Margin=new Thickness(0,8,12,8)};
    readonly CheckBox extras=new(){Content="Mover minisodios EXTRA vinculados",IsChecked=true,Margin=new Thickness(0,4,12,4)};
    readonly CheckBox scenes=new(){Content="Actualizar números de escena",IsChecked=true,Margin=new Thickness(0,4,12,4)};
    readonly TextBox start=new(){Width=64,MinHeight=44,Text="7",Margin=new Thickness(4)};
    readonly TextBox end=new(){Width=64,MinHeight=44,Text="23",Margin=new Thickness(4)};
    readonly TextBox delta=new(){Width=64,MinHeight=44,Text="1",Margin=new Thickness(4)};
    readonly CancellationTokenSource cancellation=new();
    List<Chapter> chapters=[];
    Guid? previewId,requestId,applyId;
    string? receipt;
    int? nextCursor;
    bool busy;
    public bool CatalogChanged {get;private set;}
    public bool CreateProvisional {get;private set;}
    public string SuggestedProvisional {get;private set;}="";

    internal EpisodeNumberWindow(Window owner,StudioAccount studio,Guid projectId,int seasonNumber)
    {
        Owner=owner;account=studio;project=projectId;season=seasonNumber;
        Title="Reorganizar y renumerar episodios";Width=1060;Height=800;MinWidth=760;MinHeight=600;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var root=new DockPanel{Margin=new Thickness(24)};var scroll=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};Content=scroll;
        var header=new StackPanel();
        ExteriorUi.Label(header,Title,24);
        ExteriorUi.Label(header,$"Temporada {season} · Edita los destinos o desplaza un intervalo para abrir espacio.",13,true);
        DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
        var footer=new StackPanel();
        DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var range=new WrapPanel{Margin=new Thickness(0,8,0,4)};
        // Each number field is tied to its caption so assistive technology reads «Desde», «hasta» and «posiciones».
        TextBlock Caption(string text,TextBox field){var label=new TextBlock{Text=text,VerticalAlignment=VerticalAlignment.Center};AutomationProperties.SetLabeledBy(field,label);AutomationProperties.SetName(field,text);return label;}
        range.Children.Add(Caption("Desde",start));range.Children.Add(start);
        range.Children.Add(Caption("hasta",end));range.Children.Add(end);
        range.Children.Add(Caption("posiciones",delta));range.Children.Add(delta);
        AutomationProperties.SetName(operations,"Operación del historial");AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
        range.Children.Add(ExteriorUi.Button("Desplazar intervalo",Symbol.ArrowRight24,Shift));
        range.Children.Add(ExteriorUi.Button("Crear provisional",Symbol.Add24,()=>{
            if(busy)return;
            var selected=grid.SelectedItem as Chapter;
            SuggestedProvisional=selected!=null&&int.TryParse(selected.Before,out _)?selected.Before+"A":"";
            CreateProvisional=true;Close();
        }));
        range.Children.Add(ExteriorUi.Button("Subir",Symbol.ArrowUp24,()=>Move(-1)));
        range.Children.Add(ExteriorUi.Button("Bajar",Symbol.ArrowDown24,()=>Move(1)));
        range.Children.Add(extras);range.Children.Add(scenes);footer.Children.Add(range);
        var reviewButtons=new WrapPanel();footer.Children.Add(reviewButtons);
        Add(reviewButtons,"Vista previa",Symbol.Document24,Preview);
        Add(reviewButtons,"Siguiente página",Symbol.ArrowRight24,ReviewPage);
        Add(reviewButtons,"Aplicar plan revisado",Symbol.Checkmark24,Apply,true);
        footer.Children.Add(status);footer.Children.Add(review);
        var recovery=new WrapPanel();footer.Children.Add(recovery);
        recovery.Children.Add(operations);
        Add(recovery,"Actualizar historial",Symbol.History24,History);
        Add(recovery,"Reanudar",Symbol.ArrowRight24,()=>Resume());
        Add(recovery,"Cancelar pendiente",Symbol.Dismiss24,Cancel);
        Add(recovery,"Preparar reversión",Symbol.History24,Restore);
        grid.Columns.Add(Column("Actual","Before",100,true));grid.Columns.Add(Column("Destino","After",100,false));
        grid.Columns.Add(Column("Tipo","Category",120,true));grid.Columns.Add(Column("Guion","Title",new DataGridLength(1,DataGridLengthUnitType.Star),true));
        root.Children.Add(grid);
        // The table keeps its minimum height: in short windows or with a long preview the whole page scrolls instead.
        void Fit()=>root.Height=Math.Max(Math.Max(0,scroll.ActualHeight-root.Margin.Top-root.Margin.Bottom),header.ActualHeight+footer.ActualHeight+grid.MinHeight);
        scroll.SizeChanged+=(_,_)=>Fit();header.SizeChanged+=(_,_)=>Fit();footer.SizeChanged+=(_,_)=>Fit();
        Loaded+=async (_,_)=>await Run(async()=>{await Load();await History();});
        Closed+=(_,_)=>cancellation.Cancel();
    }
    static DataGridTextColumn Column(string label,string property,DataGridLength width,bool readOnly)=>
        new(){Header=label,Binding=new Binding(property){Mode=readOnly?BindingMode.OneWay:BindingMode.TwoWay},Width=width,IsReadOnly=readOnly};
    void Add(Panel panel,string label,Symbol symbol,Func<Task> action,bool primary=false) =>
        panel.Children.Add(ExteriorUi.Button(label,symbol,async()=>await Run(action),primary));
    async Task Run(Func<Task> action)
    {
        if(busy)return;
        busy=true;
        try{await action();}
        catch(OperationCanceledException)when(cancellation.IsCancellationRequested){}
        catch(Exception ex)when(ex is IOException or HttpRequestException or JsonException or OperationCanceledException)
        {
            status.Text=(requestId.HasValue?$"Operación {requestId} · consulta el historial para recuperar el estado. ":"")+ex.Message;
        }
        finally{busy=false;}
    }
    Task<JsonElement> Send(string action,object body)=>account.EpisodeNumbering(project,action,body,cancellation.Token);
    async Task Load()
    {
        // Use the same authenticated endpoint and session as the rest of the desktop administration.
        var rows=await account.NumberingDocuments(project,cancellation.Token);
        chapters=rows.Where(r=>r.Season==season&&!string.IsNullOrWhiteSpace(r.Episode))
            .OrderBy(r=>EpisodeOrder.Key(r.Episode!),StringComparer.OrdinalIgnoreCase)
            .Select(r=>new Chapter{Id=r.Document_id,Title=r.Title,Category=r.Category??"",Before=r.Episode!,After=r.Episode!,Hash=r.Hash}).ToList();
        grid.ItemsSource=chapters;
    }
    void Move(int direction)
    {
        if(busy||grid.SelectedItem is not Chapter selected||selected.Category!="Episode")return;
        grid.CommitEdit(DataGridEditingUnit.Cell,true);grid.CommitEdit(DataGridEditingUnit.Row,true);
        var ordered=chapters.Where(c=>c.Category=="Episode").OrderBy(c=>EpisodeOrder.Key(c.After),StringComparer.OrdinalIgnoreCase).ToList();
        var target=ordered.IndexOf(selected)+direction;
        if(target<0||target>=ordered.Count)return;
        (selected.After,ordered[target].After)=(ordered[target].After,selected.After);
        var sorted=chapters.OrderBy(c=>EpisodeOrder.Key(c.After),StringComparer.OrdinalIgnoreCase).ToList();
        chapters=sorted;grid.ItemsSource=sorted;grid.SelectedItem=selected;grid.ScrollIntoView(selected);
    }
    void Shift()
    {
        if(busy)return;
        grid.CommitEdit(DataGridEditingUnit.Row,true);
        if(!int.TryParse(start.Text,out var a)||!int.TryParse(end.Text,out var b)||!int.TryParse(delta.Text,out var d)
            ||a<1||b<a||b>9999||d==0||d<-9998||d>9998||a+d<1||b+d>9999)
        {status.Text="Revisa el inicio, el final y la cantidad a desplazar.";return;}
        foreach(var c in chapters.Where(c=>c.Category=="Episode"))
        {
            var part=System.Text.RegularExpressions.Regex.Match(c.Before,@"^(\d+)([A-Za-z]?)$");
            if(part.Success&&int.TryParse(part.Groups[1].Value,out var n)&&n>=a&&n<=b)
                c.After=(n+d).ToString(CultureInfo.InvariantCulture).PadLeft(part.Groups[1].Length,'0')+part.Groups[2].Value;
        }
        grid.Items.Refresh();
        status.Text="Intervalo preparado. Para insertar un provisional, asigna su destino en la tabla y solicita la vista previa.";
    }
    async Task Preview()
    {
        grid.CommitEdit(DataGridEditingUnit.Cell,true);grid.CommitEdit(DataGridEditingUnit.Row,true);
        var mappings=chapters.Where(c=>c.Before!=c.After.Trim()).Select(c=>new {documentId=c.Id,expectedEpisode=c.Before,newEpisode=c.After.Trim(),expectedHash=c.Hash}).ToArray();
        await ShowPreview(await Send("preview_episode_renumber",new {season,mappings,updateExtras=extras.IsChecked,updateSceneNumbers=scenes.IsChecked}));
    }
    async Task ShowPreview(JsonElement result)
    {
        previewId=result.GetProperty("previewId").GetGuid();receipt=null;applyId=null;
        nextCursor=NextCursor(result);
        var lines=result.GetProperty("mappings").EnumerateArray().Select(row=>$"{row.GetProperty("from")} → {row.GetProperty("to")}   {row.GetProperty("title")}");
        review.Text=string.Join("\n",lines.Concat(Diagnostics(result,"warnings")).Concat(Diagnostics(result,"errors")));
        status.Text=nextCursor.HasValue?"Revisa las escenas y los destinos. Avanza hasta obtener el comprobante de revisión.":"Revisa las colisiones o diagnósticos y genera otra vista previa.";
        if(nextCursor.HasValue)await ReviewPage();
    }
    static int? NextCursor(JsonElement result)=>result.TryGetProperty("nextCursor",out var cursor)&&cursor.ValueKind==JsonValueKind.Number?cursor.GetInt32():null;
    static IEnumerable<string> Diagnostics(JsonElement result,string name)=>
        result.TryGetProperty(name,out var array)&&array.ValueKind==JsonValueKind.Array
            ?array.EnumerateArray().Select(x=>x.TryGetProperty("code",out var code)?code.ToString():x.ToString()).ToArray():[];
    async Task ReviewPage()
    {
        if(previewId is null||nextCursor is null)return;
        var page=await Send("preview_episode_renumber",new {previewId,cursor=nextCursor});
        var doc=page.GetProperty("document");
        var drive=page.GetProperty("drive");
        var list=page.GetProperty("sceneChanges").EnumerateArray().Select(s=>$"  {s.GetProperty("before")} → {s.GetProperty("after")}");
        review.AppendText($"\n\n{doc.GetProperty("title")} · {doc.GetProperty("sceneCount")} escenas\n{drive.GetProperty("editable")}\n{drive.GetProperty("word")}\n"+string.Join("\n",list));
        if(page.TryGetProperty("retainedSpecialNumbers",out var retained))
            foreach(var entry in retained.EnumerateArray())review.AppendText("\n  Numeración especial conservada · "+entry.GetProperty("number"));
        review.ScrollToEnd();
        nextCursor=NextCursor(page);
        if(!nextCursor.HasValue)
        {
            receipt=page.GetProperty("reviewReceipt").GetString();
            status.Text="Vista previa completa. Puedes aplicar el plan revisado.";
        }
    }
    async Task Apply()
    {
        if(!previewId.HasValue||receipt==null){status.Text="Completa la vista previa antes de aplicar.";return;}
        if(StudioDialog.Show(this,"¿Aplicar la correspondencia de la vista previa revisada?","Renumerar episodios",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        requestId=applyId??=Guid.NewGuid();
        var r=await Send("apply_episode_renumber",new {previewId,reviewReceipt=receipt,requestId});
        receipt=null;
        DisplayStatus(r);
        await Resume(requestId);
    }
    Guid? SelectedRequest()=>operations.SelectedValue is Guid id?id:requestId;
    async Task History()
    {
        var selected=SelectedRequest();
        var r=await Send("episode_renumber_status",new {season});
        var rows=r.GetProperty("operations").EnumerateArray().Select(o=>
            new KeyValuePair<Guid,string>(o.GetProperty("requestId").GetGuid(),
            $"{o.GetProperty("state")} · {DateTimeOffset.FromUnixTimeMilliseconds(o.GetProperty("createdAt").GetInt64()).LocalDateTime:g} · {o.GetProperty("actor")}")).ToList();
        operations.ItemsSource=rows;operations.DisplayMemberPath="Value";operations.SelectedValuePath="Key";
        if(selected.HasValue)operations.SelectedValue=selected.Value;
        else if(rows.Count>0)operations.SelectedIndex=0;
    }
    async Task Resume(Guid? id=null)
    {
        requestId=id??SelectedRequest();
        if(requestId==null){status.Text="Selecciona una operación en el historial.";return;}
        var r=await Send("episode_renumber_status",new {requestId});
        while(r.GetProperty("canResume").GetBoolean())
        {
            if(r.TryGetProperty("retryAt",out var retry)&&retry.ValueKind==JsonValueKind.Number&&retry.GetInt64()>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())break;
            r=await Send("resume_episode_renumber",new {requestId});
            DisplayStatus(r);
            if(Diagnostics(r,"errors").Any())break;
        }
        DisplayStatus(r);await History();
        if(r.GetProperty("state").GetString()=="complete")await Load();
    }
    async Task Cancel()
    {
        requestId=SelectedRequest();if(requestId==null)return;
        if(StudioDialog.Show(this,"¿Cancelar esta operación pendiente y liberar las salas?","Cancelar renumeración",MessageBoxButton.YesNo,destructive:true)!=MessageBoxResult.Yes)return;
        DisplayStatus(await Send("cancel_episode_renumber",new {requestId}));
        await Resume(requestId);
    }
    async Task Restore()
    {
        var id=SelectedRequest();if(id==null)return;
        await ShowPreview(await Send("restore_episode_renumber",new {requestId=id}));
    }
    void DisplayStatus(JsonElement r)
    {
        CatalogChanged|=r.GetProperty("changesRegistered").GetBoolean();
        var state=r.GetProperty("state").GetString() switch{
            "staging"=>"Preparando archivos verificados", "committed"=>"Catálogo actualizado · cerrando historial",
            "complete"=>"Confirmado en Drive", "canceling"=>"Liberando salas", "canceled"=>"Cancelado", _=>"En curso"
        };
        status.Text=$"{state} · {r.GetProperty("staged")} preparados · {r.GetProperty("processed")} procesados · {r.GetProperty("pending")} pendientes · {r.GetProperty("requestId")}"+
            string.Concat(Diagnostics(r,"errors").Select(e=>"\n"+e));
    }
}
