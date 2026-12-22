using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal static class ChapterUi
{
    internal static TextBlock Label(string text,int size=15,string color="Ink",bool bold=false) => new()
    {
        Text=text, FontFamily=StudioAppearance.Font, FontSize=size, Foreground=Brush(color),
        FontWeight=bold||size>=16?FontWeights.SemiBold:FontWeights.Normal,
        VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap
    };
    internal static T Space<T>(T view,double left=0,double top=0,double right=0,double bottom=0) where T:FrameworkElement
    { view.Margin=new Thickness(left,top,right,bottom); return view; }
    internal static StackPanel Stack(params UIElement[] views)
    {
        var panel=new StackPanel();
        foreach(var view in views)panel.Children.Add(view);
        return panel;
    }
    internal static StackPanel Row(params UIElement[] views)
    { var row=Stack(views); row.Orientation=Orientation.Horizontal; return row; }
    internal static DockPanel Place(UIElement edge, System.Windows.Controls.Dock side, UIElement rest)
    {
        var panel=new DockPanel();
        DockPanel.SetDock(edge,side);panel.Children.Add(edge);panel.Children.Add(rest);return panel;
    }
    internal static Border Box(UIElement child,string fill="Surface",string line="Line",int radius=10,int padding=0) => new()
    {
        Child=child,Background=Brush(fill),BorderBrush=Brush(line),BorderThickness=new Thickness(1),
        CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding)
    };
    internal static ScrollViewer Scroll(UIElement child)=>new(){Content=child,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
    internal static Button Btn(string title,bool primary=false,bool link=false,int radius=8)
    {
        var b=new Button{Content=title,Style=StudioAppearance.ButtonStyle(primary,radius),MinHeight=link?32:44,
            Padding=new Thickness(link?8:14,0,link?8:14,0),HorizontalContentAlignment=HorizontalAlignment.Center};
        if(link){b.Background=b.BorderBrush=Brushes.Transparent;b.FontSize=13;b.Foreground=Brush("Muted");}
        else if(!primary){b.Background=Brush("Surface");b.BorderBrush=Brush("Control");}
        return b;
    }
    internal static Grid Columns(FrameworkElement left,FrameworkElement right,double width,int gap=16)
    {
        var grid=new Grid();
        grid.ColumnDefinitions.Add(new(){Width=new(width)});
        grid.ColumnDefinitions.Add(new(){Width=new(gap)});
        grid.ColumnDefinitions.Add(new());
        Grid.SetColumn(right,2);grid.Children.Add(left);grid.Children.Add(right);
        return grid;
    }
    internal static void HideEmpty(TextBlock status)
    {
        var live=new Style(typeof(TextBlock));
        var empty=new Trigger{Property=TextBlock.TextProperty,Value=""};
        empty.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Collapsed));
        live.Triggers.Add(empty);status.Style=live;
    }
    internal static string EpisodeCode(string? episode)=>int.TryParse(episode,out var number)?$"E{number:00}":episode??"";

    // When a pair no longer fits, keep the reading order and scroll the whole page vertically.
    internal static Grid Pair(FrameworkElement first,FrameworkElement second,double width,double threshold,double firstHeight)
    {
        var grid=Columns(first,second,width);
        grid.RowDefinitions.Add(new());
        grid.RowDefinitions.Add(new(){Height=new(0)});
        grid.SizeChanged+=(_,e)=>
        {
            if(!e.WidthChanged)return;
            var compact=e.NewSize.Width<threshold;
            grid.ColumnDefinitions[0].Width=compact?new(1,GridUnitType.Star):new(width);
            grid.ColumnDefinitions[1].Width=new(compact?0:16);
            grid.ColumnDefinitions[2].Width=compact?new(0):new(1,GridUnitType.Star);
            grid.RowDefinitions[0].Height=compact?new(firstHeight):new(1,GridUnitType.Star);
            grid.RowDefinitions[1].Height=compact?new(1,GridUnitType.Star):new(0);
            Grid.SetColumn(second,compact?0:2);Grid.SetRow(second,compact?1:0);
            second.Margin=new Thickness(0,compact?14:0,0,0);
        };
        return grid;
    }

    internal static ScrollViewer Page(FrameworkElement content,double minWidth,double minHeight,double breakpoint=0,double compactHeight=0)
    {
        content.MinWidth=minWidth;content.MinHeight=minHeight;
        var bounds=new Border{Child=Space(content,24,18,24,20),MinWidth=minWidth+48,MinHeight=minHeight+38};
        var page=Scroll(bounds);
        bounds.SetBinding(FrameworkElement.WidthProperty,new System.Windows.Data.Binding("ViewportWidth"){Source=page});
        bounds.SetBinding(FrameworkElement.HeightProperty,new System.Windows.Data.Binding("ViewportHeight"){Source=page});
        page.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
        if(breakpoint>0)bounds.SizeChanged+=(_,e)=>
        {
            if(e.WidthChanged)bounds.MinHeight=(e.NewSize.Width<breakpoint+48?compactHeight:minHeight)+38;
        };
        UiMotion.Attach(content);
        return page;
    }
}
