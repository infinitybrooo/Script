using System.Text.Json;
namespace CheatGuys.Script.Core;
public static class SharedScript
{
    // The server accepts at most 500 changes. Publish layout after its new nodes exist. The cast travels
    // alone, after the text, so neither its conflict nor its size holds the text back.
    public static string[] BatchKeys(IEnumerable<string> keys)
    {
        var all=keys.ToArray();var text=all.Where(k=>k!=CharactersKey).OrderBy(k=>k=="layout"?1:0).Take(500).ToArray();return text.Length>0?text:all;
    }
    public static string Fingerprint(Dictionary<string,string> values)
    {
        var text=string.Concat(values.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>$"{p.Key.Length}:{p.Key}{p.Value.Length}:{p.Value}"));
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }
    public static Dictionary<string,string> Elements(ScriptProject project)
    {
        var values=new Dictionary<string,string> { ["metadata"]=JsonSerializer.Serialize(new {project.Title,project.Authors,project.Season,project.Episode,project.SceneNumberOffset}),["layout"]=JsonSerializer.Serialize(project.Scenes.Select(s=>new {s.Id,Blocks=s.Blocks.Select(b=>b.Id).ToArray()}))};
        foreach(var scene in project.Scenes){values["scene:"+scene.Id]=scene.DisplayNumber==null?JsonSerializer.Serialize(new {scene.Heading,scene.SourceHeading}):JsonSerializer.Serialize(new {scene.Heading,scene.SourceHeading,scene.DisplayNumber});foreach(var b in scene.Blocks)values["block:"+b.Id]=JsonSerializer.Serialize(b,ProjectCodec.Options);}return values;
    }
    // Contract with backend/src/drive-checkpoint.ts, pinned by backend/tests/fixtures/shared-contract.json.
    // A new shared key must reach both sides and that file before either is delivered.
    public const string CharactersKey="characters";
    public static readonly string[] SingletonKeys=["metadata","layout",CharactersKey];
    // The room holds the cast only once somebody edits it there. The document alone cannot know that,
    // so anything compared with a room must be described with that room's keys.
    public static Dictionary<string,string> Elements<T>(ScriptProject project,IReadOnlyDictionary<string,T> room)
    {
        var values=Elements(project);if(room.ContainsKey(CharactersKey))values[CharactersKey]=JsonSerializer.Serialize(project.Characters,ProjectCodec.Options);return values;
    }
    // The fingerprint covers the exact text stored by the room, so equal content keeps the room's own text.
    public static Dictionary<string,string> Wire(ScriptProject project,IReadOnlyDictionary<string,string> room,Func<string,string,string,bool>? same=null)
    {
        same??=Same;return Elements(project,room).ToDictionary(p=>p.Key,p=>room.TryGetValue(p.Key,out var prior)&&same(p.Key,prior,p.Value)?prior:p.Value);
    }
    public static bool Same(string key,string? left,string? right)
    {
        if(left==right)return true;if(left==null||right==null)return false;
        try{using var a=JsonDocument.Parse(left);using var b=JsonDocument.Parse(right);if(JsonElement.DeepEquals(a.RootElement,b.RootElement))return true;
            // Profiles written by other tools may omit fields that this model always writes.
            return key==CharactersKey&&JsonElement.DeepEquals(Normal(left),Normal(right));}
        catch(Exception ex)when(ex is JsonException or InvalidDataException){return false;}
        static JsonElement Normal(string raw)=>JsonSerializer.SerializeToElement(Characters(raw),ProjectCodec.Options);
    }
    static List<Character> Characters(string raw)
    {
        List<Character>? cast;try{cast=JsonSerializer.Deserialize<List<Character>>(raw,ProjectCodec.Options);}catch(JsonException ex){throw new InvalidDataException("Las fichas compartidas no son válidas.",ex);}
        return cast==null||cast.Any(c=>c?.Id==null)||cast.DistinctBy(c=>c.Id).Count()!=cast.Count?throw new InvalidDataException("Las fichas compartidas no son válidas."):cast;
    }
    // Limit of the `characters` value in validateElements, backend/src/script-model.ts.
    public const int CharactersLimit=1_000_000;
    public const string CharactersTooLarge="Las fichas de este capítulo superan el tamaño que admite el estudio; quita o reduce una imagen";
    public const string CharactersInvalid="Las fichas compartidas no son válidas; se conservan las de este equipo";
    public static bool Sendable(string key,string value)=>key!=CharactersKey||value.Length<=CharactersLimit;
    public static string CastText(ScriptProject project)=>JsonSerializer.Serialize(project.Characters,ProjectCodec.Options);
    // Mark of the cast's meaning: neither key order nor omitted defaults change it; the order of profiles does.
    public static string CastMark(string raw)
    {
        return Mark(JsonSerializer.SerializeToElement(Characters(raw),ProjectCodec.Options));
    }
    public static string ElementMark(string raw)=>Mark(JsonSerializer.Deserialize<JsonElement>(raw));
    static string Mark(JsonElement element)
    {
        using var output=new MemoryStream();using(var writer=new Utf8JsonWriter(output))Sorted(writer,element);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(output.ToArray())).ToLowerInvariant();
        static void Sorted(Utf8JsonWriter writer,JsonElement value)
        {
            if(value.ValueKind==JsonValueKind.Object){writer.WriteStartObject();foreach(var p in value.EnumerateObject().OrderBy(p=>p.Name,StringComparer.Ordinal)){writer.WritePropertyName(p.Name);Sorted(writer,p.Value);}writer.WriteEndObject();}
            else if(value.ValueKind==JsonValueKind.Array){writer.WriteStartArray();foreach(var item in value.EnumerateArray())Sorted(writer,item);writer.WriteEndArray();}
            else value.WriteTo(writer);
        }
    }
    // A room's cast is usable only if a document holding it would open. Remembered per text instance.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<string,object> readable=new();
    public static bool ValidCast(string raw)=>(bool)readable.GetValue(raw,static text=>Readable(text)!=null);
    static List<Character>? Readable(string raw)
    {
        try{var cast=Characters(raw);ProjectCodec.Decode(ProjectCodec.Encode(new ScriptProject{Characters=cast}));return cast;}
        catch(Exception ex)when(ex is InvalidDataException or JsonException or ArgumentException or NotSupportedException){return null;}
    }
    public enum CastChoice { Same, TakeRoom, Send, Ask, Invalid }
    // Both apps decide here what a room's cast means while nothing of this device waits to be sent for it.
    // `seen` marks the cast the last time this document matched the official one; unsent work matters only without it.
    // Send proposes the local cast over the room's revision; Ask proposes it over revision 0, so its author chooses.
    public static CastChoice DecideCast(ScriptProject local,string room,string? seen,bool canEdit,bool unsent)
    {
        if(!ValidCast(room))return CastChoice.Invalid;
        var mine=CastText(local);
        if(Same(CharactersKey,room,mine))return CastChoice.Same;
        if(!canEdit)return CastChoice.TakeRoom;
        if(seen!=null)return CastMark(mine)==seen?CastChoice.TakeRoom:CastMark(room)==seen?CastChoice.Send:CastChoice.Ask;
        if(!unsent)return CastChoice.TakeRoom;
        var shared=Characters(room).ToDictionary(c=>c.Id);
        return local.Characters.All(person=>shared.TryGetValue(person.Id,out var other)&&JsonElement.DeepEquals(JsonSerializer.SerializeToElement(person,ProjectCodec.Options),JsonSerializer.SerializeToElement(other,ProjectCodec.Options)))?CastChoice.TakeRoom:CastChoice.Ask;
    }
    // A capture proposes the cast only when its author may edit it, the room's is usable and theirs is not just outdated.
    public static bool ProposesCast(string room,string local,string? seen,bool canEdit)=>canEdit&&ValidCast(room)&&(seen==null||CastMark(local)!=seen);
    // A room that lost its cast would reject a saved operation that still carries it. It is rebuilt from the
    // bases only while the rest of it certainly was not applied.
    public static bool DropsWithCast(JsonElement operation,Func<string,int> revision)
    {
        var cast=false;foreach(var change in operation.GetProperty("changes").EnumerateArray()){var key=change.GetProperty("key").GetString()!;if(key==CharactersKey)cast=true;else if(change.GetProperty("base").GetInt32()!=revision(key))return false;}return cast;
    }
    // Only the layout retires nodes. Rooms may retain their values long after removal.
    public static Dictionary<string,(int Revision,string? Original)> OfflineBases(
        IReadOnlyDictionary<string,string> local,IReadOnlyDictionary<string,string> room,
        IReadOnlyDictionary<string,int> bases,Func<string,int> revision,Func<string,string?> known,
        IReadOnlyDictionary<string,string>? marks=null,JsonElement? operation=null,Action? conflict=null,bool layoutOnly=false)
    {
        var added=new Dictionary<string,(int,string?)>();
        // A replay owns its keys until its ack, even when an older cache omitted their bases.
        if(operation is {} pending)foreach(var change in pending.GetProperty("changes").EnumerateArray()){
            var key=change.GetProperty("key").GetString()!;
            if(key!=CharactersKey&&!bases.ContainsKey(key))
                added[key]=(change.TryGetProperty("base",out var rev)?rev.GetInt32():0,null);
        }
        void Ask(string key){
            added[key]=(0,known(key));
            if(!room.ContainsKey(key))return;
            // A saved operation replays its own base, independently of the next batch.
            var current=revision(key);
            if(current==0||operation is {} replay&&replay.GetProperty("changes").EnumerateArray().Any(c=>
                c.GetProperty("key").GetString()==key&&c.TryGetProperty("base",out var basis)&&basis.GetInt32()==current))
                conflict?.Invoke();
        }
        bool Matches(string key,string value)=>known(key) is {} prior?Same(key,prior,value):
            marks!=null&&marks.TryGetValue(key,out var mark)&&ElementMark(value)==mark;
        if(!layoutOnly)foreach(var (key,mine) in local){
            if(key==CharactersKey||bases.ContainsKey(key)||added.ContainsKey(key))continue;
            var other=room.GetValueOrDefault(key);
            if(Same(key,mine,other)||Matches(key,mine))continue;
            if(other!=null&&Matches(key,other))added[key]=(revision(key),known(key)??other);else Ask(key);
        }
        if(Same("layout",local["layout"],room["layout"]))return added;
        var active=ActiveNodes(room);
        // Never hide a pending edit behind a remote deletion, or silently delete a changed node.
        bool Node(string key)=>key.StartsWith("block:")||key.StartsWith("scene:");
        if(!bases.ContainsKey("layout")&&!added.ContainsKey("layout")&&
            local.Keys.Any(k=>Node(k)&&!active.Contains(k)&&(bases.ContainsKey(k)||added.ContainsKey(k))))
            Ask("layout");
        if((bases.ContainsKey("layout")||added.ContainsKey("layout"))&&active.Any(k=>!local.ContainsKey(k)&&
            room.TryGetValue(k,out var value)&&(!bases.ContainsKey("layout")||known(k)!=null||marks?.ContainsKey(k)==true)&&!Matches(k,value)))
            Ask("layout");
        if(bases.ContainsKey("layout")||added.ContainsKey("layout"))
            foreach(var key in local.Keys.Where(k=>Node(k)&&!room.ContainsKey(k)&&!bases.ContainsKey(k)&&!added.ContainsKey(k)))
                added[key]=(0,known(key));
        return added;
    }
    static HashSet<string> ActiveNodes(IReadOnlyDictionary<string,string> room)
    {
        using var layout=JsonDocument.Parse(room["layout"]);
        var active=new HashSet<string>();
        foreach(var scene in layout.RootElement.EnumerateArray()){
            active.Add("scene:"+scene.GetProperty("Id").GetGuid());
            foreach(var block in scene.GetProperty("Blocks").EnumerateArray())active.Add("block:"+block.GetGuid());
        }
        return active;
    }
    // A replay confirms the old operation, not the continued presence of its nodes.
    public static bool MissingPendingNode(IReadOnlyDictionary<string,string> local,IReadOnlyDictionary<string,string> room,IEnumerable<string> pending)
    {
        if(Same("layout",local["layout"],room["layout"]))return false;
        var active=ActiveNodes(room);
        return pending.Any(k=>(k.StartsWith("block:")||k.StartsWith("scene:"))&&local.ContainsKey(k)&&!active.Contains(k));
    }
    public static ScriptProject Apply(ScriptProject source,Dictionary<string,string> values)
    {
        var result=ProjectCodec.Clone(source);using var meta=JsonDocument.Parse(values["metadata"]);var m=meta.RootElement;result.Title=m.GetProperty("Title").GetString()!;result.Authors=m.GetProperty("Authors").GetString()!;result.Season=m.GetProperty("Season").GetInt32();result.Episode=m.GetProperty("Episode").GetString()!;result.SceneNumberOffset=m.GetProperty("SceneNumberOffset").GetInt32();if(result.Identity!=null){result.Identity.Season=source.Identity?.Season==null?null:result.Season;result.Identity.Episode=result.Episode;}
        using var layout=JsonDocument.Parse(values["layout"]);result.Scenes=[];foreach(var item in layout.RootElement.EnumerateArray()){var id=item.GetProperty("Id").GetGuid();using var heading=JsonDocument.Parse(values["scene:"+id]);var scene=new Scene {Id=id,Heading=heading.RootElement.GetProperty("Heading").GetString()!,SourceHeading=heading.RootElement.GetProperty("SourceHeading").GetString(),DisplayNumber=heading.RootElement.TryGetProperty("DisplayNumber",out var number)?number.GetString():null};foreach(var block in item.GetProperty("Blocks").EnumerateArray()){var b=JsonSerializer.Deserialize<ScriptBlock>(values["block:"+block.GetGuid()],ProjectCodec.Options)!;if(b.Id!=block.GetGuid())throw new InvalidDataException("Identidad de bloque remoto diferente.");scene.Blocks.Add(b);}result.Scenes.Add(scene);}
        if(values.TryGetValue(CharactersKey,out var cast)&&Readable(cast) is {} shared&&!Same(CharactersKey,cast,CastText(source)))result.Characters=shared;
        return ProjectCodec.Decode(ProjectCodec.Encode(result));
    }
}
