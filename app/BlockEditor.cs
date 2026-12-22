using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CheatGuys.Script.Core;

namespace CheatGuys.Script;
public partial class MainWindow
{
    private sealed record BlockField(Guid Id,string Field);
    private readonly Dictionary<Guid,Border> _blockCards=[];
    private readonly Dictionary<(Guid Id,string Field),TextBox> _blockInputs=[];
    private void RenderBlocks()
    {
        BlocksHost.Children.Clear();_blockCards.Clear();_blockInputs.Clear();
        var cast=_characters;
        foreach(var b in ActiveScene.Blocks)
        {
            var stack=new StackPanel();
            var card=new Border {Tag=b.Id,Child=stack,CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),Padding=new Thickness(14,10,14,12),Margin=new Thickness(0,0,0,12),Background=(Brush)FindResource("Page")};
            _blockCards[b.Id]=card;BlocksHost.Children.Add(card);
            var row=new DockPanel {Margin=new Thickness(0,0,0,6)};
            var tools=new Button {Content="···",Style=(Style)FindResource("QuietButton"),Padding=new Thickness(7,0,7,0),MinHeight=24,ToolTip="Mover o eliminar este bloque",FontSize=13};DockPanel.SetDock(tools,Dock.Right);row.Children.Add(tools);
            var label=BlockPresentation.Resource(b.Kind)||b.Kind==BlockKind.Imported?BlockPresentation.Label(b,cast):Kinds.First(k=>k.Key==b.Kind).Value.ToUpperInvariant();
            if(BlockPresentation.Resource(b.Kind)){card.Background=ExteriorUi.Brush("Raised");card.BorderThickness=new Thickness(3,1,1,1);}
            row.Children.Add(new TextBlock {Text=label,FontSize=10,Foreground=(Brush)FindResource("Accent"),VerticalAlignment=VerticalAlignment.Center});stack.Children.Add(row);
            void Menu(object sender,RoutedEventArgs e){SelectBlock(b.Id);PopupMenu(sender,[("Subir bloque",()=>MoveBlock(b.Id,-1)),("Bajar bloque",()=>MoveBlock(b.Id,1)),("Eliminar bloque",()=>RemoveBlock(b.Id))]);}
            tools.Click+=Menu;
            card.MouseLeftButtonDown+=(_,_)=>SelectBlock(b.Id);
            var context=new ContextMenu();foreach(var entry in new (string Label,Action Run)[]{("Subir bloque",()=>MoveBlock(b.Id,-1)),("Bajar bloque",()=>MoveBlock(b.Id,1)),("Eliminar bloque",()=>RemoveBlock(b.Id))}){var item=new MenuItem {Header=entry.Label};item.Click+=(_,_)=>{SelectBlock(b.Id);entry.Run();};context.Items.Add(item);}card.ContextMenu=context;
            if(b.Kind==BlockKind.Dialogue)
            {
                stack.Children.Add(new TextBlock {Text=DialoguePresentation.DisplayCue(b,CharacterNameFor(b.CharacterId)),Foreground=DialogueAccent(b.CharacterId),FontWeight=FontWeights.SemiBold,Margin=new Thickness(56,4,0,4),FontSize=14});
                var parenthetical=BlockInput(b,"parenthetical",b.Parenthetical,(block,v)=>block.Parenthetical=v);
                parenthetical.ToolTip="Acotación de interpretación · opcional";parenthetical.MinHeight=30;parenthetical.FontSize=14;parenthetical.Foreground=(Brush)FindResource("Muted");parenthetical.Margin=new Thickness(40,0,28,2);stack.Children.Add(parenthetical);
            }
            if(b.Kind is BlockKind.Hud or BlockKind.Subjective or BlockKind.Screen or BlockKind.ObjectText)
            {
                var opening=b.Kind==BlockKind.Hud?"HUD DE AKANE · TEXTO VISIBLE":b.Kind==BlockKind.Subjective?"RECURSO SUBJETIVO · "+CharacterNameFor(b.CharacterId):b.Kind==BlockKind.Screen?"INSERTO DE PANTALLA":"INSERTO DE OBJETO";
                stack.Children.Add(new TextBlock {Text=opening,Foreground=(Brush)FindResource("Muted"),FontSize=11,Margin=new Thickness(3,2,0,6)});
                var cue=BlockInput(b,"cue",b.Cue,(block,v)=>block.Cue=v);cue.ToolTip="Dispositivo, objeto o indicación del recurso";cue.MinHeight=32;cue.FontSize=13;stack.Children.Add(cue);
            }
            var body=BlockInput(b,"text",b.Text,(block,v)=>block.Text=v);body.MinHeight=58;
            if(b.Kind==BlockKind.Dialogue)body.Margin=new Thickness(30,0,28,0);
            if(b.Kind==BlockKind.Transition)body.TextAlignment=TextAlignment.Right;
            if(b.Kind is BlockKind.SequenceStart or BlockKind.SequenceEnd or BlockKind.Camera)body.FontWeight=FontWeights.SemiBold;
            if(b.Kind==BlockKind.Note){body.FontStyle=FontStyles.Italic;body.Foreground=(Brush)FindResource("Muted");}
            stack.Children.Add(body);
            if(b.Kind is BlockKind.Hud or BlockKind.Subjective or BlockKind.Screen or BlockKind.ObjectText)
                stack.Children.Add(new TextBlock {Text=b.Kind==BlockKind.Hud?"FIN DEL HUD":b.Kind==BlockKind.Subjective?"FIN DEL RECURSO SUBJETIVO":"FIN DEL INSERTO",FontSize=10,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(3,8,0,0)});
            if(b.Kind==BlockKind.Note)stack.Children.Add(new TextBlock {Text="Solo trabajo · no se exporta a Word/PDF",FontSize=10,Foreground=(Brush)FindResource("Muted"),Margin=new Thickness(3,8,0,0)});
        }
        _blocksStale=false;
        ApplyBlockFont(new FontFamily(_preferences.Font));SyncBlockBorders();
    }
    private TextBox BlockInput(ScriptBlock block,string field,string text,Action<ScriptBlock,string> update)
    {
        var box=new TextBox {Text=text,Tag=new BlockField(block.Id,field),AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(3,6,3,6),FontSize=16,IsUndoEnabled=false,MinHeight=38,Margin=new Thickness(0)};
        System.Windows.Automation.AutomationProperties.SetName(box,Kinds.First(k=>k.Key==block.Kind).Value+" · "+(field=="text"?"Texto":field=="cue"?"Indicación":"Acotación"));
        _blockInputs[(block.Id,field)]=box;box.IsReadOnly=!CanWriteDocument()||_drawFailed;
        box.GotKeyboardFocus+=(_,_)=>SelectBlock(block.Id);
        box.TextChanged+=(_,_)=>
        {
            if(_rendering||!CanWriteDocument()||!DrawnCurrent)return;
            // Guardar en Drive cambia los objetos del guion sin redibujar: se busca siempre el bloque vigente.
            var current=ActiveScene.Blocks.FirstOrDefault(b=>b.Id==block.Id);if(current==null){RenderAll();return;}
            SelectBlock(block.Id);Capture(block.Id+field);current.SourceLines=null;update(current,box.Text);_continuousStale=true;Changed();
        };
        return box;
    }
    private void SyncBlockBorders()
    {
        foreach(var (id,card) in _blockCards)card.BorderBrush=(Brush)FindResource(id==_selected?"Accent":"Line");
    }
    private void ApplyBlockFont(FontFamily font)
    {
        HeadingInput.FontFamily=font;
        foreach(var box in _blockInputs.Values)box.FontFamily=font;
    }
    private void FocusBlock(Guid id,string field="text",int offset=-1,int length=0)
    {
        if(!_blockInputs.TryGetValue((id,field),out var box))return;
        SelectBlock(id);box.Focus();box.Select(offset<0?box.Text.Length:Math.Min(offset,box.Text.Length),length);box.BringIntoView();
    }
}
