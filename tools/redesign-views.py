from pathlib import Path
r=Path(__file__).resolve().parents[1]/'app'
p=r/'DesktopFeatures.cs';s=p.read_text(encoding='utf-8-sig')
s=s.replace('private void Characters_Click(object sender,RoutedEventArgs e)=>CreateCharacters().ShowDialog();','private void Characters_Click(object sender,RoutedEventArgs e)=>SetWorkspace("people");')
s=s.replace('private void SizePaper(){if(EditorScroll.ActualWidth>0)Paper.Width=Math.Max(360,EditorScroll.ActualWidth-24);}', '''private void SizePaper()
    {
        if(EditorScroll.ActualWidth<=0)return;
        Paper.Width=Math.Max(240,Math.Min(840,(EditorScroll.ActualWidth-48)/(_preferences.Zoom/100d)));
        if(ScriptEditor.Document!=null)ScriptEditor.Document.PagePadding=new Thickness(Paper.Width<500?22:48,32,Paper.Width<500?22:48,60);
    }''')
start=s.index('        HeadingInput.FontFamily=font;');end=s.index('        if(_preferences.View==1)',start)
s=s[:start]+'''        ScriptEditor.Document.FontFamily=font;
        EditorScroll.Visibility=_workspace=="script"&&_preferences.View==0?Visibility.Visible:Visibility.Collapsed;
        ReadingView.Visibility=_workspace=="script"&&_preferences.View==1?Visibility.Visible:Visibility.Collapsed;
        OutlineScroll.Visibility=_workspace=="structure"?Visibility.Visible:Visibility.Collapsed;
        PeopleHost.Visibility=_workspace=="people"?Visibility.Visible:Visibility.Collapsed;
        ReferencesScroll.Visibility=_workspace=="references"?Visibility.Visible:Visibility.Collapsed;
        ApplyPanelLayout();
'''+s[end:]
s=s.replace('if(_preferences.View==2)','if(_workspace=="structure")')
s=s.replace('RenderAll();SavePreferences();};','SetWorkspace("script");RenderAll();SavePreferences();};')
s=s.replace('        _preferences.View=Math.Clamp(ViewPicker.SelectedIndex,0,2);ApplyView();SavePreferences();','        _preferences.View=Math.Clamp(ViewPicker.SelectedIndex,0,2);SetWorkspace(_preferences.View==2?"structure":"script");SavePreferences();')
p.write_text(s,encoding='utf-8')
