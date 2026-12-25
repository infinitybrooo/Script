using CheatGuys.Script.Core;
using System.Text.Json;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    const string RhythmKey="script.timing.v1";
    static bool ValidTempo(double value)=>value is >=10 and <=1000;
    static TimingProfile LocalRhythm()
    {
        try
        {
            var p=JsonSerializer.Deserialize<TimingProfile>(Preferences.Get(RhythmKey,"{}"));
            if(p!=null&&ValidTempo(p.DialogueWordsPerMinute)&&ValidTempo(p.ActionWordsPerMinute)
                &&p.Calibration is >0 and <=1000)return p;
        }
        catch(Exception e) when(e is JsonException or InvalidCastException or Java.Lang.ClassCastException){}
        return new();
    }

    async Task StatisticsPage()
    {
        var source=Doc;
        var copy=workspace.Snapshot();
        var cast=DisplayCast;
        var page=Sheet("Estadísticas y duración");
        var profile=LocalRhythm();
        bool Current()=>ReferenceEquals(source,workspace.Document)&&source.Revision==copy.Revision
            &&Navigation.NavigationStack.LastOrDefault()==page;
        page.Body=Scroll(Text("Calculando duración…"));
        await Navigation.PushAsync(page);
        await Calculate(profile);

        async Task Adjust()
        {
            async Task<int?> Rate(string name,double value)
            {
                var text=await AskText(name,"Palabras por minuto (10–1000)","Continuar",keyboard:Keyboard.Numeric,initialValue:value.ToString("0"));
                if(text==null)return null;
                if(int.TryParse(text,out var rate)&&ValidTempo(rate))return rate;
                await Notice("Ritmo inválido","Escribe un número entero entre 10 y 1000.","Aceptar");
                return null;
            }
            if(await Rate("Diálogo",profile.DialogueWordsPerMinute) is not int dialogue)return;
            if(await Rate("Acción",profile.ActionWordsPerMinute) is int action)
                await Calculate(profile with{DialogueWordsPerMinute=dialogue,ActionWordsPerMinute=action},true);
        }
        async Task Calibrate()
        {
            var input=await AskText("Duración real","Minutos y segundos del capítulo (mm:ss)","Calibrar",placeholder:"12:30");
            if(input==null)return;
            var parts=input.Trim().Split(':');
            if(parts.Length!=2||parts[1].Length!=2||!parts.All(p=>p.All(char.IsAsciiDigit))
                ||!int.TryParse(parts[0],out int m)||m>9999||!int.TryParse(parts[1],out int s)||s>59||m+s==0)
            {
                await Notice("Duración inválida","Usa mm:ss, por ejemplo 04:35.","Aceptar");return;
            }
            await Calculate(profile,true,TimeSpan.FromSeconds(m*60+s));
        }
        async Task Calculate(TimingProfile proposed,bool save=false,TimeSpan? actual=null)
        {
            if(!Current())return;
            page.Body=Scroll(Text("Calculando duración…"));
            var (next,report)=await Task.Run(()=>{
                var rhythm=actual.HasValue?ScriptTiming.Calibrate(copy,cast,proposed,actual.Value):proposed;
                return (rhythm,ScriptTiming.Calculate(copy,cast,rhythm));
            });
            if(!Current()){page.Body=Text("El guion cambió. Vuelve a abrir las estadísticas.");return;}
            profile=next;
            if(save)Preferences.Set(RhythmKey,JsonSerializer.Serialize(profile));
            var scroll=new ScrollView();
            var list=new LazyBlocks(scroll,()=>Current()&&page.Body==scroll,[]){Padding=16,Spacing=14};
            string Time(TimeSpan time)=>ScriptTiming.Format(time);
            list.Add(Text($"≈ {Time(report.Estimate)}",30,Accent,true));
            list.Add(Text($"Rango {Time(report.Low)} – {Time(report.High)}\n≈ {report.Pages} {(report.Pages==1?"página":"páginas")} · {report.Scenes.Count} {(report.Scenes.Count==1?"escena":"escenas")} · {report.Words} palabras"));
            list.Add(Text($"Diálogo {profile.DialogueWordsPerMinute:0} y acción {profile.ActionWordsPerMinute:0} palabras/min · factor {profile.Calibration:0.###}",14,Muted));
            list.Add(Panel(Button("Ajustar ritmo o calibrar",async()=>{
                string[] options=report.Estimate>TimeSpan.Zero?["Cambiar palabras por minuto","Calibrar con duración real","Restablecer"]:["Cambiar palabras por minuto","Restablecer"];
                switch(await AskChoice("Ritmo de este dispositivo","Cancelar",null,options))
                {
                    case "Cambiar palabras por minuto":await Adjust();break;
                    case "Calibrar con duración real":await Calibrate();break;
                    case "Restablecer":await Calculate(new(),true);break;
                }
            })));
            var items=new List<LazyBlocks.Item>();
            void Row(Func<View> view,double height=90)=>items.Add(new(new object(),view,height));
            void Section(string name)=>Row(()=>Text(name,21,Ink,true),36);
            Section("Personajes");
            foreach(var c in report.Characters)
                Row(()=>Panel(Stack(Text(c.Id==""?"Sin asignar":c.Name,17,Ink,true),
                    Text($"{c.Speeches} {(c.Speeches==1?"parlamento":"parlamentos")} · {c.Share:P1} · ≈ {Time(c.Voice)}\n{c.Words} {(c.Words==1?"palabra":"palabras")} · {c.Scenes} {(c.Scenes==1?"escena":"escenas")} · máximo {c.LongestWords} palabras\nPensamientos {c.Thoughts} · Canciones {c.Songs} · Escritos {c.Written}",14))),155);
            Section("Escenas");
            foreach(var scene in report.Scenes)
                Row(()=>{
                    var link=Button($"{scene.Heading}\n≈ {Time(scene.Duration)} · {scene.Words} palabras",async()=>{
                        if(!Current())return;
                        await Navigation.PopToRootAsync();
                        if(ReferenceEquals(source,workspace.Document)&&source.Revision==copy.Revision)
                        {
                            reading=false;
                            await GoToDeliveryFinding(new(scene.Index,null,"",false,scene.SceneId));
                        }
                    });
                    link.LineBreakMode=LineBreakMode.WordWrap;
                    return link;
                });
            Section("Ritmo");
            Row(()=>Text($"Voz · {report.DialogueRatio:P0} de la duración. Barras relativas a la escena más larga.",14));
            double peak=Math.Max(1,report.Scenes.Select(x=>x.Duration.TotalSeconds).DefaultIfEmpty().Max());
            foreach(var scene in report.Scenes)
                Row(()=>Stack(Text($"Escena {scene.Index+1} · ≈ {Time(scene.Duration)}\nVoz {Time(scene.Voice)} · Acción {Time(scene.Action)} · Visible {Time(scene.Visible)}",14),
                    new ProgressBar{Progress=scene.Duration.TotalSeconds/peak}.Paint(ProgressBar.ProgressColorProperty,Accent)));
            list.SetItems(items);
            scroll.Content=list;page.Body=scroll;
            list.Settled=true;list.Cover(0,Height>0?Height:800);
        }
    }
}
