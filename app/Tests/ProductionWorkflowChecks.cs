using CheatGuys.Script.Core;
internal static class ProductionWorkflowChecks
{
 internal static void Run(Action<bool,string> check)
 {
  var cases=new (string? Role,ProductionStage? Stage,string[] Assigned,ProductionCapabilities Expected)[]{
   (null,ProductionStage.Draft,["me"],new(false,false,false,false,false)),
   ("reader",null,[],new(true,false,false,false,false)),
   ("editor",null,[],new(true,true,true,true,false)),
   ("administrator",ProductionStage.Final,[],new(true,true,true,true,true)),
   ("editor",ProductionStage.Draft,[],new(true,true,true,true,false)),
   ("editor",ProductionStage.Review,[],new(true,true,true,true,false)),
   ("commenter",ProductionStage.Review,[],new(true,false,true,false,false)),
   ("reader",ProductionStage.Review,[],new(true,false,false,false,false)),
   ("editor",ProductionStage.Preliminary,[],new(true,false,true,true,false)),
   ("editor",ProductionStage.Preliminary,["me"],new(true,true,true,true,false)),
   ("editor",ProductionStage.Preliminary,["same display name"],new(true,false,true,true,false)),
   ("reader",ProductionStage.Preliminary,[],new(true,false,true,false,false)),
   ("editor",ProductionStage.Final,["me"],new(true,false,false,true,false)),
   ("commenter",ProductionStage.Final,[],new(true,false,false,false,false)),
   ("reader",ProductionStage.Final,[],new(true,false,false,false,false)),
  };
  foreach(var c in cases){var workflow=c.Stage is {} stage?new ProductionWorkflow(stage,1,c.Assigned):null;
   check(ProductionPolicy.Evaluate(c.Role,"me",workflow)==c.Expected,$"Production policy: {c.Role??"no membership"} / {c.Stage?.ToString()??"legacy"} / assigned={c.Assigned.Contains("me")}");}
  var status=new ScriptProject{Status="Final · approved"};
  check(ProductionPolicy.Evaluate("editor","me",null).Edit&&status.Status=="Final · approved","free-text Status does not control the independent production policy");
 }
}
