using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private void RunInputChecks(string source,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        void VisibleText(TextBox box,string label)
        {UpdateLayout();box.ApplyTemplate();var host=(ScrollViewer)box.Template.FindName("PART_ContentHost",box);Check(host.ActualHeight-host.Padding.Top-host.Padding.Bottom>=box.FontSize&&box.GetRectFromCharacterIndex(0).Height>=box.FontSize,label);}
        try
        {
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)));_project=DocxImporter.Import(source,_baseCharacters);_path=Path.Combine(folder,"CheatStart.cgs.json");AcquireInitialLock();_dirty=true;RenderAll();Check(SaveNow(),"copia de prueba guardada");
            var hoshi=System.Text.Json.JsonSerializer.Deserialize<Character>(System.Text.Json.JsonSerializer.Serialize(_characters.Single(c=>c.Id=="hoshi")))!;hoshi.Favorite=true;SaveCharacter(hoshi,false);
            SetWorkspace("people");var panel=(CharacterPanel)PeopleHost.Content;panel.SelectPerson("akane");UpdateLayout();
            var view=(ListCollectionView)panel.CastList.ItemsSource;var groups=view.Groups!.Cast<CollectionViewGroup>().Select(g=>g.Name?.ToString()).ToList();
            Check(groups[0]=="Protagonistas"&&groups[1]=="Principales"&&groups.Contains("Antagonistas")&&groups.Last()=="Sin clasificar","elenco agrupado con encabezados nativos por tipo");
            Check(((ListBoxItem)panel.CastList.Items[0]).Tag is Character {Id:"akane"},"favorito antagonista no desplaza a la protagonista");CaptureWindow(Path.Combine(folder,"elenco-agrupado.png"));
            panel.SearchInput.Text="Rika Tanaka";UpdateLayout();VisibleText(panel.SearchInput,"búsqueda tiene altura suficiente para texto y cursor");Check(panel.CastList.Items.Count==1&&((ListBoxItem)panel.CastList.Items[0]).Tag is Character {Id:"rika"},"búsqueda visible filtra por nombre");CaptureWindow(Path.Combine(folder,"buscar-rika.png"));panel.SearchInput.Text="";
            panel.CastFilter.SelectedIndex=2;Check(panel.CastList.Items.Count==1&&((ListBoxItem)panel.CastList.Items[0]).Tag is Character {Id:"hoshi"},"filtro de favoritos conserva agrupación");panel.CastFilter.SelectedIndex=0;
            panel.BeginSection("identity");panel.DraftInput!.Text="Akane Hoshizora";VisibleText(panel.DraftInput,"campo de nombre muestra la línea completa");panel.PendingDecision=()=>PendingChoice.Discard;Check(panel.CanLeave(),"cancelar datos sin modificar referencia");panel.RestoreView("scene",0);
            panel.BeginSection("voice");panel.DraftInput!.Text="Primera línea de ensayo.\nSegunda línea: áéíóú ñ 日本語.";VisibleText(panel.DraftInput,"editor multilínea conserva altura de texto legible");CaptureWindow(Path.Combine(folder,"texto-multilinea.png"));panel.PendingDecision=()=>PendingChoice.Discard;Check(panel.CanLeave(),"texto de ensayo se descarta sin guardar");panel.RestoreView("appearance",0);panel.BeginSection("visual");UpdateLayout();
            var picker=panel.ColorPicker!;var original=_characters.Single(c=>c.Id=="akane").AccentColor;
            picker.ChannelInput(0).Text="17";picker.ChannelInput(1).Text="34";picker.ChannelInput(2).Text="51";
            Check(picker.Hex=="#112233"&&picker.IsValid,"canales RGB se sincronizan con HEX");VisibleText(picker.ChannelInput(0),"valor RGB se lee completo");VisibleText(picker.HexInput,"código HEX se lee completo");
            Check(_characters.Single(c=>c.Id=="akane").AccentColor==original,"vista previa no modifica el proyecto antes de guardar");
            picker.HexInput.Text="#ABCDEF";Check(picker.Value==Color.FromRgb(171,205,239)&&picker.ChannelInput(1).Text=="205","HEX actualiza los tres canales");
            picker.ChannelInput(0).Text="300";Check(!picker.IsValid&&picker.Hex=="#ABCDEF","RGB fuera de rango no altera el último color válido");picker.SetColor(Color.FromRgb(90,120,210));
            CaptureWindow(Path.Combine(folder,"selector-rgb.png"));Check(panel.SaveDraft(),"selector RGB se guarda con el resto de la ficha");Check(ProjectStore.Read(_path).Characters.Single(c=>c.Id=="akane").AccentColor=="#5A78D2","color exacto persiste al reabrir");
            panel.BeginSection("visual");panel.ColorPicker!.SetColor(Colors.Red);panel.PendingDecision=()=>PendingChoice.Discard;panel.SelectPerson("rika");Check(_characters.Single(c=>c.Id=="akane").AccentColor=="#5A78D2","descartar selector conserva el color guardado");
            var rikaSource=CharacterDossier.Attribute(_characters.Single(c=>c.Id=="rika"),"Jerarquía");panel.BeginSection("identity");panel.HierarchyPicker!.SelectedItem="Recurrente";Check(panel.SaveDraft()&&CharacterHierarchy.Type(_characters.Single(c=>c.Id=="rika")).Name=="Recurrentes"&&CharacterDossier.Attribute(_characters.Single(c=>c.Id=="rika"),"Jerarquía")==rikaSource,"editar tipo reagrupa el personaje sin cambiar la Biblia");
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716&&_project.Scenes.Count==62,"correcciones de interfaz conservan guion y conteos");Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)))==hash,"Word original intacto");
            checks.Add($"RESULT: {checks.Count} input/RGB/grouping checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"input-checks.txt"),checks);foreach(var session in _sessions)session.Dirty=false;
    }
}
