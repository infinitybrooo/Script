using Stopwatch=System.Diagnostics.Stopwatch;
namespace InfinityScript.Mobile;

// Una escena puede tener cientos de bloques. Solo se crean los cercanos a la pantalla; los demás reservan su altura
// estimada y se completan en los ratos sin actividad. Lo que el autor está viendo no se mueve cuando cambia lo de arriba.
sealed class LazyBlocks:VerticalStackLayout
{
    internal sealed record Item(object Key,Func<View> Create,double Estimate);
    // Cada lote es un subárbol que Android no vuelve a medir mientras no cambie.
    internal sealed class Batch:VerticalStackLayout
    {
        internal readonly List<Item> Items=[];
        internal bool Complete=>Children.Count>=Items.Count;
        internal double Reserved=>Items.Sum(item=>item.Estimate)+Spacing*(Items.Count-1);
    }

    const int BatchSize=4;
    readonly ScrollView viewport;
    readonly Func<bool> alive;
    readonly Dictionary<object,double> heights;
    List<(object Key,double Top,double Bottom)> positions=[];
    object? kept;
    long keptUntil,lastActivity;
    bool pumping;

    // Falso mientras se restaura la posición inicial: hasta entonces no se corrige nada.
    internal bool Settled {get;set;}

    internal LazyBlocks(ScrollView viewport,Func<bool> alive,Dictionary<object,double> heights)
    {
        this.viewport=viewport;this.alive=alive;this.heights=heights;
        viewport.Scrolled+=(_,_)=>Busy();
    }

    internal void Busy()=>lastActivity=Environment.TickCount64;
    // El bloque elegido manda sobre el primero visible mientras se acomoda el cambio.
    internal void Keep(object key){kept=key;keptUntil=Environment.TickCount64+600;}
    internal object? FirstVisible(double top)=>positions.FirstOrDefault(p=>p.Bottom>top).Key;

    // Conserva los lotes iguales del principio y del final y reutiliza las vistas de los que cambian.
    internal void SetItems(IReadOnlyList<Item> items)
    {
        var batches=Children.OfType<Batch>().ToList();
        bool Same(Batch batch,int at)
        {
            for(var i=0;i<batch.Items.Count;i++)if(!Equals(batch.Items[i].Key,items[at+i].Key))return false;
            return true;
        }
        int head=0,start=0,tail=batches.Count,end=items.Count;
        while(head<tail&&start+batches[head].Items.Count<=end&&Same(batches[head],start))start+=batches[head++].Items.Count;
        while(tail>head&&end-batches[tail-1].Items.Count>=start&&Same(batches[tail-1],end-batches[tail-1].Items.Count))end-=batches[--tail].Items.Count;
        var at=head>0?Children.IndexOf(batches[head-1])+1:batches.Count>0?Children.IndexOf(batches[0]):Children.Count;
        var views=new Dictionary<object,View>();
        foreach(var batch in batches[head..tail])
        {
            for(var i=0;i<batch.Children.Count;i++)views[batch.Items[i].Key]=(View)batch.Children[i];
            batch.Clear();Remove(batch);
        }
        for(;start<end;start+=BatchSize)
        {
            var batch=new Batch{Spacing=Spacing};
            batch.Items.AddRange(items.Skip(start).Take(Math.Min(BatchSize,end-start)));
            if(batch.Items.Any(item=>views.ContainsKey(item.Key)))
                foreach(var item in batch.Items)batch.Add(views.TryGetValue(item.Key,out var view)?view:item.Create());
            else batch.MinimumHeightRequest=batch.Reserved;
            Insert(at++,batch);
        }
        Start();
    }

    // Posición prevista de un bloque antes de que Android lo mida.
    internal double Expected(object key)
    {
        var y=Padding.Top;
        foreach(var child in Children)
        {
            if(child is not Batch batch){y+=40+Spacing;continue;}
            foreach(var item in batch.Items){if(Equals(item.Key,key))return y;y+=item.Estimate+Spacing;}
        }
        return 0;
    }

    // Lo que se verá en el primer fotograma se crea de inmediato.
    internal void Cover(double top,double bottom)
    {
        var y=Padding.Top;
        foreach(var child in Children.ToArray())
        {
            if(child is not Batch batch){y+=40+Spacing;continue;}
            var height=batch.Reserved;
            if(y+height>=top&&y<=bottom)while(!batch.Complete)Fill(batch,1000);
            y+=height+Spacing;
        }
    }

    static void Fill(Batch batch,long milliseconds)
    {
        var watch=Stopwatch.StartNew();
        do batch.Add(batch.Items[batch.Children.Count].Create());
        while(!batch.Complete&&watch.ElapsedMilliseconds<milliseconds);
        if(batch.Complete)batch.ClearValue(MinimumHeightRequestProperty);
    }

    void Start()
    {
        if(pumping)return;
        pumping=true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(16),Pump);
    }

    void Pump()
    {
        var pending=alive()?Children.OfType<Batch>().Where(batch=>!batch.Complete).ToList():[];
        if(pending.Count==0){pumping=false;return;}
        var delay=100;
        if(Settled&&viewport.Height>0&&Height>0)
        {
            var top=viewport.ScrollY;var bottom=top+viewport.Height;
            // Primero lo visible y lo que viene; lo de arriba, después.
            double Distance(Batch batch)=>batch.Y>=bottom?batch.Y-bottom:batch.Y+batch.Height<=top?(top-batch.Y-batch.Height)*1.5:0;
            var next=pending.MinBy(Distance)!;
            if(Distance(next)<=viewport.Height*2){Fill(next,8);delay=16;}
            else if(Environment.TickCount64-lastActivity>600){Fill(next,0);delay=80;}
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(delay),Pump);
    }

    // Android coloca los bloques antes de dibujarlos: corregir aquí evita que se vea el salto.
    protected override Size ArrangeOverride(Rect bounds)
    {
        var size=base.ArrangeOverride(bounds);
        var now=new List<(object Key,double Top,double Bottom)>(positions.Count+BatchSize);
        foreach(var batch in Children.OfType<Batch>())
            for(var i=0;i<batch.Children.Count;i++)
            {
                var view=(View)batch.Children[i];
                if(view.Height<=0)continue;
                now.Add((batch.Items[i].Key,batch.Y+view.Y,batch.Y+view.Y+view.Height));
                heights[batch.Items[i].Key]=view.Height;
            }
        if(Settled&&positions.Count>0&&viewport.Handler?.PlatformView is Android.Views.View native)
        {
            var density=native.Resources!.DisplayMetrics!.Density;
            var top=native.ScrollY/density;
            var current=now.ToDictionary(p=>p.Key,p=>p.Top);
            var anchor=Environment.TickCount64<keptUntil?positions.FirstOrDefault(p=>Equals(p.Key,kept)&&current.ContainsKey(p.Key)):default;
            if(anchor.Key==null&&top>=positions[0].Top)anchor=positions.FirstOrDefault(p=>p.Bottom>top&&current.ContainsKey(p.Key));
            if(anchor.Key!=null)
            {
                var pixels=(int)Math.Round((current[anchor.Key]-anchor.Top)*density);
                if(pixels!=0)native.ScrollBy(0,pixels);
            }
        }
        positions=now;
        return size;
    }
}
