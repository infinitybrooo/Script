from pathlib import Path
import zipfile
root=Path(__file__).resolve().parents[1]
app=root/'app'
with zipfile.ZipFile(root/'backups/pre-blocks-0.8.zip','w',zipfile.ZIP_DEFLATED) as z:
    for p in app.glob('*'):
        if p.is_file():z.write(p,p.name)
def edit(name,old,new):
    p=app/name;s=p.read_text(encoding='utf-8-sig');assert old in s,(name,old[:90]);p.write_text(s.replace(old,new),encoding='utf-8')
edit('MainWindow.xaml','<RowDefinition Height="38"/><RowDefinition Height="*"/>','<RowDefinition Height="38"/><RowDefinition Height="Auto"/><RowDefinition Height="*"/>')
p=app/'MainWindow.xaml';s=p.read_text(encoding='utf-8')
start=s.index('    <TextBlock Text="ELEMENTO ACTIVO"');end=s.index('    <Border Height="1"',start)
s=s[:start]+s[end:]
hidden=s.index('  <Grid Visibility="Collapsed">');s=s[:hidden]+'''  <Grid Visibility="Collapsed"><TextBox x:Name="TitleInput" TextChanged="Metadata_Changed"/><TextBox x:Name="EpisodeInput" TextChanged="Metadata_Changed"/><ComboBox x:Name="SeasonPicker" SelectionChanged="Season_Changed"/><TextBlock x:Name="DocumentTitle"/></Grid>
 </Grid>
</Window>
'''
toolbar='''    <Border x:Name="WritingTools" Grid.Row="1" BorderBrush="{StaticResource Line}" BorderThickness="0,0,0,1" Padding="16,8" Background="{StaticResource Panel}"><StackPanel>
     <WrapPanel x:Name="BlockControls" VerticalAlignment="Center">
      <StackPanel Margin="0,0,10,0"><TextBlock Text="Bloque activo / nuevo" FontSize="11" Foreground="{StaticResource Muted}" Margin="3,0,0,4"/><ComboBox x:Name="TypePicker" Width="175" SelectionChanged="Type_Changed" AutomationProperties.Name="Tipo de bloque"/></StackPanel>
      <StackPanel Margin="0,0,10,0"><TextBlock Text="Personaje" FontSize="11" Foreground="{StaticResource Muted}" Margin="3,0,0,4"/><ComboBox x:Name="CharacterPicker" Width="165" IsEditable="True" IsTextSearchEnabled="True" TextSearch.TextPath="Name" SelectionChanged="Character_Changed" AutomationProperties.Name="Personaje del bloque"/></StackPanel>
      <StackPanel Margin="0,0,10,0"><TextBlock Text="Modalidad de voz" FontSize="11" Foreground="{StaticResource Muted}" Margin="3,0,0,4"/><ComboBox x:Name="ModePicker" Width="155" SelectionChanged="Mode_Changed" AutomationProperties.Name="Modalidad de voz"/></StackPanel>
      <WrapPanel VerticalAlignment="Bottom" Margin="0,17,0,0"><Button Content="+ Bloque" Click="AddBlock_Click" Style="{StaticResource PrimaryButton}" ToolTip="Insertar después del bloque activo · Ctrl+Enter"/><Button Content="Deshacer" Click="Undo_Click" Style="{StaticResource QuietButton}"/><Button Content="Rehacer" Click="Redo_Click" Style="{StaticResource QuietButton}"/></WrapPanel>
     </WrapPanel>
     <WrapPanel Margin="0,6,0,0"><ComboBox x:Name="ViewPicker" Width="175" SelectionChanged="View_Changed" AutomationProperties.Name="Vista del guion"><ComboBoxItem Content="Escritura continua"/><ComboBoxItem Content="Lectura"/><ComboBoxItem Content="Estructura"/><ComboBoxItem Content="Bloques editables"/></ComboBox><ComboBox x:Name="FontPicker" Width="165" SelectionChanged="Font_Changed" AutomationProperties.Name="Fuente de visualización"/><StackPanel x:Name="DialogueOptions" Orientation="Horizontal"><Button Content="Acotación" Click="Parenthetical_Click" Style="{StaticResource QuietButton}"/></StackPanel><TextBlock Text="Fuente y zoom: solo visualización" FontSize="10" Foreground="{StaticResource Muted}" VerticalAlignment="Center" Margin="10,0"/></WrapPanel>
    </StackPanel></Border>
'''
s=s.replace('    <Grid Grid.Row="1"><ScrollViewer',toolbar+'    <Grid Grid.Row="2"><ScrollViewer')
s=s.replace('<RichTextBox x:Name="ScriptEditor"','<Grid><StackPanel x:Name="BlockPaper" Visibility="Collapsed" Margin="32,28,32,44"><TextBlock Text="CHEATGUYS! / GUION DE TRABAJO" Foreground="{StaticResource Muted}" FontSize="10" Margin="4,0,0,22"/><TextBox x:Name="HeadingInput" TextChanged="Heading_Changed" FontFamily="Courier New" FontWeight="Bold" FontSize="16" AcceptsReturn="True" TextWrapping="Wrap" Background="Transparent" BorderThickness="0" Margin="0,0,0,20" AutomationProperties.Name="Encabezado de escena"/><StackPanel x:Name="BlocksHost"/></StackPanel><RichTextBox x:Name="ScriptEditor"')
s=s.replace('PreviewKeyDown="Continuous_KeyDown"/></Border>','PreviewKeyDown="Continuous_KeyDown"/></Grid></Border>')
p.write_text(s,encoding='utf-8')
edit('MainWindow.xaml.cs','RenderContinuous();RefreshSceneLabels();','RenderContinuous();RenderBlocks();RefreshSceneLabels();')
edit('MainWindow.xaml.cs','        var b=Selected;\n        if(b!=null)','        SyncBlockBorders();\n        var b=Selected;\n        if(b!=null)')
edit('MainWindow.xaml.cs','if(_workspace=="script")ScriptEditor.Focus();','if(_workspace=="script"&&Selected!=null)FocusContinuous(Selected.Id);')
edit('MainWindow.xaml.cs','if(Keyboard.FocusedElement is TextBox && e.Key is Key.Z or Key.Y or Key.A or Key.C or Key.X or Key.V)return;','if(Keyboard.FocusedElement is TextBox box && (e.Key is Key.A or Key.C or Key.X or Key.V || box.Tag is not BlockField && e.Key is Key.Z or Key.Y))return;')
edit('MainWindow.xaml.cs','if(args.Length==3&&args[0]=="--verify-inputs")','if(args.Length==3&&args[0]=="--verify-blocks"){RunBlockChecks(args[1],args[2]);Close();return;}\n            if(args.Length==3&&args[0]=="--verify-inputs")')
edit('MainWindow.xaml.cs','{_project=ProjectStore.Read(args[1]);_path=','{_preferences.View=3;ViewPicker.SelectedIndex=3;_project=ProjectStore.Read(args[1]);_path=')
edit('MainWindow.xaml.cs','Estudio 0.8','Estudio 0.9')
edit('DesktopFeatures.cs','public int View {get;set;}','public int EditorView {get;set;}=3;\n    public bool BlocksRestored {get;set;}\n    public int View {get;set;}')
edit('DesktopFeatures.cs','_preferences.View=Math.Clamp(_preferences.View,0,2);','_preferences.View=Math.Clamp(_preferences.View,0,3);\n        if(!_verificationMode&&!_preferences.BlocksRestored){_preferences.View=3;_preferences.BlocksRestored=true;}')
edit('DesktopFeatures.cs','_preferences.View=Math.Clamp(ViewPicker.SelectedIndex,0,2);SetWorkspace','var before=_rendering;_rendering=true;RenderContinuous();RenderBlocks();_rendering=before;\n        _preferences.View=Math.Clamp(ViewPicker.SelectedIndex,0,3);if(_preferences.View is 0 or 3)_preferences.EditorView=_preferences.View;SetWorkspace')
edit('DesktopFeatures.cs','ScriptEditor.Document.FontFamily=font;','ScriptEditor.Document.FontFamily=font;ApplyBlockFont(font);\n        ScriptEditor.Visibility=_preferences.View==3?Visibility.Collapsed:Visibility.Visible;\n        BlockPaper.Visibility=_preferences.View==3?Visibility.Visible:Visibility.Collapsed;\n        WritingTools.Visibility=_workspace=="script"?Visibility.Visible:Visibility.Collapsed;\n        BlockControls.Visibility=_preferences.View is 0 or 3?Visibility.Visible:Visibility.Collapsed;')
edit('DesktopFeatures.cs','_workspace=="script"&&_preferences.View==0?','_workspace=="script"&&_preferences.View is 0 or 3?')
edit('DesktopFeatures.cs','_preferences.View=0;_viewRendering=true;ViewPicker.SelectedIndex=0;','_preferences.View=_preferences.EditorView;_viewRendering=true;ViewPicker.SelectedIndex=_preferences.View;')
edit('StudioWorkspace.cs','{_preferences.View=0;SetWorkspace("script");}','{_preferences.View=_preferences.EditorView;_viewRendering=true;ViewPicker.SelectedIndex=_preferences.View;_viewRendering=false;SetWorkspace("script");}')
edit('StudioWorkspace.cs','[("Escritura",()=>ViewPicker.SelectedIndex=0),','[("Bloques editables",()=>ViewPicker.SelectedIndex=3),("Escritura continua",()=>ViewPicker.SelectedIndex=0),')
edit('ContinuousEditor.cs','        var p=ScriptEditor.Document.Blocks.OfType<Paragraph>().FirstOrDefault(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field==field);','        if(_preferences.View==3){FocusBlock(id,field,offset,length);return;}\n        var p=ScriptEditor.Document.Blocks.OfType<Paragraph>().FirstOrDefault(p=>p.Tag is EditorPart t&&t.Id==id&&t.Field==field);')
edit('ContinuousEditor.cs','    private void FocusSpeaker(Guid id)\n    {','    private void FocusSpeaker(Guid id)\n    {\n        if(_preferences.View==3){SelectBlock(id);CharacterPicker.Focus();CharacterPicker.IsDropDownOpen=true;return;}')
edit('CheatGuys.Script.csproj','<Version>0.8.0</Version>','<Version>0.9.0</Version>')
