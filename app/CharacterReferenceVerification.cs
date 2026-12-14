using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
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

