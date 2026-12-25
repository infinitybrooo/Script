using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text;
using Character=CheatGuys.Script.Core.Character;
namespace InfinityScript.Mobile;
public partial class WorkbenchPage
{
 List<Character> LegacyDisplayCast=>CharacterReferences.Merge(Doc.Characters,catalog);
 IReadOnlyList<Character> DossierCast=>(Doc.Identity?.ProjectId==null?LegacyDisplayCast:ActiveProductionCast(Doc))
  .Where(CharacterHierarchy.HasDossier).ToList();
 IReadOnlyList<Character> ActiveProductionCast(ScriptProject document)
 {
  var project=document.Identity?.ProjectId;
  var production=DocumentProductionCast(project);
  var active=production?.Characters??[];
  if(project is not Guid id||id!=Guid.Parse("c4ea7001-11f1-4111-8111-000000000001"))return active;
  return active.Concat(catalog.Where(c=>production?.ArchivedCharacters.ContainsKey(c.Id)!=true))
   .DistinctBy(c=>c.Id).Select(c=>production?.CharacterRevisions.ContainsKey(c.Id)==true?c:WithLegacyPicture(id,c)).ToList();
 }
 List<Character> PublicationCast(ScriptProject document)
 {
  var project=document.Identity?.ProjectId;
  if(project==null)return CharacterReferences.Merge(document.Characters,catalog);
  return CharacterReferences.ForProduction(document,ActiveProductionCast(document),
   DocumentProductionCast(project)?.ArchivedCharacters.Values.AsEnumerable()??[]);
 }
 List<Character> DisplayCast=>PublicationCast(Doc);
 void ChangeCharacter(Character character,Action<Character> edit)=>Changed(document=>{
  // Materialize the display projection only on an explicit edit, inside the undo checkpoint.
  var index=document.Characters.FindIndex(item=>item.Id==character.Id);edit(character);
  if(index<0)document.Characters.Add(character);else document.Characters[index]=character;
 });
 async Task Characters()=>await ExteriorCharacters();
 async Task Dossier(Character c){
  var production=Doc.Identity?.ProjectId!=null;
  var localEditor=CanEdit&&!production;
  c=DisplayCast.FirstOrDefault(item=>item.Id==c.Id)??c;
  var page=Sheet("Ficha de personaje");var body=new VerticalStackLayout{Spacing=16,Padding=20};var section="En escena";
  void Render(){
   var cast=DisplayCast;
   c=cast.FirstOrDefault(item=>item.Id==c.Id)??c;
   body.Clear();var hero=new Grid{ColumnDefinitions={new(new GridLength(64)),new(GridLength.Star)},ColumnSpacing=14};
   View portrait=Text(c.Name.Length>1?c.Name[..2]:c.Name,26,StudioThemeService.Character(c.AccentColor),true);
   if(c.ReferenceImageBase64!=null){var initials=portrait;var picture=new Image{HeightRequest=78,Aspect=Aspect.AspectFill};var slot=new Grid{Children={picture}};portrait=slot;StudioImages.Show(picture,c.ReferenceImageBase64,64,78,ok=>{if(!ok){slot.Clear();slot.Add(initials);}});}
   hero.Add(portrait,0,0);hero.Add(Stack(Text(CharacterHierarchy.Type(c).Name,10,Muted),Text(c.FullName,23,bold:true),Text(c.Name,12,StudioThemeService.Character(c.AccentColor))),1,0);body.Add(hero);
   var stats=ScriptStatistics.ForCharacter(ScriptStatistics.Calculate(Doc,cast),c);
   body.Add(Text(string.Join(" · ",UsagePages.Count(stats.Spoken,"parlamento hablado","parlamentos hablados"),UsagePages.Count(stats.Words,"palabra","palabras"),UsagePages.Count(stats.Scenes,"escena con voz","escenas con voz")),12,Muted));
   body.Add(Text(string.Join(" · ",UsagePages.Count(stats.Thoughts,"pensamiento audible","pensamientos audibles"),UsagePages.Count(stats.Songs,"canto","cantos"),UsagePages.Count(stats.Written,"mensaje escrito","mensajes escritos")),12,Muted));
   body.Add(Button("Estadísticas CSV",ShareStatistics));
   var scenes=CharacterDossier.Scenes(Doc,c.Id);
   if(production&&api.HasSession)body.Add(Button(BaseCanEdit?"Editar ficha de producción":"Ver ficha de producción",()=>OpenDocumentCastEditor(c.Id),true));
   var tabs=new HorizontalStackLayout{Spacing=6};foreach(var label in new[]{"En escena","Historia","Datos"}){var tab=Button(label,()=>{section=label;Render();return Task.CompletedTask;},section==label);tab.FontSize=12;tabs.Add(tab);}body.Add(new ScrollView{Content=tabs,Orientation=ScrollOrientation.Horizontal,HorizontalScrollBarVisibility=ScrollBarVisibility.Never});
   if(section=="Datos"){
    if(localEditor){body.Add(Button("Imagen y color RGB",async()=>{await CharacterAppearance(c);Render();},true));body.Add(Button("Editar identificación",async()=>{var full=await AskText("Nombre completo","Identificación","Guardar","Cancelar",initialValue:c.FullName,maxLength:150);if(string.IsNullOrWhiteSpace(full))return;var name=await AskText("Nombre de diálogo","Nombre de los parlamentos","Guardar","Cancelar",initialValue:c.Name,maxLength:80);if(string.IsNullOrWhiteSpace(name))return;var hierarchy=await AskChoice("Tipo de personaje","Conservar",null,"Protagonista","Principal","Secundario","Antagonista","Recurrente","Terciario");ChangeCharacter(c,c=>{c.FullName=full;c.Name=name;if(hierarchy!=null&&hierarchy!="Conservar")c.ProfileFields["hierarchy"]=hierarchy;});Render();}));body.Add(Button(c.Favorite?"Quitar de favoritos":"Marcar favorito",()=>{ChangeCharacter(c,c=>c.Favorite=!c.Favorite);Render();return Task.CompletedTask;}));}
    body.Add(Text("Color de diálogo: "+c.AccentColor,14,StudioThemeService.Character(c.AccentColor)));if(Uri.TryCreate(c.SourceUrl,UriKind.Absolute,out var uri)&&uri.Scheme=="https")body.Add(Button("Consultar fuente de producción",()=>Browser.OpenAsync(uri,BrowserLaunchMode.SystemPreferred)));
   }
   var fields=section=="En escena"?new[]{"voice","personality","acting"}:section=="Historia"?new[]{"motivation","vulnerability","limits","humor","relationships","continuity"}:new[]{"appearance","notes"};
   foreach(var key in fields){var field=CharacterDossier.Field(c,key,Doc.Season,production);var card=Stack(Text(field.Title,18,Accent,true),Text(field.Origin,10,Muted),Text(string.IsNullOrWhiteSpace(field.Text)?"Sin datos documentados.":field.Text,15));if(localEditor)card.Add(Button("Editar",async()=>{await EditLong(field.Title,field.Text,text=>ChangeCharacter(c,c=>{if(key=="notes")c.Notes=text;else c.ProfileFields[key]=text;}));Render();}));body.Add(Panel(card));}
  }
  Render();page.Appearing+=(_,_)=>Render();page.Body=Scroll(body);await Navigation.PushAsync(page);
 }
 async Task EditLong(string title,string current,Action<string> save){var page=Sheet(title);var editor=new Editor{Text=current,FontSize=17,VerticalOptions=LayoutOptions.Fill,AutoSize=EditorAutoSizeOption.Disabled};var grid=new Grid{RowDefinitions={new(GridLength.Star),new(GridLength.Auto)},Padding=20,RowSpacing=12};grid.Add(editor,0,0);grid.Add(Button("Guardar",async()=>{save(editor.Text??"");Flush();await Navigation.PopAsync();},true),0,1);page.Body=grid;await Navigation.PushAsync(page);}
 async Task<string?> PickCharacterReference()
 {
  var photos=await MediaPicker.PickPhotosAsync(new MediaPickerOptions{SelectionLimit=1});
  var photo=photos?.FirstOrDefault();if(photo==null)return null;
  using var input=await photo.OpenReadAsync();using var bytes=new MemoryStream();
  var buffer=new byte[65536];int read;
  while((read=await input.ReadAsync(buffer))!=0){
   if(bytes.Length+read>20*1024*1024)throw new IOException("Elige una imagen de menos de 20 MB.");
   bytes.Write(buffer,0,read);
  }
  var data=bytes.ToArray();var bounds=new Android.Graphics.BitmapFactory.Options{InJustDecodeBounds=true};
  Android.Graphics.BitmapFactory.DecodeByteArray(data,0,data.Length,bounds);
  var sample=1;while(bounds.OutWidth/sample>1024||bounds.OutHeight/sample>1024)sample*=2;
  using var bitmap=Android.Graphics.BitmapFactory.DecodeByteArray(data,0,data.Length,new(){InSampleSize=sample})??throw new IOException("No se pudo leer la imagen.");
  using var result=new MemoryStream();bitmap.Compress(Android.Graphics.Bitmap.CompressFormat.Jpeg!,85,result);
  return Convert.ToBase64String(result.ToArray());
 }
 async Task CharacterAppearance(Character c){var page=Sheet("Imagen y color de diálogo");var body=new VerticalStackLayout{Spacing=18,Padding=24};var color=Color.FromArgb(c.AccentColor);var preview=Text("PERSONAJE\nAsí se distinguirá su diálogo.",20,StudioThemeService.Character(c.AccentColor),true);var rgb=new[]{(double)(color.Red*255),(double)(color.Green*255),(double)(color.Blue*255)};var hex=new Entry{Text=c.AccentColor,MaxLength=7};var sliders=new List<Slider>();bool updating=false;void Update(){var result=Color.FromRgb((int)rgb[0],(int)rgb[1],(int)rgb[2]);updating=true;hex.Text=result.ToHex().Substring(0,7);preview.Paint(Label.TextColorProperty,StudioThemeService.Character(hex.Text));updating=false;}body.Add(preview);foreach(var i in Enumerable.Range(0,3)){body.Add(Text(new[]{"Rojo","Verde","Azul"}[i],15));var value=Text(Math.Round(rgb[i]).ToString(),12,Muted);var slider=new Slider{Minimum=0,Maximum=255,Value=rgb[i]};slider.ValueChanged+=(_,e)=>{rgb[i]=e.NewValue;value.Text=Math.Round(e.NewValue).ToString();Update();};sliders.Add(slider);body.Add(slider);body.Add(value);}body.Add(Text("Color hexadecimal",13,Muted));body.Add(hex);hex.TextChanged+=(_,e)=>{if(updating||!System.Text.RegularExpressions.Regex.IsMatch(e.NewTextValue??"",@"^#[a-fA-F0-9]{6}$"))return;var parsed=Color.FromArgb(e.NewTextValue);rgb[0]=parsed.Red*255;rgb[1]=parsed.Green*255;rgb[2]=parsed.Blue*255;updating=true;for(var i=0;i<3;i++)sliders[i].Value=rgb[i];updating=false;preview.Paint(Label.TextColorProperty,StudioThemeService.Character(e.NewTextValue));};body.Add(Button("Subir imagen de referencia",async()=>{var image=await PickCharacterReference();if(image==null)return;ChangeCharacter(c,current=>current.ReferenceImageBase64=image);Flush();body.Add(Text("Imagen guardada en el guion.",13,Muted));}));body.Add(Button("Quitar imagen",()=>{ChangeCharacter(c,current=>current.ReferenceImageBase64=null);Flush();return Task.CompletedTask;}));body.Add(Button("Guardar color",async()=>{if(!System.Text.RegularExpressions.Regex.IsMatch(hex.Text??"",@"^#[a-fA-F0-9]{6}$"))throw new IOException("Escribe un color como #C2ACFF.");ChangeCharacter(c,current=>current.AccentColor=hex.Text!);Flush();await Navigation.PopAsync();},true));page.Body=Scroll(body);await Navigation.PushAsync(page);}
 async Task Import()
 {
  var file=await FilePicker.PickAsync(new PickOptions{PickerTitle="Abrir CGS, DOCX, FDX, Fountain, MD o TXT"});
  if(file==null)return;
  var ext=System.IO.Path.GetExtension(file.FileName).ToLowerInvariant();
  var temp=System.IO.Path.Combine(FileSystem.CacheDirectory,Guid.NewGuid()+ext);
  var external=false;
  try
  {
   using(var input=await file.OpenReadAsync())
   using(var output=File.Create(temp))
   {
    var buffer=new byte[65536];long total=0;int n;
    while((n=await input.ReadAsync(buffer))>0)
    {
     total+=n;
     if(total>50*1024*1024)throw new IOException("El archivo supera 50 MB.");
     await output.WriteAsync(buffer.AsMemory(0,n));
    }
   }
   ScriptProject? document;
   if(file.FileName.EndsWith(".cgs.json",StringComparison.OrdinalIgnoreCase))
    document=await Task.Run(()=>ProjectStore.Read(temp));
   else if(ext is ".docx" or ".fdx" or ".fountain")
   {
    try{document=await ReviewImport(temp,file.FileName,ext==".docx");}
    catch(ComplexWordDocumentException) when(ext==".docx")
    {
     await Notice("Word con tablas o imágenes","Este archivo se abrirá con un visor compatible del teléfono para conservar su composición.","Abrir");
     external=await Launcher.OpenAsync(new OpenFileRequest{File=new ReadOnlyFile(temp,"application/vnd.openxmlformats-officedocument.wordprocessingml.document")});
     return;
    }
    if(document==null||await ChooseWordChapter(document))return;
   }
   else if(ext is ".md" or ".txt"){await ViewText(file.FileName,await File.ReadAllTextAsync(temp));return;}
   else throw new IOException("Abre un editable .cgs.json, DOCX, FDX, Fountain, MD o TXT. El formato Word antiguo .doc requiere un visor externo.");
   if(document==null)return;
   if(File.Exists(workspace.PathFor(document.Id))&&!await Confirm("Editable ya existente","¿Reemplazar la copia del dispositivo con este archivo? Se conserva el archivo de origen.","Reemplazar copia","Cancelar",true))return;
   if(!await Open(document))return;
   Flush();RefreshSaveIndicator();
  }
  finally{if(!external&&File.Exists(temp))File.Delete(temp);}
 }

