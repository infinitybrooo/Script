using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace CheatGuys.Script;
// Optional standalone host used only by legacy visual checks.
internal sealed class HomeWindow:Window
{
    public HomeWindow(IReadOnlyList<RecentScript> opened,IReadOnlyList<RecentScript> recent,string folder,Func<string,bool> open,Action create,Func<bool> browse,Func<string> chooseFolder)
    {Title="Inicio · Infinity Brothers Script Editor";Width=1040;Height=760;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowTheme.Apply(this);Content=new RecentDocumentsView(opened,recent,folder,open,create,browse,chooseFolder,Close);}
}
