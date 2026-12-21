using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using Character=CheatGuys.Script.Core.Character;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    Label OutsideAccountText(string text,double size=16,Color? color=null,bool bold=false){var label=OutsideText(text,size,color==Muted,bold);if(color!=null&&color!=Muted)label.TextColor=color;return label;}
    Button OutsideAccountButton(string label,Func<Task> action,bool primary=false)=>OutsideButton(label,action,null,primary);
    // These helpers are used only by exterior views; do not replace editor helpers.
    static readonly Color OutsideInk=Color.FromArgb(StudioVisualTokens.Ink),OutsideMuted=Color.FromArgb(StudioVisualTokens.Muted),OutsideAccent=Color.FromArgb(StudioVisualTokens.Accent),OutsideSurface=Color.FromArgb(StudioVisualTokens.Surface),OutsideLine=Color.FromArgb(StudioVisualTokens.Line);
    Label OutsideText(string text,double size=15,bool muted=false,bool strong=false)=>new(){Text=text,FontSize=size,TextColor=muted?OutsideMuted:OutsideInk,FontFamily=size>=26?"InstrumentSansBold":strong?"InstrumentSansSemiBold":"InstrumentSans",LineBreakMode=LineBreakMode.WordWrap};
    Button OutsideButton(string label,Func<Task> run,string? icon=null,bool primary=false,bool managedState=false)
    {
        var button=new Button{Text=label,FontFamily="InstrumentSansSemiBold",FontSize=15,TextColor=primary?Color.FromArgb(StudioVisualTokens.OnAccent):OutsideInk,BackgroundColor=primary?OutsideAccent:Color.FromArgb(StudioVisualTokens.Raised),BorderColor=primary?OutsideAccent:Color.FromArgb("#4A4753"),BorderWidth=1,CornerRadius=8,MinimumHeightRequest=48,Padding=new Thickness(14,11)};
        VisualStateManager.GetVisualStateGroups(button).Add(new VisualStateGroup{Name="CommonStates",States={new VisualState{Name="Normal",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=1d}}},new VisualState{Name="Disabled",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=.45d}}},new VisualState{Name="Pressed",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=.75d}}}}});
        if(icon!=null)button.ImageSource=icon+".png";button.Clicked+=async(_,_)=>{if(!button.IsEnabled)return;button.IsEnabled=false;try{await Run(run);}finally{if(!managedState)button.IsEnabled=true;}};return button;
    }
    Border OutsideCard(View content)=>new(){Content=content,Padding=22,BackgroundColor=OutsideSurface,Stroke=OutsideLine,StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=10}};
    ExteriorSheet OutsidePage(string title)=>new(title);
    record OutsideRow(string Title,string Meta,string Number,Func<Task> Open,string Group="",string? ReferenceImage=null,string? Stage=null){public string Caption=>string.IsNullOrEmpty(Stage)?Meta:Meta+" · "+Stage;}
    sealed class OutsideGroup(string name,IEnumerable<OutsideRow> rows):List<OutsideRow>(rows){public string Name=>name;}
    static string OutsideInitials(string name){var words=name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Where(w=>char.IsLetter(w[0])).ToList();return words.Count==0?"?":words[0][0]+(words.Count>1?words[^1][0].ToString():"");}
    CollectionView OutsideRows(IEnumerable<OutsideRow> rows)
    {
        var list=new CollectionView{ItemsSource=rows.ToList(),SelectionMode=SelectionMode.Single,ItemSizingStrategy=ItemSizingStrategy.MeasureAllItems,EmptyView=OutsideText("No hay elementos que coincidan.",15,true),BackgroundColor=Colors.Transparent};
        list.ItemTemplate=new DataTemplate(()=>{var grid=new Grid{ColumnDefinitions={new(new GridLength(44)),new(GridLength.Star),new(new GridLength(20))},ColumnSpacing=14,Padding=new Thickness(10,17),MinimumHeightRequest=82};
            var number=OutsideText("",16,false,true);number.TextColor=OutsideAccent;number.VerticalOptions=LayoutOptions.Center;number.SetBinding(Label.TextProperty,nameof(OutsideRow.Number));var avatar=new Grid{VerticalOptions=LayoutOptions.Center};avatar.Add(number);var portrait=new Image{WidthRequest=36,HeightRequest=36,Aspect=Aspect.AspectFill,IsVisible=false};avatar.Add(new Border{Content=portrait,StrokeThickness=0,Padding=0,StrokeShape=new RoundRectangle{CornerRadius=8}});grid.Add(avatar);grid.BindingContextChanged+=(_,_)=>{portrait.IsVisible=false;number.IsVisible=true;portrait.Source=null;if(grid.BindingContext is OutsideRow{ReferenceImage: string data}&&data.Length<=3000000)try{var bytes=Convert.FromBase64String(data);portrait.Source=ImageSource.FromStream(()=>new MemoryStream(bytes));portrait.IsVisible=true;number.IsVisible=false;}catch(FormatException){}};
            var text=new VerticalStackLayout{Spacing=5,VerticalOptions=LayoutOptions.Center};var title=OutsideText("",16,false,true);title.SetBinding(Label.TextProperty,nameof(OutsideRow.Title));var meta=OutsideText("",12,true);meta.SetBinding(Label.TextProperty,nameof(OutsideRow.Caption));text.Add(title);text.Add(meta);grid.Add(text,1);grid.Add(new Image{Source="chevron_right.png",WidthRequest=18,HeightRequest=18,VerticalOptions=LayoutOptions.Center},2);
            var row=new Border{Content=grid,Stroke=OutsideLine,StrokeThickness=0,Padding=0};return new VerticalStackLayout{Spacing=0,Children={row,new BoxView{Color=OutsideLine,HeightRequest=1}}};});
        list.SelectionChanged+=async(_,e)=>{if(e.CurrentSelection.FirstOrDefault() is not OutsideRow row)return;list.SelectedItem=null;await Run(row.Open);};return list;
    }
    View OutsideActionRow(string title,string subtitle,string icon,Func<Task> run,string? cover=null)
    {
        var row=new Grid{ColumnDefinitions={new(new GridLength(44)),new(GridLength.Star),new(new GridLength(20))},ColumnSpacing=14,Padding=new Thickness(16,18)};
        row.Add(new Border{BackgroundColor=Color.FromArgb(StudioVisualTokens.Selected),Stroke=Color.FromArgb("#5A4C72"),StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=13},WidthRequest=44,HeightRequest=48,Content=new Image{Source=icon+".png",WidthRequest=23,HeightRequest=23}});
        if(cover!=null)try{var bytes=Convert.FromBase64String(cover);if(bytes.Length<=750000){row.Children.RemoveAt(0);row.Add(new Image{Source=ImageSource.FromStream(()=>new MemoryStream(bytes)),WidthRequest=44,HeightRequest=52,Aspect=Aspect.AspectFit});}}catch(FormatException){}
        var labels=new VerticalStackLayout{Spacing=5,VerticalOptions=LayoutOptions.Center};labels.Add(OutsideText(title,16,false,true));labels.Add(OutsideText(subtitle,12,true));row.Add(labels,1);row.Add(new Image{Source="chevron_right.png",WidthRequest=18,HeightRequest=18,VerticalOptions=LayoutOptions.Center},2);
        var hit=new Button{Text="",BackgroundColor=Colors.Transparent,CornerRadius=15};SemanticProperties.SetDescription(hit,title+". "+subtitle);hit.Clicked+=async(_,_)=>{if(!hit.IsEnabled)return;hit.IsEnabled=false;try{await Run(run);}finally{hit.IsEnabled=true;}};AutomationProperties.SetIsInAccessibleTree(row,false);var layer=new Grid();layer.Add(row);layer.Add(hit);return new Border{Content=layer,Stroke=OutsideLine,StrokeThickness=1,BackgroundColor=OutsideSurface,StrokeShape=new RoundRectangle{CornerRadius=15},Margin=new Thickness(0,3)};
    }
    View OutsideHeader()
    {
        var header=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=12,Padding=new Thickness(18,12),BackgroundColor=Color.FromArgb(StudioVisualTokens.Background)};
        header.Add(new Image{Source="infinity_brand.png",WidthRequest=36,HeightRequest=36,Aspect=Aspect.AspectFit});var text=new VerticalStackLayout{Spacing=2,VerticalOptions=LayoutOptions.Center};text.Add(OutsideText("Infinity Script",16,false,true));text.Add(OutsideText(api.HasSession?profile?.DisplayName??"Conectado al estudio":needsLogin?"Sesión finalizada · copia local":"Infinity Brothers Studios",11,true));header.Add(text,1);
        var account=new ImageButton{Source=api.HasSession&&SessionSafety.GooglePicture(profile?.Picture_url)?profile!.Picture_url:"circle_user_round.png",HeightRequest=48,WidthRequest=48,Padding=api.HasSession?6:14,BackgroundColor=Colors.Transparent,CornerRadius=24};SemanticProperties.SetDescription(account,api.HasSession?"Mi cuenta":"Iniciar sesión");account.Clicked+=async(_,_)=>await Run(Account);header.Add(account,2);return header;
    }
    View OutsideNavigation(bool rail=false)
    {
        var nav=new Grid{AutomationId="ibs_navigation",ColumnSpacing=6,Padding=new Thickness(10,6),BackgroundColor=OutsideSurface};if(rail){nav.RowDefinitions.Add(new(GridLength.Auto));nav.RowDefinitions.Add(new(GridLength.Auto));nav.RowDefinitions.Add(new(GridLength.Auto));}else foreach(var n in Enumerable.Range(0,3))nav.ColumnDefinitions.Add(new(GridLength.Star));
        var entries=new[]{("Inicio","house",(Func<Task>)(()=>{Home();return Task.CompletedTask;})),("Estudio","cloud",(Func<Task>)StudioProjects),("Cuenta","circle_user_round",(Func<Task>)Account)};
        for(var i=0;i<entries.Length;i++){var item=entries[i];var b=OutsideButton(item.Item1,item.Item3,item.Item2);b.AutomationId=i switch{0=>"ibs_nav_home",1=>"ibs_nav_studio",_=>"ibs_nav_account"};b.ContentLayout=new Microsoft.Maui.Controls.Button.ButtonContentLayout(Microsoft.Maui.Controls.Button.ButtonContentLayout.ImagePosition.Top,5);b.FontSize=11;SemanticProperties.SetDescription(b,i==1?"Producciones del estudio":item.Item1);b.MinimumHeightRequest=64;b.BorderWidth=0;b.BackgroundColor=i==0?Color.FromArgb(StudioVisualTokens.Selected):Colors.Transparent;nav.Add(b,rail?0:i,rail?i:0);}return nav;
    }
    Label? homeSaveStatus;Guid? homeSaveId;bool homeWide;
    void ExteriorHome()
    {
        homeWide=Width>=600;Add(OutsideHeader(),0);var body=new VerticalStackLayout{Spacing=20,Padding=new Thickness(20,22,20,28)};body.Add(OutsideText("TU ESPACIO CREATIVO",10,true));body.Add(OutsideText("Tu estudio de historias",35,false,true));body.Add(OutsideText("Guiones, personajes y producciones para continuar.",13,true));
        if(needsLogin){var banner=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=10};var message=new VerticalStackLayout{Spacing=4};message.Add(OutsideText("Tu sesión terminó",16,false,true));message.Add(OutsideText("Tus borradores siguen aquí.",12,true));banner.Add(message);banner.Add(OutsideButton("Entrar",Account,null,true),1);body.Add(OutsideCard(banner));}
        homeSaveStatus=null;homeSaveId=null;var documentCount=workspace.DocumentPaths().Length;if(workspace.Documents().FirstOrDefault().Document is {} recent){var content=new VerticalStackLayout{Spacing=5};content.Add(OutsideText("CONTINUAR ESCRIBIENDO",10,true));content.Add(OutsideText(recent.Title,21,false,true));content.Add(OutsideText($"T{recent.Season:00} · Cap. {recent.Episode}",12,true));if(recent.Identity?.ProjectId!=null){homeSaveId=recent.Id;homeSaveStatus=OutsideText(DriveState(recent).Label,12,true);content.Add(homeSaveStatus);}var open=OutsideButton("Continuar escribiendo",async()=>{await Open(recent,true);},null,true);open.AutomationId="ibs_continue";open.Margin=new Thickness(0,10,0,0);content.Add(open);body.Add(OutsideCard(content));}
        var heading=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)}};heading.Add(OutsideText("Producciones",18,false,true));heading.Add(OutsideButton("Ver todas",StudioProjects),1);body.Add(heading);var productions=new VerticalStackLayout{Spacing=6};body.Add(productions);outsideProductionPreview=productions;productions.Add(OutsideText(api.HasSession?"Cargando biblioteca…":"Entra para abrir las producciones del estudio.",13,true));if(api.HasSession)_ = LoadOutsidePreview(productions);
        body.Add(OutsideText("Empieza algo nuevo",17,false,true));var actions=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};actions.Add(OutsideButton("Nuevo guion",NewDocument,"plus"));actions.Add(OutsideButton("Abrir archivo",Import,"download"),1);body.Add(actions);body.Add(OutsideActionRow("En este dispositivo",$"{documentCount} guiones locales y recientes","library",LocalLibrary));
        body.Add(OutsideActionRow("Producción","Etapas, permisos y solicitudes","clapperboard",ProductionPage));
        body.Add(OutsideActionRow("Sincronización","Revisar guiones, fichas y publicaciones en Drive","cloud",ShowDriveQueue));StudioMotion.Attach(body);var scroll=new ScrollView{AutomationId="ibs_home",Content=body};if(homeWide){var layout=new Grid{ColumnDefinitions={new(new GridLength(98)),new(GridLength.Star)}};layout.Add(OutsideNavigation(true));layout.Add(scroll,1);Add(layout,1);}else{Add(scroll,1);Add(OutsideNavigation(),2);}
    }
    VerticalStackLayout? outsideProductionPreview;
    async Task LoadOutsidePreview(VerticalStackLayout host)
    {
        var sub=profile?.Sub;try{var projects=await api.Projects();await SyncCharacterImages(projects);if(route!="home"||!api.HasSession||profile?.Sub!=sub||!ReferenceEquals(host,outsideProductionPreview))return;host.Clear();foreach(var project in projects){if(sub!=null)Preferences.Set("role:"+sub+":"+project.Id,project.Effective_role??"reader");}void Render(){
          if(route!="home"||!api.HasSession||profile?.Sub!=sub||!ReferenceEquals(host,outsideProductionPreview))return;
          host.Clear();
          foreach(var project in projects.Take(3))host.Add(OutsideActionRow(project.Name,
              sub==null?"Catálogo por descargar":CatalogStatus(project,sub),"clapperboard",()=>StudioDocuments(project),project.Cover_image_base64));
          if(projects.Count==0)host.Add(OutsideText("Tu cuenta no tiene producciones asignadas.",13,true));
        }Render();await SyncAssignedProductions(projects,Render);}catch(Exception e)when(e is IOException or HttpRequestException){if(ReferenceEquals(host,outsideProductionPreview)){host.Clear();host.Add(OutsideText("No se pudo consultar el estudio. Puedes abrir tus copias locales o revisar tu cuenta.",13,true));}}
    }
    async Task LocalLibrary()
    {
        var page=OutsidePage("En este dispositivo");page.Body=OutsideText("Cargando archivos del dispositivo…",15,true);await Navigation.PushAsync(page);var docs=await Task.Run(()=>workspace.Documents().ToList());page.Body=OutsideLibrary(docs.Select(item=>new RemoteDocument("",item.Document.Id.ToString(),"",item.Document.Title,item.Document.Season,item.Document.Episode,item.Document.Identity?.Category.ToString())),async row=>{if(await Open(docs.First(d=>d.Document.Id.ToString()==row.Document_id).Document,true))await Navigation.PopToRootAsync();},true);
    }
    readonly Dictionary<string,int> outsideSeasons=[];
    View OutsideLibrary(IEnumerable<RemoteDocument> source,Func<RemoteDocument,Task> open,bool local=false,IReadOnlyDictionary<string,string>? stages=null,string? cover=null)=>NightLibrary(source,open,local,stages,cover);
    async Task ExteriorCharacters()
    {
        if(workspace.Document==null)return;
        var production=Doc.Identity?.ProjectId!=null;
        if(production){
            try{await RefreshDocumentCast();}
            catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){}
        }else await SyncCharacterImages();
        var page=OutsidePage(production?"Personajes de producción":"Personajes");var root=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(20,8,20,12),RowSpacing=10};var search=new SearchBar{Placeholder="Buscar personaje",TextColor=OutsideInk,PlaceholderColor=OutsideMuted,BackgroundColor=OutsideSurface};root.Add(search);
        var groups=CharacterHierarchy.Sort(DossierCast).Select(c=>CharacterHierarchy.Type(c).Name).Distinct().ToList();var filter=new StudioPicker(PickFilter){Title="Todos los tipos",ItemsSource=new[]{"Todos los tipos"}.Concat(groups).ToList(),SelectedIndex=0,TextColor=OutsideInk,BackgroundColor=OutsideSurface};root.Add(filter,0,1);var list=OutsideRows([]);list.IsGrouped=true;list.GroupHeaderTemplate=new DataTemplate(()=>{var label=OutsideText("",11,true,true);label.Margin=new Thickness(0,16,0,4);label.SetBinding(Label.TextProperty,nameof(OutsideGroup.Name));return label;});root.Add(list,0,2);
        void Render(){list.ItemsSource=CharacterHierarchy.Sort(DossierCast.Where(c=>(c.FullName+" "+c.Name).Contains(search.Text??"",StringComparison.CurrentCultureIgnoreCase)&&(filter.SelectedIndex<=0||CharacterHierarchy.Type(c).Name==filter.SelectedItem?.ToString()))).Select(c=>new OutsideRow(c.FullName,CharacterHierarchy.Label(c),OutsideInitials(c.FullName),()=>Dossier(c),CharacterHierarchy.Type(c).Name,c.ReferenceImageBase64)).GroupBy(r=>r.Group).Select(g=>new OutsideGroup(g.Key,g)).ToList();}
        search.TextChanged+=(_,_)=>Render();filter.SelectedIndexChanged+=(_,_)=>Render();
        if(production&&DocumentProductionCast()?.RemoteCharactersLoaded!=true)
            root.Add(OutsideText("Catálogo de producción pendiente de descarga.",13,true),0,3);
        else if(production?BaseCanEdit:CanEdit)
            root.Add(OutsideButton("Crear personaje",async()=>{await CreateScriptCharacter();Render();},"plus"),0,3);
        page.Appearing+=(_,_)=>Render();
        Render();root.AutomationId="ibs_characters";page.Body=root;await Navigation.PushAsync(page);
    }
}
