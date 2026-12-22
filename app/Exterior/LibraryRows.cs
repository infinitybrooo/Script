using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
using System.Windows.Media;
using static CheatGuys.Script.ExteriorUi;

namespace CheatGuys.Script;

internal sealed partial class StudioLibraryView
{
    static ListBox ChapterList()
    {
        var list=Rows();
        list.Background=Brushes.Transparent;list.Padding=new Thickness(0);
        list.Template=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ListBox">
          <ScrollViewer xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" x:Name="Scroll" CanContentScroll="True" HorizontalScrollBarVisibility="Disabled" VerticalScrollBarVisibility="Auto" Focusable="False">
            <ItemsPresenter/>
          </ScrollViewer>
        </ControlTemplate>
        """);
        var style=new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(AutomationProperties.NameProperty,new Binding("AccessibleLabel")));
        style.Setters.Add(new Setter(TemplateProperty,(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListBoxItem">
          <Grid Height="61">
            <Border x:Name="Fill" Background="Transparent" BorderBrush="{DynamicResource Line}" BorderThickness="0,0,0,1">
              <ContentPresenter/>
            </Border>
            <Border x:Name="Focus" BorderThickness="2" BorderBrush="{DynamicResource Accent}" Visibility="Collapsed" IsHitTestVisible="False"/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Fill" Property="Background" Value="{DynamicResource Hover}"/></Trigger>
            <Trigger Property="IsSelected" Value="True"><Setter TargetName="Fill" Property="Background" Value="{DynamicResource Selected}"/></Trigger>
            <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Focus" Property="Visibility" Value="Visible"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """)));
        list.ItemContainerStyle=style;
        list.ItemTemplate=new DataTemplate{VisualTree=new FrameworkElementFactory(typeof(ChapterLine))};
        return list;
    }

    // Solo se crean elementos para los contenedores visibles. El reciclaje cambia su DataContext.
    public sealed class ChapterLine:Grid
    {
        public ChapterLine()
        {
            DataContextChanged+=(_,e)=>{if(e.NewValue is Row row)Render(row);};
        }

        void Render(Row row)
        {
            Children.Clear();ColumnDefinitions.Clear();
            Margin=new Thickness(18,0,18,0);
            if(row.Id==Guid.Empty){Children.Add(Caption(row.Title,15,"Muted"));return;}
            ColumnDefinitions.Add(new(){Width=new GridLength(92)});
            ColumnDefinitions.Add(new());
            ColumnDefinitions.Add(new(){Width=new GridLength(134)});
            ColumnDefinitions.Add(new(){Width=new GridLength(440)});
            var code=Caption(row.Number,15,"Muted");code.FontWeight=FontWeights.SemiBold;
            code.Margin=new Thickness(0,0,16,0);code.ToolTip=row.Number;Children.Add(code);
            var titles=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,16,0)};
            SetColumn(titles,1);Children.Add(titles);
            var title=Caption(row.Title,16);title.FontWeight=FontWeights.Medium;title.ToolTip=row.Title;titles.Children.Add(title);
            if(row.Production.Length>0)titles.Children.Add(Caption(row.Production,13,"Muted"));
            string color=row.Stage switch{"Borrador"=>"Draft","Preliminar"=>"Preliminary","Revisión"=>"Review","Final"=>"Final",_=>"Muted"};
            var stage=Badge(row.Stage,color,false);SetColumn(stage,2);Children.Add(stage);
            var warnings=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,FlowDirection=FlowDirection.RightToLeft};
            SetColumn(warnings,3);Children.Add(warnings);
            if(row.WarningText.Contains("Guardado local"))warnings.Children.Add(Badge("Guardado local · pendiente","Pending",true));
            if(row.WarningText.Contains("Versiones"))warnings.Children.Add(Badge("Versiones por revisar","Info",true));
            if(row.Assignment.Length>0)warnings.Children.Add(Badge(row.Assignment,"Muted",true));
        }

        protected override Size MeasureOverride(Size size)
        {
            if(ColumnDefinitions.Count==4){
                bool compact=size.Width<900;
                if(Children[^1] is WrapPanel badges)foreach(Border badge in badges.Children){badge.Height=compact?26:28;badge.VerticalAlignment=VerticalAlignment.Center;badge.Margin=new Thickness(0,compact?1:0,8,compact?1:0);}
                ColumnDefinitions[0].Width=new GridLength(compact?84:92);
                ColumnDefinitions[2].Width=new GridLength(compact?124:134);
                ColumnDefinitions[3].Width=new GridLength(compact?Math.Max(320,size.Width-530):440);
            }
            return base.MeasureOverride(size);
        }

        static Border Badge(string label,string key,bool outline)
        {
            var content=Horizontal();
            if(key!="Muted"){
                var icon=LibraryIcons.Draw(label,14,key);icon.Margin=new Thickness(0,0,6,0);content.Children.Add(icon);
            }
            var text=Caption(label,13,key);
            if(!outline&&key=="Muted"){
                text.MaxWidth=98;text.TextWrapping=TextWrapping.Wrap;text.TextAlignment=TextAlignment.Center;
                text.FontSize=12;text.LineHeight=13;text.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
            }
            text.FontWeight=outline?FontWeights.Medium:FontWeights.SemiBold;
            content.Children.Add(text);
            var frame=new Border{FlowDirection=FlowDirection.LeftToRight,Height=28,CornerRadius=new CornerRadius(14),
                HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,
                Padding=new Thickness(10,0,10,0),Child=content,ToolTip=label};
            if(outline){
                frame.BorderBrush=Brush(key);frame.BorderThickness=new Thickness(1);frame.Margin=new Thickness(0,0,8,0);
            }else if(key is "Muted" or "Draft")frame.Background=Brush("Hover");
            else{
                // Dos capas vivas conservan la mezcla incluso sobre una fila seleccionada.
                frame.Background=Brush("Surface");frame.Padding=new Thickness(0);frame.Child=null;
                var layers=new Grid();frame.Child=layers;
                layers.Children.Add(new Border{Background=Brush(key),Opacity=key=="Final"?.14:.16,CornerRadius=new CornerRadius(14)});
                content.Margin=new Thickness(10,0,10,0);layers.Children.Add(content);
            }
            return frame;
        }
    }
}
