using CheatGuys.Script.Core;
using InfinityScript.Client;
using System.Net;

static class UsageTests
{
    public static async Task Run(Action<bool,string> check)
    {
        var project=Guid.NewGuid();var document=Guid.NewGuid();
        var a=new NamedRevision(Guid.NewGuid(),"A","Ana",0,"a");
        var b=a with{Id=Guid.NewGuid(),Name="B"};
        foreach(bool denied in new[]{false,true}){
            var api=new StudioClient(new ResponseHandler(request=>{
                bool usage=request.RequestUri!.AbsolutePath.EndsWith("/season/usage");
                var status=denied?HttpStatusCode.Forbidden:usage?HttpStatusCode.NotFound:HttpStatusCode.BadRequest;
                var error=denied?"project_not_authorized":usage?"not_found":"invalid_review_action";
                return new(status){Content=System.Net.Http.Json.JsonContent.Create(new{error})};
            })){Session=new(new string('a',64),DateTimeOffset.UtcNow.ToUnixTimeSeconds()+900,new("qa","Ensayo","editor"))};
            foreach(bool usage in new[]{true,false}){
                try{
                    if(usage)await api.Usage(project,1,null,default);
                    else await api.Reviews(project,document).Impact(a,b);
                    check(false,"Reject missing or denied reports");
                }catch(IOException ex){
                    check(denied?!ex.Message.Contains("no disponible"):ex.Message.Contains("no disponible"),
                        "Separate legacy studio from denied access · "+usage+" · "+denied+" · "+ex.Message);
                }
            }
        }
        var first=new UsagePage(2,[],[new(Guid.NewGuid(),"drive_missing")],new(1,0));
        var last=new UsagePage(2,[new(1,Guid.NewGuid(),1,"2","hash",[new("A","Ana",3,6,1,0,0,0)],[])],[],null);
        int calls=0;
        var report=await UsagePages.ReadAll((cursor,_)=>{
            calls++;
            return Task.FromResult(cursor==null?first:last);
        },default);
        check(calls==2&&report.Characters.Single().Stats.Spoken==3&&
            UsagePages.Describe(report,_=>null).Contains("Drive"),"Empty usage page retains omissions and totals");
        using var changed=new CancellationTokenSource();
        try{
            await UsagePages.ReadAll(async (_,_)=>{await Task.Yield();changed.Cancel();return last;},changed.Token);
            check(false,"Discard late production");
        }catch(OperationCanceledException){}
        calls=0;
        try{
            await UsagePages.ReadAll((_,_)=>Task.FromResult(++calls>2?last:first),default);
            check(false,"Reject repeated cursor");
        }catch(IOException){check(calls==2,"Stop at duplicate cursor");}
    }
}
