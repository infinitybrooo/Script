using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Xml.Linq;
using CheatGuys.Script.Core;
namespace CheatGuys.Script;
public partial class MainWindow
{
    private void RunRedesignChecks(string source,string folder)
    {
        Directory.CreateDirectory(folder);var checks=new List<string>();
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks.Add("PASS: "+label);}
        try
        {
            var hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)));
            _project=DocxImporter.Import(source,_baseCharacters);_path=Path.Combine(folder,"CheatStart.cgs.json");AcquireInitialLock();_dirty=true;RenderAll();Check(SaveNow(),"guardado inicial de la copia de prueba");
            var chapter=ProjectCodec.Encode(_project);Continuous_TextChanged(ScriptEditor,new TextChangedEventArgs(TextBox.TextChangedEvent,UndoAction.None));
            Check(ProjectCodec.Encode(_project)==chapter,"reconstruir el documento no cambia ningún texto ni la procedencia importada");
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==716,"capítulo de prueba conserva 716 parlamentos");
            Check(ScriptEditor.Document.Blocks.OfType<Paragraph>().All(p=>p.BorderThickness==new Thickness(0)),"sin recuadros de formulario por parlamento");
            Check(Inspector.Visibility==Visibility.Collapsed,"contexto cerrado al iniciar");
            var first=ActiveScene.Blocks[0];var second=ActiveScene.Blocks[1];
            ScriptEditor.Selection.Select(_textParagraphs[first.Id].ContentStart,_textParagraphs[second.Id].ContentEnd);
            Check(ScriptEditor.Selection.Text.Contains(first.Text)&&ScriptEditor.Selection.Text.Contains(second.Text),"selección continua entre dos elementos");
            ScriptEditor.Selection.Text="Ensayo transversal ñ 日本語.";
            Check(ActiveScene.Blocks.Select(b=>b.Text).Any(t=>t.Contains("Ensayo transversal")),"sustituir selección entre elementos actualiza el modelo");
            Undo(false);Check(ProjectCodec.Encode(_project).Replace("\r","").Contains("CheatStart"),"deshacer edición continua recupera el guion");
            _project=ProjectCodec.Decode(chapter);RenderAll();
            var speech=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Dialogue);_selected=speech.Id;RenderAll();
            var oldText=speech.Text;_textParagraphs[speech.Id].Inlines.Add(new Run("\nEnsayo de salto.\n"));
            Check(speech.Text==oldText+"\nEnsayo de salto.\n","saltos internos y salto final se conservan literalmente");
            var untouched=ActiveScene.Blocks.First(b=>b.Id!=speech.Id);
            Check(untouched.SourceLines!=null,"editar un diálogo conserva los párrafos importados de otros elementos");
            Undo(false);Check(Selected!.Text==oldText,"deshacer recupera texto multilineal original");
            var before=ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken);
            InsertTransition("CORTE A NEGRO.");Check(Selected!.Kind==BlockKind.Transition,"transición tiene tipo semántico propio");
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==before,"transiciones no inflan diálogos");
            Check(ScriptText.Lines(_project,_characters).Any(l=>l.Style=="Transition"&&l.Text=="CORTE A NEGRO."),"transición llega a la salida con estilo propio");
            InsertSequence("MONTAJE");var seq=ActiveScene.Blocks;var body=seq.FindIndex(b=>b.Id==_selected);
            Check(seq[body-1].Kind==BlockKind.SequenceStart&&seq[body+1].Kind==BlockKind.SequenceEnd,"montaje inserta límites y cuerpo independiente");
            TypePicker.SelectedValue=BlockKind.Dialogue;var montageSpeech=Selected!;_textParagraphs[montageSpeech.Id].Inlines.Add(new Run("Parlamento de ensayo dentro de montaje."));
            Check(ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==before+1,"diálogo dentro de montaje cuenta exactamente una vez");
            InsertSoundBridge("J-CUT · AUDIO ANTICIPADO: ensayo.");
            Check(Selected!.Kind==BlockKind.Sound&&ScriptStatistics.Calculate(_project,_characters).Sum(x=>x.Spoken)==before+1,"puente de sonido se conserva separado del diálogo");
            ScriptExport.Docx(_project,_characters,Path.Combine(folder,"transiciones.docx"));ScriptExport.Pdf(_project,_characters,Path.Combine(folder,"transiciones.pdf"));ScriptExport.Markdown(_project,_characters,Path.Combine(folder,"transiciones.md"));
            using(var zip=ZipFile.OpenRead(Path.Combine(folder,"transiciones.docx")))
            {using var stream=zip.GetEntry("word/styles.xml")!.Open();var styles=XDocument.Load(stream);XNamespace w="http://schemas.openxmlformats.org/wordprocessingml/2006/main";Check(styles.Descendants(w+"style").Any(s=>(string?)s.Attribute(w+"styleId")=="Transition"&&s.Descendants(w+"jc").Any(j=>(string?)j.Attribute(w+"val")=="right")),"Word define el estilo de transición alineado a la derecha");}
            Check(File.ReadAllText(Path.Combine(folder,"transiciones.md")).Contains("FIN DE MONTAJE")&&File.ReadAllText(Path.Combine(folder,"transiciones.md")).Contains("CORTE A NEGRO."),"Markdown conserva límites y transiciones para IA");
            _project=ProjectCodec.Decode(chapter);_sceneIndex=0;RenderAll();var total=_project.Scenes.Count;var ids=ActiveScene.Blocks.Select(b=>b.Id).ToList();_selected=ids[1];SplitScene();
            Check(_project.Scenes.Count==total+1&&_project.Scenes[0].Blocks.Count==1&&ids.All(id=>_project.Scenes.Take(2).SelectMany(s=>s.Blocks).Any(b=>b.Id==id)),"dividir escena conserva orden y todas las identidades");
            Undo(false);Check(_project.Scenes.Count==total,"deshacer división recupera las escenas");_sceneIndex=0;RenderAll();DuplicateScene();
            Check(_project.Scenes.Count==total+1&&_project.Scenes.SelectMany(s=>s.Blocks).Select(b=>b.Id).Distinct().Count()==_project.Scenes.Sum(s=>s.Blocks.Count),"duplicar escena crea identidades nuevas");
            _project=ProjectCodec.Decode(chapter);_sceneIndex=0;_selected=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Dialogue).Id;RenderAll();
            var action=ActiveScene.Blocks.First(b=>b.Kind==BlockKind.Action);_selected=action.Id;RenderAll();var originalAction=action.Text;
            FocusContinuous(action.Id,"text",12);Continuous_KeyDown(ScriptEditor,new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this)!,0,Key.Enter){RoutedEvent=Keyboard.PreviewKeyDownEvent});
            Check(ActiveScene.Blocks[0].Text==originalAction[..12]&&ActiveScene.Blocks[1].Text==originalAction[12..],"Enter divide el texto en el punto del cursor sin pérdida");Undo(false);_sceneIndex=0;RenderAll();
            InsertKind(BlockKind.Dialogue);Check(ScriptEditor.Selection.Text==CharacterNameFor(Selected!.CharacterId),"nuevo diálogo selecciona el nombre para sustituirlo");
            ScriptEditor.Selection.Text="RI";RefreshSuggestions();Check(_suggestionList?.Items.Cast<Character>().Any(c=>c.Id=="rika")==true,"autocompletado encuentra a Rika desde el nombre escrito");
            _suggestionList!.SelectedItem=_suggestionList.Items.Cast<Character>().First(c=>c.Id=="rika");AcceptSuggestion();Check(Selected!.CharacterId=="rika"&&Selected.SpeakerCue==null,"aceptar sugerencia asigna identidad estable");
            _project=ProjectCodec.Decode(chapter);_sceneIndex=0;RenderAll();
            var excerpt=ProjectCodec.Clone(_project);excerpt.Scenes=[excerpt.Scenes[4]];excerpt.SceneNumberOffset=4;Check(ScriptText.Heading(excerpt,0).StartsWith("01.05"),"exportar una escena aislada mantiene su número original");
            var invalid=new ScriptProject {Scenes=[new Scene {Blocks=[new ScriptBlock {Kind=BlockKind.SequenceStart,Text="MONTAJE"},new ScriptBlock {Kind=BlockKind.Transition}]}]};Check(ScriptValidation.Check(invalid).Count==2,"revisión detecta secuencia sin cierre y transición vacía");
            var character=_characters.First(c=>c.Id=="akane");var edited=System.Text.Json.JsonSerializer.Deserialize<Character>(System.Text.Json.JsonSerializer.Serialize(character))!;edited.Notes="Ensayo de alcance local";SaveCharacter(edited,false);
            Check(_project.Characters.Any(c=>c.Id==edited.Id&&c.Notes==edited.Notes)&&!_library.Any(c=>c.Id==edited.Id&&c.Notes==edited.Notes),"editar ficha solo en proyecto no contamina biblioteca");
            _project=ProjectCodec.Decode(chapter);RenderAll();SetWorkspace("people");UpdateLayout();Check(PeopleHost.Content is CharacterPanel {IsEditing:false},"personajes abre en lectura dentro del espacio de trabajo");CaptureWindow(Path.Combine(folder,"personajes.png"));
            ((CharacterPanel)PeopleHost.Content).BeginEdit();UpdateLayout();CaptureWindow(Path.Combine(folder,"personaje-edicion.png"));Check(((CharacterPanel)PeopleHost.Content).CanLeave(),"salir de una ficha sin cambios no pide confirmación");
            SetWorkspace("structure");UpdateLayout();Check(OutlineHost.Children.Count==62,"estructura presenta las 62 escenas");CaptureWindow(Path.Combine(folder,"estructura.png"));
            SetWorkspace("references");UpdateLayout();Check(ReferencesHost.Children.Count>5,"referencias reúne origen y estado local de Drive");CaptureWindow(Path.Combine(folder,"referencias.png"));
            SetWorkspace("script");_contextOpen=true;_navOpen=true;Width=1440;UpdateLayout();ApplyPanelLayout();Focus_Click(FocusButton,new());Focus_Click(FocusButton,new());
            Check(Navigation.Visibility==Visibility.Visible&&Inspector.Visibility==Visibility.Visible,"concentración restaura la configuración previa de paneles");
            Width=1100;UpdateLayout();ApplyPanelLayout();Check(Navigation.Visibility==Visibility.Collapsed&&Inspector.Visibility==Visibility.Visible,"ventana estrecha prioriza un solo panel");
            _contextOpen=false;ApplyPanelLayout();
            foreach(var width in new[]{960,1280,1600})
            {
                Width=width;Height=850;UpdateLayout();SizePaper();UpdateLayout();
                Check(Paper.ActualWidth*_preferences.Zoom/100<=EditorScroll.ActualWidth&&ScriptEditor.ActualWidth>200,$"documento ajustado sin desbordamiento horizontal a {width} DIP");CaptureWindow(Path.Combine(folder,$"guion-{width}.png"));
            }
            Width=1440;UpdateLayout();SetZoom(180);UpdateLayout();Check(Paper.ActualWidth*1.8<=EditorScroll.ActualWidth,"zoom 180 % ajusta el ancho sin cortar el documento");SetZoom(100);
            var snapshot=ProjectCodec.Encode(_project);ViewPicker.SelectedIndex=1;ViewPicker.SelectedIndex=0;Check(ProjectCodec.Encode(_project)==snapshot,"cambiar lectura y escritura no altera datos");
            _sceneIndex=0;RenderAll();UpdateLayout();CaptureWindow(Path.Combine(folder,"guion.png"));
            var home=CreateHome();home.Show();CaptureOther(home,Path.Combine(folder,"inicio.png"));home.Close();
            var export=new ExportWindow(_project,_characters,_sceneIndex,(_,_,_)=>{}){Owner=this};export.Show();CaptureOther(export,Path.Combine(folder,"exportar.png"));export.Close();
            Check(SaveNow(),"guardado final de la copia de prueba");Check(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(source)))==hash,"Word de origen permanece idéntico tras todas las pruebas");
            checks.Add($"RESULT: {checks.Count} redesign checks passed. No live Drive sync or physical DPI setting changes tested.");
        }
        catch(Exception ex){checks.Add("FAILED: "+ex);}
        File.WriteAllLines(Path.Combine(folder,"redesign-checks.txt"),checks);
        foreach(var session in _sessions)session.Dirty=false;
    }
}
