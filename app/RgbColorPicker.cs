using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CheatGuys.Script;
internal sealed class RgbColorPicker:UserControl
{
    private readonly Slider[] _sliders=new Slider[3];
    private readonly TextBox[] _values=new TextBox[3];
    private readonly TextBox _hex=new(){Height=38,Width=132,HorizontalAlignment=HorizontalAlignment.Left};
    private readonly Border _sample=new(){Width=72,Height=56,CornerRadius=new CornerRadius(8),Margin=new Thickness(0,0,16,0)};
    private readonly TextBlock _preview=new(){Text="Vista del diálogo",FontSize=18,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,0)};
    private readonly TextBlock _error=new(){Text="Usa RGB entre 0 y 255 o un HEX de seis cifras.",TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,10,0,0),Visibility=Visibility.Collapsed};
    private bool _sync;
    internal Color Value {get;private set;}
    internal string Hex=>$"#{Value.R:X2}{Value.G:X2}{Value.B:X2}";
    internal bool IsValid {get;private set;}=true;
    internal TextBox HexInput=>_hex;
    internal TextBox ChannelInput(int index)=>_values[index];
    internal Slider ChannelSlider(int index)=>_sliders[index];
    internal event EventHandler? Edited;
    public RgbColorPicker(string initial)
    {
        var root=new StackPanel();Content=root;
        var preview=new DockPanel {Margin=new Thickness(0,0,0,16)};root.Children.Add(preview);DockPanel.SetDock(_sample,Dock.Left);preview.Children.Add(_sample);var info=new StackPanel();preview.Children.Add(info);info.Children.Add(new TextBlock {Text="Color de énfasis",FontSize=16,FontWeight=FontWeights.SemiBold});info.Children.Add(_preview);
        var names=new[]{"R · Rojo","G · Verde","B · Azul"};
        for(int i=0;i<3;i++)
        {
            var index=i;var row=new Grid {Margin=new Thickness(0,0,0,12)};row.ColumnDefinitions.Add(new(){Width=new GridLength(72)});row.ColumnDefinitions.Add(new());row.ColumnDefinitions.Add(new(){Width=new GridLength(66)});root.Children.Add(row);
            row.Children.Add(new TextBlock {Text=names[i],FontSize=12,VerticalAlignment=VerticalAlignment.Center});
            var slider=new Slider {Minimum=0,Maximum=255,SmallChange=1,LargeChange=16,TickFrequency=1,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,14,0),Style=(Style)FindResource("RgbSlider")};_sliders[i]=slider;Grid.SetColumn(slider,1);row.Children.Add(slider);System.Windows.Automation.AutomationProperties.SetName(slider,names[i]+" de 0 a 255");
            var value=new TextBox {Height=38,TextAlignment=TextAlignment.Center,Padding=new Thickness(5,6,5,6),MaxLength=3};_values[i]=value;Grid.SetColumn(value,2);row.Children.Add(value);System.Windows.Automation.AutomationProperties.SetName(value,names[i]);
            slider.ValueChanged+=(_,_)=>{if(_sync)return;var channels=new[]{Value.R,Value.G,Value.B};channels[index]=(byte)Math.Round(slider.Value);SetColor(Color.FromRgb(channels[0],channels[1],channels[2]),true);};
            value.TextChanged+=(_,_)=>{if(_sync)return;var channels=new byte[3];for(int n=0;n<3;n++)if(!byte.TryParse(_values[n].Text,NumberStyles.None,CultureInfo.InvariantCulture,out channels[n])){Invalid();return;}SetColor(Color.FromRgb(channels[0],channels[1],channels[2]),true);};
        }
        root.Children.Add(new TextBlock {Text="HEX",FontSize=11,Margin=new Thickness(0,2,0,6)});root.Children.Add(_hex);System.Windows.Automation.AutomationProperties.SetName(_hex,"Color HEX");_error.Foreground=(Brush)FindResource("Accent");root.Children.Add(_error);
        _hex.TextChanged+=(_,_)=>{if(_sync)return;if(!Regex.IsMatch(_hex.Text,@"^#[0-9A-Fa-f]{6}$")){Invalid();return;}SetColor((Color)ColorConverter.ConvertFromString(_hex.Text),true);};
        Color color;try{color=(Color)ColorConverter.ConvertFromString(initial);}catch{color=Color.FromRgb(196,160,255);}SetColor(color,false);
    }
    private void Invalid(){IsValid=false;_error.Visibility=Visibility.Visible;Edited?.Invoke(this,EventArgs.Empty);}
    internal void SetColor(Color color,bool notify=true)
    {
        _sync=true;Value=Color.FromRgb(color.R,color.G,color.B);_hex.Text=Hex;var channels=new[]{Value.R,Value.G,Value.B};
        for(int i=0;i<3;i++){_values[i].Text=channels[i].ToString(CultureInfo.InvariantCulture);_sliders[i].Value=channels[i];var low=new[]{Value.R,Value.G,Value.B};var high=(byte[])low.Clone();low[i]=0;high[i]=255;_sliders[i].Background=new LinearGradientBrush(Color.FromRgb(low[0],low[1],low[2]),Color.FromRgb(high[0],high[1],high[2]),0);}
        _sample.Background=new SolidColorBrush(Value);_preview.Foreground=Readability.CharacterAccent(Hex);IsValid=true;_error.Visibility=Visibility.Collapsed;_sync=false;if(notify)Edited?.Invoke(this,EventArgs.Empty);
    }
}
