using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using SymbolIcon=Wpf.Ui.Controls.SymbolIcon;
using SymbolRegular=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;
internal static class StudioUi
{
    internal static Style RadioStyle()
    {
        var grid=new FrameworkElementFactory(typeof(Grid));grid.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var ring=new FrameworkElementFactory(typeof(Border));ring.Name="Ring";ring.SetValue(FrameworkElement.WidthProperty,18d);ring.SetValue(FrameworkElement.HeightProperty,18d);ring.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);ring.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);ring.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));ring.SetResourceReference(Border.BorderBrushProperty,"Line");ring.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        var dot=new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse));dot.Name="Dot";dot.SetValue(FrameworkElement.WidthProperty,8d);dot.SetValue(FrameworkElement.HeightProperty,8d);dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty,"Accent");dot.SetValue(UIElement.VisibilityProperty,Visibility.Collapsed);ring.AppendChild(dot);grid.AppendChild(ring);
        var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(FrameworkElement.MarginProperty,new Thickness(28,0,0,0));content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);grid.AppendChild(content);
        var template=new ControlTemplate(typeof(RadioButton)){VisualTree=grid};var selected=new Trigger {Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};selected.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Visible,"Dot"));selected.Setters.Add(new Setter(Border.BorderBrushProperty,new DynamicResourceExtension("Accent"),"Ring"));template.Triggers.Add(selected);
        var focus=new Trigger {Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(2),"Ring"));template.Triggers.Add(focus);
        var style=new Style(typeof(RadioButton));style.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension("Ink")));style.Setters.Add(new Setter(Control.TemplateProperty,template));style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,30d));return style;
    }
    internal static Brush Brush(string key)=>ExteriorUi.Brush(key);
    internal static SymbolIcon Icon(SymbolRegular symbol,int size=21)=>new(){Symbol=symbol,FontSize=size,Foreground=Brush("Accent"),VerticalAlignment=VerticalAlignment.Center};
    internal static TextBlock Text(string value,int size=15,bool muted=false)=>new(){Text=value,FontFamily=StudioAppearance.Font,FontWeight=size>=26?FontWeights.Bold:size>=17?FontWeights.SemiBold:FontWeights.Normal,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=Brush(muted?"Muted":"Ink"),Margin=new Thickness(0,0,0,10)};
    internal static void Label(Panel parent,string value,int size=15,bool muted=false)=>parent.Children.Add(Text(value,size,muted));
    internal static Border Card(UIElement content)=>new(){Child=content,Background=Brush("Panel"),BorderBrush=Brush("Line"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(20),Margin=new Thickness(0,0,0,16)};
    internal static System.Windows.Controls.Button Button(string title,SymbolRegular icon,Action action,bool primary=false)
    {
        var row=new StackPanel {Orientation=Orientation.Horizontal};row.Children.Add(Icon(icon,18));row.Children.Add(new TextBlock {Text=title,Margin=new Thickness(10,0,0,0),VerticalAlignment=VerticalAlignment.Center});
        var button=new System.Windows.Controls.Button {Content=row,Style=(Style)Application.Current.FindResource(primary?"PrimaryButton":"QuietButton"),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,8,8),Padding=new Thickness(13,10,13,10)};
        if(primary)((SymbolIcon)row.Children[0]).Foreground=Brush("AppBackground");
        AutomationProperties.SetName(button,title);button.Click+=(_,_)=>action();return button;
    }
}
