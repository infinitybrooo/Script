using System.IO;
using System.Text.Json;
using CheatGuys.Script.Core;
// Isolated native visual-review data; never used by normal navigation or an account.
namespace InfinityScript.Verification;
internal sealed class WorkflowFixtureService:IWorkflowService
{
 internal static SceneReviews ReviewFixture(ScriptProject doc){
  var first=Guid.NewGuid();var second=Guid.NewGuid();var at=DateTimeOffset.Now.ToUnixTimeMilliseconds();
  var scene=doc.Scenes[0];var block=scene.Blocks.FirstOrDefault();
  var board=new ReviewBoard("fixture",null,false,false,
   [new(second,"Lectura de mesa","Bruno",at,"b"),new(first,"Primer borrador","Elena",at-86400000,"a")],
   [new(Guid.NewGuid(),scene.Id,block?.Id,scene.Id,"1 · INT. ESTACIÓN — DÍA","Revisar la pausa antes de responder.","Bruno","Elena",at,"open",1)],null);
  return new(body=>{
   var action=JsonSerializer.SerializeToElement(body).GetProperty("action").GetString();
   if(action=="list")return Task.FromResult(JsonSerializer.SerializeToElement(board));
   if(action=="compare")return Task.FromResult(JsonSerializer.SerializeToElement(new{changes=new[]{new AffectedScene(scene.Id,"INT. ESTACIÓN — DÍA","1","1",["Texto","Hablante"])}}));
   throw new IOException("La prueba de lectura no admite cambios.");
  });
 }
 internal const string Project="90222222-2222-4222-8222-000000000001";
 internal bool DeliveryPending;
 public async Task<DeliveryReviewSource> ReviewDelivery(string project,string document,CancellationToken ct=default){
  var basis=await Workflow(project,document,ct);
  return new(basis.Version??0,basis.Revision,basis.Hash??"",JsonSerializer.SerializeToElement(new ScriptProject(),ProjectCodec.Options));
 }
 public async Task PublishDelivery(string project,string document,WorkflowSnapshot basis,CancellationToken ct=default){
  var current=await Workflow(project,document,ct);
  if(!current.Capabilities.Administer||current.Workflow?.Stage!="final"||current.Revision!=basis.Revision||current.Version!=basis.Version||current.Hash!=basis.Hash)
   throw new IOException("La entrega de ensayo cambió.");
  DeliveryPending=false;
 }
 public async Task<ProductionDeliveryStatus> Delivery(string project,string document,CancellationToken ct=default){var state=await Workflow(project,document,ct);var receipt=new ProductionDelivery("ensayo-entrega",state.Version??1,state.Revision,state.Hash!,"fingerprint","production-clean-v1","infinity-export-1",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),"Administración · ensayo",new(){["word"]=new("word",new string('a',64)),["pdf"]=new("pdf",new string('b',64)),["markdown"]=new("markdown",new string('c',64))});return new(DeliveryPending?null:receipt,DeliveryPending,state.Workflow?.Stage,[receipt]);}
 internal string Role="administrator";public string UserSub=>Role=="administrator"?"qa-admin":"qa-editor";
 readonly List<WorkflowChapter> chapters=Enumerable.Range(1,12).Select(n=>new WorkflowChapter(Project,"Horizonte · producción de ensayo",$"90333333-3333-4333-8333-{n:000000000000}",new[]{"El mapa del regreso","Una señal en el bosque","La puerta del observatorio","Kilómetros de silencio","Lo que queda del viaje","Antes del amanecer"}[(n-1)%6],(n-1)/6+1,((n-1)%6+1).ToString("00"),WorkflowState.Stages[(n-1)%4],1,7,new string('a',64),n%4==3?["qa-editor"]:[])).ToList();
 readonly List<WorkflowInboxItem> requests=[];readonly Dictionary<Guid,JsonElement> receipts=[];
 internal WorkflowFixtureService()
 {
  chapters.Add(new("90222222-2222-4222-8222-000000000002","Órbita · segunda producción",
   "90333333-3333-4333-8333-000000000013","La estación de ensayo",1,"01","draft",1,7,new string('b',64),[]));
 }
 public Task<List<WorkflowChapter>> Production(CancellationToken ct=default)=>Task.FromResult(chapters.ToList());
 public Task<List<WorkflowInboxItem>> ProductionRequests(CancellationToken ct=default)=>Task.FromResult(requests.Where(r=>Role=="administrator"||r.Request.Actor==UserSub).ToList());
 public Task<WorkflowSnapshot> Workflow(string project,string document,CancellationToken ct=default){var c=chapters.Single(c=>c.DocumentId==document);var state=new WorkflowState(c.Stage!,c.Version,c.Editors.ToList());return Task.FromResult(new WorkflowSnapshot(true,state,c.Revision,c.Hash,ProductionPolicy.Evaluate(Role,UserSub,new(state.Phase,state.Version,state.Editors)),EffectiveRole:Role));}
 public Task<List<WorkflowRequest>> WorkflowRequests(string project,string document,CancellationToken ct=default)=>Task.FromResult(requests.Where(r=>r.Chapter.DocumentId==document&&(Role=="administrator"||r.Request.Actor==UserSub)).Select(r=>r.Request).ToList());
 public Task<List<WorkflowPerson>> WorkflowEditors(string project,CancellationToken ct=default)=>Task.FromResult(new List<WorkflowPerson>{new("qa-editor","Elena · edición"),new("qa-editor-2","Bruno · edición")});
 public Task<JsonElement> WorkflowEvents(string project,string document,CancellationToken ct=default)=>Task.FromResult(JsonSerializer.SerializeToElement(new[]{new{at=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),kind="transition",actorName="Administración · ensayo"}}));
 public async Task<JsonElement> ChangeWorkflow(string project,string document,string action,WorkflowMutation command,CancellationToken ct=default){
  if(receipts.TryGetValue(command.RequestId,out var receipt))return receipt;var c=chapters.Single(c=>c.DocumentId==document);var state=await Workflow(project,document,ct);
  if(action=="request"){if(!state.Capabilities.RequestChange)throw new IOException("Se necesita un editor autorizado.");requests.Insert(0,new(c,new(command.RequestId.ToString(),UserSub,command.Stage!,command.Reason!,state.Version!.Value,state.Revision,state.Hash!,"pending",DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),ActorName:"Elena · edición")));}
  else if(action=="cancel"){var at=requests.FindIndex(r=>r.Request.Id==command.Request&&r.Request.Actor==UserSub);if(at<0)throw new IOException("La solicitud pertenece a otra cuenta.");requests[at]=requests[at] with{Request=requests[at].Request with{Status="canceled"}};}
  else {if(!state.Capabilities.Administer)throw new IOException("Solo administración decide etapas.");if(action=="reject"){var at=requests.FindIndex(r=>r.Request.Id==command.Request);requests[at]=requests[at] with{Request=requests[at].Request with{Status="rejected",Decision=command.Reason}};}
   else {if(command.ExpectedWorkflowVersion!=state.Version||command.ExpectedRevision!=state.Revision||command.ExpectedHash!=state.Hash)throw new IOException("La revisión cambió.");chapters[chapters.IndexOf(c)]=c with{Stage=command.Stage,Version=c.Version+1,Editors=command.Editors??[]};if(action=="approve"){var at=requests.FindIndex(r=>r.Request.Id==command.Request);requests[at]=requests[at] with{Request=requests[at].Request with{Status="approved"}};}}}
  var result=JsonSerializer.SerializeToElement(new{ok=true});receipts[command.RequestId]=result;return result;
 }
}
