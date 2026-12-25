using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
namespace CheatGuys.Script;

// Dibujo del mapa del capítulo: pocos elementos propios que se pintan solos y se reparten el ancho según la duración.
internal static class StatisticsDraw
{
    // Cada escena ocupa 2 px fijos (1 de aire a cada lado) más su parte del resto según su duración.
    internal static (double X,double Width)[] Slots(double width,IReadOnlyList<double> weights)
    {
        var slots=new (double,double)[weights.Count];if(weights.Count==0)return slots;
        var total=weights.Sum();var pad=Math.Min(2,width/weights.Count);var free=Math.Max(0,width-pad*weights.Count);double x=0;
        for(var i=0;i<weights.Count;i++){var w=pad+free*(total>0?weights[i]/total:1d/weights.Count);slots[i]=(x,w);x+=w;}
        return slots;
    }
    internal static Brush Brush(string key)=>ExteriorUi.Brush(key);
    internal static Brush Hatch()
    {
        var brush=new DrawingBrush(new GeometryDrawing(Brush("Ink"),null,new RectangleGeometry(new Rect(0,0,1.5,4.5))))
        {TileMode=TileMode.Tile,Viewport=new Rect(0,0,4.5,4.5),ViewportUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,4.5,4.5),ViewboxUnits=BrushMappingMode.Absolute,Transform=new RotateTransform(45)};
        return brush;
    }
    internal static void HatchRect(DrawingContext dc,Rect rect,double radius)
    {
        dc.DrawRoundedRectangle(Hatch(),null,rect,radius,radius);
        if(rect.Width>2&&rect.Height>2){rect.Inflate(-.5,-.5);dc.DrawRoundedRectangle(null,new Pen(Brush("Control"),1),rect,radius,radius);}
    }
    internal static FormattedText Text(Visual visual,string value,Brush brush,bool bold=false)=>new(value,System.Globalization.CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,
        new Typeface(StudioAppearance.Font,FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal),12,brush,VisualTreeHelper.GetDpi(visual).PixelsPerDip);
}

internal sealed class StatisticsRibbon(IReadOnlyList<double> weights):Panel
{
    protected override Size MeasureOverride(Size available)
    {
        var width=double.IsInfinity(available.Width)?0:available.Width;var slots=StatisticsDraw.Slots(width,weights);
        for(var i=0;i<InternalChildren.Count;i++)InternalChildren[i].Measure(new Size(slots[i].Width,Height));
        return new Size(width,Height);
    }
    protected override Size ArrangeOverride(Size final)
    {
        var slots=StatisticsDraw.Slots(final.Width,weights);
        for(var i=0;i<InternalChildren.Count;i++)InternalChildren[i].Arrange(new Rect(slots[i].X,0,slots[i].Width,final.Height));
        return final;
    }
}

/// <summary>Una escena del mapa: texto en pantalla arriba, acción en medio y voz abajo. Clic elige; Enter va al guion.</summary>
internal sealed class StatisticsColumn:Button
{
    readonly double _voice,_action,_visible;readonly Action _open;bool _chosen;
    internal Guid SceneId{get;}
    internal StatisticsColumn(Guid sceneId,double voice,double action,double visible,Action open)
    {
        SceneId=sceneId;_voice=voice;_action=action;_visible=visible;_open=open;
        Style=new Style(typeof(Button));Template=null;FocusVisualStyle=null;MinWidth=0;MinHeight=0;Cursor=Cursors.Hand;SnapsToDevicePixels=true;
    }
    internal bool Chosen{get=>_chosen;set{_chosen=value;Panel.SetZIndex(this,value?1:0);InvalidateVisual();}}
    protected override void OnKeyDown(KeyEventArgs e){if(e.Key==Key.Enter){e.Handled=true;_open();return;}base.OnKeyDown(e);}
    protected override void OnMouseEnter(MouseEventArgs e){base.OnMouseEnter(e);InvalidateVisual();}
    protected override void OnMouseLeave(MouseEventArgs e){base.OnMouseLeave(e);InvalidateVisual();}
    protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e){base.OnIsKeyboardFocusedChanged(e);InvalidateVisual();}
    protected override void OnRender(DrawingContext dc)
    {
        var bounds=new Rect(RenderSize);
        dc.DrawRoundedRectangle(IsMouseOver?StatisticsDraw.Brush("Hover"):Brushes.Transparent,null,bounds,4,4);
        var inner=bounds.Width>=3?bounds.Width-2:bounds.Width;var left=(bounds.Width-inner)/2;
        var parts=new[]{_visible,_action,_voice};var count=parts.Count(p=>p>0);var sum=parts.Sum();
        if(sum>0)
        {
            var heights=parts.Select(p=>p>0?Math.Max(2,(bounds.Height-count)*p/sum):0).ToArray();
            var excess=heights.Sum()+count-bounds.Height;var tallest=Array.IndexOf(heights,heights.Max());heights[tallest]-=Math.Max(0,excess);
            double y=0;
            for(var i=0;i<3;i++)
            {
                if(heights[i]<=0)continue;y+=1;var rect=new Rect(left,y,inner,heights[i]);y+=heights[i];
                if(i==0)StatisticsDraw.HatchRect(dc,rect,0);else dc.DrawRectangle(StatisticsDraw.Brush(i==1?"Control":"Accent"),null,rect);
            }
        }
        if(Chosen){bounds.Inflate(1,1);dc.DrawRoundedRectangle(null,new Pen(StatisticsDraw.Brush("Ink"),2),bounds,4,4);}
        if(IsKeyboardFocused){bounds.Inflate(3,3);dc.DrawRoundedRectangle(null,new Pen(StatisticsDraw.Brush("Accent"),2),bounds,6,6);}
    }
}

