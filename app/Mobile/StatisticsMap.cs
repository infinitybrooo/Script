using Microsoft.Maui.Graphics.Platform;
using Font=Microsoft.Maui.Graphics.Font;
namespace InfinityScript.Mobile;

// Dibujos de Estadísticas. Los colores del tema se leen al pintar; los de personaje llegan ya resueltos.
internal static class StatisticsDraw
{
    internal static Color Theme(Func<CheatGuys.Script.Core.StudioPalette,string> pick)=>Color.FromArgb(pick(StudioThemeService.Palette));

    internal static GraphicsView View(IDrawable drawable,double height,double width=-1)
    {
        var view=new GraphicsView{Drawable=drawable,HeightRequest=height,BackgroundColor=Colors.Transparent,InputTransparent=true};
        if(width>0)view.WidthRequest=width;
        AutomationProperties.SetIsInAccessibleTree(view,false);
        return view;
    }

    // Trama del texto en pantalla: diagonales de tinta con borde, distinguible sin color.
    internal static void Hatch(ICanvas canvas,RectF area)
    {
        if(area.Width<=0||area.Height<=0)return;
        canvas.SaveState();
        canvas.ClipRectangle(area);
        canvas.StrokeColor=Theme(p=>p.Ink);canvas.StrokeSize=1.5f;
        for(var x=area.Left-area.Height;x<area.Right;x+=6.36f)canvas.DrawLine(x,area.Bottom,x+area.Height,area.Top);
        canvas.RestoreState();
        canvas.StrokeColor=Theme(p=>p.Control);canvas.StrokeSize=1;
        canvas.DrawRectangle(area.X+.5f,area.Y+.5f,Math.Max(0,area.Width-1),Math.Max(0,area.Height-1));
    }
}

internal sealed class HatchDrawable:IDrawable
{
    public void Draw(ICanvas canvas,RectF rect)
    {
        canvas.SaveState();
        var shape=new PathF();shape.AppendRoundedRectangle(rect,3);canvas.ClipPath(shape);
        StatisticsDraw.Hatch(canvas,rect);
        canvas.RestoreState();
    }
}

// Controles deslizantes de «Ajustar ritmo».
internal sealed class SlidersDrawable:IDrawable
{
    public void Draw(ICanvas canvas,RectF rect)
    {
        canvas.StrokeColor=StatisticsDraw.Theme(p=>p.Ink);canvas.StrokeSize=1.75f;canvas.StrokeLineCap=LineCap.Round;
        canvas.DrawLine(4,7,14,7);canvas.DrawLine(18,7,20,7);canvas.DrawCircle(16,7,2);
        canvas.DrawLine(4,17,6,17);canvas.DrawLine(10,17,20,17);canvas.DrawCircle(8,17,2);
    }
}

// Presencia de un personaje: una marca por escena, tan ancha como dura.
internal sealed class TrackDrawable(IReadOnlyList<double> weights,Func<int,bool> speaks,Color color):IDrawable
{
    public void Draw(ICanvas canvas,RectF rect)
    {
        var total=weights.Sum();float x=rect.Left;
        var line=StatisticsDraw.Theme(p=>p.Line);
        for(var i=0;i<weights.Count;i++)
        {
            var width=(float)(weights[i]/total*rect.Width);var pad=Math.Min(1,width*.2f);
            var on=speaks(i);var height=on?10f:2f;
            canvas.FillColor=on?color:line;
            canvas.FillRoundedRectangle(x+pad,rect.Center.Y-height/2,width-pad*2,height,on?2:1);
            x+=width;
        }
    }
}

// Reparto del tiempo de una escena; el largo de la barra es relativo a la escena más larga.
internal sealed class ShareBarDrawable(double voice,double action,double visible,double peak):IDrawable
{
    public void Draw(ICanvas canvas,RectF rect)
    {
        var total=voice+action+visible;
        if(total<=0){canvas.FillColor=StatisticsDraw.Theme(p=>p.Line);canvas.FillRectangle(rect.Left,rect.Center.Y-1,rect.Width,2);return;}
        var width=(float)(total/peak*rect.Width);
        var parts=(voice>0?1:0)+(action>0?1:0)+(visible>0?1:0);
        var text=visible>0?Math.Max(6,(float)(visible/total*width)):0;
        var rest=Math.Max(0,width-text-(parts-1));
        float x=rect.Left;
        void Part(double seconds,Color color)
        {
            if(seconds<=0)return;
            var w=(float)(seconds/(voice+action)*rest);
            canvas.FillColor=color;canvas.FillRoundedRectangle(x,rect.Top,w,rect.Height,2);x+=w+1;
        }
        Part(voice,StatisticsDraw.Theme(p=>p.Accent));
        Part(action,StatisticsDraw.Theme(p=>p.Control));
        if(text>0)StatisticsDraw.Hatch(canvas,new RectF(x,rect.Top,text,rect.Height));
    }
}

// Mapa del capítulo en un solo lienzo: columnas por escena y sus números.
internal sealed class ChapterMap:IDrawable
{
    const float Edge=2,Columns=88;
    readonly (double Voice,double Action,double Visible)[] scenes;
    readonly double[] weights;
    readonly double total;
    readonly float scale;
    float width;
    internal int Selected;
    internal GraphicsView View {get;}
    internal double[] Weights=>weights;

    // Una escena sin duración conserva un hueco mínimo; si ninguna dura, todas miden igual.
    internal static double[] Weigh(IReadOnlyList<double> seconds)
    {
        var sum=seconds.Sum();
        return [..seconds.Select(s=>sum>0?Math.Max(s,sum/500):1)];
    }

