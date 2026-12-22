using CheatGuys.Script.Core;
using InfinityScript.Mobile;

static class ThemeTests
{
    public static void Run(Action<bool,string> check)
    {
        check(new[]{null,""," ","azul","7","2","Dark,Light"}.All(v=>ThemePreference.Mode(v)==StudioThemeMode.System&&ThemePreference.Accent(v)==StudioAccent.Lavender),"AT1: valores ausentes o raros vuelven a Sistema y Lavanda");
        check(ThemePreference.Mode(" light ")==StudioThemeMode.Light&&ThemePreference.Accent("CORAL")==StudioAccent.Coral
            &&Enum.GetValues<StudioThemeMode>().All(m=>ThemePreference.Mode(m.ToString())==m)&&Enum.GetValues<StudioAccent>().All(a=>ThemePreference.Accent(a.ToString())==a),"AT1: cada elección guardada se recupera");
        check(!StudioTheme.Resolve(StudioThemeMode.System,StudioAccent.Coral,false).IsDark&&StudioTheme.Resolve(StudioThemeMode.System,StudioAccent.Coral,true).IsDark
            &&StudioTheme.Resolve(StudioThemeMode.Dark,StudioAccent.Coral,false).IsDark&&!StudioTheme.Resolve(StudioThemeMode.Light,StudioAccent.Coral,true).IsDark,"AT1: solo Sistema sigue el modo del teléfono");
        var low=new List<string>();
        foreach(var dark in new[]{true,false})foreach(var accent in Enum.GetValues<StudioAccent>())
        {
            var p=StudioTheme.Resolve(StudioThemeMode.System,accent,dark);
            var pairs=new List<(string,string)>{(p.OnAccent,p.Accent)};
            foreach(var back in new[]{p.Background,p.Surface,p.Raised,p.Selected})pairs.AddRange([(p.Ink,back),(p.Muted,back)]);
            foreach(var back in new[]{p.Background,p.Surface})pairs.AddRange([(p.Accent,back),(p.Review,back)]);
            low.AddRange(pairs.Where(x=>Ratio(x.Item1,x.Item2)<4.5).Select(x=>$"{accent}/{dark}: {x.Item1} sobre {x.Item2}"));
        }
        check(low.Count==0,"AT1: el texto de la paleta da al menos 4,5:1 "+string.Join("; ",low));

        var saved=new[]{"#FFFFFF","#FFE066","#8ABEFF","#C2ACFF","#000000","no es color",null};
        check(Enum.GetValues<StudioAccent>().All(a=>{var p=StudioTheme.Resolve(StudioThemeMode.Light,a);return saved.All(c=>new[]{p.Selected,p.Surface,p.Raised,p.Background}.All(back=>Ratio(ThemePreference.Readable(c,p.Selected),back)>=4.5));}),
            "AT1b: en Claro cualquier color de personaje se lee sobre todos los fondos");
        check(ThemePreference.Readable("#123456","#FFFFFF")=="#123456"&&ThemePreference.Hex("#12345")=="#BCA9DC"&&ThemePreference.Wash("#000000","#FFFFFF")=="#DBDBDB","AT1b: un color ya legible no se toca y lo ilegible cae en el neutro");
    }

    static double Ratio(string a,string b)
    {
        static double L(string hex){double C(int i){var s=Convert.ToInt32(hex.Substring(i,2),16)/255d;return s<=.04045?s/12.92:Math.Pow((s+.055)/1.055,2.4);}return .2126*C(1)+.7152*C(3)+.0722*C(5);}
        var (x,y)=(L(a),L(b));return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}
