from pathlib import Path
p=Path('app/DocumentTabs.cs');s=p.read_text(encoding='utf-8-sig');start=s.index('    private bool ImportWord(string path)');end=s.index('    private void OpenRestoredProject',start)
s=s[:start]+'''    private bool ImportWord(string path)
    {
        try
        {
            path=Path.GetFullPath(path);using var cache=new SourceConversion();var input=path;
            if(Path.GetExtension(path).ToLowerInvariant() is not (".docx" or ".docm" or ".dotx" or ".dotm"))
                input=SourceProgressWindow.Run(this,token=>cache.ConvertAsync(path,"docx",token));
            var analysis=ImportReview.Analyze(input,_baseCharacters);
            if(analysis.Project==null){OpenViewer(path);return true;}
            analysis.Project.SourceFileName=Path.GetFileName(path);analysis.Project.SourceSha256=LinkedProject.Fingerprint(path);
            var destination=ChooseImportTarget(analysis);if(destination==null)return false;
            if(analysis.Questions.Count>0&&!(_reviewImport?.Invoke(analysis)??(new ImportReviewWindow(analysis,_baseCharacters){Owner=this}.ShowDialog()==true)))return false;
            return CommitImport(analysis,path,destination);
        }
        catch(ComplexWordDocumentException){OpenViewer(path);return true;}
        catch(OperationCanceledException){return false;}
        catch(Exception ex){Error("No se pudo convertir el documento. La fuente no se modificó.",ex);return false;}
    }
''' +s[end:];p.write_text(s,encoding='utf-8')
p=Path('app/MainWindow.xaml.cs');s=p.read_text(encoding='utf-8-sig');s=s.replace('||args.Contains("--verify-features")','||args.Contains("--verify-features")||args.Contains("--verify-opening")',1)
s=s.replace('        InitializeDesktopFeatures();','        InitializeDesktopFeatures();BuildCommandMenu();',1)
s=s.replace('            if(args.Length==3&&args[0]=="--verify-features")','            if(args.Length==3&&args[0]=="--verify-opening"){await RunOpeningChecks(args[1],args[2]);Close();return;}\n            if(args.Length==3&&args[0]=="--verify-features")',1)
s=s.replace('Loaded += (_, _) =>','Loaded += async (_, _) =>',1)
s=s.replace('var supplied = args.FirstOrDefault(a => a.EndsWith(".cgs.json", StringComparison.OrdinalIgnoreCase)||a.EndsWith(".docx",StringComparison.OrdinalIgnoreCase));','var supplied=args.FirstOrDefault(a=>a.EndsWith(".cgs.json",StringComparison.OrdinalIgnoreCase)||WordFormats.Contains(Path.GetExtension(a).ToLowerInvariant())||ViewFormats.Contains(Path.GetExtension(a).ToLowerInvariant()));')
s=s.replace('if(path.EndsWith(".docx",StringComparison.OrdinalIgnoreCase))return ImportWord(path);','if(WordFormats.Contains(Path.GetExtension(path).ToLowerInvariant()))return ImportWord(path);\n        if(ViewFormats.Contains(Path.GetExtension(path).ToLowerInvariant())){OpenViewer(path);return true;}',1)
s=s.replace('Filter="Guion CheatGuys o Word|*.cgs.json;*.docx|Proyecto CheatGuys|*.cgs.json|Word DOCX|*.docx|Respaldo anterior|*.bak"','Filter=SourceFilter',1)
s=s.replace('        if(Keyboard.Modifiers!=ModifierKeys.Control)return;','''        if(Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift)&&e.Key==Key.Z){e.Handled=true;Undo(true);return;}
        if(Keyboard.Modifiers!=ModifierKeys.Control)return;
        if(e.Key==Key.Z){e.Handled=true;Undo(false);return;}
        if(e.Key==Key.Y){e.Handled=true;Undo(true);return;}
        if(e.Key==Key.F||e.Key==Key.H){e.Handled=true;ShowFind();return;}''',1)
s=s.replace('Prueba técnica 0.3','Prueba técnica 0.4');p.write_text(s,encoding='utf-8')
p=Path('app/DesktopFeatures.cs');s=p.read_text(encoding='utf-8-sig').replace('Filter="Guion o Word|*.cgs.json;*.docx;*.bak"','Filter=SourceFilter');p.write_text(s,encoding='utf-8')
p=Path('app/MainWindow.xaml');s=p.read_text(encoding='utf-8-sig').replace('PRUEBA TÉCNICA 0.3','PRUEBA TÉCNICA 0.4').replace('<RowDefinition Height="80"/>','<RowDefinition Height="112"/>',1).replace('   <Grid Margin="22,0">','   <DockPanel><Menu x:Name="CommandMenu" DockPanel.Dock="Top" Height="29" Background="{StaticResource Panel}"/>\n   <Grid Margin="22,0">',1).replace('   </Grid>\n  </Border>','   </Grid></DockPanel>\n  </Border>',1).replace('El editable se guarda junto al Word. Drive para escritorio sincroniza esa carpeta.','La fuente se conserva. Elige dónde guardar el proyecto convertido.');p.write_text(s,encoding='utf-8')
p=Path('app/CheatGuys.Script.csproj');s=p.read_text(encoding='utf-8-sig').replace('<Version>0.3.0</Version>','<Version>0.4.0</Version>');p.write_text(s,encoding='utf-8')
p=Path('app/FeatureVerification.cs');s=p.read_text(encoding='utf-8-sig').replace('            Check(ImportWord(word),"abrir Word crea el editable automáticamente");','''            var destinationFolder=Path.Combine(folder,"Destino-elegido");Directory.CreateDirectory(destinationFolder);
            _chooseImportTarget=_=>Path.Combine(destinationFolder,"CheatStart.cgs.json");
            _reviewImport=analysis=>{foreach(var q in analysis.Questions){var b=analysis.Project!.Scenes.SelectMany(s=>s.Blocks).Single(b=>b.Id==q.BlockId);ImportReview.Resolve(analysis.Project,q,b.Kind==BlockKind.Dialogue?ImportRole.Dialogue:ImportRole.Action,b.CharacterId);}return true;};
            Check(ImportWord(word),"abrir Word convierte en el destino elegido");''').replace('var path=LinkedProject.EditablePath(word);','var path=Path.Combine(destinationFolder,"CheatStart.cgs.json");').replace('editable junto al Word en la misma carpeta','editable guardado fuera de la carpeta de origen').replace('Check(ImportWord(word)&&_sessions.Count==before&&_session==linked,"reabrir Word recupera el editable sin duplicar ni perder cambios");','Check(OpenProject(path)&&_sessions.Count==before&&_session==linked,"abrir el proyecto recupera el editable sin duplicarlo");').replace('RESULT: {results.Count} v0.3','RESULT: {results.Count} v0.4');p.write_text(s,encoding='utf-8')
p=Path('app/Tests/EditingChecks.cs');s=p.read_text(encoding='utf-8-sig').replace('        check(LinkedProject.EditablePath(Path.Combine(folder,"cap.docx"))==path,"Word se vincula a un editable estable en su carpeta");','''        try{SourceExport.ValidateDestination(Path.Combine(folder,"cap.docx"),Path.Combine(folder,"cap.docx"));check(false,"fuente original protegida como destino de conversión");}catch(InvalidDataException){check(true,"fuente original protegida como destino de conversión");}''');p.write_text(s,encoding='utf-8')
