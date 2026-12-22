namespace InfinityScript.Mobile;

// Todo color de interfaz sale de un recurso «ibs.*»: cambia solo, sin reconstruir vistas ni suscribirse.
public static class StudioPaint
{
    // Tinte de lo que MAUI no expone: iconos, cursor, subrayado y lupa nativos.
    public static readonly BindableProperty TintProperty=BindableProperty.CreateAttached("Tint",typeof(Color),typeof(StudioPaint),null,
        propertyChanged:(view,_,_)=>(view as VisualElement)?.Handler?.UpdateValue("IbsTint"));
    public static Color? GetTint(BindableObject view)=>(Color?)view.GetValue(TintProperty);
    public static void SetTint(BindableObject view,Color? value)=>view.SetValue(TintProperty,value);

    internal static T Paint<T>(this T element,BindableProperty property,string token) where T:Element
    {
        element.ClearValue(property);element.SetDynamicResource(property,"ibs."+token);return element;
    }

    // La etapa siempre va escrita; el color solo la refuerza.
    internal static string? Stage(string? label)=>label switch{"Borrador"=>"Draft","Revisión"=>"Review","Preliminar"=>"Preliminary","Final"=>"Final",_=>null};

    internal static void MapNative()
    {
#if ANDROID
        Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Icon(handler.PlatformView,view as Image,(view as Image)?.Source));
        Microsoft.Maui.Handlers.ImageHandler.Mapper.AppendToMapping(nameof(Microsoft.Maui.IImage.Source),(handler,view)=>Icon(handler.PlatformView,view as Image,(view as Image)?.Source));
        Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Icon(handler.PlatformView,view as ImageButton,(view as ImageButton)?.Source));
        Microsoft.Maui.Handlers.ImageButtonHandler.Mapper.AppendToMapping(nameof(Microsoft.Maui.IImage.Source),(handler,view)=>Icon(handler.PlatformView,view as ImageButton,(view as ImageButton)?.Source));
        Microsoft.Maui.Handlers.ButtonHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>
        {
            if(handler.PlatformView is Google.Android.Material.Button.MaterialButton button&&Native(view as BindableObject) is{} color)
            {
                button.IconTintMode=Android.Graphics.PorterDuff.Mode.SrcIn!;button.IconTint=Android.Content.Res.ColorStateList.ValueOf(color);
            }
        });
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Field(handler.PlatformView,view as BindableObject));
        Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Field(handler.PlatformView,view as BindableObject));
        Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Field(handler.PlatformView,view as BindableObject));
        Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("IbsTint",(handler,view)=>Search(handler.PlatformView,view as BindableObject));
#endif
    }

#if ANDROID
    static Android.Graphics.Color? Native(BindableObject? view)=>view!=null&&GetTint(view) is{} color?Microsoft.Maui.Platform.ColorExtensions.ToPlatform(color):null;

    // Solo los iconos propios; logo, carátulas y fotos conservan sus colores.
    static void Icon(Android.Widget.ImageView image,BindableObject? view,ImageSource? source)
    {
        if(source is FileImageSource file&&!file.File.StartsWith("infinity_",StringComparison.Ordinal)&&Native(view) is{} color)image.SetColorFilter(color);
        else image.ClearColorFilter();
    }

    static void Field(Android.Widget.TextView field,BindableObject? view)
    {
        if(Native(view) is not{} color)return;
        // Con fondo propio no hay subrayado nativo: teñirlo pintaría toda la caja.
        if(view is VisualElement{BackgroundColor:null})field.BackgroundTintList=Android.Content.Res.ColorStateList.ValueOf(color);
        field.TextCursorDrawable?.SetTint(color);
        field.TextSelectHandle?.SetTint(color);field.TextSelectHandleLeft?.SetTint(color);field.TextSelectHandleRight?.SetTint(color);
        field.SetHighlightColor(Android.Graphics.Color.Argb(96,color.R,color.G,color.B));
    }

    static void Search(Android.Views.View native,BindableObject? view)
    {
        if(native is Android.Widget.ImageView image&&Native(view) is{} color)image.SetColorFilter(color);
        if(native is Android.Views.ViewGroup group)for(var i=0;i<group.ChildCount;i++)if(group.GetChildAt(i) is{} child)Search(child,view);
    }
#endif
}
