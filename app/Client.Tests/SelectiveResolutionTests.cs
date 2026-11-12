using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Text.Json;
static class SelectiveResolutionTests
{
 public static async Task Run(string root,Action<bool,string> check){
  var baseDoc=new ScriptProject();baseDoc.Scenes[0].Blocks.Add(new(){Text="Base B"});baseDoc.Scenes[0].Blocks[0].Text="Base A";
  var local=ProjectCodec.Clone(baseDoc);var remote=ProjectCodec.Clone(baseDoc);local.Scenes[0].Blocks[0].Text="Local A";remote.Scenes[0].Blocks[1].Text="Remoto B";
  var rv=SharedScript.Elements(remote);var review=SyncReview.Create(local,rv,SharedScript.Elements(baseDoc));var choices=review.Differences.ToDictionary(d=>d.Key,d=>d.Key=="block:"+local.Scenes[0].Blocks[0].Id);
  var merged=SelectiveResolution.Build(local,rv,review,choices);check(merged.Scenes[0].Blocks[0].Text=="Local A"&&merged.Scenes[0].Blocks[1].Text=="Remoto B"&&merged.Id==local.Id,"Selective merge preserves both authors' chosen blocks and permanent identity");
  check(review.Differences.All(d=>d.Base!=null),"Three-way review displays the captured common base");
  try{SelectiveResolution.Build(local,rv,review,new Dictionary<string,bool>());throw new Exception("Missing choices accepted");}catch(IOException){check(true,"Every difference requires an explicit choice");}
  var newer=ProjectCodec.Clone(local);newer.Title="Changed during review";try{SelectiveResolution.Build(newer,rv,review,choices);throw new Exception("Stale accepted");}catch(IOException){check(true,"A changed local version invalidates the entire selection");}
  var extended=ProjectCodec.Clone(local);extended.Scenes.Add(new(){Blocks=[new(){Text="Added scene"}]});var sr=SyncReview.Create(extended,rv);var all=sr.Differences.ToDictionary(d=>d.Key,_=>true);var incompatible=new Dictionary<string,bool>(all){["layout"]=false};try{SelectiveResolution.Build(extended,rv,sr,incompatible);throw new Exception("Detached block accepted");}catch(IOException){check(true,"Structure cannot silently discard a selected scene or block");}
  check(SelectiveResolution.Build(extended,rv,sr,all).Scenes.Count==2,"A consistent added-scene selection remains valid");
  var cache=Path.Combine(root,"selective.live.json");using(var link=new LiveSession(cache)){await link.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=SharedScript.Elements(baseDoc).ToDictionary(p=>p.Key,p=>new{value=p.Value,revision=1}),history=Array.Empty<object>()}),baseDoc,false);link.Capture(local);}
  using(var restored=new LiveSession(cache)){await restored.Accept(JsonSerializer.SerializeToElement(new{type="snapshot",values=rv.ToDictionary(p=>p.Key,p=>new{value=p.Value,revision=2}),history=Array.Empty<object>()}),local,true);var pinned=restored.Review(local);check(pinned.Differences.Any(d=>d.Base?.Contains("Base A")==true),"Original block text survives cache restart and a later shared revision");var selection=pinned.Differences.ToDictionary(d=>d.Key,d=>d.Key=="block:"+local.Scenes[0].Blocks[0].Id);var result=restored.Resolve(local,pinned,selection);check(restored.Pending&&!restored.Conflict&&result.Scenes[0].Blocks[1].Text=="Remoto B","Resolution remains a revision-checked pending proposal, not a fake Drive confirmation");}
 }
}
