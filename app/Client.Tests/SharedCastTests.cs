using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text.Json;
using System.Text.Json.Nodes;
// Fichas del capítulo (`characters`) en la sala compartida. Sin red.
static class SharedCastTests
{
 const string Key="characters";
 public static async Task Run(string root,Action<bool,string> check){
  var folder=Path.Combine(root,"shared-cast");Directory.CreateDirectory(folder);
  Character Person(string id,string notes)=>new(){Id=id,Name=id.ToUpperInvariant(),FullName="Ficha "+id,Notes=notes,AccentColor="#AA77FF"};
  ScriptProject Doc(params Character[] cast){var d=DocumentWorkspace.New("Ensayo de fichas · no canon",[]);d.Scenes[0].Blocks=[new(){Text="Uno"},new(){Text="Dos"}];d.Characters=[..cast];return d;}
  ScriptProject Edit(ScriptProject d,Action<ScriptProject> change){var copy=ProjectCodec.Clone(d);change(copy);return copy;}
  string Cast(IEnumerable<Character> cast,bool indented)=>JsonSerializer.Serialize(cast,new JsonSerializerOptions(ProjectCodec.Options){WriteIndented=indented});
  Dictionary<string,string> Room(ScriptProject d,string? cast){var values=SharedScript.Elements(d);if(cast!=null)values[Key]=cast;return values;}
  Dictionary<string,string> Full(ScriptProject d)=>Room(d,Cast(d.Characters,false));
  Dictionary<string,object> Values(Dictionary<string,string> values,int revision)=>values.ToDictionary(p=>p.Key,p=>(object)new{value=p.Value,revision});
  JsonElement Snapshot(Dictionary<string,string> values,int revision)=>JsonSerializer.SerializeToElement(new{type="snapshot",values=Values(values,revision),history=Array.Empty<object>()});
  JsonElement Ack(string opId,string status,Dictionary<string,object> values)=>JsonSerializer.SerializeToElement(new{type="ack",opId,status,values,history=Array.Empty<object>()});
  string File_()=>Path.Combine(folder,Guid.NewGuid()+".live.json");
  async Task Send(LiveSession link,ScriptProject d){try{await link.Flush(d);}catch(Exception ex)when(ex is InvalidOperationException or System.Net.WebSockets.WebSocketException){}}
  JsonNode State(string path)=>JsonNode.Parse(File.ReadAllText(path))!;
  JsonObject? Operation(string path)=>State(path)["operation"] as JsonObject;
  string[] Sent(string path)=>Operation(path)?["changes"]!.AsArray().Select(c=>c!["key"]!.GetValue<string>()).ToArray()??[];
  int? SentBase(string path)=>Operation(path)?["changes"]!.AsArray().SingleOrDefault(c=>c!["key"]!.GetValue<string>()==Key)?["base"]!.GetValue<int>();
  int? Base(string path,string key=Key)=>State(path)["bases"]![key]?.GetValue<int>();
  string Block(ScriptProject d,int i)=>"block:"+d.Scenes[0].Blocks[i].Id;
  string Notes(ScriptProject? d)=>d==null?"sin cambios":string.Join("|",d.Characters.Select(c=>c.Id+":"+c.Notes));
  WorkflowSnapshot Reader()=>new(false,null,0,null,new(true,false,false,false,false),EffectiveRole:"reader");

  var shared=Doc(Person("a","sala"),Person("c","otra"));
  var official=SharedScript.CastText(shared);var mark=SharedScript.CastMark(official);

  // La marca y la decisión, sin sesión.
  {
   var reordered="[{\"Notes\":\"sala\",\"FullName\":\"Ficha a\",\"Name\":\"A\",\"Id\":\"a\",\"AccentColor\":\"#AA77FF\"},{\"AccentColor\":\"#AA77FF\",\"Id\":\"c\",\"Name\":\"C\",\"FullName\":\"Ficha c\",\"Notes\":\"otra\"}]";
   check(SharedScript.CastMark(reordered)==mark&&SharedScript.CastMark(Cast(shared.Characters.AsEnumerable().Reverse(),false))!=mark,"Fichas · la marca ignora claves y valores por defecto, no el orden de fichas");
   var same=Edit(shared,_=>{});var edited=Edit(shared,d=>d.Characters[0].Notes="mía");var subset=Edit(shared,d=>d.Characters.RemoveAt(1));var moved=Edit(shared,d=>d.Characters[0].Notes="nueva sala");var room=SharedScript.CastText(moved);
   SharedScript.CastChoice Decide(ScriptProject local,string remote,string? seen,bool edit=true,bool unsent=true)=>SharedScript.DecideCast(local,remote,seen,edit,unsent);
   check(Decide(same,official,null)==SharedScript.CastChoice.Same,"Fichas · iguales no cambian nada");
   check(Decide(edited,room,mark,false)==SharedScript.CastChoice.TakeRoom,"Fichas · sin permiso se toma la sala");
   check(Decide(shared,room,mark)==SharedScript.CastChoice.TakeRoom,"Fichas · sin edición propia se toma la sala aunque haya texto pendiente");
   check(Decide(edited,official,mark,unsent:false)==SharedScript.CastChoice.Send,"Fichas · solo editó el autor: se envía");
   check(Decide(edited,room,mark)==SharedScript.CastChoice.Ask,"Fichas · ambos cambiaron: elige la persona");
   check(Decide(edited,room,null,unsent:false)==SharedScript.CastChoice.TakeRoom&&Decide(subset,official,null)==SharedScript.CastChoice.TakeRoom&&Decide(edited,official,null)==SharedScript.CastChoice.Ask,"Fichas · sin marca: sala si no hay envíos o todo está en ella; si no, se pregunta");
   foreach(var invalid in new[]{"{","[{\"Id\":\"a\"},{\"Id\":\"a\"}]","[{\"Id\":\"a\",\"AccentColor\":\"rojo\"}]","[{\"Id\":\"\"}]","null"})
    check(!SharedScript.ValidCast(invalid)&&Decide(edited,invalid,mark)==SharedScript.CastChoice.Invalid,"Fichas · se rechazan fichas remotas inválidas "+invalid);
   check(SharedScript.BatchKeys([Key,"layout","metadata"]).SequenceEqual(["metadata","layout"])&&SharedScript.BatchKeys([Key]).SequenceEqual([Key]),"Fichas · viajan en un lote propio después del texto");
  }

  foreach(var indented in new[]{false,true}){
   var room=Room(shared,Cast(shared.Characters,indented));var format=indented?"indentadas":"compactas";
   using var link=new LiveSession(File_());var local=Edit(shared,d=>d.Characters[0].Notes="vieja");var applied=await link.Accept(Snapshot(room,3),local,false);
   check(Notes(applied)=="a:sala|c:otra"&&!link.Pending&&!link.Conflict,"Fichas · una ficha remota llega al documento sincronizado ("+format+")");
   check(link.Fingerprint(applied!)==SharedScript.Fingerprint(room),"Fichas · la huella es la de la sala con fichas "+format);
  }
  {
   // Tras aplicar y guardar, un cambio posterior vuelve a tomarse, también al reiniciar.
   var path=File_();var doc=Edit(shared,d=>d.Characters[0].Notes="vieja");
   using(var link=new LiveSession(path)){doc=(await link.Accept(Snapshot(Full(shared),3),doc,false))!;link.Settle(doc);}
   check(State(path)["castSeen"]!.GetValue<string>()==mark,"Fichas · se recuerda la última versión coincidente");
   var deleted=Edit(shared,d=>d.Characters.RemoveAt(1));var typed=Edit(doc,d=>d.Scenes[0].Blocks[0].Text="texto pendiente");
   using var next=new LiveSession(path);var applied=await next.Accept(Snapshot(Full(deleted),4),typed,true);
   check(Notes(applied)=="a:sala"&&applied!.Scenes[0].Blocks[0].Text=="texto pendiente"&&Base(path)==null&&!next.Conflict,"Fichas · una ficha borrada en la sala no resucita al reiniciar con texto pendiente");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,_=>{});await link.Accept(Snapshot(Full(shared),4),doc,false);
   doc.Characters[0].Notes="edición local";link.Capture(doc);await Send(link,doc);
   check(Sent(path).SequenceEqual([Key])&&SentBase(path)==4,"Fichas · una edición local viaja con la revisión conocida");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,_=>{});await link.Accept(Snapshot(Room(shared,null),2),doc,false);
   check(State(path)["castSeen"]!.GetValue<string>()==mark,"Fichas · sin fichas en la sala y todo en Drive, la oficial es la del documento");
   doc.Characters[0].Notes="solo aquí";link.Capture(doc);await Send(link,doc);
   check(!link.Pending&&link.Fingerprint(doc)==SharedScript.Fingerprint(Room(shared,null)),"Fichas · una sala sin fichas no las recibe");
  }
  // Estado guardado por la versión anterior: `known` ya traía fichas que nunca se aplicaron y no hay marca.
  foreach(var withBlock in new[]{false,true})foreach(var subset in new[]{false,true}){
   var path=File_();var doc=Edit(shared,d=>{if(subset)d.Characters.RemoveAt(1);else d.Characters[0].Notes="vieja";if(withBlock)d.Scenes[0].Blocks[0].Text="pendiente";});
   var bases=withBlock?new Dictionary<string,int>{[Block(doc,0)]=2}:[];
   File.WriteAllText(path,JsonSerializer.Serialize(new{known=Values(Full(shared),2),bases,comments=new{}}));
   using var link=new LiveSession(path);var applied=await link.Accept(Snapshot(Full(shared),2),doc,true);
   var name=(subset?"contenidas en la sala":"distintas")+(withBlock?" con un bloque pendiente":" sin bases");
   if(subset)check(Notes(applied)=="a:sala|c:otra"&&Base(path)==null&&!link.Conflict,"Fichas · estado anterior, "+name+": se toma la sala");
   else check(Base(path)==0&&(applied??doc).Characters[0].Notes=="vieja","Fichas · estado anterior, "+name+": elige la persona");
   if(withBlock)check(Base(path,Block(doc,0))==2&&(applied??doc).Scenes[0].Blocks[0].Text=="pendiente","Fichas · estado anterior, "+name+": el bloque se conserva");
  }
  {
   var path=File_();var doc=Edit(shared,_=>{});
   using(var link=new LiveSession(path)){await link.Accept(Snapshot(Full(shared),5),doc,false);doc.Scenes[0].Blocks[0].Text="antes de cortar";link.Capture(doc);}
   doc.Characters[0].Notes="sin conexión";
   using var next=new LiveSession(path);var applied=await next.Accept(Snapshot(Full(shared),5),doc,true);
   check(applied==null&&Base(path)==5&&Base(path,Block(doc,0))==5,"Fichas · una ficha editada sin conexión se detecta aunque haya bases de bloques");
  }
  {
   var path=File_();var doc=Edit(shared,d=>d.Characters[0].Notes="vieja");
   File.WriteAllText(path,JsonSerializer.Serialize(new{known=Values(Full(shared),2),bases=new Dictionary<string,int>{[Key]=0},comments=new{}}));
   using var link=new LiveSession(path);link.ConfigureWorkflow(Reader(),"reader","qa");
   var applied=await link.Accept(Snapshot(Full(shared),2),doc,true);
   check(Notes(applied)=="a:sala|c:otra"&&Base(path)==null&&!link.Pending,"Fichas · quien solo lee toma la sala y se limpia la base que quedara");
   applied!.Characters[0].Notes="local";link.Capture(applied);check(!link.Pending,"Fichas · capturar sin permiso no crea bases de fichas");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,_=>{});await link.Accept(Snapshot(Full(shared),1),doc,false);
   doc.Characters[0].Notes="mía";doc.Scenes[0].Blocks[0].Text="texto";link.Capture(doc);await Send(link,doc);
   check(Sent(path).SequenceEqual([Block(doc,0)]),"Fichas · el primer lote lleva solo el texto");
   var room=Values(Full(shared),1);room[Block(doc,0)]=new{value=SharedScript.Elements(doc)[Block(doc,0)],revision=2};
   await link.Accept(Ack(Operation(path)!["opId"]!.GetValue<string>(),"accepted",room),doc,true);await Send(link,doc);
   check(Sent(path).SequenceEqual([Key])&&Base(path,Block(doc,0))==null,"Fichas · las fichas van después, solas");
   var moved=Edit(shared,d=>d.Characters[0].Notes="ajena");room[Key]=new{value=Cast(moved.Characters,false),revision=2};
   await link.Accept(Ack(Operation(path)!["opId"]!.GetValue<string>(),"conflict",room),doc,true);
   check(link.Conflict&&Base(path,Block(doc,0))==null&&Base(path)==1,"Fichas · su conflicto no retiene el texto ya confirmado");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,d=>{d.Characters[0].Notes="vieja";d.Scenes[0].Blocks[0].Text="texto";});
   File.WriteAllText(path,JsonSerializer.Serialize(new{known=Values(Room(shared,Cast(shared.Characters,false)),1),bases=new Dictionary<string,int>{[Block(doc,0)]=1},comments=new{}}));
   using var next=new LiveSession(path);await next.Accept(Snapshot(Full(shared),1),doc,true);await Send(next,doc);
   check(Sent(path).SequenceEqual([Block(doc,0)])&&Base(path)==0,"Fichas · el texto sale aunque las fichas vayan a entrar en conflicto");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,_=>{});await link.Accept(Snapshot(Full(shared),1),doc,false);
   doc.Characters[0].Notes=new string('x',SharedScript.CharactersLimit);doc.Scenes[0].Blocks[0].Text="texto";link.Capture(doc);await Send(link,doc);
   check(Sent(path).SequenceEqual([Block(doc,0)])&&!link.CastBlocked&&link.CastNotice==SharedScript.CharactersTooLarge,"Fichas · demasiado grandes no frenan el texto y se avisa");
   var room=Values(Full(shared),1);room[Block(doc,0)]=new{value=SharedScript.Elements(doc)[Block(doc,0)],revision=2};
   await link.Accept(Ack(Operation(path)!["opId"]!.GetValue<string>(),"accepted",room),doc,true);await Send(link,doc);await Send(link,doc);
   check(Operation(path)==null&&link.CastBlocked&&link.Pending&&link.Rejection==null&&link.Status==SharedScript.CharactersTooLarge,"Fichas · quedan pendientes sin enviarse y con un estado claro");
   doc.Characters[0].Notes="reducida";await Send(link,doc);check(Sent(path).SequenceEqual([Key])&&!link.CastBlocked,"Fichas · al reducirlas se envían");
  }
  // Operación guardada que aún lleva fichas y sala que ya no las tiene.
  foreach(var scenario in new[]{"con bloques","solo fichas","otro bloque cambiado"}){
   var path=File_();var doc=Edit(shared,d=>{if(scenario!="solo fichas")d.Scenes[0].Blocks[0].Text="pendiente";});var values=SharedScript.Elements(doc);var opId=Guid.NewGuid();
   var keys=scenario=="solo fichas"?new[]{Key}:new[]{Block(doc,0),Key};
   File.WriteAllText(path,JsonSerializer.Serialize(new{known=Values(Full(shared),3),bases=keys.ToDictionary(k=>k,k=>3),operation=new{type="edit",opId,changes=keys.Select(k=>new{key=k,@base=3,value=k==Key?SharedScript.CastText(doc):values[k]})},comments=new{}}));
   using var link=new LiveSession(path);var room=Values(Room(shared,null),3);if(scenario=="otro bloque cambiado")room[Block(doc,0)]=new{value=SharedScript.Elements(shared)[Block(doc,0)],revision=4};
   await link.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=room,history=Array.Empty<object>()}),doc,true);
   if(scenario=="otro bloque cambiado"){check(Operation(path)?["opId"]!.GetValue<Guid>()==opId,"Fichas · si cambió otra revisión, la operación guardada espera respuesta");continue;}
   check(Operation(path)==null&&Base(path)==null&&doc.Characters.Count==2,"Fichas · se descarta la operación que llevaba fichas ("+scenario+")");
   await Send(link,doc);
   check(scenario=="solo fichas"?Operation(path)==null&&!link.Pending:Sent(path).SequenceEqual([Block(doc,0)])&&Operation(path)!["opId"]!.GetValue<Guid>()!=opId,"Fichas · se rehace desde las bases con otro identificador ("+scenario+")");
  }
  {
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,d=>d.Scenes[0].Blocks[0].Text="texto");
   File.WriteAllText(path,JsonSerializer.Serialize(new{known=Values(Full(shared),1),bases=new Dictionary<string,int>{[Block(doc,0)]=1,[Key]=1},comments=new{}}));
   using var next=new LiveSession(path);var room=Room(shared,"[{\"Id\":\"a\",\"AccentColor\":\"rojo\"}]");
   var applied=await next.Accept(Snapshot(room,1),doc,true);
   check(applied==null&&Base(path)==null&&!next.Conflict&&next.CastNotice==SharedScript.CharactersInvalid&&next.Status==SharedScript.CharactersInvalid,"Fichas · unas fichas inválidas dejan las locales, sin base, y avisan");
   await Send(next,doc);check(Sent(path).SequenceEqual([Block(doc,0)]),"Fichas · el texto sigue sincronizándose");
   var review=next.Review(doc);var taken=await next.TakeRemote(doc,review);
   check(review.Differences.All(d=>d.Key!=Key)&&Notes(taken)=="a:sala|c:otra","Fichas · comparar y tomar la versión remota no fallan");
  }
  {
   var room=Full(shared);var doc=Edit(shared,d=>{d.Characters[0].Notes="local";d.Characters[0].ReferenceImageBase64="QUJDREVGR0g=";});
   var review=SyncReview.Create(doc,room);var row=review.Differences.SingleOrDefault(d=>d.Key==Key);
   check(row!=null&&row.Label=="Personajes del capítulo"&&row.Local.Contains("Ficha a")&&row.Local.Contains("local")&&row.Shared.Contains("sala")&&!row.Local.Contains("QUJDREVGR0g")&&!row.Local.Contains("Ficha c")&&review.Differences.Count==1,"Fichas · la comparación muestra solo lo distinto, sin la imagen");
   var taken=SelectiveResolution.Build(doc,room,review,new Dictionary<string,bool>{[Key]=false});var kept=SelectiveResolution.Build(doc,room,review,new Dictionary<string,bool>{[Key]=true});
   check(Notes(taken)=="a:sala|c:otra"&&Notes(kept)=="a:local|c:otra"&&review.IsCurrent(doc,room),"Fichas · se puede elegir la versión local o la compartida");
   check(!review.IsCurrent(Edit(doc,d=>d.Characters[0].Notes="otra"),room),"Fichas · cambiar una ficha invalida la comparación abierta");
   var path=File_();using var link=new LiveSession(path);await link.Accept(Snapshot(room,6),doc,true);var pinned=link.Review(doc);link.Resolve(doc,pinned,new Dictionary<string,bool>{[Key]=true});
   check(link.Pending&&Base(path)==6,"Fichas · conservar la local queda pendiente sobre la revisión de la sala");
  }
  {
   // Sin haber anotado el guardado: el documento sigue siendo el de la sala anterior.
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,d=>d.Characters[0].Notes="vieja");
   doc=(await link.Accept(Snapshot(Full(shared),1),doc,false))!;
   var next=Edit(shared,d=>d.Characters[0].Notes="otra más");var applied=await link.Accept(Snapshot(Full(next),2),doc,true);
   check(Notes(applied)=="a:otra más|c:otra"&&Base(path)==null&&!link.Conflict,"Fichas · dos cambios seguidos de la sala no inventan un conflicto");
  }
  {
   // La marca guardada no puede adelantarse a un documento que todavía no está en disco.
   var path=File_();var disk=Edit(shared,_=>{});using(var link=new LiveSession(path))await link.Accept(Snapshot(Full(shared),1),disk,false);
   var deleted=Edit(shared,d=>d.Characters.RemoveAt(1));
   using(var link=new LiveSession(path){Unsaved=()=>true}){var memory=(await link.Accept(Snapshot(Full(deleted),2),disk,false))!;await link.Accept(Snapshot(Full(deleted),2),memory,false);}
   check(State(path)["castSeen"]!.GetValue<string>()==mark,"Fichas · un guardado fallido no adelanta la marca");
   using var next=new LiveSession(path);var applied=await next.Accept(Snapshot(Full(deleted),2),disk,true);
   check(Notes(applied)=="a:sala"&&Base(path)==null,"Fichas · tras un guardado fallido no resucita una ficha borrada");
  }
  foreach(var target in new[]{Key,"block"}){
   // El envío llegó, se perdió la respuesta, otra persona cambió lo mismo y aquí se siguió editando.
   var path=File_();var doc=Edit(shared,_=>{});var key=target==Key?Key:Block(doc,0);
   void Set(ScriptProject d,string text){if(target==Key)d.Characters[0].Notes=text;else d.Scenes[0].Blocks[0].Text=text;}
   using var link=new LiveSession(path);await link.Accept(Snapshot(Full(shared),1),doc,false);
   Set(doc,"enviado");link.Capture(doc);await Send(link,doc);var id=Operation(path)!["opId"]!.GetValue<string>();Set(doc,"posterior");link.Capture(doc);
   var other=Edit(shared,d=>Set(d,"ajeno"));await link.Accept(Ack(id,"duplicate",Values(Full(other),3)),doc,true);
   check(Base(path,key)==0,"Reenvío · un cambio ajeno posterior se pregunta, no se pisa ("+target+")");
  }
  foreach(var editsCast in new[]{false,true}){
   // Lo que se escribe mientras llegan fichas nuevas se conserva.
   var path=File_();using var link=new LiveSession(path);var doc=Edit(shared,_=>{});await link.Accept(Snapshot(Full(shared),1),doc,false);
   var next=Edit(shared,d=>d.Characters[0].Notes="nueva");var started=new ManualResetEventSlim();var go=new ManualResetEventSlim();link.Working=()=>{started.Set();go.Wait();};ScriptProject? applied=null;
   var work=link.AcceptInBackground(Snapshot(Full(next),2),()=>doc,false,p=>applied=p);started.Wait();doc.Scenes[0].Blocks[0].Text="tecleado";if(editsCast)doc.Characters[0].Notes="a la vez";link.Capture(doc);go.Set();await work;
   if(editsCast)check((applied??doc).Characters[0].Notes=="a la vez"&&Base(path)==0,"Fichas · una ficha editada a la vez que llega otra sale como conflicto");
   else check(Notes(applied)=="a:nueva|c:otra"&&applied!.Scenes[0].Blocks[0].Text=="tecleado"&&Base(path)==null,"Fichas · teclear durante la llegada no retiene las fichas nuevas");
  }
 }
}
