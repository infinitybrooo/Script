using System.Windows;
using System.Windows.Controls;
using Symbol=Wpf.Ui.Controls.SymbolRegular;
namespace CheatGuys.Script;

// Espera visible mientras el servidor confirma el acceso. Solo aparece cuando la respuesta tarda.
internal sealed class AccessWaitWindow:Window
{
    bool _done,_canceled;
    /// <summary>Devuelve false si la persona cancela. El resultado o el fallo de la consulta lo lee quien llama.</summary>
    internal static bool Wait(Window owner,Task query,bool canCancel)
    {
        var window=new AccessWaitWindow(canCancel){Owner=owner};
        window.Loaded+=async(_,_)=>{await query.ContinueWith(_=>{},TaskScheduler.Default);window._done=true;window.Close();};
        window.Closing+=(_,e)=>{if(window._done)return;if(canCancel)window._canceled=true;else e.Cancel=true;};
        window.ShowDialog();return !window._canceled;
    }
    AccessWaitWindow(bool canCancel)
    {
        Title="Acceso al estudio";Width=460;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);ExteriorUi.Apply(this);
        var panel=new StackPanel{Margin=new Thickness(26)};Content=panel;
        panel.Children.Add(ExteriorUi.Text("Comprobando tu acceso…",19));
        var detail=ExteriorUi.Text("El servidor del estudio tarda en responder. Tus copias locales no cambian.",14,true);detail.TextWrapping=TextWrapping.Wrap;detail.Margin=new Thickness(0,8,0,18);panel.Children.Add(detail);
        panel.Children.Add(new ProgressBar{IsIndeterminate=SystemParameters.ClientAreaAnimation,Height=4});
        if(!canCancel)return;
        var cancel=ExteriorUi.Button("Cancelar",Symbol.Dismiss24,Close);cancel.HorizontalAlignment=HorizontalAlignment.Right;cancel.Margin=new Thickness(0,20,0,0);cancel.IsCancel=true;panel.Children.Add(cancel);
    }
}
