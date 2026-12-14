using System.Security.Cryptography;
namespace CheatGuys.Script.Core;
public sealed record ProductionAsset(string Id,string Sha256);
public sealed record ProductionDelivery(string Id,long WorkflowVersion,long Revision,string Hash,string Fingerprint,string Profile,string Exporter,long At,string Author,Dictionary<string,ProductionAsset> Files)
{
 public bool Matches(WorkflowSnapshot workflow)=>workflow.Workflow?.Stage=="final"&&WorkflowVersion==workflow.Version&&Revision==workflow.Revision&&Hash==workflow.Hash&&Profile=="production-clean-v1";
 public void Verify(string format,byte[] bytes){if(!Files.TryGetValue(format,out var file)||bytes.Length==0||Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()!=file.Sha256)throw new IOException("La descarga no coincide con la entrega confirmada. No se guardó como archivo oficial.");}
}
public sealed record ProductionDeliveryStatus(ProductionDelivery? Current,bool Pending,string? Stage,List<ProductionDelivery> History);
