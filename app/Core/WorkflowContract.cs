using System.Text.Json;
namespace CheatGuys.Script.Core;
public sealed record WorkflowState(string Stage,long Version,List<string> Editors)
{
 public ProductionStage Phase=>Stage switch{"review"=>ProductionStage.Review,"preliminary"=>ProductionStage.Preliminary,"final"=>ProductionStage.Final,_=>ProductionStage.Draft};
 public string Label=>LabelFor(Stage);
 public static readonly string[] Stages=["draft","review","preliminary","final"];
 public static string LabelFor(string? stage)=>stage switch{"draft"=>"Borrador","review"=>"Revisión","preliminary"=>"Preliminar","final"=>"Final",_=>"Sin incorporar"};
}
public sealed record WorkflowSnapshot(bool Managed,WorkflowState? Workflow,long Revision,string? Hash,ProductionCapabilities Capabilities,int MinimumProtocol=0,bool ProjectionPending=false,string? EffectiveRole=null)
{
 public long? Version=>Workflow?.Version;
 public string AccessLabel=>Capabilities.Edit?"Puedes editar":Capabilities.Comment?"Lectura y comentarios":"Solo lectura";
 public static WorkflowSnapshot FromMessage(JsonElement message,string? role,string sub,string? hash=null){
  var json=new JsonSerializerOptions{PropertyNameCaseInsensitive=true};var state=message.TryGetProperty("workflow",out var value)&&value.ValueKind==JsonValueKind.Object?value.Deserialize<WorkflowState>(json):null;
  var revision=message.TryGetProperty("workflowRevision",out var rev)?rev.GetInt64():0;
  return new(state!=null,state,revision,hash,ProductionPolicy.Evaluate(role,sub,state==null?null:new(state.Phase,state.Version,state.Editors)),state==null?0:1,EffectiveRole:role);
 }
}
public sealed record WorkflowChapter(string ProjectId,string ProjectName,string DocumentId,string Title,int Season,string? Episode,string? Stage,long Version,long Revision,string Hash,string[] Editors);
public sealed record WorkflowProject(string? Id,string Name)
{
 public override string ToString()=>Name;
 public static WorkflowProject[] Choices(IEnumerable<WorkflowChapter> chapters)=>[
  new(null,"Todos los proyectos"),
  ..chapters.DistinctBy(chapter=>chapter.ProjectId).OrderBy(chapter=>chapter.ProjectName,StringComparer.CurrentCultureIgnoreCase)
   .Select(chapter=>new WorkflowProject(chapter.ProjectId,chapter.ProjectName))
 ];
}
public sealed record WorkflowRequest(string Id,string Actor,string Target,string Reason,long Version,long Revision,string Hash,string Status,long At,string? Decision=null,string? DecidedBy=null,long? DecidedAt=null,string? Note=null,string? ActorName=null);
public sealed record WorkflowRollout(bool NewDocuments);
public sealed record WorkflowPerson(string Sub,string Name);
public static class WorkflowMessages
{
 public static string EventLabel(string? kind)=>kind switch{"enroll"=>"Incorporación como Borrador","created_draft"=>"Creación como Borrador","transition"=>"Cambio de etapa o editores","requested"=>"Solicitud de cambio","approved"=>"Solicitud aprobada","rejected"=>"Solicitud rechazada","canceled"=>"Solicitud cancelada","superseded"=>"Solicitud superada",_=>"Decisión de producción"};
 public static bool IsWorkflow(string? code)=>code?.StartsWith("review_",StringComparison.Ordinal)==true||code is "shared_document_not_ready" or "invalid_review_text"||code?.StartsWith("workflow_",StringComparison.Ordinal)==true||code?.StartsWith("delivery_",StringComparison.Ordinal)==true||code=="final_delivery_profile_pending";
 public static string Describe(string? code)=>code switch{
  "shared_document_not_ready"=>"Conecta el guion a la sala del estudio antes de consultar revisiones.",
  "review_base_changed"=>"El guion compartido cambió. Actualiza y revisa la nueva versión antes de continuar.",
  "review_version_changed"=>"Otra persona actualizó la observación. Vuelve a consultar la bandeja.",
  "review_anchor_missing"=>"El bloque o la escena cambió de lugar. Vuelve a seleccionarlo.",
  "restore_scene_missing"=>"Alguna escena elegida no existe en la revisión de origen. Actualiza la comparación.",
  "milestone_missing"=>"Esa revisión ya no está disponible. Actualiza la bandeja.",
  "review_assignee_invalid"=>"Esa cuenta ya no puede recibir observaciones en esta producción. Elige a otra persona.",
  "commenter_required"=>"Tu cuenta puede comentar en esta etapa, pero no asignar responsables.",
  "review_request_reused"=>"La solicitud ya se usó con otros datos. Actualiza la bandeja.",
  "invalid_review_text"=>"Comprueba la longitud del texto y usa una sola línea.",
  "workflow_edit_forbidden"=>"La etapa actual no permite editar este capítulo. Tu propuesta local está conservada.",
  "workflow_comment_forbidden"=>"Esta etapa no permite añadir comentarios con tu cuenta.",
  "workflow_changed" or "workflow_basis_changed" or "workflow_request_stale"=>"El capítulo o su etapa cambió. Revisa la versión actual antes de enviar; tu propuesta local está conservada.",
  "workflow_protocol_required"=>"Actualiza la información de etapa antes de enviar este capítulo.",
  "workflow_publication_busy"=>"Se está confirmando un guardado. Espera un momento y vuelve a intentar.",
  "workflow_projection_pending"=>"La decisión quedó registrada; su confirmación está pendiente. Reintenta la misma operación.",
  "workflow_publication_expired"=>"El envío caducó. Tu copia local se conserva para reintentar.",
  "workflow_request_pending"=>"Ya tienes una solicitud pendiente para esa etapa.",
  "delivery_not_current" or "delivery_basis_changed"=>"La entrega de producción necesita actualizarse para la revisión vigente. Tus archivos locales se conservan.",
  "delivery_unresolved_content"=>"Hay contenido importado sin clasificar. Revísalo antes de entregar a producción.",
  "delivery_unsupported_glyph"=>"La tipografía de entrega no incluye un carácter del guion. El texto se conserva; revisa la exportación antes de publicar.",
  "final_delivery_profile_pending"=>"El capítulo está en Final. La entrega limpia a producción todavía está pendiente; la copia editable se conserva.",
  _=>"No se completó la operación de producción. Actualiza y revisa tus permisos."
 };
}
public sealed record WorkflowCacheEntry(string Owner,Guid Project,Guid Document,WorkflowSnapshot Snapshot);
public static class WorkflowCache
{
 public static void Save(string path,string owner,Guid project,Guid document,WorkflowSnapshot snapshot)=>LocalStateFile.Write(path,new WorkflowCacheEntry(owner,project,document,snapshot));
 public static WorkflowSnapshot? Read(string path,string owner,Guid project,Guid document){var entry=LocalStateFile.Read<WorkflowCacheEntry>(path);return entry is { }&&entry.Owner==owner&&entry.Project==project&&entry.Document==document?entry.Snapshot:null;}
}
