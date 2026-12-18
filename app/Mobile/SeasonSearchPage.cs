using CheatGuys.Script.Core;
using InfinityScript.Client;

namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
    // Season-wide text search and character continuity, served by the studio (same rules as the MCP tools).
    async Task SeasonSearch(InfinityScript.Client.StudioProject project)
    {
        var session=api.Session;if(session==null)return;
        var id=Guid.Parse(project.Id);var owner=session.User.Sub;
        bool Current()=>ReferenceEquals(api.Session,session);
        var rows=ProductionDocuments(owner).Read(id)?.Documents??[];
        var seasons=rows.Select(r=>r.Season).Where(s=>s>0).Distinct().Order().ToList();
        var cast=new List<Character>();
        try{cast=ProductionCast(owner).Project(id).Characters.OrderBy(c=>c.FullName.Length>0?c.FullName:c.Name).ToList();}catch(InvalidDataException){}
        var page=OutsidePage("Buscar en la temporada");
        var body=new VerticalStackLayout{Spacing=12,Padding=18};page.Body=Scroll(body);
        Picker Choice(string title,IList<string> items,int index)=>new(){Title=title,ItemsSource=items.ToList(),SelectedIndex=index,TextColor=OutsideInk,BackgroundColor=OutsideSurface,FontSize=15};
        var mode=Choice("Modo",["Buscar texto","Continuidad del personaje","Estadísticas de temporada"],0);
        var season=Choice("Temporada",seasons.Select(s=>"Temporada "+s).ToList(),seasons.Count-1);
        var people=new List<string>{"Todos los personajes"};people.AddRange(cast.Select(c=>c.FullName.Length>0?c.FullName:c.Name));
        var character=Choice("Personaje",people,0);
        var text=new Entry{Placeholder="Texto literal",MaxLength=200,TextColor=OutsideInk,PlaceholderColor=OutsideMuted,BackgroundColor=OutsideSurface};
        var through=new Entry{Placeholder="Hasta el episodio (número)",MaxLength=4,Keyboard=Keyboard.Numeric,TextColor=OutsideInk,PlaceholderColor=OutsideMuted,BackgroundColor=OutsideSurface};
        var status=OutsideText("",14,true);var results=new VerticalStackLayout{Spacing=12};
        body.Add(OutsideText(project.Name,22,false,true));body.Add(mode);body.Add(season);body.Add(character);body.Add(text);body.Add(through);
        CancellationTokenSource? pending=null;
        var gap=new Entry{Placeholder="Ausencia mínima en episodios",Text="2",Keyboard=Keyboard.Numeric,TextColor=OutsideInk};
        var gapLabel=OutsideText("Ausencia mínima en episodios",13,true);
        body.Add(gapLabel);body.Add(gap);

        int generation=0;
        page.Disappearing+=(_,_)=>{generation++;pending?.Cancel();};
        void Reset(){generation++;pending?.Cancel();results.Clear();status.Text="";}
        season.SelectedIndexChanged+=(_,_)=>Reset();character.SelectedIndexChanged+=(_,_)=>Reset();
        gap.TextChanged+=(_,_)=>Reset();text.TextChanged+=(_,_)=>Reset();through.TextChanged+=(_,_)=>Reset();
        void Mode(){Reset();gapLabel.IsVisible=gap.IsVisible=mode.SelectedIndex==2;character.IsVisible=!gap.IsVisible;text.IsVisible=mode.SelectedIndex==0;through.IsVisible=mode.SelectedIndex==1;}
        mode.SelectedIndexChanged+=(_,_)=>Mode();Mode();
        SeasonQuery? query=null;
        async Task Page(SeasonCursor? cursor){
            if(!Current())throw new IOException("La cuenta cambió. Vuelve a abrir la búsqueda.");
            var request=++generation;
            var found=await api.SeasonSearch(id,query!,cursor);
            if(!Current()||generation!=request)return;
            if(cursor==null)results.Clear();
            if(results.Count>0&&results[^1] is Button{AutomationId:"more"} more)results.Remove(more);
            foreach(var skipped in found.Skipped){
                var title=rows.FirstOrDefault(r=>r.Document_id==skipped.DocumentId.ToString())?.Title??"Guion sin título";
                results.Add(OutsideText($"Omitido · {title} · {skipped.Describe()}",13,true));
            }
            foreach(var hit in found.Hits){
                var card=new VerticalStackLayout{Spacing=8};
                card.Add(OutsideText(hit.Caption,13,true));card.Add(OutsideText(hit.Line,15));
                card.Add(OutsideButton("Abrir aquí",async()=>{
                    var row=rows.FirstOrDefault(r=>r.Document_id==hit.DocumentId.ToString())??throw new IOException("Actualiza la producción para abrir este guion.");
                    if(!await OpenStudioDocument(row)||workspace.Document?.Id!=hit.DocumentId)return;
                    if(Guid.TryParse(hit.SceneId,out var sceneId)&&Doc.Scenes.FindIndex(s=>s.Id==sceneId) is var index and >=0){
                        sceneIndex=index;selected=Guid.TryParse(hit.BlockId,out var blockId)&&Doc.Scenes[index].Blocks.Any(b=>b.Id==blockId)?blockId:Doc.Scenes[index].Blocks.FirstOrDefault()?.Id;
                        reading=false;RenderEditor();
                    }
                    await Navigation.PopToRootAsync();
                }));
                results.Add(OutsideCard(card));
            }
            status.Text=results.Count==0&&found.Next==null?"Sin resultados.":"";
            if(found.Next is {} next){var nextButton=OutsideButton("Más resultados",()=>Page(next));nextButton.AutomationId="more";results.Add(nextButton);}
        }
        body.Add(OutsideButton("Buscar",async()=>{
            if(season.SelectedIndex<0)throw new IOException("Esta producción no tiene temporadas numeradas.");
            var number=seasons[season.SelectedIndex];var characterId=character.SelectedIndex>0?cast[character.SelectedIndex-1].Id:null;
            if(!Current())return;
            if(mode.SelectedIndex==2){
                if(!int.TryParse(gap.Text,out var minimum)||minimum<1){status.Text="Indica la ausencia mínima en episodios.";return;}
                pending?.Cancel();
                using var operation=pending=new CancellationTokenSource();
                results.Clear();
                status.Text="Leyendo episodios…";
                try{
                    var report=await UsagePages.ReadAll((cursor,ct)=>api.Usage(id,number,cursor,ct),operation.Token,minimum);
                    if(!operation.IsCancellationRequested&&Current()){
                        status.Text="";
                        var sections=UsagePages.Sections(report,key=>rows.FirstOrDefault(r=>r.Document_id==key.ToString())?.Title);
                        int offset=0;
                        void ShowBatch(){
                            if(!Current())return;
                            if(offset>0)results.RemoveAt(results.Count-1);
                            foreach(var section in sections.Skip(offset).Take(50))results.Add(OutsideText(section,15));
                            offset+=50;
                            if(offset<sections.Count)results.Add(OutsideButton("Más estadísticas",()=>{ShowBatch();return Task.CompletedTask;}));
                        }
                        ShowBatch();
                    }
                }catch(OperationCanceledException){if(Current()&&!operation.IsCancellationRequested)status.Text="Consulta interrumpida.";}
                catch(Exception ex){if(Current()&&!operation.IsCancellationRequested)status.Text=ex is IOException?ex.Message:"No se pudo leer la temporada."; }
                finally{if(pending==operation)pending=null;}
                return;
            }
            try{
                if(mode.SelectedIndex==0)query=SeasonQuery.Search(text.Text??"",number,characterId);
                else{
                    if(!int.TryParse(through.Text,out var episode)||episode<1)throw new ArgumentException("Indica hasta qué episodio revisar.");
                    query=SeasonQuery.Continuity(characterId??"",number,episode);
                }
            }catch(ArgumentException ex){throw new IOException(ex.Message);}
            await Page(null);
        },primary:true));
        body.Add(status);body.Add(results);
        await Navigation.PushAsync(page);
    }
}
