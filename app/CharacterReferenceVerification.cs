using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    async Task VerifyProjectCast(string folder)
    {
        Directory.CreateDirectory(folder);
        var checks=new List<string>();
        void Check(bool value,string label){if(!value)throw new IOException(label);checks.Add("PASS "+label);}
        try{
            _studioCatalog=new StudioCatalog(Path.Combine(folder,"library"));
            _productionConfigOverride=Path.Combine(folder,"no-production.json");
            var project=Catalog.Create("Producción de ensayo");
            var identity=Path.Combine(folder,"fixture-identity");
            await new ProtectedTokenStore(identity).StoreAsync("session",new StudioSession(new string('f',64),
                DateTimeOffset.UtcNow.ToUnixTimeSeconds()+600,new("fixture","Cuenta de ensayo","administrator"),true));
            _nativeAccountOverride=new StudioAccount(identity,new AccessFixture(project.ProjectId));
            var first=Catalog.CreateDocument(project.ProjectId,"Primer capítulo",ScriptCategory.Episode,1,"1");
            var second=Catalog.CreateDocument(project.ProjectId,"Segundo capítulo",ScriptCategory.Episode,1,"2");
            const string id="qa-cast";
            foreach(var path in new[]{first,second}){
                var doc=ProjectStore.Read(path);
                doc.Scenes[0].Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId=id,Text="Parlamento de ensayo."}];
                if(path==first)doc.Characters=[new(){Id=id,Name="COPIA ANTIGUA",FullName="Copia antigua"}];
                ProjectStore.Save(path,doc);
            }
            var hashes=new[]{first,second}.Select(LinkedProject.Fingerprint).ToArray();
            Catalog.SaveCharacter(project.ProjectId,new(){Id=id,Name="COMPARTIDA",FullName="Ficha compartida"});
            Catalog.SaveCharacter(project.ProjectId,new(){Id="qa-legacy-incidental",Name="PORTERA ANTERIOR",FullName="Portera anterior",
                ProfileFields=new(){["hierarchy"]="Incidental"}});
            Check(OpenProject(first,true)&&DossierCast.Single().Id==id&&_characters.Single(c=>c.Id==id).Name=="COMPARTIDA",
                "El primer capítulo utiliza la ficha compartida por ID.");
            var edit=DossierEditor()??throw new IOException("El catálogo de ensayo no admite edición.");
            edit(new(){Id=id,Name="ACTUALIZADA",FullName="Ficha actualizada"},false);
            Check(OpenProject(second,true)&&DossierCast.Single().Name=="ACTUALIZADA"&&_project.Characters.Count==0,
                "Editar desde el capítulo actualiza el catálogo y el segundo capítulo lo lee sin copia.");
            Check(new[]{first,second}.Select(LinkedProject.Fingerprint).SequenceEqual(hashes),
                "Los dos editables conservan sus hashes.");
            Check(DossierCast.All(c=>c.Id!="qa-legacy-incidental"),"El hablante incidental histórico queda fuera de la galería de fichas.");
            var dialogue=ActiveScene.Blocks.Single();
            Check(DialoguePresentation.SetIncidental(_project,dialogue,"Portera")&&_project.Characters.Count==0,"El parlamento incidental se asigna sin crear ficha.");
            RenderAll();
            Check(CharacterName.Text=="Portera"&&!OpenDossierButton.IsEnabled,"El editor muestra el rótulo y deshabilita el acceso a ficha.");
            SetWorkspace("people");
            await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            CaptureWindow(Path.Combine(folder,"catalogo.png"));
        }catch(Exception ex){checks.Add("FAILED "+ex);}
        finally{foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }

    async Task VerifyCharacterReferences(string source,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        try{
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)));
            _project=ProjectStore.Read(source);
            var resolved=_characters;var person=resolved.Single(c=>c.Id=="akane");
            _rendering=true;CharacterPicker.ItemsSource=_characters;CharacterPicker.SelectedValue=person.Id;_rendering=false;
            if((CharacterPicker.SelectedItem as Character)?.Id!=person.Id)throw new IOException("Speaker selection lost after projection refresh");
            checks.Add("PASS speaker picker selects by permanent ID across refreshed reference objects");
            if(person.BibleProfile.Length==0||CharacterHierarchy.Type(person).Order!=0)throw new IOException("Reference or hierarchy missing");
            checks.Add("PASS real chapter resolves complete profile and hierarchy by existing ID");
            foreach(var season in new[]{1,2,3,4}){
                var browser=new CharacterBrowser(resolved,season,ScriptStatistics.Calculate(_project,resolved),_=>{},()=>false,person.Id){Owner=this,Width=1440,Height=920};
                browser.Show();await Dispatcher.InvokeAsync(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);await Task.Delay(80);
                var content=(FrameworkElement)browser.Content;content.UpdateLayout();var bitmap=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(content);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(folder,$"ficha-t{season}.png")))png.Save(file);browser.Close();
                if(CharacterDossier.Field(person,"voice",season).Text.Length==0)throw new IOException("Voice reference missing at season "+season);
                checks.Add("PASS voice reference available at season "+season);
            }
            if(hash!=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source))))throw new IOException("Source file changed");
            checks.Add("PASS original chapter remains byte-identical; no ID or dialogue changes");
        }catch(Exception ex){checks.Add("FAILED "+ex);}
        finally{foreach(var session in _sessions)session.Dirty=false;}
        File.WriteAllLines(Path.Combine(folder,"checks.txt"),checks);
    }
}