 async Task<ScriptProject?> ReviewImport(string temp,string name,bool word)
 {
  var analysis=await Task.Run(()=>word?ImportReview.Analyze(temp,catalog):ScreenplayAdapters.Analyze(temp,catalog));
  var document=analysis.Project;
  if(document==null)
  {
   if(!word)throw new IOException("No se pudo interpretar el guion.");
   await ViewText(name,await Task.Run(()=>string.Join("\n\n",DocxImporter.ReadParagraphs(temp).Select(p=>p.Text))));
   return null;
  }
  document.SourceFileName=name;
  if(string.IsNullOrWhiteSpace(document.Title)||document.Title==System.IO.Path.GetFileNameWithoutExtension(temp)||document.Title==System.IO.Path.GetFileName(temp))
   document.Title=System.IO.Path.GetFileNameWithoutExtension(name);
  document.Characters=catalog.Concat(document.Characters).DistinctBy(c=>c.Id).ToList();
  if(document.ImportWarnings.Count>0)await Notice("Avisos de importación",string.Join("\n",document.ImportWarnings),"Continuar");
  foreach(var question in analysis.Questions)
  {
   if(ImportReview.Newcomer(document,question) is {} person)
   {
    if(await AskChoice($"«{person.Name}» no está en el reparto","Decidir después",null,"Es un personaje nuevo","Ya existe con otro nombre")!="Ya existe con otro nombre")continue;
    var known=document.Characters.Where(c=>c.Id!=person.Id).ToList();
    var match=await AskChoiceIndex($"¿Quién es «{person.Name}»?","Dejarlo como nuevo",null,ChoiceLabels.Unique(known,c=>c.FullName,c=>c.Id,"personaje"));
    if(match>=0)ImportReview.Resolve(document,question,ImportRole.Dialogue,known[match].Id);
    continue;
   }
   var role=await AskChoice("Revisar texto importado: "+question.OriginalText[..Math.Min(180,question.OriginalText.Length)],"Conservar sin clasificar",null,"Acción","Diálogo","Nota");
   var kind=role=="Acción"?ImportRole.Action:role=="Diálogo"?ImportRole.Dialogue:role=="Nota"?ImportRole.Note:ImportRole.Unclassified;
   string? speaker=null;
   if(kind==ImportRole.Dialogue)
   {
    var index=await AskChoiceIndex("¿Quién habla?","Conservar sin clasificar",null,ChoiceLabels.Unique(document.Characters,c=>c.FullName,c=>c.Id,"personaje"));
    if(index>=0)speaker=document.Characters[index].Id;
    else kind=ImportRole.Unclassified;
   }
   ImportReview.Resolve(document,question,kind,speaker);
  }
  return document;
 }

 async Task ViewText(string title,string text){var page=Sheet(title+" · lectura");var label=Text(text,17);label.FontFamily="monospace";page.Body=Scroll(Padded(Stack(Text("VISUALIZACIÓN DE TEXTO",11,Muted),label)));await Navigation.PushAsync(page);}
}
