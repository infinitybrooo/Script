using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using CheatGuys.Script.Core;
using static CheatGuys.Script.ExteriorUi;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;

// Configuración · Apariencia (maquetas win/Apariencia). Tema y énfasis se aplican al instante y se guardan.
internal sealed class AppearanceWindow:Window
{
    readonly Action<StudioThemeMode,StudioAccent> choose;
    readonly StackPanel body=new(){Margin=new Thickness(28)};
    readonly List<RadioButton> modes=[],accents=[];
    readonly TextBlock note=Text("",13,true);

    const string Segment="""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="RadioButton">
          <Border x:Name="Shell" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="{DynamicResource Input}" BorderBrush="{DynamicResource ControlBorder}" BorderThickness="1" CornerRadius="8" Padding="18,10" MinWidth="110">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Shell" Property="Background" Value="{DynamicResource Hover}"/></Trigger>
            <Trigger Property="IsChecked" Value="True"><Setter TargetName="Shell" Property="Background" Value="{DynamicResource Selected}"/><Setter TargetName="Shell" Property="BorderBrush" Value="{DynamicResource Accent}"/><Setter TargetName="Shell" Property="BorderThickness" Value="2"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Shell" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """;
    const string Swatch="""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="RadioButton">
          <StackPanel xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Width="84" Margin="0,0,10,0" Background="Transparent">
            <Border x:Name="Ring" Width="48" Height="48" CornerRadius="24" BorderBrush="Transparent" BorderThickness="3" HorizontalAlignment="Center"><Ellipse Fill="{TemplateBinding Background}" Margin="3"/></Border>
            <ContentPresenter HorizontalAlignment="Center" Margin="0,6,0,0"/>
          </StackPanel>
          <ControlTemplate.Triggers>
            <Trigger Property="IsChecked" Value="True"><Setter TargetName="Ring" Property="BorderBrush" Value="{DynamicResource Ink}"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Ring" Property="BorderBrush" Value="{DynamicResource Accent}"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """;

    internal AppearanceWindow(Action<StudioThemeMode,StudioAccent> choose)
    {
        this.choose=choose;Title="Configuración · Apariencia";Width=760;Height=760;MinWidth=520;MinHeight=520;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);Apply(this);
        Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Build();StudioThemeService.Changed+=Refresh;Closed+=(_,_)=>StudioThemeService.Changed-=Refresh;Refresh();
    }

    void Build()
    {
        Label(body,"Apariencia",30);
        Label(body,"Elige cómo se ve Infinity Script. Los cambios se ven al instante.",14,true);
        Label(body,"Tema",19);
        var row=new WrapPanel{Margin=new Thickness(0,4,0,4)};body.Children.Add(row);
        foreach(var mode in new[]{StudioThemeMode.System,StudioThemeMode.Dark,StudioThemeMode.Light})
        {
            var option=new RadioButton{Content=StudioThemeService.ModeName(mode),Tag=mode,GroupName="tema",Template=(ControlTemplate)XamlReader.Parse(Segment),Margin=new Thickness(0,0,8,0),Foreground=Brush("Ink"),Cursor=System.Windows.Input.Cursors.Hand};
            AutomationProperties.SetName(option,"Tema "+StudioThemeService.ModeName(mode));
            option.Checked+=(_,_)=>{if(StudioThemeService.Mode!=mode)choose(mode,StudioThemeService.Accent);};
            modes.Add(option);row.Children.Add(option);
        }
        body.Children.Add(note);
        Label(body,"Color de énfasis",19);
        var swatches=new WrapPanel{Margin=new Thickness(0,8,0,4)};body.Children.Add(swatches);
        foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            var option=new RadioButton{Content=StudioThemeService.AccentName(accent),Tag=accent,GroupName="enfasis",Template=(ControlTemplate)XamlReader.Parse(Swatch),Foreground=Brush("Ink"),Cursor=System.Windows.Input.Cursors.Hand};
            AutomationProperties.SetName(option,"Énfasis "+StudioThemeService.AccentName(accent));
            option.Checked+=(_,_)=>{if(StudioThemeService.Accent!=accent)choose(StudioThemeService.Mode,accent);};
            accents.Add(option);swatches.Children.Add(option);
        }
        Label(body,"Vista previa",19);
        var preview=new StackPanel();
        Label(preview,"Editor · T1 · E03 La señal",13,true);
        Label(preview,"ELENA",13,true);Label(preview,"Llegué justo a tiempo.",15);
        Label(preview,"Biblioteca · La última estación",13,true);
        foreach(var (stage,key) in new[]{("Final","Final"),("Revisión","Review"),("Preliminar","Preliminary")})
        {
            var line=new DockPanel{Margin=new Thickness(0,4,0,4)};
            var tag=Text(stage,13);tag.SetResourceReference(TextBlock.ForegroundProperty,key);DockPanel.SetDock(tag,Dock.Right);line.Children.Add(tag);line.Children.Add(Text(stage=="Final"?"T1 · E03 La señal":stage=="Revisión"?"T1 · E06 Mara en la vía 3":"T1 · E02 El andén vacío",14));
            preview.Children.Add(line);
        }
        var sample=Button("Nuevo guion",Symbol.DocumentAdd24,()=>{},true);sample.IsHitTestVisible=false;sample.Focusable=false;sample.HorizontalAlignment=HorizontalAlignment.Left;preview.Children.Add(sample);
        body.Children.Add(Card(preview));
        Label(body,"La fuente del manuscrito y los colores de personaje no cambian con el tema.",13,true);
        var done=Button("Listo",Symbol.Checkmark24,Close);done.HorizontalAlignment=HorizontalAlignment.Left;done.Margin=new Thickness(0,16,0,0);body.Children.Add(done);
    }

    void Refresh()
    {
        foreach(var option in modes)option.IsChecked=(StudioThemeMode)option.Tag==StudioThemeService.Mode;
        foreach(var option in accents)
        {
            var accent=(StudioAccent)option.Tag;
            option.IsChecked=accent==StudioThemeService.Accent;
            option.Background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(StudioThemeService.PaletteFor(StudioThemeService.Mode,accent).Accent));
        }
        note.Text=StudioThemeService.Mode==StudioThemeMode.System?$"Sigue el modo de Windows. Ahora Windows usa el tema {(StudioThemeService.SystemIsDark()?"oscuro":"claro")}.":
            $"Tema {(StudioThemeService.Mode==StudioThemeMode.Dark?"oscuro":"claro")} fijo, sin importar el modo de Windows.";
    }
}

public partial class MainWindow
{
    AppearanceWindow? _appearance;
    internal void ShowAppearance()
    {
        if(_appearance is {IsVisible:true} open){open.Activate();return;}
        _appearance=new AppearanceWindow(SetAppearance){Owner=this};_appearance.Show();
    }
    internal void SetAppearance(StudioThemeMode mode,StudioAccent accent)
    {
        _preferences.Theme=StudioThemeService.ModeKey(mode);_preferences.Accent=StudioThemeService.AccentKey(accent);
        StudioThemeService.Set(mode,accent);SavePreferences();
    }
}
