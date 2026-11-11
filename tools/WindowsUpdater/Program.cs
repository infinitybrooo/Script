using System.Runtime.InteropServices;
using CheatGuys.Script.Core;
internal static class Program
{
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int MessageBox(IntPtr window,string text,string title,uint flags);
 [STAThread]static async Task<int> Main(string[] args){try{if(args.Length!=1)throw new IOException("Falta la solicitud verificada de actualización.");await WindowsUpdateRunner.Run(args[0]);return 0;}catch(OperationCanceledException){return 2;}catch(Exception ex){MessageBox(IntPtr.Zero,"No se completó la actualización. Tus guiones no se han eliminado.\n\n"+ex.Message,"Infinity Script · Actualización",0x10);return 1;}}
}
