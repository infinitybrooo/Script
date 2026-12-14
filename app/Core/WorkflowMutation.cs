namespace CheatGuys.Script.Core;
public sealed record WorkflowMutation(Guid RequestId,long ExpectedWorkflowVersion,long ExpectedRevision,string ExpectedHash,string? Stage=null,string[]? Editors=null,string? Reason=null,string? Request=null,string? Note=null)
{
 public static WorkflowMutation Create(WorkflowSnapshot basis,string? stage=null,string[]? editors=null,string? reason=null,string? request=null)=>new(Guid.NewGuid(),basis.Version??0,basis.Revision,basis.Hash??"",stage,editors??[],reason,request);
}
