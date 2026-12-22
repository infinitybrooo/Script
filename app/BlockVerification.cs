using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private void RunBlockChecks(string source,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        try
        {
            var hash=LinkedProject.Fingerprint(source);_project=DocxImporter.Import(source,_baseCharacters);_path=Path.Combine(folder,"CheatStart.cgs.json");AcquireInitialLock();_dirty=true;RenderAll();Check(SaveNow(),"capítulo convertido en copia independiente");
            var original=ProjectCodec.Encode(_project);ViewPicker.SelectedIndex=3;UpdateLayout();
            Check(BlockPaper.IsVisible&&!ScriptEditor.IsVisible&&TypePicker.IsVisible&&CharacterPicker.IsVisible&&ModePicker.IsVisible,"bloques y controles directos visibles sin abrir inspector");
            Check(_blockCards.Count==ActiveScene.Blocks.Count&&_blockInputs.Count>=ActiveScene.Blocks.Count,"todos los bloques de la escena son editables");
            Check(ProjectCodec.Encode(_project)==original,"cambio de vista conserva el guion exacto");
            var action=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Action);FocusBlock(action.Id);var body=_blockInputs[(action.Id,"text")];var old=action.Text;
            Check(body.IsKeyboardFocused&&Selected?.Id==action.Id,"selección y foco del bloque sincronizan barra");
            body.Text=old+"\nPrueba ñ 日本語 💜.";Check(action.Text==body.Text&&action.SourceLines==null,"edición multilínea actualiza modelo y conserva Unicode");
            UpdateLayout();body.ApplyTemplate();var host=(ScrollViewer)body.Template.FindName("PART_ContentHost",body);Check(host.ActualHeight-host.Padding.Top-host.Padding.Bottom>=body.FontSize,"texto y cursor tienen altura legible");
            Undo(false);Check(Selected?.Text==old,"deshacer edición de bloque");Undo(true);Check(Selected?.Text.EndsWith("日本語 💜.")==true,"rehacer edición de bloque");
            var after=ProjectCodec.Encode(_project);ViewPicker.SelectedIndex=0;Check(ProjectCodec.Encode(_project)==after&&_textParagraphs[action.Id].Inlines.Count>0,"escritura continua recibe el texto editado sin alterar contenido");ViewPicker.SelectedIndex=3;
            SelectBlock(action.Id);TypePicker.SelectedValue=BlockKind.Dialogue;CharacterPicker.SelectedValue="rika";ModePicker.SelectedValue=VoiceMode.OffScreen;
            Check(Selected is {Kind:BlockKind.Dialogue,CharacterId:"rika",Mode:VoiceMode.OffScreen},"tipo personaje y modalidad modifican el bloque activo");
            Parenthetical_Click(this,new());_blockInputs[(action.Id,"parenthetical")].Text="en voz baja";Check(Selected!.Parenthetical=="en voz baja","acotación separada editable");
            var count=ActiveScene.Blocks.Count;AddBlock();Check(ActiveScene.Blocks.Count==count+1&&Selected is {Kind:BlockKind.Dialogue,CharacterId:"rika",Mode:VoiceMode.OffScreen}&&_blockInputs[(Selected.Id,"text")].IsKeyboardFocused,"añadir bloque hereda tipo personaje voz y enfoca texto");
            var added=Selected!.Id;RemoveBlock(added);Check(ActiveScene.Blocks.Count==count,"eliminar bloque conserva el resto");Undo(false);Check(ActiveScene.Blocks.Any(b=>b.Id==added),"deshacer eliminación recupera bloque");
            InsertTransition("CORTE A:");Check(Selected is {Kind:BlockKind.Transition,Text:"CORTE A:"}&&_blockInputs[(Selected.Id,"text")].TextAlignment==TextAlignment.Right,"transiciones conservan formato y foco en bloques");
            InsertKind(BlockKind.Hud);_blockInputs[(Selected!.Id,"text")].Text="ENSAYO HUD";Check(Selected.Kind==BlockKind.Hud&&Selected.Text=="ENSAYO HUD","HUD editable con delimitadores");
            FontPicker.SelectedItem="Consolas";SetZoom(110);Check(_blockInputs[(Selected.Id,"text")].FontFamily.Source=="Consolas"&&Paper.LayoutTransform is ScaleTransform {ScaleX:1.1},"fuente y zoom funcionan en bloques");SetZoom(100);FontPicker.SelectedItem="Courier New";
            // Confirmar en Drive relee el guion guardado y cambia los objetos en memoria sin redibujar las tarjetas.
            FocusBlock(action.Id);var typed=_blockInputs[(action.Id,"text")];typed.Text="Antes de guardar en Drive.";Check(SaveNow(),"guardado previo a la confirmación de Drive");
            _session.Project=ProjectStore.Read(_path);typed.Text+=" Después.";_blockInputs[(action.Id,"parenthetical")].Text="más bajo";
            Check(ActiveScene.Blocks.Single(b=>b.Id==action.Id) is {Text:"Antes de guardar en Drive. Después.",Parenthetical:"más bajo"},"escribir en bloques tras confirmar Drive llega al guion");
            Check(SaveNow()&&ProjectStore.Read(_path).Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==action.Id).Text=="Antes de guardar en Drive. Después.","lo escrito tras confirmar Drive queda guardado en disco");
            _project=ProjectCodec.Decode(original);_sceneIndex=0;_selected=null;RenderAll();UpdateLayout();CaptureWindow(Path.Combine(folder,"bloques-restaurados.png"));
            var dialogue=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Dialogue);FocusBlock(dialogue.Id);UpdateLayout();CaptureWindow(Path.Combine(folder,"dialogo-restaurado.png"));
            SetWorkspace("people");SetWorkspace("script");Check(_preferences.View==3&&BlockPaper.IsVisible,"volver de fichas conserva vista de bloques");
            ViewPicker.SelectedIndex=1;Check(ReadingView.IsVisible&&!BlockControls.IsVisible,"lectura conserva su vista sin controles de edición");ViewPicker.SelectedIndex=3;
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(s=>s.Spoken)==716&&_project.Scenes.Count==62,"capítulo de 62 escenas y 716 parlamentos intacto");
            _dirty=true;Check(SaveNow()&&ProjectStore.Read(_path).Scenes.Count==62,"guardado y reapertura del proyecto");
            ScriptExport.Markdown(_project,_characters,Path.Combine(folder,"CheatStart.md"));ScriptExport.Docx(_project,_characters,Path.Combine(folder,"CheatStart.docx"));Check(File.Exists(Path.Combine(folder,"CheatStart.docx")),"exportación Word y Markdown disponible");
            Check(LinkedProject.Fingerprint(source)==hash,"Word original intacto");checks.Add($"RESULT: {checks.Count} block checks passed.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"block-checks.txt"),checks);foreach(var session in _sessions)session.Dirty=false;
    }
}
