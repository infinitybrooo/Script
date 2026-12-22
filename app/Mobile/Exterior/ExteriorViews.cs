using CheatGuys.Script.Core;
using InfinityScript.Client;
using Microsoft.Maui.Controls.Shapes;
using Character=CheatGuys.Script.Core.Character;
namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    Label OutsideAccountText(string text,double size=16,string? color=null,bool bold=false){var label=OutsideText(text,size,false,bold);if(color!=null)label.Paint(Label.TextColorProperty,color);return label;}
    Button OutsideAccountButton(string label,Func<Task> action,bool primary=false)=>OutsideButton(label,action,null,primary);
    // These helpers are used only by exterior views; do not replace editor helpers.
    Label OutsideText(string text,double size=15,bool muted=false,bool strong=false)=>new Label{Text=text,FontSize=size,FontFamily=size>=26?"InstrumentSansBold":strong?"InstrumentSansSemiBold":"InstrumentSans",LineBreakMode=LineBreakMode.WordWrap}.Paint(Label.TextColorProperty,muted?"Muted":"Ink");
    Button OutsideButton(string label,Func<Task> run,string? icon=null,bool primary=false,bool managedState=false)
    {
        var button=new Button{Text=label,FontFamily="InstrumentSansSemiBold",FontSize=15,BorderWidth=1,CornerRadius=8,MinimumHeightRequest=48,Padding=new Thickness(14,11)}
            .Paint(Microsoft.Maui.Controls.Button.TextColorProperty,primary?"OnAccent":"Ink").Paint(BackgroundColorProperty,primary?"Accent":"Raised").Paint(Microsoft.Maui.Controls.Button.BorderColorProperty,primary?"Accent":"Control").Paint(StudioPaint.TintProperty,primary?"OnAccent":"Accent");
        VisualStateManager.GetVisualStateGroups(button).Add(new VisualStateGroup{Name="CommonStates",States={new VisualState{Name="Normal",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=1d}}},new VisualState{Name="Disabled",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=.45d}}},new VisualState{Name="Pressed",Setters={new Setter{Property=VisualElement.OpacityProperty,Value=.75d}}}}});
        if(icon!=null)button.ImageSource=icon+".png";button.Clicked+=async(_,_)=>{if(!button.IsEnabled)return;button.IsEnabled=false;try{await Run(run);}finally{if(!managedState)button.IsEnabled=true;}};return button;
    }
    Border OutsideCard(View content)=>new Border{Content=content,Padding=22,StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=10}}.Paint(BackgroundColorProperty,"Surface").Paint(Border.StrokeProperty,"Line");
    ExteriorSheet OutsidePage(string title)=>new(title);
    record OutsideRow(string Title,string Meta,string Number,Func<Task> Open,string Group="",string? ReferenceImage=null,string? Stage=null){public string Caption=>string.IsNullOrEmpty(Stage)?Meta:Meta+" · "+Stage;}
    sealed class OutsideGroup(string name,IEnumerable<OutsideRow> rows):List<OutsideRow>(rows){public string Name=>name;}
    static string OutsideInitials(string name){var words=name.Split(' ',StringSplitOptions.RemoveEmptyEntries).Where(w=>char.IsLetter(w[0])).ToList();return words.Count==0?"?":words[0][0]+(words.Count>1?words[^1][0].ToString():"");}
    CollectionView OutsideRows(IEnumerable<OutsideRow> rows)
    {
        var list=new CollectionView{ItemsSource=rows.ToList(),SelectionMode=SelectionMode.Single,ItemSizingStrategy=ItemSizingStrategy.MeasureAllItems,EmptyView=OutsideText("No hay elementos que coincidan.",15,true),BackgroundColor=Colors.Transparent};
        list.ItemTemplate=new DataTemplate(()=>{var grid=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(new GridLength(20))},ColumnSpacing=14,Padding=new Thickness(10,17),MinimumHeightRequest=82};
            var number=OutsideText("",16,false,true);number.Paint(Label.TextColorProperty,"Accent");number.VerticalOptions=LayoutOptions.Center;number.SetBinding(Label.TextProperty,nameof(OutsideRow.Number));var avatar=new Grid{VerticalOptions=LayoutOptions.Center,MinimumWidthRequest=44};avatar.Add(number);var portrait=new Image{WidthRequest=36,HeightRequest=36,Aspect=Aspect.AspectFill,IsVisible=false};avatar.Add(new Border{Content=portrait,StrokeThickness=0,Padding=0,StrokeShape=new RoundRectangle{CornerRadius=8}});grid.Add(avatar);grid.BindingContextChanged+=(_,_)=>{portrait.IsVisible=false;number.IsVisible=true;portrait.Source=null;if(grid.BindingContext is OutsideRow shown&&grid.Children.OfType<VerticalStackLayout>().FirstOrDefault()?.Children.LastOrDefault() is Label caption)caption.Paint(Label.TextColorProperty,StudioPaint.Stage(shown.Stage??shown.Meta)??"Muted");if(grid.BindingContext is OutsideRow{ReferenceImage: string data}&&data.Length<=3000000)try{var bytes=Convert.FromBase64String(data);portrait.Source=ImageSource.FromStream(()=>new MemoryStream(bytes));portrait.IsVisible=true;number.IsVisible=false;}catch(FormatException){}};
            var text=new VerticalStackLayout{Spacing=5,VerticalOptions=LayoutOptions.Center};var title=OutsideText("",16,false,true);title.SetBinding(Label.TextProperty,nameof(OutsideRow.Title));var meta=OutsideText("",12,true);meta.SetBinding(Label.TextProperty,nameof(OutsideRow.Caption));text.Add(title);text.Add(meta);grid.Add(text,1);grid.Add(new Image{Source="chevron_right.png",WidthRequest=18,HeightRequest=18,VerticalOptions=LayoutOptions.Center},2);
            var row=new Border{Content=grid,StrokeThickness=0,Padding=0};return new VerticalStackLayout{Spacing=0,Children={row,new BoxView{HeightRequest=1}.Paint(BoxView.ColorProperty,"Line")}};});
        list.SelectionChanged+=async(_,e)=>{if(e.CurrentSelection.FirstOrDefault() is not OutsideRow row)return;list.SelectedItem=null;await Run(row.Open);};return list;
    }
    View OutsideActionRow(string title,string subtitle,string icon,Func<Task> run,string? cover=null)
    {
        var row=new Grid{ColumnDefinitions={new(new GridLength(44)),new(GridLength.Star),new(new GridLength(20))},ColumnSpacing=14,Padding=new Thickness(16,18)};
        row.Add(new Border{StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=13},WidthRequest=44,HeightRequest=48,Content=new Image{Source=icon+".png",WidthRequest=23,HeightRequest=23}}.Paint(BackgroundColorProperty,"Selected").Paint(Border.StrokeProperty,"Control"));
        if(cover!=null)try{var bytes=Convert.FromBase64String(cover);if(bytes.Length<=750000){row.Children.RemoveAt(0);row.Add(new Image{Source=ImageSource.FromStream(()=>new MemoryStream(bytes)),WidthRequest=44,HeightRequest=52,Aspect=Aspect.AspectFit});}}catch(FormatException){}
        var labels=new VerticalStackLayout{Spacing=5,VerticalOptions=LayoutOptions.Center};labels.Add(OutsideText(title,16,false,true));labels.Add(OutsideText(subtitle,12,true));row.Add(labels,1);row.Add(new Image{Source="chevron_right.png",WidthRequest=18,HeightRequest=18,VerticalOptions=LayoutOptions.Center},2);
        var hit=new Button{Text="",BackgroundColor=Colors.Transparent,CornerRadius=15};SemanticProperties.SetDescription(hit,title+". "+subtitle);hit.Clicked+=async(_,_)=>{if(!hit.IsEnabled)return;hit.IsEnabled=false;try{await Run(run);}finally{hit.IsEnabled=true;}};AutomationProperties.SetIsInAccessibleTree(row,false);var layer=new Grid();layer.Add(row);layer.Add(hit);return new Border{Content=layer,StrokeThickness=1,StrokeShape=new RoundRectangle{CornerRadius=15},Margin=new Thickness(0,3)}.Paint(BackgroundColorProperty,"Surface").Paint(Border.StrokeProperty,"Line");
    }
    View OutsideHeader()
    {
        var header=new Grid{ColumnDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=12,Padding=new Thickness(18,12)}.Paint(BackgroundColorProperty,"Background");
        header.Add(new Image{Source="infinity_brand.png",WidthRequest=36,HeightRequest=36,Aspect=Aspect.AspectFit});var text=new VerticalStackLayout{Spacing=2,VerticalOptions=LayoutOptions.Center};text.Add(OutsideText("Infinity Script",16,false,true));text.Add(OutsideText(api.HasSession?profile?.DisplayName??"Conectado al estudio":needsLogin?"Sesión finalizada · copia local":"Infinity Brothers Studios",11,true));header.Add(text,1);
        var account=new ImageButton{Source=api.HasSession&&SessionSafety.GooglePicture(profile?.Picture_url)?profile!.Picture_url:"circle_user_round.png",HeightRequest=48,WidthRequest=48,Padding=api.HasSession?6:14,BackgroundColor=Colors.Transparent,CornerRadius=24};SemanticProperties.SetDescription(account,api.HasSession?"Mi cuenta":"Iniciar sesión");account.Clicked+=async(_,_)=>await Run(Account);header.Add(account,2);return header;
    }
    View OutsideNavigation(bool rail=false)
    {
        var nav=new Grid{AutomationId="ibs_navigation"}.Paint(BackgroundColorProperty,"Surface");
        if(rail)nav.RowDefinitions=new RowDefinitionCollection{new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Auto)};
        else{nav.RowDefinitions.Add(new(GridLength.Auto));nav.RowDefinitions.Add(new(GridLength.Auto));foreach(var n in Enumerable.Range(0,3))nav.ColumnDefinitions.Add(new(GridLength.Star));var line=StudioKit.Divider();Grid.SetColumnSpan(line,3);nav.Add(line);}
        var entries=new[]{("Inicio","ui_home","ibs_nav_home",(Func<Task>)(()=>{Home();return Task.CompletedTask;})),("Producción","ui_board","ibs_nav_studio",(Func<Task>)ProductionPage),("Cuenta","ui_user","ibs_nav_account",(Func<Task>)Account)};
        for(var i=0;i<entries.Length;i++)
        {
            var item=entries[i];var on=i==0;
            var pill=StudioKit.Box(StudioKit.Icon(item.Item2,22,on?"Accent":"Muted"),on?"Selected":"Transparent",on?"Accent":"Transparent",16,new Thickness(0));
            pill.WidthRequest=56;pill.HeightRequest=32;pill.HorizontalOptions=LayoutOptions.Center;
            var label=StudioKit.Text(item.Item1,12,on?"Accent":"Muted",on?700:500);label.HorizontalTextAlignment=TextAlignment.Center;
            var cell=StudioKit.Tap(new VerticalStackLayout{Spacing=2,Padding=new Thickness(2,6,2,8),MinimumHeightRequest=71,Children={pill,label}},item.Item1,()=>Run(item.Item4));
            if(on)SemanticProperties.SetHint((Button)cell.Children[1],"Sección actual");
            ((Button)cell.Children[1]).AutomationId=item.Item3;
            if(rail){cell.WidthRequest=98;nav.Add(cell,0,i);}else nav.Add(cell,i,1);
        }
        return nav;
    }
    Label? homeSaveStatus;Guid? homeSaveId;bool homeWide;
    void ExteriorCover()
    {
        Add(OutsideHeader(),0);var body=new VerticalStackLayout{Spacing=20,Padding=new Thickness(20,22,20,28)};body.Add(OutsideText("TU ESPACIO CREATIVO",10,true));body.Add(OutsideText("Tu estudio de historias",35,false,true));body.Add(OutsideText("Guiones, personajes y producciones para continuar.",13,true));
        if(needsLogin){var banner=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)},ColumnSpacing=10};var message=new VerticalStackLayout{Spacing=4};message.Add(OutsideText("Tu sesión terminó",16,false,true));message.Add(OutsideText("Tus borradores siguen aquí.",12,true));banner.Add(message);banner.Add(OutsideButton("Entrar",Account,null,true),1);body.Add(OutsideCard(banner));}
        homeSaveStatus=null;homeSaveId=null;var documentCount=workspace.DocumentPaths().Length;if(workspace.Documents().FirstOrDefault().Document is {} recent){var content=new VerticalStackLayout{Spacing=5};content.Add(OutsideText("CONTINUAR ESCRIBIENDO",10,true));content.Add(OutsideText(recent.Title,21,false,true));content.Add(OutsideText($"T{recent.Season:00} · Cap. {recent.Episode}",12,true));if(recent.Identity?.ProjectId!=null){homeSaveId=recent.Id;homeSaveStatus=OutsideText(DriveState(recent).Label,12,true);content.Add(homeSaveStatus);}var open=OutsideButton("Continuar escribiendo",async()=>{await Open(recent,true);},null,true);open.AutomationId="ibs_continue";open.Margin=new Thickness(0,10,0,0);content.Add(open);body.Add(OutsideCard(content));}
        var heading=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Auto)}};heading.Add(OutsideText("Producciones",18,false,true));heading.Add(OutsideButton("Ver todas",StudioProjects),1);body.Add(heading);var productions=new VerticalStackLayout{Spacing=6};body.Add(productions);productions.Add(OutsideText(!api.HasSession?"Entra para abrir las producciones del estudio.":homeNotice??(homeProjects!=null?"Tu cuenta no tiene producciones asignadas.":"Cargando biblioteca…"),13,true));
        body.Add(OutsideText("Empieza algo nuevo",17,false,true));var actions=new Grid{ColumnDefinitions={new(GridLength.Star),new(GridLength.Star)},ColumnSpacing=8};actions.Add(OutsideButton("Nuevo guion",NewDocument,"plus"));actions.Add(OutsideButton("Abrir archivo",Import,"download"),1);body.Add(actions);body.Add(OutsideActionRow("En este dispositivo",$"{documentCount} guiones locales y recientes","library",LocalLibrary));
        body.Add(OutsideActionRow("Producción","Etapas, permisos y solicitudes","clapperboard",ProductionPage));
        body.Add(OutsideActionRow("Sincronización","Revisar guiones, fichas y publicaciones en Drive","cloud",ShowDriveQueue));StudioMotion.Attach(body);AddHomeBody(new ScrollView{AutomationId="ibs_home",Content=body});
    }
    async Task LocalLibrary()
    {
        var page=OutsidePage("En este dispositivo");page.Body=OutsideText("Cargando archivos del dispositivo…",15,true);await Navigation.PushAsync(page);var docs=await Task.Run(()=>workspace.Documents().ToList());
        var more=new ImageButton{Source="ui_more.png",WidthRequest=48,HeightRequest=48,Padding=12,BackgroundColor=Colors.Transparent};SemanticProperties.SetDescription(more,"Más: tipo de guion");more.Clicked+=async(_,_)=>await Run(()=>ChooseLibraryKind("local"));page.Action=more;
        page.Body=NightLibrary(new(docs.Select(item=>new RemoteDocument("",item.Document.Id.ToString(),"",item.Document.Title,item.Document.Season,item.Document.Episode,item.Document.Identity?.Category.ToString())).ToList(),
            async row=>{if(await Open(docs.First(d=>d.Document.Id.ToString()==row.Document_id).Document,true))await Navigation.PopToRootAsync();},"local","En este dispositivo"){Local=true});
    }
    readonly Dictionary<string,int> outsideSeasons=[];
    async Task ExteriorCharacters()
    {
        if(workspace.Document==null)return;
        var production=Doc.Identity?.ProjectId!=null;
        if(production){
            try{await RefreshDocumentCast();}
            catch(Exception ex)when(ex is IOException or HttpRequestException or OperationCanceledException){}
        }else await SyncCharacterImages();
        var page=OutsidePage(production?"Personajes de producción":"Personajes");var root=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)},Padding=new Thickness(20,8,20,12),RowSpacing=10};var search=new SearchBar{Placeholder="Buscar personaje"};root.Add(search);
        var groups=CharacterHierarchy.Sort(DossierCast).Select(c=>CharacterHierarchy.Type(c).Name).Distinct().ToList();var filter=new StudioPicker(PickFilter){Title="Todos los tipos",ItemsSource=new[]{"Todos los tipos"}.Concat(groups).ToList(),SelectedIndex=0}.Paint(BackgroundColorProperty,"Surface");root.Add(filter,0,1);var list=OutsideRows([]);list.IsGrouped=true;list.GroupHeaderTemplate=new DataTemplate(()=>{var label=OutsideText("",11,true,true);label.Margin=new Thickness(0,16,0,4);label.SetBinding(Label.TextProperty,nameof(OutsideGroup.Name));return label;});root.Add(list,0,2);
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
