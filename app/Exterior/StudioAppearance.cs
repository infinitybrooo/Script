using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace CheatGuys.Script;

// Presentation only. Document controls, commands and permissions retain their own behavior.
internal static class StudioAppearance
{
    internal static readonly FontFamily Font = new(new Uri("pack://application:,,,/"), "./Assets/Fonts/#Instrument Sans");
    internal static Brush Surface(string? first = null, string? last = null) =>
        first == null ? ExteriorUi.Brush("Panel") : new SolidColorBrush((Color)ColorConverter.ConvertFromString(first));

    internal static Style ButtonStyle(bool primary = false)
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.FontFamilyProperty, Font));
        style.Setters.Add(new Setter(Control.FontSizeProperty, 15d));
        style.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
        style.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(primary ? "OnAccent" : "Ink")));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(primary ? "Accent" : "Input")));
        style.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(primary ? "Accent" : "ControlBorder")));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(14, 10, 14, 10)));
        style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 42d));
        style.Setters.Add(new Setter(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Hand));
        var hover = primary ? "{DynamicResource AccentHover}" : "{DynamicResource Hover}";
        style.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)XamlReader.Parse($$"""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
          <Grid>
            <Border x:Name="Surface" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="8" Padding="{TemplateBinding Padding}">
              <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center" RecognizesAccessKey="True"/>
            </Border>
            <Border x:Name="Focus" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" BorderBrush="{DynamicResource Ink}" BorderThickness="2" CornerRadius="11" Margin="-3" Visibility="Collapsed" IsHitTestVisible="False"/>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="Background" Value="{{hover}}"/><Setter TargetName="Surface" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Focus" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value="0.45"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """)));
        return style;
    }

    internal static Border Pill(string value, string color = "#B8C5E2") => new()
    {
        Background = ExteriorUi.Brush("#252C3A"), BorderBrush = ExteriorUi.Brush("#424C61"), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(7), Padding = new Thickness(9, 5, 9, 5), Margin = new Thickness(0, 0, 7, 5),
        Child = new TextBlock { Text = value, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = ExteriorUi.Brush(color) }
    };

    internal static Border IconTile(UIElement icon, int size = 44) => new()
    {
        Child = icon, Width = size, Height = size, CornerRadius = new CornerRadius(13),
        Background = Surface("#393048", "#282C40"), BorderBrush = ExteriorUi.Brush("#5A4C72"), BorderThickness = new Thickness(1),
        Padding = new Thickness(10), VerticalAlignment = VerticalAlignment.Center
    };
}
