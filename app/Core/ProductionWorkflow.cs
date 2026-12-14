namespace CheatGuys.Script.Core;

// Server metadata, deliberately independent of ScriptProject.Status and the editable CGS.
public enum ProductionStage { Draft, Review, Preliminary, Final }
public sealed record ProductionWorkflow(ProductionStage Stage,long Version,IReadOnlyCollection<string> AssignedEditors);
public sealed record ProductionCapabilities(bool Read,bool Edit,bool Comment,[property:System.Text.Json.Serialization.JsonPropertyName("request")]bool RequestChange,[property:System.Text.Json.Serialization.JsonPropertyName("admin")]bool Administer);
public static class ProductionPolicy
{
 public static ProductionCapabilities Evaluate(string? effectiveRole,string sub,ProductionWorkflow? workflow)
 {
  var member=effectiveRole is "administrator" or "editor" or "commenter" or "reader";
  var admin=effectiveRole=="administrator";var editor=effectiveRole=="editor";
  return new(member,admin||editor&&(workflow==null||workflow.Stage!=ProductionStage.Final&&(workflow.Stage!=ProductionStage.Preliminary||workflow.AssignedEditors.Contains(sub))),
   member&&(admin||(workflow?.Stage==ProductionStage.Preliminary?true:workflow?.Stage==ProductionStage.Final?false:effectiveRole!="reader")),admin||editor,admin);
 }
}
