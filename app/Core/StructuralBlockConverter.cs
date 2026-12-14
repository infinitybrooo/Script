using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace CheatGuys.Script.Core;

// Keep SchemaVersion 5 readable by earlier clients and preserve the printed
// heading on the Worker versions that still know only Imported/ScreenHeader.
internal sealed class StructuralBlockConverter : JsonConverter<ScriptBlock>
{
    private const string Prefix = "infinity:structure:";
    private readonly ConditionalWeakTable<JsonSerializerOptions, JsonSerializerOptions> plainOptions = new();

    private JsonSerializerOptions Plain(JsonSerializerOptions options) => plainOptions.GetValue(options, original =>
    {
        var copy = new JsonSerializerOptions(original);
        copy.Converters.Remove(this);
        return copy;
    });

    public override ScriptBlock? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var block = JsonSerializer.Deserialize<ScriptBlock>(ref reader, Plain(options));
        if (block is not {Kind:BlockKind.Imported, Cue:string cue} || !cue.StartsWith(Prefix,StringComparison.Ordinal))
            return block;

        var separator = cue.IndexOf(':', Prefix.Length);
        if (separator < 0 || !Enum.TryParse<BlockKind>(cue.AsSpan(Prefix.Length, separator-Prefix.Length),out var kind) ||
            !ScriptStructure.IsStructuralBlock(kind))
            return block;

        block.Kind = kind;
        block.Cue = cue[(separator+1)..];
        if (block.ExportStyle=="ScreenHeader" && block.SourceLines is [{Style:"ScreenHeader"} line] && line.Text==block.Text)
        {
            block.ExportStyle = "Action";
            block.SourceLines = null;
        }
        return block;
    }

    public override void Write(Utf8JsonWriter writer, ScriptBlock block, JsonSerializerOptions options)
    {
        var plain = Plain(options);
        if (!ScriptStructure.IsStructuralBlock(block.Kind))
        {
            JsonSerializer.Serialize(writer,block,plain);
            return;
        }

        var node = JsonSerializer.SerializeToNode(block,plain)!.AsObject();
        node[nameof(ScriptBlock.Kind)] = nameof(BlockKind.Imported);
        node[nameof(ScriptBlock.Cue)] = Prefix + block.Kind + ":" + block.Cue;
        if (block.SourceLines == null && !string.IsNullOrWhiteSpace(block.Text))
        {
            node[nameof(ScriptBlock.ExportStyle)] = "ScreenHeader";
            node[nameof(ScriptBlock.SourceLines)] = JsonSerializer.SerializeToNode(new[]{new PrintLine("ScreenHeader",block.Text)},plain);
        }
        node.WriteTo(writer,plain);
    }
}
