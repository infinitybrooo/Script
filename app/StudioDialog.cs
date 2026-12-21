using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;

/// <summary>Diálogo propio (win/Dialogo): título, texto, botones con verbo, Esc cancela, Enter ejecuta la acción segura.</summary>
internal static class StudioDialog
{
    /// <summary>Solo en modo verificación: responde sin mostrar nada. Sin respuesta programada se elige la salida de cancelación.</summary>
    internal static readonly DialogResponder Responder=new();
    internal static List<(string Title,string Text,DialogChoice Choice)> Log=>Responder.Log;

    internal static DialogChoice Show(Window? owner,string text,string title,DialogSpec spec,DialogKind kind=DialogKind.Info)
    {
        if(App.CheckMode)
        {
            return Responder.Resolve(title,text,spec);
        }
        var app=Application.Current;
        if(app==null||app.Dispatcher.HasShutdownStarted||(owner==null&&app.MainWindow==null))return Native(owner,text,title,spec,kind);
        return Build(owner,text,title,spec,kind);
    }

    // Solo la construcción cae al respaldo nativo: una excepción durante ShowDialog (bucle modal) se propaga y nunca abre un segundo diálogo.
    static DialogChoice Build(Window? owner,string text,string title,DialogSpec spec,DialogKind kind)
    {
        Window dialog;Func<DialogChoice> read;
        try{(dialog,read)=Create(owner,text,title,spec,kind);}
        catch(Exception ex)when(ex is not OperationCanceledException){return Native(owner,text,title,spec,kind);}
        dialog.ShowDialog();
        return read();
    }

    static (Window,Func<DialogChoice>) Create(Window? owner,string text,string title,DialogSpec spec,DialogKind kind)
    {
        owner??=Application.Current?.Windows.OfType<Window>().FirstOrDefault(w=>w.IsActive)??Application.Current?.MainWindow;
        var result=spec.Cancel;
        var dialog=new Window{Title=title,Owner=owner is{IsVisible:true}?owner:null,SizeToContent=SizeToContent.Height,Width=520,MinWidth=380,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            WindowStartupLocation=owner is{IsVisible:true}?WindowStartupLocation.CenterOwner:WindowStartupLocation.CenterScreen};
        WindowTheme.Apply(dialog);
        var accent=kind switch{DialogKind.Error=>"Error",DialogKind.Warning=>"Pending",_=>"Accent"};
        var root=new StackPanel{Margin=new Thickness(28,24,28,22)};
        var head=new TextBlock{Text=title,FontSize=20,FontWeight=FontWeights.SemiBold,Foreground=StudioUi.Brush("Ink"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
        var body=new TextBlock{Text=text,Foreground=StudioUi.Brush("Muted"),TextWrapping=TextWrapping.Wrap,LineHeight=22};
        var bar=new Border{Height=3,Width=40,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(2),Background=StudioUi.Brush(accent),Margin=new Thickness(0,0,0,14)};
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,MaxHeight=360,Content=body};
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,22,0,0),FlowDirection=FlowDirection.LeftToRight};
        Button? defaultButton=null;
        foreach(var b in spec.Buttons.Reverse())
        {
            var primary=b.Choice==spec.Default;
            var button=new Button{Content=b.Label,MinHeight=44,MinWidth=96,Padding=new Thickness(18,0,18,0),Margin=new Thickness(10,0,0,0),
                Style=(Style)Application.Current!.FindResource(primary?"PrimaryButton":"QuietButton"),IsDefault=primary};
            AutomationProperties.SetName(button,b.Label);
            var choice=b.Choice;button.Click+=(_,_)=>{result=choice;dialog.DialogResult=true;};
            buttons.Children.Insert(0,button);if(primary)defaultButton=button;
        }
        root.Children.Add(bar);root.Children.Add(head);root.Children.Add(scroll);root.Children.Add(buttons);
        dialog.Content=root;
        AutomationProperties.SetName(dialog,title);AutomationProperties.SetHelpText(dialog,text);
        KeyboardNavigation.SetTabNavigation(dialog,KeyboardNavigationMode.Cycle);KeyboardNavigation.SetControlTabNavigation(dialog,KeyboardNavigationMode.Cycle);
        dialog.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){result=spec.Cancel;e.Handled=true;dialog.DialogResult=false;}};
        dialog.Loaded+=(_,_)=>defaultButton?.Focus();
        return (dialog,()=>result);
    }

    // Respaldo: mismo texto y mismo resultado lógico si los recursos de tema no están o la app se cierra.
    static DialogChoice Native(Window? owner,string text,string title,DialogSpec spec,DialogKind kind)
    {
        var image=kind switch{DialogKind.Error=>MessageBoxImage.Error,DialogKind.Warning=>MessageBoxImage.Warning,DialogKind.Confirm=>MessageBoxImage.Question,_=>MessageBoxImage.Information};
        var yes=spec.Buttons.Any(b=>b.Choice==DialogChoice.Yes);var cancel=spec.Buttons.Any(b=>b.Choice==DialogChoice.Cancel);
        var button=yes?(cancel?MessageBoxButton.YesNoCancel:MessageBoxButton.YesNo):spec.Buttons.Count>1?MessageBoxButton.OKCancel:MessageBoxButton.OK;
        var r=owner!=null&&owner.IsLoaded?MessageBox.Show(owner,text,title,button,image):MessageBox.Show(text,title,button,image);
        return r switch{MessageBoxResult.Yes=>DialogChoice.Yes,MessageBoxResult.No=>DialogChoice.No,MessageBoxResult.Cancel=>DialogChoice.Cancel,_=>DialogChoice.Ok};
    }

    internal static MessageBoxResult Show(Window? owner,string text,string title="",MessageBoxButton buttons=MessageBoxButton.OK,MessageBoxImage image=MessageBoxImage.None,bool destructive=false)
    {
        var kind=image switch{MessageBoxImage.Error=>DialogKind.Error,MessageBoxImage.Warning=>DialogKind.Warning,MessageBoxImage.Question=>DialogKind.Confirm,_=>DialogKind.Info};
        var spec=buttons switch{MessageBoxButton.YesNo=>DialogSpec.YesNo(destructive:destructive),MessageBoxButton.OKCancel=>DialogSpec.OkCancel(destructive:destructive),MessageBoxButton.YesNoCancel=>DialogSpec.YesNoCancel(destructive:destructive),MessageBoxButton.OK=>DialogSpec.Ok(),_=>throw new NotSupportedException("Botones de diálogo no soportados: "+buttons)};
        return Show(owner,text,title,spec,kind) switch{DialogChoice.Yes=>MessageBoxResult.Yes,DialogChoice.No=>MessageBoxResult.No,DialogChoice.Cancel=>MessageBoxResult.Cancel,_=>MessageBoxResult.OK};
    }
    internal static MessageBoxResult Show(string text,string title,MessageBoxButton buttons=MessageBoxButton.OK,MessageBoxImage image=MessageBoxImage.None)=>Show(null,text,title,buttons,image);
}
