from pathlib import Path
root=Path(__file__).resolve().parents[1]/'app'
p=root/'MainWindow.xaml.cs'
s=p.read_text(encoding='utf-8-sig')
s=s.replace('new(BlockKind.Imported,"Recurso importado")','new(BlockKind.Transition,"Transición"),new(BlockKind.SequenceStart,"Inicio de secuencia"),new(BlockKind.SequenceEnd,"Fin de secuencia"),new(BlockKind.Camera,"Plano / cámara"),new(BlockKind.Imported,"Recurso importado")')
s=s.replace('InitializeDesktopFeatures();LoadCharacterLibrary();BuildCommandMenu();','InitializeDesktopFeatures();LoadCharacterLibrary();BuildCommandMenu();InitializeStudio();')
s=s.replace('Estudio 0.5','Estudio 0.6')
s=s.replace('        BlocksHost.Children.Clear();\n        foreach(var block in ActiveScene.Blocks) BlocksHost.Children.Add(BuildBlock(block));','        RenderContinuous();RefreshSceneLabels();')
start=s.index('    private Border BuildBlock(')
end=s.index('    private string CharacterNameFor',start)
s=s[:start]+s[end:]
start=s.index('        foreach(Border border in BlocksHost.Children)')
end=s.index('        var b=Selected;',start)
s=s[:start]+s[end:]
s=s.replace('        CharacterPicker.IsEnabled = b?.Kind is BlockKind.Dialogue or BlockKind.Subjective;','        DialogueOptions.Visibility=b?.Kind is BlockKind.Dialogue or BlockKind.Subjective?Visibility.Visible:Visibility.Collapsed;\n        CharacterPicker.IsEnabled = b?.Kind is BlockKind.Dialogue or BlockKind.Subjective;')
s=s.replace('            BlockKind.Note=>','            BlockKind.Transition=>"Corte o transición escrita. No añade una escena ni un parlamento. El texto se conserva al exportar.",\n            BlockKind.SequenceStart or BlockKind.SequenceEnd=>"Delimita una secuencia. Sus acciones y diálogos siguen siendo elementos independientes.",\n            BlockKind.Note=>')
start=s.index('        var border=BlocksHost.Children.OfType<Border>().First(x=>(Guid)x.Tag==block.Id);')
end=s.index('\n    }',start)
s=s[:start]+'        FocusContinuous(block.Id);'+s[end:]
start=s.index('        _focus=!_focus;Navigation.Visibility=Inspector.Visibility=')
end=s.index('\n    }',start)
s=s[:start]+'''        _focus=!_focus;ApplyPanelLayout();
        FocusButton.ToolTip=_focus?"Salir de concentración · F11":"Concentración · F11";
        if(_workspace=="script")ScriptEditor.Focus();'''+s[end:]