    internal ChapterMap((double Voice,double Action,double Visible)[] scenes,int selected,Action<int> choose)
    {
        this.scenes=scenes;Selected=selected;
        weights=Weigh([..scenes.Select(s=>s.Voice+s.Action+s.Visible)]);total=weights.Sum();
        scale=Android.Content.Res.Resources.System?.Configuration?.FontScale??1;
        View=new GraphicsView{Drawable=this,HeightRequest=Edge+Columns+4+18*scale,Margin=new Thickness(-Edge,0),BackgroundColor=Colors.Transparent};
        View.HandlerChanged+=(_,_)=>{
            if(View.Handler?.PlatformView is not Android.Views.View native)return;
            var slop=Android.Views.ViewConfiguration.Get(native.Context!)!.ScaledTouchSlop;
            var density=native.Resources!.DisplayMetrics!.Density;
            float x=0,y=0;var dragging=false;
            // Toque o arrastre horizontal eligen; el gesto vertical sigue siendo del desplazamiento.
            native.Touch+=(_,e)=>{
                if(e.Event is not{} touch)return;
                e.Handled=true;
                var dx=Math.Abs(touch.GetX()-x);var dy=Math.Abs(touch.GetY()-y);
                switch(touch.ActionMasked)
                {
                    case Android.Views.MotionEventActions.Down:x=touch.GetX();y=touch.GetY();dragging=false;break;
                    case Android.Views.MotionEventActions.Move:
                        if(!dragging&&dx>slop&&dx>dy){dragging=true;native.Parent?.RequestDisallowInterceptTouchEvent(true);}
                        if(dragging)choose(At(touch.GetX()/density));
                        break;
                    case Android.Views.MotionEventActions.Up:
                        if(dragging||dx<=slop&&dy<=slop)choose(At(touch.GetX()/density));
                        dragging=false;break;
                    case Android.Views.MotionEventActions.Cancel:dragging=false;break;
                }
            };
        };
    }

    int At(float x)
    {
        var at=(x-Edge)/Math.Max(1,width-Edge*2)*total;
        for(var i=0;i<weights.Length;i++)if((at-=weights[i])<0)return i;
        return weights.Length-1;
    }

    public void Draw(ICanvas canvas,RectF rect)
    {
        width=rect.Width;
        var inner=rect.Width-Edge*2;
        var accent=StatisticsDraw.Theme(p=>p.Accent);var control=StatisticsDraw.Theme(p=>p.Control);
        var centers=new float[weights.Length];
        RectF chosen=default;
        float x=Edge;
        for(var i=0;i<weights.Length;i++)
        {
            var w=(float)(weights[i]/total*inner);var pad=Math.Min(1,w*.2f);
            centers[i]=x+w/2;
            if(i==Selected)chosen=new RectF(x,Edge,w,Columns);
            var (voice,action,visible)=scenes[i];var seconds=voice+action+visible;
            if(seconds<=0){canvas.FillColor=StatisticsDraw.Theme(p=>p.Line);canvas.FillRectangle(x+pad,Edge+Columns-2,w-pad*2,2);}
            else
            {
                var parts=(voice>0?1:0)+(action>0?1:0)+(visible>0?1:0);
                float Height(double s)=>s>0?Math.Max(2,(float)(s/seconds*(Columns-parts))):0;
                float hv=Height(voice),ha=Height(action),ht=Height(visible);
                var excess=hv+ha+ht-(Columns-parts);
                if(hv>=ha&&hv>=ht)hv-=excess;else if(ha>=ht)ha-=excess;else ht-=excess;
                var y=(float)Edge;
                if(ht>0){y++;StatisticsDraw.Hatch(canvas,new RectF(x+pad,y,w-pad*2,ht));y+=ht;}
                if(ha>0){y++;canvas.FillColor=control;canvas.FillRectangle(x+pad,y,w-pad*2,ha);y+=ha;}
                if(hv>0){y++;canvas.FillColor=accent;canvas.FillRectangle(x+pad,y,w-pad*2,hv);}
            }
            x+=w;
        }
        if(chosen.Height>0)
        {
            var w=Math.Max(10,chosen.Width);
            canvas.StrokeColor=StatisticsDraw.Theme(p=>p.Ink);canvas.StrokeSize=2;
            canvas.DrawRoundedRectangle(Math.Clamp(chosen.Center.X-w/2,1,Math.Max(1,rect.Width-w-1)),1,w,Columns+2,4);
        }

        // Con muchas escenas: la 1, cada 10 y la elegida; nunca se pisan.
        var used=new List<(float Left,float Right)>();
        var size=12*scale;
        void Number(int i,bool strong)
        {
            var text=(i+1).ToString();var w=text.Length*size*.6f;
            var left=Math.Clamp(centers[i]-w/2,0,Math.Max(0,rect.Width-w));
            if(used.Any(u=>left<u.Right+1&&left+w>u.Left-1))return;
            used.Add((left,left+w));
            canvas.Font=new Font(strong?"InstrumentSans-Bold.ttf":"InstrumentSans-Regular.ttf");
            canvas.FontSize=size;canvas.FontColor=StatisticsDraw.Theme(p=>strong?p.Ink:p.Muted);
            canvas.DrawString(text,left-4,Edge+Columns+4,w+8,18*scale,HorizontalAlignment.Center,VerticalAlignment.Center);
        }
        if(Selected>=0&&Selected<weights.Length)Number(Selected,true);
        for(var i=0;i<weights.Length;i++)if(weights.Length<=16||i==0||(i+1)%10==0)Number(i,false);
    }
}
