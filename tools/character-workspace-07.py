from pathlib import Path
r=Path(__file__).resolve().parents[1]/'app'
p=r/'MainWindow.xaml';s=p.read_text(encoding='utf-8-sig')
s=s.replace('<Grid><Grid.RowDefinitions><RowDefinition Height="30"/>','<Grid><Grid.ColumnDefinitions><ColumnDefinition Width="72"/><ColumnDefinition Width="*"/></Grid.ColumnDefinitions><Grid.RowDefinitions><RowDefinition Height="30"/>',1)
s=s.replace('<Menu x:Name="CommandMenu"','<Menu Grid.ColumnSpan="2" x:Name="CommandMenu"',1)
s=s.replace('<Border Grid.Row="1" Background=', '<Border Grid.Column="1" Grid.Row="1" Background=',1)
s=s.replace('<Border Grid.Row="2" BorderBrush=', '<Border Grid.Column="1" Grid.Row="2" BorderBrush=',1)
s=s.replace('<Grid Grid.Row="3" x:Name="WorkGrid">','<Grid Grid.Column="1" Grid.Row="3" x:Name="WorkGrid">',1)
s=s.replace('<Border Grid.Row="4" Background=', '<Border Grid.ColumnSpan="2" Grid.Row="4" Background=',1)
start=s.index('   <StackPanel Orientation="Horizontal"><RadioButton x:Name="ScriptWorkspace"');end=s.index('</StackPanel>',start)+len('</StackPanel>')
s=s[:start]+'''   <DockPanel><Button DockPanel.Dock="Right" Content="Buscar herramienta…" Style="{StaticResource QuietButton}" Click="Palette_Click" Foreground="{StaticResource Muted}" FontSize="12" ToolTip="Ctrl+Mayús+P"/><TextBlock x:Name="WorkspaceCaption" Text="Guion / Escritura" VerticalAlignment="Center" FontSize="13" FontWeight="SemiBold" Margin="10,0"/></DockPanel>'''+s[end:]
rail='''  <Border Grid.Row="1" Grid.RowSpan="3" Background="#191A1F" BorderBrush="{StaticResource Line}" BorderThickness="0,0,1,0"><DockPanel>
   <Image DockPanel.Dock="Top" Source="Assets/cheatguys-script.png" Width="34" Height="34" Margin="0,12,0,22"/>
   <StackPanel>
'''
for name,label,icon,handler in [('ScriptWorkspace','Guion','Document24','ScriptWorkspace_Click'),('StructureWorkspace','Escenas','Board24','StructureWorkspace_Click'),('PeopleWorkspace','Personajes','People24','PeopleWorkspace_Click'),('ReferenceWorkspace','Fuentes','BookOpen24','ReferenceWorkspace_Click')]:
 rail+=f'''    <RadioButton x:Name="{name}" GroupName="Workspace" Style="{{StaticResource RailTab}}" Checked="{handler}" AutomationProperties.Name="{label}" ToolTip="{label}"><StackPanel><ui:SymbolIcon Symbol="{icon}" FontSize="21" HorizontalAlignment="Center"/><TextBlock Text="{label}" FontSize="10" HorizontalAlignment="Center" Margin="0,7,0,0"/></StackPanel></RadioButton>\n'''
rail+='''   </StackPanel></DockPanel></Border>\n'''
s=s.replace('  <Grid Grid.Column="1" Grid.Row="3" x:Name="WorkGrid">',rail+'  <Grid Grid.Column="1" Grid.Row="3" x:Name="WorkGrid">')
s=s.replace('<TextBlock Text="VOZ · REFERENCIA DE TEMPORADA 1"','<TextBlock Text="CÓMO HABLA"').replace('<TextBlock x:Name="VoiceText" TextWrapping="Wrap"','<TextBlock x:Name="VoiceText" MaxHeight="145" TextWrapping="Wrap"')
s=s.replace('<Button x:Name="SourceButton"','<TextBlock Text="PERSONALIDAD Y ACTUACIÓN" Foreground="{StaticResource Muted}" FontSize="10" Margin="0,18,0,8"/><TextBlock x:Name="ContextTraits" TextWrapping="Wrap" LineHeight="20" MaxHeight="120"/><Button Content="Abrir ficha del personaje ↗" Click="OpenDossier_Click" Style="{StaticResource QuietButton}" HorizontalAlignment="Left" Margin="0,12,0,0"/><Button x:Name="SourceButton"')
p.write_text(s,encoding='utf-8')
p=r/'MainWindow.xaml.cs';s=p.read_text(encoding='utf-8-sig')
start=s.index('        VoiceText.Text = _project.Season==1 ?');end=s.index('\n        SourceButton.IsEnabled',start)
s=s[:start]+'''        VoiceText.Text=character==null?"Selecciona un personaje para consultar su voz.":CharacterDossier.Field(character,"voice",_project.Season).Text;
        ContextTraits.Text=character==null?"":CharacterDossier.Field(character,"personality",_project.Season).Text+"\\n\\n"+CharacterDossier.Field(character,"acting",_project.Season).Text;'''+s[end:]
s=s.replace('Estudio 0.6','Estudio 0.7')
s=s.replace('            if(args.Length==3&&args[0]=="--verify-redesign")','            if(args.Length==3&&args[0]=="--verify-dossier"){RunDossierChecks(args[1],args[2]);Close();return;}\n            if(args.Length==3&&args[0]=="--verify-redesign")',1)
p.write_text(s,encoding='utf-8')
p=r/'CheatGuys.Script.csproj';s=p.read_text(encoding='utf-8-sig').replace('<Version>0.6.0','<Version>0.7.0');p.write_text(s,encoding='utf-8')
