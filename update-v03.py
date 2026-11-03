from pathlib import Path
p=Path('app/MainWindow.xaml')
s=p.read_text(encoding='utf-8-sig')
s=s.replace('PRUEBA TÉCNICA 0.2','PRUEBA TÉCNICA 0.3')
s=s.replace('<Button Content="Nuevo" Click="New_Click"/>','<Button Content="Inicio" Click="Home_Click"/><Button Content="Nuevo" Click="New_Click"/>',1)
s=s.replace('Content="+ Escena" Click="AddScene_Click" HorizontalAlignment="Stretch" Margin="0,0,0,12"','Content="+ Escena" Click="AddScene_Click" HorizontalAlignment="Stretch" Margin="0,0,0,3"',1)
s=s.replace('</StackPanel><StackPanel DockPanel.Dock="Bottom">','<WrapPanel><Button Content="↑" Click="SceneUp_Click" ToolTip="Subir escena" Padding="9,4"/><Button Content="↓" Click="SceneDown_Click" ToolTip="Bajar escena" Padding="9,4"/><Button Content="Fusionar" Click="MergeScenes_Click" Padding="9,4"/><Button Content="Eliminar escena" Click="RemoveScene_Click" Padding="9,4"/></WrapPanel></StackPanel><StackPanel DockPanel.Dock="Bottom">',1)
s=s.replace('<Button Content="Google Drive" Click="Drive_Click"','<Button Content="Fichas de personajes" Click="Characters_Click" Margin="0,8,0,0"/><Button Content="Cambios externos" x:Name="ConflictButton" Click="ResolveConflict_Click" Visibility="Collapsed"/><Button Content="Google Drive" Click="Drive_Click"',1)
s=s.replace('Guardado local automático.&#10;OAuth configurable en Google Drive.','El editable se guarda junto al Word. Drive para escritorio sincroniza esa carpeta.')
s=s.replace('<Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/><RowDefinition Height="*"/></Grid.RowDefinitions>','<Grid.RowDefinitions><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/><RowDefinition Height="Auto"/><RowDefinition Height="*"/></Grid.RowDefinitions>',1)
s=s.replace('<WrapPanel Grid.Row="1"','<WrapPanel x:Name="WritingTools" Grid.Row="1"',1)
s=s.replace('<ScrollViewer x:Name="EditorScroll" Grid.Row="2"','''<WrapPanel Grid.Row="2" Margin="0,0,0,12" VerticalAlignment="Center">
     <ComboBox x:Name="ViewPicker" Width="145" SelectionChanged="View_Changed" ToolTip="Vista del guion"><ComboBoxItem Content="Bloques editables" IsSelected="True"/><ComboBoxItem Content="Lectura continua"/><ComboBoxItem Content="Estructura"/></ComboBox>
     <ComboBox x:Name="FontPicker" Width="140" SelectionChanged="Font_Changed" ToolTip="Fuente de visualización"/>
     <Button Content="−" Click="ZoomOut_Click" Padding="10,5" ToolTip="Alejar"/><Button x:Name="ZoomLabel" Content="100 %" Click="ZoomReset_Click" Padding="10,5" ToolTip="Restablecer zoom"/><Button Content="+" Click="ZoomIn_Click" Padding="10,5" ToolTip="Acercar"/>
     <TextBlock Text="Solo visualización" Foreground="{StaticResource Muted}" FontSize="10" VerticalAlignment="Center" Margin="8,0,0,0"/>
    </WrapPanel>
    <FlowDocumentScrollViewer x:Name="ReadingView" Grid.Row="3" Visibility="Collapsed" Background="{StaticResource Page}" Foreground="{StaticResource Ink}" VerticalScrollBarVisibility="Auto" IsToolBarVisible="False"/>
    <ScrollViewer x:Name="OutlineScroll" Grid.Row="3" Visibility="Collapsed" VerticalScrollBarVisibility="Auto"><StackPanel x:Name="OutlineHost"/></ScrollViewer>
    <ScrollViewer x:Name="EditorScroll" Grid.Row="3"''',1)
