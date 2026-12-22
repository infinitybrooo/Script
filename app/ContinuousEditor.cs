using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

public partial class MainWindow
{
    private sealed record EditorPart(Guid Id,string Field);
    private bool _documentRendering;
    private readonly Dictionary<Guid,Paragraph> _textParagraphs=[];
    private Popup? _suggestions;
    private ListBox? _suggestionList;
    private Guid _suggestionBlock;
    private Paragraph? _headingParagraph;
    // Dentro de una lista, TextRange antepone la viñeta: se leen solo las partes del párrafo.
    private static string ParagraphText(Paragraph p)=>(p.Parent is ListItem
        ?string.Concat(p.Inlines.Select(i=>i is Run r?r.Text:i is LineBreak?"\n":new TextRange(i.ContentStart,i.ContentEnd).Text))
        :new TextRange(p.ContentStart,p.ContentEnd).Text).Replace("\r\n","\n");
    // Textos de la última pasada: al teclear solo se relee el párrafo tocado. Ante cualquier duda se leen todos.
    private List<(Paragraph Paragraph,object? Tag,string Text)>? _readCache;
    private bool _readFull,_composing,_skipReadCheck;
    private int _partialReads;
    private static string EditedText(Paragraph p)=>p.Inlines.FirstInline is Run {NextInline:null} run?run.Text.Replace("\r\n","\n"):ParagraphText(p);
    // Devuelve el único párrafo cambiado, o null si hay que releerlo todo.
    private Paragraph? EditedParagraph(TextChangedEventArgs e)
    {
        if(_readCache==null||_readFull||_composing||e.UndoAction is UndoAction.Undo or UndoAction.Redo||e.Changes.Count!=1)return null;
        var change=e.Changes.First();
        // Una tecla añade o quita muy pocos símbolos; lo demás (pegar, selecciones, formato) se lee entero.
        if(change.AddedLength+change.RemovedLength==0||change.AddedLength>4||change.RemovedLength>4)return null;
        var start=ScriptEditor.Document.ContentStart.GetPositionAtOffset(change.Offset);
        var edited=start?.Paragraph;
        if(edited?.Tag is not EditorPart {Field:not "label"}||!ReferenceEquals(edited,start!.GetPositionAtOffset(change.AddedLength)?.Paragraph))return null;
        // Los mismos párrafos, en el mismo orden y con la misma identidad que en la pasada anterior.
        var i=0;var found=false;
        foreach(var block in ScriptEditor.Document.Blocks)
        {
            if(i>=_readCache.Count||!ReferenceEquals(block,_readCache[i].Paragraph)||!ReferenceEquals(_readCache[i].Paragraph.Tag,_readCache[i].Tag))return null;
            found|=ReferenceEquals(block,edited);i++;
        }
        return found&&i==_readCache.Count?edited:null;
    }
    private Paragraph MakeParagraph(Guid id,string field,string text,string style="Action")
    {
        var paragraph=new Paragraph(new Run(text)){Tag=new EditorPart(id,field),Margin=new Thickness(0,0,0,16),LineHeight=24};
        if(style=="Scene"){paragraph.FontWeight=FontWeights.Bold;paragraph.Margin=new Thickness(0,0,0,30);}
        if(style=="Character"){paragraph.Margin=new Thickness(100,10,30,0);paragraph.Foreground=DialogueAccent(ActiveScene.Blocks.FirstOrDefault(b=>b.Id==id)?.CharacterId);}
        if(style=="Dialogue")paragraph.Margin=new Thickness(64,0,60,20);
        if(style=="Parenthetical"){paragraph.Margin=new Thickness(82,0,68,0);paragraph.Foreground=(Brush)FindResource("Muted");}
        if(style=="Transition"){paragraph.TextAlignment=TextAlignment.Right;paragraph.Margin=new Thickness(0,12,0,22);}
        if(style=="ScreenHeader"){paragraph.FontWeight=FontWeights.SemiBold;paragraph.Foreground=(Brush)FindResource("Accent");paragraph.Margin=new Thickness(0,14,0,10);}
        if(style=="Note"){paragraph.Foreground=(Brush)FindResource("Muted");paragraph.FontStyle=FontStyles.Italic;}
        return paragraph;
    }
    private static IEnumerable<Paragraph> Paragraphs(Block block)=>block switch
    {
        Paragraph paragraph=>new[]{paragraph},
        List list=>list.ListItems.SelectMany(item=>item.Blocks.SelectMany(Paragraphs)),
        Section section=>section.Blocks.SelectMany(Paragraphs),
        Table table=>table.RowGroups.SelectMany(g=>g.Rows).SelectMany(r=>r.Cells).SelectMany(c=>c.Blocks.SelectMany(Paragraphs)),
        _=>[]
    };
    // Último dibujado COMPLETO. Si falla a medias, lo que sigue en pantalla es de otra escena y no puede escribir en el guion.
    // Se compara por identidad: confirmar Drive sustituye el objeto del guion sin redibujar.
    private (DocumentSession Session,Guid Project,Guid Scene)? _drawn;
    private bool _drawFailed,_redrawing;
    // Al escribir en una vista, la otra queda vieja: se redibuja antes de volver a enseñarla.
    private bool _continuousStale,_blocksStale;
    private bool DrawnCurrent=>_drawn is {} d&&d.Session==_session&&d.Project==_project.Id&&_sceneIndex>=0&&_sceneIndex<_project.Scenes.Count&&d.Scene==ActiveScene.Id;
    private void DrawFailed()
    {
        _drawFailed=true;ScriptEditor.IsReadOnly=HeadingInput.IsReadOnly=true;
        foreach(var box in _blockInputs.Values)box.IsReadOnly=true;
        if(_redrawing){SaveStatus.Text="No se pudo mostrar la escena · editor en solo lectura. Cambia de escena para reintentarlo.";return;}
        Dispatcher.BeginInvoke(()=>
        {
            if(DrawnCurrent)return;
            _redrawing=true;
            try{RenderAll();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            finally{_redrawing=false;}
        });
    }
    // Redibujar sustituye el documento y las tarjetas: sin esto el cursor vuelve al inicio y lo siguiente se escribe en el encabezado.
    private sealed record CaretMark(Guid Id,string Field,int Offset,string Text,List<Guid> Order);
    private CaretMark? MarkCaret()
    {
        if(!DrawnCurrent)return null;
        var scene=ActiveScene.Id;
        if(_preferences.View==3)
        {
            // En bloques solo se restaura si se estaba escribiendo: no se roba el foco.
            var order=BlocksHost.Children.OfType<Border>().Select(card=>(Guid)card.Tag).ToList();
            if(HeadingInput.IsKeyboardFocused)return new(scene,"heading",HeadingInput.CaretIndex,HeadingInput.Text,order);
            return Keyboard.FocusedElement is TextBox {Tag:BlockField field} box&&field.Id==_selected&&_blockInputs.ContainsValue(box)?new(field.Id,field.Field,box.CaretIndex,box.Text,order):null;
        }
        var caret=ScriptEditor.CaretPosition;
        // Si ya se eligió otro bloque por código (ir a un resultado, insertar), el cursor no lo pisa.
        if(caret.Paragraph is not {Tag:EditorPart tag} paragraph||tag.Id!=scene&&tag.Id!=_selected)return null;
        return new(tag.Id,tag.Field,new TextRange(paragraph.ContentStart,caret).Text.Replace("\r\n","\n").Length,ParagraphText(paragraph),
            ScriptEditor.Document.Blocks.SelectMany(Paragraphs).Select(p=>p.Tag).OfType<EditorPart>().Where(t=>t.Field!="heading").Select(t=>t.Id).Distinct().ToList());
    }
    // Lo que cambió antes del cursor lo desplaza; si el cambio lo contiene, queda al final del cambio.
    private static int MapCaret(string before,string after,int offset)
    {
        var prefix=0;while(prefix<before.Length&&prefix<after.Length&&before[prefix]==after[prefix])prefix++;
        var suffix=0;while(suffix<before.Length-prefix&&suffix<after.Length-prefix&&before[^(suffix+1)]==after[^(suffix+1)])suffix++;
        if(offset>=before.Length-suffix)return offset+after.Length-before.Length;
        return offset<=prefix?offset:after.Length-suffix;
    }
    private void RestoreCaret(CaretMark mark)
    {
        var (id,field,offset,text,order)=mark;var wasSelected=_selected==id;var moved=false;
        bool Exists(Guid other)=>ActiveScene.Blocks.Any(b=>b.Id==other);
        if(id!=ActiveScene.Id&&!Exists(id))
        {
            // El bloque ya no existe: final del anterior que quede o, si no, inicio del siguiente.
            var at=order.IndexOf(id);var previous=order.Take(Math.Max(0,at)).LastOrDefault(Exists);var next=order.Skip(at+1).FirstOrDefault(Exists);
            (id,field,offset)=previous!=default?(previous,"text",int.MaxValue):next!=default?(next,"text",0):ActiveScene.Blocks.Count>0?(ActiveScene.Blocks[0].Id,"text",0):(ActiveScene.Id,"heading",0);
            wasSelected=moved=true;
        }
        if(wasSelected&&id!=ActiveScene.Id)_selected=id;
        // Si desapareció solo el campo, el cursor va al inicio del texto del mismo bloque.
        int Place(string now,bool sameField)=>Math.Clamp(moved?offset:sameField?MapCaret(text,now,offset):0,0,now.Length);
        if(_preferences.View==3)
        {
            var box=field=="heading"?HeadingInput:_blockInputs.GetValueOrDefault((id,field));var same=box!=null;
            box??=_blockInputs.GetValueOrDefault((id,"text"));
            if(box==null)return;
            box.Focus();box.CaretIndex=Place(box.Text,same);return;
        }
        var parts=ScriptEditor.Document.Blocks.OfType<Paragraph>().Where(p=>p.Tag is EditorPart t&&t.Id==id).ToList();
        var target=parts.FirstOrDefault(p=>((EditorPart)p.Tag).Field==field);var found=target!=null;
        target??=parts.FirstOrDefault(p=>((EditorPart)p.Tag).Field=="text");
        if(target?.Inlines.FirstInline is Run run)ScriptEditor.CaretPosition=run.ContentStart.GetPositionAtOffset(Place(run.Text,found))??run.ContentEnd;
    }
    // La escena activa se sigue por identidad; si ya no existe, la más cercana.
    private static (int Index,bool Gone) SameScene(ScriptProject before,int index,ScriptProject after)
    {
        if(index<0||index>=before.Scenes.Count)return (index,false);
        int Find(Scene scene)=>after.Scenes.FindIndex(s=>s.Id==scene.Id);
        var at=Find(before.Scenes[index]);if(at>=0)return (at,false);
        foreach(var scene in before.Scenes.Take(index).Reverse().Concat(before.Scenes.Skip(index+1))){at=Find(scene);if(at>=0)return (at,true);}
        return (Math.Clamp(index,0,after.Scenes.Count-1),true);
    }
    private bool Writing=>ScriptEditor.IsKeyboardFocusWithin||HeadingInput.IsKeyboardFocused||Keyboard.FocusedElement is TextBox {Tag:BlockField};
    private void LeaveEditor(){if(!SceneList.Focus())Keyboard.ClearFocus();}
    // Una selección que empieza o acaba fuera del texto se recorta a los textos: ningún campo pasa a otro.
    // Devuelve false si no queda texto que editar; entonces no se toca nada.
    private bool KeepFieldsApart(string? command=null)
    {
        var selection=ScriptEditor.Selection;if(selection.IsEmpty)return !JoinsFields(command);
        var start=selection.Start;var end=selection.End;
        // Seleccionar todo deja los extremos fuera de cualquier párrafo.
        var first=start.Paragraph??start.GetInsertionPosition(LogicalDirection.Forward)?.Paragraph;var last=end.Paragraph??(end=end.GetInsertionPosition(LogicalDirection.Backward)??end).Paragraph;
        if(first==null||last==null)return false;
        if(first==last||IsText(first)&&IsText(last))return true;
        var parts=ScriptEditor.Document.Blocks.SelectMany(Paragraphs).ToList();
        // Seleccionar hasta el principio del renglón siguiente no lo incluye.
        if(new TextRange(last.ContentStart,end).IsEmpty)
        {
            last=parts[parts.IndexOf(last)-1];end=last.ContentEnd;
            if(first==last){selection.Select(start,end);return !selection.IsEmpty||command is not ("Delete" or "DeleteNextWord" or "Backspace" or "DeletePreviousWord");}
        }
        var from=parts.IndexOf(first);var texts=parts.GetRange(from,parts.IndexOf(last)-from+1).Where(IsText).ToList();
        if(texts.Count==0)return false;
        if(!IsText(first))start=texts[0].ContentStart;
        if(!IsText(last))end=texts[^1].ContentEnd;
        selection.Select(start,end);return !selection.IsEmpty;
    }
    private static bool IsText(Paragraph p)=>p.Tag is EditorPart {Field:"text"};
    // Sin selección, borrar en el borde de un campo une dos párrafos: solo se permite entre dos textos.
    private bool JoinsFields(string? command)
    {
        var forward=command is "Delete" or "DeleteNextWord";
        if(!forward&&command is not ("Backspace" or "DeletePreviousWord"))return false;
        var caret=ScriptEditor.CaretPosition;var paragraph=caret.Paragraph;
        if(paragraph==null||!new TextRange(forward?caret:paragraph.ContentStart,forward?paragraph.ContentEnd:caret).IsEmpty)return false;
        var parts=ScriptEditor.Document.Blocks.SelectMany(Paragraphs).ToList();var at=parts.IndexOf(paragraph);
        var other=at<0?null:parts.ElementAtOrDefault(at+(forward?1:-1));
        return other!=null&&!(IsText(paragraph)&&IsText(other));
    }
    private void RenderContinuous()
    {
        _documentRendering=true;
        try
        {
            _suggestions?.SetCurrentValue(Popup.IsOpenProperty,false);_textParagraphs.Clear();
            var doc=new FlowDocument {FontFamily=new FontFamily(_preferences.Font),FontSize=16,Foreground=(Brush)FindResource("Ink"),PagePadding=new Thickness(48,36,48,60),ColumnWidth=10000,Language=System.Windows.Markup.XmlLanguage.GetLanguage("es-MX")};
            _headingParagraph=MakeParagraph(ActiveScene.Id,"heading",ActiveScene.Heading,"Scene");doc.Blocks.Add(_headingParagraph);
            void Label(ScriptBlock b,string caption)
            {
                var p=MakeParagraph(b.Id,"label","","ScreenHeader");
                p.Inlines.Add(new InlineUIContainer(new TextBlock {Text=caption,FontSize=11,Foreground=(Brush)FindResource("Accent"),FontFamily=new FontFamily("Segoe UI"),IsHitTestVisible=false}));doc.Blocks.Add(p);
            }
            var cast=_characters;
            foreach(var b in ActiveScene.Blocks)
            {
                if(b.Kind==BlockKind.Dialogue)
                {
                    doc.Blocks.Add(MakeParagraph(b.Id,"speaker",DialoguePresentation.DisplayCue(b,CharacterNameFor(b.CharacterId)),"Character"));
                    if(b.Parenthetical.Length>0)doc.Blocks.Add(MakeParagraph(b.Id,"parenthetical","("+b.Parenthetical.Trim('(',')')+")","Parenthetical"));
                }
                if(b.Kind is BlockKind.Hud or BlockKind.Subjective or BlockKind.Screen or BlockKind.ObjectText)
                {
                    Label(b,BlockPresentation.Label(b,cast));
                    if(b.Cue.Length>0)doc.Blocks.Add(MakeParagraph(b.Id,"cue",b.Cue));
                }
                var style=b.Kind switch {BlockKind.Dialogue=>"Dialogue",BlockKind.Transition=>"Transition",BlockKind.SequenceStart or BlockKind.SequenceEnd or BlockKind.Camera or BlockKind.SecondaryHeading or BlockKind.Intercut or BlockKind.Montage or BlockKind.Flashback or BlockKind.ReturnToPresent or BlockKind.InsertShot=>"ScreenHeader",BlockKind.Note=>"Note",BlockKind.Imported=>b.ExportStyle,_=>"Action"};
                var body=MakeParagraph(b.Id,"text",b.Text,style);if(BlockPresentation.Resource(b.Kind)){body.Background=ExteriorUi.Brush("Raised");body.BorderBrush=ExteriorUi.Brush("Accent");body.BorderThickness=new Thickness(3,0,0,0);body.Padding=new Thickness(12,8,12,8);}if(b.Kind==BlockKind.Imported&&b.ExportStyle=="Action")Label(b,"SIN CLASIFICAR");doc.Blocks.Add(body);_textParagraphs[b.Id]=body;

            }
            ScriptEditor.Document=doc;_continuousStale=false;
        }
        finally{_documentRendering=false;}
    }
    private void Continuous_TextChanged(object sender,TextChangedEventArgs e)
    {
        // Un cambio que no se procesa deja los textos recordados sin validez.
        if(_documentRendering||_rendering||_baseCharacters==null||!CanWriteDocument()||!DrawnCurrent){_readCache=null;return;}
        var edited=EditedParagraph(e);var cache=_readCache;_readCache=null;_readFull=false;
        // Una lista, tabla o sección ajena no oculta sus párrafos ni autoriza a quitar bloques del guion.
        var nested=ScriptEditor.Document.Blocks.Any(x=>x is not Paragraph);
        var paragraphs=ScriptEditor.Document.Blocks.SelectMany(Paragraphs).ToList();
        var texts=paragraphs.Select((p,i)=>edited==null?ParagraphText(p):ReferenceEquals(p,edited)?EditedText(p):cache![i].Text).ToList();
        if(edited!=null)
        {
            _partialReads++;
            if(_verificationMode&&!_skipReadCheck&&paragraphs.Where((p,i)=>ParagraphText(p)!=texts[i]).Any())
                throw new InvalidOperationException("La lectura parcial del editor continuo difiere de la lectura completa.");
        }
        Func<string?,string>? nameOf=null;
        var old=ActiveScene.Blocks.ToDictionary(b=>b.Id);var next=new List<ScriptBlock>();var updates=new List<Action>();var seenFields=new HashSet<(Guid,string)>();
        for(var index=0;index<paragraphs.Count;index++)
        {
            var p=paragraphs[index];var text=texts[index];var tag=p.Tag as EditorPart;
            if(tag?.Field=="heading")
            {if(text!=ActiveScene.Heading)updates.Add(()=>{ActiveScene.Heading=text;ActiveScene.SourceHeading=null;});continue;}
            if(tag?.Field=="label"&&string.IsNullOrWhiteSpace(text))continue;
            if(tag==null||tag.Field=="label"||!old.ContainsKey(tag.Id)||!seenFields.Add((tag.Id,tag.Field)))
            {
                var added=new ScriptBlock {Kind=BlockKind.Action,Text=text};p.Tag=new EditorPart(added.Id,"text");old[added.Id]=added;next.Add(added);_textParagraphs[added.Id]=p;continue;
            }
            var b=old[tag.Id];
            if(!next.Contains(b))next.Add(b);
            string value=tag.Field=="parenthetical"?text.Trim().Trim('(',')'):text;
            var current=tag.Field switch {"speaker"=>DialoguePresentation.DisplayCue(b,(nameOf??=CharacterNames())(b.CharacterId)),"parenthetical"=>b.Parenthetical,"cue"=>b.Cue,_=>b.Text};
            if(value==current)continue;
            updates.Add(()=>
            {
                b.SourceLines=null;
                switch(tag.Field)
                {
                    case "speaker":
                        b.SpeakerCue=value;
                        var name=System.Text.RegularExpressions.Regex.Replace(value,@"\s*\([^)]*\)\s*$","").Trim();
                        if(!DialoguePresentation.HasIncidentalId(b.CharacterId)){
                            var prior=CharacterFor(b.CharacterId);
                            var pool=DossierCast;
                            if(prior!=null&&!CharacterHierarchy.HasDossier(prior))pool=pool.Append(prior).ToList();
                            b.CharacterId=pool.FirstOrDefault(c=>c.Name.Equals(name,StringComparison.OrdinalIgnoreCase)||c.FullName.Equals(name,StringComparison.OrdinalIgnoreCase))?.Id;
                        }
                        break;
                    case "parenthetical":b.Parenthetical=value;break;
                    case "cue":b.Cue=value;break;
                    default:b.Text=value;break;
                }
            });
        }
        _readCache=paragraphs.Select((p,i)=>(p,(object?)p.Tag,texts[i])).ToList();
        // Removing a body while leaving its speaker/header must remove the spoken text as well.
        if(nested)for(var i=0;i<ActiveScene.Blocks.Count;i++)if(!next.Contains(ActiveScene.Blocks[i]))next.Insert(Math.Min(i,next.Count),ActiveScene.Blocks[i]);
        foreach(var b in next.Where(b=>!nested&&ActiveScene.Blocks.Contains(b)))
        {
            if(!seenFields.Contains((b.Id,"text"))&&b.Text.Length>0)updates.Add(()=>{b.Text="";b.SourceLines=null;});
            if(!seenFields.Contains((b.Id,"parenthetical"))&&b.Parenthetical.Length>0)updates.Add(()=>{b.Parenthetical="";b.SourceLines=null;});
            if(!seenFields.Contains((b.Id,"cue"))&&b.Cue.Length>0)updates.Add(()=>{b.Cue="";b.SourceLines=null;});
        }
        var structure=!ActiveScene.Blocks.Select(b=>b.Id).SequenceEqual(next.Select(b=>b.Id));
        if(updates.Count==0&&!structure)return;
        Capture("continuous:"+ActiveScene.Id+":"+(_selected?.ToString()??"heading"));
        foreach(var update in updates)update();ActiveScene.Blocks=next;
        var currentTag=ScriptEditor.CaretPosition.Paragraph?.Tag as EditorPart;
        if(currentTag!=null&&next.Any(b=>b.Id==currentTag.Id))_selected=currentTag.Id;
        _documentRendering=true;_rendering=true;
        try{HeadingInput.Text=ActiveScene.Heading;RefreshSceneLabels();}
        finally{_rendering=false;_documentRendering=false;}
        _blocksStale=true;Changed();RefreshSuggestions();
    }
    private void RefreshSceneLabels()
    {
        var labels=_project.Scenes.Select((s,i)=>ScriptText.Heading(_project,i)).ToList();
        if(SceneList.ItemsSource is not IEnumerable<string> shown||!shown.SequenceEqual(labels))SceneList.ItemsSource=labels;
        SceneList.SelectedIndex=_sceneIndex;
        SceneCount.Text=$"{_project.Scenes.Count} escenas · {ScriptText.DocumentLabel(_project)}";
    }
    private void Continuous_SelectionChanged(object sender,RoutedEventArgs e)
    {
        if(_rendering||_documentRendering||_preferences.View!=0)return;
        if(ScriptEditor.CaretPosition.Paragraph?.Tag is EditorPart tag&&ActiveScene.Blocks.Any(b=>b.Id==tag.Id))SelectBlock(tag.Id);
        if(_suggestions?.IsOpen==true&&ScriptEditor.CaretPosition.Paragraph?.Tag is not EditorPart {Field:"speaker"})_suggestions.IsOpen=false;
    }
    private void FocusContinuous(Guid id,string field="text",int offset=-1,int length=0)
    {
        if(_preferences.View==3){FocusBlock(id,field,offset,length);return;}
        var p=ScriptEditor.Document.Blocks.OfType<Paragraph>().FirstOrDefault(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field==field);if(p==null)return;
        ScriptEditor.Focus();var pointer=p.ContentStart;
        if(offset>=0){var run=p.Inlines.OfType<Run>().FirstOrDefault();if(run!=null)pointer=run.ContentStart.GetPositionAtOffset(Math.Min(offset,run.Text.Length))??pointer;}
        else pointer=p.ContentEnd;
        ScriptEditor.CaretPosition=pointer;if(length>0)ScriptEditor.Selection.Select(pointer,pointer.GetPositionAtOffset(length)??pointer);p.BringIntoView();
    }
    private void Continuous_KeyDown(object sender,KeyEventArgs e)
    {
        _composing=e.Key==Key.ImeProcessed;
        if(!DrawnCurrent){e.Handled=e.Key is Key.Enter or Key.Tab;return;}
        if(_suggestions?.IsOpen==true&&e.Key is Key.Down or Key.Up or Key.Escape or Key.Tab or Key.Enter)
        {
            e.Handled=true;if(e.Key==Key.Escape){_suggestions.IsOpen=false;return;}
            if(e.Key is Key.Down or Key.Up){_suggestionList!.SelectedIndex=Math.Clamp(_suggestionList.SelectedIndex+(e.Key==Key.Down?1:-1),0,_suggestionList.Items.Count-1);return;}
            AcceptSuggestion();return;
        }
        if(e.Key==Key.Tab&&Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {e.Handled=true;var kinds=Kinds.Where(k=>k.Key!=BlockKind.Imported).Select(k=>k.Key).ToList();var i=kinds.IndexOf(Selected?.Kind??BlockKind.Action);var n=(i+(Keyboard.Modifiers==ModifierKeys.Shift?-1:1)+kinds.Count)%kinds.Count;TypePicker.SelectedValue=kinds[n];if(Selected!=null){if(Selected.Kind==BlockKind.Dialogue)FocusSpeaker(Selected.Id);else FocusContinuous(Selected.Id);}return;}
        if(e.Key!=Key.Enter||Keyboard.Modifiers!=ModifierKeys.None)return;
        e.Handled=true;
        if(!ScriptEditor.Selection.IsEmpty&&(!CanWriteDocument()||!KeepFieldsApart()))return;
        if(ScriptEditor.CaretPosition.Paragraph?.Tag is not EditorPart tag)return;
        if(tag.Field=="heading"){if(ActiveScene.Blocks.Count==0)InsertKind(BlockKind.Action);else FocusContinuous(ActiveScene.Blocks[0].Id);return;}
        if(tag.Field is "speaker" or "parenthetical" or "cue"){FocusContinuous(tag.Id);return;}
        if(tag.Field=="label"){FocusContinuous(tag.Id);return;}
        if(!ScriptEditor.Selection.IsEmpty)ScriptEditor.Selection.Text="";
        // Borrar la selección puede quitar bloques: se parte el que tiene ahora el cursor.
        var para=ScriptEditor.CaretPosition.Paragraph;
        if(para?.Tag is not EditorPart {Field:"text"} current||ActiveScene.Blocks.FirstOrDefault(b=>b.Id==current.Id) is not { } block)return;
        var tail=new TextRange(ScriptEditor.CaretPosition,para.ContentEnd).Text.Replace("\r\n","\n");
        var head=new TextRange(para.ContentStart,ScriptEditor.CaretPosition).Text.Replace("\r\n","\n");
        Mutate(()=>
        {
            block.Text=head;block.SourceLines=null;var added=new ScriptBlock {Kind=BlockKind.Action,Text=tail};var index=ActiveScene.Blocks.IndexOf(block);ActiveScene.Blocks.Insert(index+1,added);_selected=added.Id;
        });FocusContinuous(_selected!.Value);
    }
    private void RefreshSuggestions()
    {
        if(ScriptEditor.CaretPosition.Paragraph?.Tag is not EditorPart {Field:"speaker"} tag){if(_suggestions!=null)_suggestions.IsOpen=false;return;}
        var query=ParagraphText(ScriptEditor.CaretPosition.Paragraph).Trim();if(query.Length==0){if(_suggestions!=null)_suggestions.IsOpen=false;return;}
        var matches=DossierCast.Where(c=>c.Name.StartsWith(query,StringComparison.OrdinalIgnoreCase)||c.FullName.StartsWith(query,StringComparison.OrdinalIgnoreCase)).Take(7).ToList();
        if(matches.Count==0||matches.Any(c=>c.Name.Equals(query,StringComparison.OrdinalIgnoreCase))){if(_suggestions!=null)_suggestions.IsOpen=false;return;}
        if(_suggestions==null)
        {
            _suggestionList=new ListBox {MinWidth=220,MaxHeight=260,DisplayMemberPath="Name",Background=(Brush)FindResource("Panel")};
            _suggestions=new Popup {PlacementTarget=ScriptEditor,Placement=PlacementMode.Relative,StaysOpen=false,AllowsTransparency=true,Child=new Border {Child=_suggestionList,Padding=new Thickness(6),Background=(Brush)FindResource("Panel"),BorderBrush=(Brush)FindResource("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8)}};
            _suggestionList.PreviewMouseLeftButtonUp+=(_,_)=>AcceptSuggestion();
        }
        _suggestionBlock=tag.Id;_suggestionList!.ItemsSource=matches;_suggestionList.SelectedIndex=0;
        var rect=ScriptEditor.CaretPosition.GetCharacterRect(LogicalDirection.Forward);_suggestions.HorizontalOffset=rect.Left;_suggestions.VerticalOffset=rect.Bottom+6;_suggestions.IsOpen=true;
    }
    private void AcceptSuggestion()
    {
        if(_suggestionList?.SelectedItem is not Character person)return;_suggestions!.IsOpen=false;
        var block=ActiveScene.Blocks.FirstOrDefault(b=>b.Id==_suggestionBlock);if(block==null)return;
        Mutate(()=>{block.CharacterId=person.Id;block.SpeakerCue=null;block.SourceLines=null;_selected=block.Id;});FocusContinuous(block.Id);
    }
    private void FocusSpeaker(Guid id)
    {
        if(_preferences.View==3){SelectBlock(id);CharacterPicker.Focus();CharacterPicker.IsDropDownOpen=true;return;}
        var p=ScriptEditor.Document.Blocks.OfType<Paragraph>().FirstOrDefault(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field=="speaker");if(p==null)return;
        ScriptEditor.Focus();ScriptEditor.Selection.Select(p.ContentStart,p.ContentEnd);p.BringIntoView();
    }
    private void Parenthetical_Click(object sender,RoutedEventArgs e)
    {
        if(Selected is not {Kind:BlockKind.Dialogue} b)return;
        if(b.Parenthetical.Length==0)Mutate(()=>b.Parenthetical=" ");FocusContinuous(b.Id,"parenthetical",1);
    }
}