s=s.replace('        if(Keyboard.Modifiers==ModifierKeys.Alt&&e.Key==Key.Home)', '        if(e.Key==Key.F11){e.Handled=true;Focus_Click(FocusButton,new());return;}\n        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.P){e.Handled=true;ShowPalette();return;}\n        if(Keyboard.Modifiers==ModifierKeys.Alt&&e.Key==Key.Home)')
# Metadata controls are dialog backing fields; keyboard undo remains local to forms.
s=s.replace('        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.Z)', '        if(Keyboard.FocusedElement is TextBox && e.Key is Key.Z or Key.Y or Key.A or Key.C or Key.X or Key.V)return;\n        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.Z)')
s=s.replace('            var selectedBorder=BlocksHost.Children.OfType<Border>().First(b=>(Guid)b.Tag==_selected);\n            var textBox=((StackPanel)selectedBorder.Child).Children.OfType<TextBox>().Last();\n            textBox.Text+=" Ensayo ñ 日本語 💜.";', '            var paragraph=_textParagraphs[_selected!.Value];\n            paragraph.Inlines.Add(new System.Windows.Documents.Run(" Ensayo ñ 日本語 💜."));')
s=s.replace('Check(Navigation.Visibility==Visibility.Visible&&Inspector.Visibility==Visibility.Visible,"salir de concentración recupera paneles")','Check(Navigation.Visibility==Visibility.Visible&&Inspector.Visibility==Visibility.Collapsed,"salir de concentración recupera paneles previos")')
s=s.replace('CheckMode','CheckMode')
p.write_text(s,encoding='utf-8')
p=root/'Core/ScriptModel.cs';s=p.read_text(encoding='utf-8-sig').replace('Sound, Note, Imported }','Sound, Note, Imported, Transition, SequenceStart, SequenceEnd, Camera }')
s=s.replace('= 3;','= 4;').replace('(1 or 2 or 3)','(1 or 2 or 3 or 4)').replace('p.SchemaVersion=3','p.SchemaVersion=4')
s=s.replace('                    case BlockKind.Sound:', '                    case BlockKind.Transition: result.Add(new("Transition",b.Text));break;\n                    case BlockKind.SequenceStart: result.Add(new("ScreenHeader",b.Text));break;\n                    case BlockKind.SequenceEnd: result.Add(new("ScreenEnd",b.Text));break;\n                    case BlockKind.Camera: result.Add(new("Action",b.Text));break;\n                    case BlockKind.Sound:')
p.write_text(s,encoding='utf-8')
p=root/'Tests/Program.cs';s=p.read_text(encoding='utf-8-sig').replace('copy.SchemaVersion=4','copy.SchemaVersion=99');p.write_text(s,encoding='utf-8')
p=root/'CommandTools.cs';s=p.read_text(encoding='utf-8-sig')
s=s.replace('"Bloques editables","Lectura continua","Estructura"','"Escritura continua","Lectura","Estructura"')
s=s.replace('Item(file,"Inicio",','Item(file,"Datos del guion…","",ShowMetadata);Item(file,"Inicio",')
s=s.replace('var insert=Group("_Insertar");','Item(view,"Escenas","",()=>Navigation_Click(this,new()));Item(view,"Contexto","",()=>Context_Click(this,new()));Item(view,"Concentración","F11",()=>Focus_Click(FocusButton,new()));\n        var insert=Group("_Insertar");')
s=s.replace('        var script=Group("_Guion");','        AddScreenplayMenus(insert,Item);\n        var script=Group("_Guion");')
s=s.replace('()=>InspectorTabs.SelectedIndex=1','()=>{_contextOpen=true;InspectorTabs.SelectedIndex=1;ApplyPanelLayout();}')
s=s.replace('        if(BlocksHost.Children.OfType<Border>().FirstOrDefault(b=>(Guid)b.Tag==block.Id)?.Child is StackPanel panel)panel.Children.OfType<TextBox>().LastOrDefault()?.Focus();','        SetWorkspace("script");FocusContinuous(block.Id,kind==BlockKind.Dialogue?"speaker":"text");')
s=s.replace('        var border=BlocksHost.Children.OfType<Border>().Single(b=>(Guid)b.Tag==hit.Block);border.BringIntoView();\n        var box=((StackPanel)border.Child).Children.OfType<TextBox>().Last();box.Focus();box.Select(hit.Position,length);','        SetWorkspace("script");FocusContinuous(hit.Block,"text",hit.Position,length);')
p.write_text(s,encoding='utf-8')
p=root/'ChapterVerification.cs';s=p.read_text(encoding='utf-8-sig').replace('var block=Selected!;var editable=BlocksHost.Children.OfType<Border>().Select(b=>b.Child).OfType<StackPanel>().SelectMany(p=>p.Children.OfType<TextBox>()).Last();\n            editable.Text="Ensayo independiente de la pestaña B.";', 'var block=Selected!;_textParagraphs[block.Id].Inlines.Clear();_textParagraphs[block.Id].Inlines.Add(new System.Windows.Documents.Run("Ensayo independiente de la pestaña B."));');p.write_text(s,encoding='utf-8')
p=root/'FeatureVerification.cs';s=p.read_text(encoding='utf-8-sig')
s=s.replace('            var actionText=((StackPanel)((Border)BlocksHost.Children[0]).Child).Children.OfType<TextBox>().Last();\n            Check(actionText.ActualHeight>60&&Paper.ActualWidth<EditorScroll.ActualWidth,"el editor mantiene el ajuste de línea a zoom 100 %");','            Check(ScriptEditor.Document.Blocks.Count>ActiveScene.Blocks.Count&&Paper.ActualWidth<EditorScroll.ActualWidth,"documento continuo con estilos y ajuste al ancho");')
s=s.replace('RenderAll();var tinted=BlocksHost.Children.OfType<Border>().Single(b=>(Guid)b.Tag==_selected);\n            Check(tinted.BorderThickness.Left==4&&((SolidColorBrush)tinted.BorderBrush).Color==Color.FromRgb(138,190,255),"color de personaje distingue su diálogo en el editor");','RenderAll();var tinted=ScriptEditor.Document.Blocks.OfType<System.Windows.Documents.Paragraph>().First(p=>p.Tag is EditorPart t&&t.Id==_selected&&t.Field=="speaker");\n            Check(((SolidColorBrush)tinted.Foreground).Color==Color.FromRgb(138,190,255),"color de personaje distingue su nombre sin encerrar el diálogo");')
s=s.replace('v0.5 checks','v0.6 checks');p.write_text(s,encoding='utf-8')
p=root/'CheatGuys.Script.csproj';s=p.read_text(encoding='utf-8-sig').replace('<Version>0.5.0','<Version>0.6.0');p.write_text(s,encoding='utf-8')