s=s.replace('HorizontalScrollBarVisibility="Disabled" Padding="0,0,6,22"','HorizontalScrollBarVisibility="Auto" Padding="0,0,6,22"',1)
s=s.replace('<StackPanel><DockPanel Margin="0,0,0,20">','<StackPanel><DockPanel Margin="0,0,0,20">',1)
p.write_text(s,encoding='utf-8')
p=Path('app/MainWindow.xaml.cs');s=p.read_text(encoding='utf-8-sig')
s=s.replace('args.Contains("--verify-chapter")','args.Contains("--verify-chapter")||args.Contains("--verify-features")',1)
s=s.replace('_rendering = false;\n        Directory.CreateDirectory(_local);','_rendering = false;\n        InitializeDesktopFeatures();\n        Directory.CreateDirectory(_local);',1)
s=s.replace('if(args.Length==3&&args[0]=="--verify-chapter")','if(args.Length==3&&args[0]=="--verify-features"){RunFeatureChecks(args[1],args[2]);Close();return;}\n            if(args.Length==3&&args[0]=="--verify-chapter")',1)
s=s.replace('if(supplied==null&&RestoreWorkspace())return;','if(supplied==null&&RestoreWorkspace()){ShowHome();return;}',1)
s=s.replace('if (File.Exists(last) && OpenProject(last)) return;','if (File.Exists(last) && OpenProject(last)){ShowHome();return;}',1)
s=s.replace('_dirty = true; RenderAll(); SaveNow();\n        };','_dirty = true; RenderAll(); SaveNow();ShowHome();\n        };',1)
s=s.replace('Drive sin conectar','carpeta de trabajo',2).replace('Prueba técnica 0.2','Prueba técnica 0.3')
s=s.replace('ProjectStore.Save(session.Path,session.Project); session.Dirty=false;','session.DiskHash=LinkedProject.Save(session.Path,session.Project,session.DiskHash); session.Dirty=false;session.ExternalConflict=false;Remember(session);',1)
s=s.replace('catch(Exception ex)\n        {\n            session.SaveStatus="Error de guardado','catch(Exception ex)\n        {\n            if(ex is ExternalProjectChangeException)session.ExternalConflict=true;\n            session.SaveStatus="Error de guardado',1)
s=s.replace('if(session==_session){SaveStatus.Text=session.SaveStatus;SaveStatus.ToolTip=ex.Message;}return false;','if(session==_session){SaveStatus.Text=session.ExternalConflict?"Cambio externo detectado · pulsa Cambios externos":session.SaveStatus;SaveStatus.ToolTip=ex.Message;UpdateConflict();}return false;',1)
s=s.replace('        RefreshTabs();\n    }\n    private Border BuildBlock','        RefreshTabs();ApplyView();UpdateConflict();\n    }\n    private Border BuildBlock',1)
s=s.replace('new DocumentSession {Project=candidate,Path=Path.GetFullPath(path),Lock=nextLock,SaveStatus=','new DocumentSession {Project=candidate,Path=Path.GetFullPath(path),Lock=nextLock,DiskHash=LinkedProject.Fingerprint(path),SaveStatus=',1)
s=s.replace('nextLock=LockFor(path);var candidate=ProjectStore.Read(path);','nextLock=LockFor(path);var loaded=LinkedProject.Read(path);var candidate=loaded.Project;',1)
s=s.replace('DiskHash=LinkedProject.Fingerprint(path)','DiskHash=loaded.Hash',1)
s=s.replace('AttachSession(next);SaveStatus.ToolTip=_path;','AttachSession(next);Remember(next);SaveStatus.ToolTip=_path;',1)
s=s.replace('ProjectStore.Save(dialog.FileName,_project);_projectLock?.Dispose();','ProjectStore.Save(dialog.FileName,_project);_session.DiskHash=LinkedProject.Fingerprint(dialog.FileName);_session.ExternalConflict=false;_projectLock?.Dispose();',1)
s=s.replace(' _autosave.Stop();foreach(var session',' _externalPoll.Stop();_autosave.Stop();foreach(var session',1)
s=s.replace('FileName=SafeFileName(_project.Title),AddExtension=true','FileName=SafeFileName(_project.Title),AddExtension=true',1)
s=s.replace('Estadísticas (*.csv)|*.csv','Estadísticas (*.csv)|*.csv|Markdown para IA (*.md)|*.md',1)
s=s.replace('else ScriptExport.Csv(snapshot,_characters,dialog.FileName);','else if(dialog.FilterIndex==3)ScriptExport.Csv(snapshot,_characters,dialog.FileName);\n            else ScriptExport.Markdown(snapshot,_characters,dialog.FileName);',1)
s=s.replace('else if(e.Key==Key.N)','else if(e.Key==Key.Home){e.Handled=true;ShowHome();}\n        else if(e.Key==Key.N)',1)
p.write_text(s,encoding='utf-8')
p=Path('app/DocumentTabs.cs');s=p.read_text(encoding='utf-8-sig')
s=s.replace('    public bool Dirty {get;set;}','    public bool Dirty {get;set;}\n    public string? DiskHash {get;set;}\n    public bool ExternalConflict {get;set;}')
start=s.index('            var project=DocxImporter.Import(path,_baseCharacters);')
end=s.index('            if(project.ImportWarnings.Count',start)
s=s[:start]+'''            path=Path.GetFullPath(path);var editable=LinkedProject.EditablePath(path);
            if(File.Exists(editable))
            {
                var saved=ProjectStore.Read(editable);
                if(saved.SourceFileName!=Path.GetFileName(path))throw new IOException("Ya existe un proyecto con ese nombre. Abre el proyecto directamente o cambia el nombre del Word para importar otra copia.");
                if(!OpenProject(editable))return false;
                SaveStatus.Text=saved.SourceSha256!=LinkedProject.Fingerprint(path)?"Editable recuperado · el Word cambió; no se reemplazó tu trabajo":"Editable recuperado junto al Word · guardado automático";
                return true;
            }
            var project=DocxImporter.Import(path,_baseCharacters);
            var next=new DocumentSession {Project=project,Path=editable,Dirty=true};
            next.Lock=LockFor(next.Path);
            try{next.DiskHash=LinkedProject.Save(editable,project,null);next.Dirty=false;}
            catch{next.Lock.Dispose();throw;}
            AttachSession(next);Remember(next);RefreshTabs();
            SaveStatus.Text=$"Word convertido · {project.Scenes.Count} escenas · editable en la misma carpeta";
''' +s[end:]
s=s.replace('catch(Exception ex)when(ex is IOException or JsonException or KeyNotFoundException)','catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException)')
p.write_text(s,encoding='utf-8')
p=Path('app/ScriptExport.cs');s=p.read_text(encoding='utf-8-sig');s=s.replace('    public static void Csv(','''    public static void Markdown(ScriptProject project,IEnumerable<Character> characters,string path)
        =>Publish(path,temp=>File.WriteAllText(temp,MarkdownExport.Write(project,characters),new UTF8Encoding(false)));
    public static void Csv(''',1);p.write_text(s,encoding='utf-8')
