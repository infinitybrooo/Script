from pathlib import Path
r=Path(__file__).resolve().parents[1]/'app'
p=r/'CharacterBrowser.cs';s=p.read_text(encoding='utf-8-sig')
s=s.replace('var full=Field("Nombre completo",c.FullName);DraftInput=full;var name=Field("Nombre en los diálogos",c.Name);var scope=Scope(stack);', '''var full=Field("Nombre completo",c.FullName);DraftInput=full;var name=Field("Nombre en los diálogos",c.Name);
        var typeLabel=Text("Tipo de personaje",12,true);typeLabel.Margin=new Thickness(0,16,0,6);stack.Children.Add(typeLabel);
        var originalType=CharacterHierarchy.Label(c);var choices=new List<string>{"Protagonista","Principal","Secundario","Antagonista","Recurrente","Terciario","Sin clasificar"};if(originalType.Length>0&&!choices.Contains(originalType))choices.Add(originalType);
        var type=new ComboBox {ItemsSource=choices,SelectedItem=originalType.Length==0?"Sin clasificar":originalType,Margin=new Thickness(0,0,0,16)};SetAccessibleName(type,"Tipo de personaje");type.SelectionChanged+=(_,_)=>_pending=true;stack.Children.Add(type);var scope=Scope(stack);'''.replace('\n+','\n'))
s=s.replace('updated.FullName=full.Text.Trim();updated.Name=name.Text.Trim();return Persist(updated,scope.IsChecked==true);', 'updated.FullName=full.Text.Trim();updated.Name=name.Text.Trim();var selectedType=type.SelectedItem as string??originalType;if(selectedType!="Sin clasificar"&&selectedType!=originalType)updated.ProfileFields["hierarchy"]=selectedType;else if(selectedType=="Sin clasificar"&&originalType.Length>0)updated.ProfileFields["hierarchy"]="";return Persist(updated,scope.IsChecked==true);')
start=s.index('    private void RenderVisualEdit(');end=s.index('    private void RenderScenes(',start)
s=s[:start]+'''    private void RenderVisualEdit(Character c)
    {
        if(!_pending)_draftImage=c.ReferenceImageBase64;var stack=new StackPanel();stack.Children.Add(Text("Imagen y color de diálogo",22));
        var layout=new Grid {Margin=new Thickness(0,20,0,20)};layout.ColumnDefinitions.Add(new(){Width=new GridLength(232)});layout.ColumnDefinitions.Add(new());layout.RowDefinitions.Add(new(){Height=GridLength.Auto});layout.RowDefinitions.Add(new(){Height=GridLength.Auto});stack.Children.Add(layout);
        var reference=new StackPanel {Margin=new Thickness(0,0,20,0)};layout.Children.Add(reference);reference.Children.Add(Text("Imagen de referencia",12,true));
        var image=new Image {Source=Decode(_draftImage),Stretch=Stretch.Uniform};var empty=Text("Sin imagen de referencia",12,true);empty.HorizontalAlignment=HorizontalAlignment.Center;empty.VerticalAlignment=VerticalAlignment.Center;var frame=new Grid();frame.Children.Add(image);frame.Children.Add(empty);reference.Children.Add(new Border {Child=frame,Height=150,Background=R("Input"),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,10,0,12)});
        void RefreshImage(){image.Source=Decode(_draftImage);empty.Visibility=image.Source==null?Visibility.Visible:Visibility.Collapsed;}RefreshImage();
        reference.Children.Add(Button("Subir imagen…",()=>{var dialog=new OpenFileDialog {Filter="Imágenes|*.png;*.jpg;*.jpeg;*.bmp"};if(dialog.ShowDialog(Window.GetWindow(this))==true)try{_draftImage=EncodeImage(dialog.FileName);RefreshImage();_pending=true;}catch(Exception ex){ShowError(ex.Message);}}));reference.Children.Add(Button("Quitar referencia",()=>{_draftImage=null;RefreshImage();_pending=true;}));
        var color=new RgbColorPicker(c.AccentColor);ColorPicker=color;Grid.SetColumn(color,1);layout.Children.Add(color);color.Edited+=(_,_)=>_pending=true;
        void SizeLayout(){var narrow=layout.ActualWidth<600;layout.ColumnDefinitions[0].Width=narrow?new GridLength(1,GridUnitType.Star):new GridLength(232);layout.ColumnDefinitions[1].Width=narrow?new GridLength(0):new GridLength(1,GridUnitType.Star);Grid.SetColumn(color,narrow?0:1);Grid.SetRow(color,narrow?1:0);}layout.SizeChanged+=(_,_)=>SizeLayout();
        var scope=Scope(stack);var row=new WrapPanel();stack.Children.Add(row);row.Children.Add(Button("Guardar imagen y color",()=>SaveDraft(),true));row.Children.Add(Button("Cancelar",DiscardEdit));_page.Children.Add(Shell(stack,true));
        _commit=()=>{if(!color.IsValid){ShowError("Revisa los valores RGB o el código HEX antes de guardar.");return false;}var updated=Copy(c);updated.ReferenceImageBase64=_draftImage;updated.AccentColor=color.Hex;return Persist(updated,scope.IsChecked==true);};
    }
'''+s[end:]
p.write_text(s,encoding='utf-8')
p=r/'MainWindow.xaml.cs';s=p.read_text(encoding='utf-8-sig').replace('Estudio 0.7','Estudio 0.8');s=s.replace('            if(args.Length==3&&args[0]=="--verify-dossier")','            if(args.Length==3&&args[0]=="--verify-inputs"){RunInputChecks(args[1],args[2]);Close();return;}\n            if(args.Length==3&&args[0]=="--verify-dossier")',1);p.write_text(s,encoding='utf-8')
p=r/'CheatGuys.Script.csproj';s=p.read_text(encoding='utf-8-sig').replace('<Version>0.7.0','<Version>0.8.0');p.write_text(s,encoding='utf-8')