/// <summary>Números de escena bajo el mapa. Con muchas escenas solo la primera, cada diez y la elegida.</summary>
internal sealed class StatisticsNumbers(IReadOnlyList<double> weights):FrameworkElement
{
    int _chosen=-1;
    internal int Chosen{set{_chosen=value;InvalidateVisual();}}
    protected override void OnRender(DrawingContext dc)
    {
        var slots=StatisticsDraw.Slots(ActualWidth,weights);if(slots.Length==0)return;
        var every=slots.Length<=20?1:10;while(every>1&&every*ActualWidth/slots.Length<28)every*=every.ToString()[0]=='1'?5:2;
        for(var i=0;i<slots.Length;i++)
        {
            var chosen=i==_chosen;
            if(!chosen&&!(every==1||i==0||(i+1)%every==0))continue;
            var text=StatisticsDraw.Text(this,(i+1).ToString(),StatisticsDraw.Brush(chosen?"Ink":"Muted"),chosen);
            var x=Math.Clamp(slots[i].X+(slots[i].Width-text.Width)/2,0,Math.Max(0,ActualWidth-text.Width));
            // Ningún número encima del de la escena elegida.
            if(!chosen&&_chosen>=0&&Math.Abs(slots[_chosen].X+slots[_chosen].Width/2-(x+text.Width/2))<text.Width/2+12&&(every>1||slots[i].Width<text.Width))continue;
            dc.DrawText(text,new Point(x,1));
        }
    }
}

/// <summary>Pista de un personaje: un tramo en cada escena donde habla.</summary>
internal sealed class StatisticsLane(IReadOnlyList<double> weights,IReadOnlyList<bool> speaks,Color color):FrameworkElement
{
    int _band=-1;bool _dim;
    internal Color Color=>color;
    internal IReadOnlyList<bool> Speaks=>speaks;
    internal void State(int band,bool dim){_band=band;_dim=dim;InvalidateVisual();}
    protected override void OnRender(DrawingContext dc)
    {
        var slots=StatisticsDraw.Slots(ActualWidth,weights);
        var surface=((SolidColorBrush)StatisticsDraw.Brush("Panel")).Color;
        byte Mix(byte a,byte b)=>(byte)Math.Round(b+(a-b)*.38);
        var fill=new SolidColorBrush(_dim?Color.FromRgb(Mix(color.R,surface.R),Mix(color.G,surface.G),Mix(color.B,surface.B)):color);
        for(var i=0;i<slots.Length;i++)
        {
            var (x,width)=slots[i];
            if(i==_band)dc.DrawRectangle(StatisticsDraw.Brush("Selected"),null,new Rect(x,0,width,ActualHeight));
            var inner=width>=3?width-2:width;var height=speaks[i]?10:2;
            dc.DrawRoundedRectangle(speaks[i]?fill:StatisticsDraw.Brush("Line"),null,new Rect(x+(width-inner)/2,Math.Round((ActualHeight-height)/2),inner,height),2,2);
        }
    }
}

/// <summary>Eje de tiempo del mapa.</summary>
internal sealed class StatisticsAxis(TimeSpan total):FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        var muted=StatisticsDraw.Brush("Muted");var seconds=total.TotalSeconds;
        dc.DrawText(StatisticsDraw.Text(this,"0:00",muted),new Point(0,1));
        if(seconds<=0||ActualWidth<=0)return;
        var end=StatisticsDraw.Text(this,Core.ScriptTiming.Format(total),muted);var limit=ActualWidth-end.Width-8;
        var step=new[]{60,300,600,900,1800,3600,7200,36000}.FirstOrDefault(s=>ActualWidth*s/seconds>=56&&(s>=300||seconds<600),36000);
        for(double t=step;t<seconds;t+=step)
        {
            var text=StatisticsDraw.Text(this,Core.ScriptTiming.Format(TimeSpan.FromSeconds(t)),muted);var x=ActualWidth*t/seconds-text.Width/2;
            if(x+text.Width<=limit)dc.DrawText(text,new Point(x,1));
        }
        dc.DrawText(end,new Point(ActualWidth-end.Width,1));
    }
}

/// <summary>Reparto del tiempo de una fila: voz, acción y texto en pantalla, proporcional a la escena más larga.</summary>
internal sealed class StatisticsBar(double voice,double action,double visible,double longest):FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        var sum=voice+action+visible;if(sum<=0||longest<=0)return;
        var width=ActualWidth*sum/longest;var top=Math.Round((ActualHeight-8)/2);double x=0;
        var parts=new[]{voice,action,visible};var gaps=parts.Count(p=>p>0)-1;
        for(var i=0;i<3;i++)
        {
            if(parts[i]<=0)continue;var w=Math.Max(i==2?6:1,(width-gaps)*parts[i]/sum);var rect=new Rect(x,top,w,8);x+=w+1;
            if(i==2)StatisticsDraw.HatchRect(dc,rect,2);else dc.DrawRoundedRectangle(StatisticsDraw.Brush(i==0?"Accent":"Control"),null,rect,2,2);
        }
    }
}
