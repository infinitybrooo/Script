using CheatGuys.Script.Core;
using InfinityScript.Client;

static class SyncInventoryTests
{
    public static void Run(string root,Action<bool,string> check)
    {
        var work=new DocumentWorkspace(Path.Combine(root,"device"));
        var library=new ProductionLibraryCache(Path.Combine(root,"downloads"));
        var project=Guid.NewGuid();
        var other=Guid.NewGuid();
        var doc=DocumentWorkspace.New("Private draft",[]);
        doc.Identity=new(){ProjectId=project};
        work.Open(doc);
        work.Change(p=>p.Scenes[0].Blocks[0].Text="Private text");
        work.Flush();
        var path=work.PathFor(doc.Id);
        PendingDriveQueue.Track(path,doc,"alice");
        var original=File.ReadAllBytes(path);
        RemoteDocument row=new(project.ToString(),doc.Id.ToString(),"hash","Published",1,Updated_at:100,Cgs_id:"cgs",Word_id:"word");
        work.RememberRemote(doc.Id,row);
        var second=row with{Document_id=Guid.NewGuid().ToString(),Title="New episode"};
        ProductionLibraryCache.Inventory inventory=new([row,row,second,row with{Project_id=other.ToString()}],true);
        var copies=new SyncInventory(work,"alice");
        var rows=copies.Rows(project,library,inventory,doc.Id,false,StudioSync.Confirmed,null).ToList();
        check(rows.Count==2&&rows.Single(r=>r.Working).State is {Studio:StudioSync.Confirmed,Drive:DriveSync.Pending},
            "Downloaded and open copies share a row without masking a pending upload");
        check(rows.Single(r=>!r.Working).State is {Device:DeviceSync.Missing,Studio:StudioSync.Unknown,Drive:DriveSync.Pair},
            "A remote pair is distinct from a missing device download");
        check(!copies.Rows(other,library,null,doc.Id,false,StudioSync.Confirmed,null).Any(),
            "Only the requested project contributes local rows");
        var switched=new SyncInventory(work,"bob").Rows(project,library,inventory,null,false,StudioSync.Unknown,null);
        check(switched.All(r=>!r.Working&&r.Title!=doc.Title),"A different account sees only its own catalog");
        File.WriteAllText(path+".conflict","review");
        var restart=new SyncInventory(new DocumentWorkspace(Path.Combine(root,"device")),"alice");
        check(restart.Rows(project,library,null,null,false,StudioSync.Unknown,null).Single().State.Drive==DriveSync.Conflict,
            "A restarted device retains conflicts even without a downloaded catalog");
        check(original.SequenceEqual(File.ReadAllBytes(path))&&File.Exists(path+".pending")&&File.Exists(path+".conflict"),
            "Inspection leaves the editable and recovery markers unchanged");
    }
}
