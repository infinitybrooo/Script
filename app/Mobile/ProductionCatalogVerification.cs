#if DEBUG
using System.Net;
using System.Net.Http.Json;
using System.Text;
using CheatGuys.Script.Core;
using InfinityScript.Client;
using RemoteProject=InfinityScript.Client.StudioProject;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    bool IsCatalogVerification=>AppInfo.PackageName.EndsWith(".qa",StringComparison.Ordinal)&&
        DeviceInfo.DeviceType==DeviceType.Virtual&&Platform.CurrentActivity?.Intent?.GetStringExtra("ibs-qa-scenario")=="production-catalog";
    StudioClient CreateStudioClient()=>IsCatalogVerification?new StudioClient(new CatalogFixture(),new Uri("http://127.0.0.1:1/")):new StudioClient();

    sealed class CatalogFixture:HttpMessageHandler
    {
        internal static readonly RemoteProject Project=new("f3100687-dd18-4279-99b9-4b7b6bb3ca37","Producción de ensayo","editor",
            Drive_folder_id:"fixture",Storage_state:"ready");
        static readonly Character[] Cast=Enumerable.Range(1,40).Select(i=>new Character{
            Id=$"ensayo-{i:D2}",Name=$"PERSONAJE {i:D2}",FullName=$"Personaje de ensayo {i:D2}",Notes="Referencia sintética del emulador."
        }).ToArray();
        readonly Dictionary<string,byte[]> documents=new();
        readonly List<RemoteDocument> inventory=[];

        public CatalogFixture()
        {
            for(var i=1;i<=14;i++){
                var episode=i.ToString("D2");
                var doc=new ScriptProject{
                    Title="Guion de ensayo "+episode,Episode=episode,
                    Identity=new(){ProjectId=Guid.Parse(Project.Id),Category=ScriptCategory.Episode,Season=1,Episode=episode},
                    Characters=Cast.ToList(),
                    Scenes=[new(){Heading="INT. ENSAYO",Blocks=[new(){Kind=BlockKind.Dialogue,CharacterId=Cast[0].Id,Text="Referencia sintética."}]}]
                };
                var json=ProjectCodec.Encode(doc);
                documents[doc.Id.ToString()]=Encoding.UTF8.GetBytes(json);
                inventory.Add(new(Project.Id,doc.Id.ToString(),StudioClient.Hash(json),doc.Title,1,episode,"Episode",Cgs_id:"fixture",Word_id:"fixture"));
            }
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var uri=request.RequestUri!;
            var path=uri.AbsolutePath.Trim('/').Split('/');
            HttpContent? content=null;
            if(path.Length==2&&path[1]=="projects")content=JsonContent.Create(new[]{Project});
            if(path.Length==2&&path[1]=="me")content=JsonContent.Create(new StudioProfile("catalog-fixture","Prueba de catálogo","editor",null,null,[]));
            if(path.Length>=4&&path[2]==Project.Id){
                if(path.Length==4&&path[3]=="documents")content=JsonContent.Create(inventory);
                if(path.Length==6&&path[3]=="documents"&&documents.TryGetValue(path[4],out var bytes)){
                    if(path[5]=="cgs")content=new ByteArrayContent(bytes);
                    if(path[5]=="word")content=new ByteArrayContent(Encoding.UTF8.GetBytes("Fixture de transferencia Word"));
                }
                if(path.Length==5&&path[3]=="catalog"){
                    if(uri.Query.StartsWith("?id=",StringComparison.Ordinal)){
                        var id=Uri.UnescapeDataString(uri.Query[4..]);
                        var person=Cast.Single(c=>c.Id==id);
                        content=JsonContent.Create(new ProjectCharacter(id,1,person),options:ProjectCodec.Options);
                    }
                    else content=JsonContent.Create(new ProjectCharacterPage(Cast.Select(c=>new ProjectCharacterSummary(c.Id,1,c.Name,c.FullName)).ToList(),null));
                }
            }
            return Task.FromResult(content==null?new HttpResponseMessage(HttpStatusCode.NotFound):new HttpResponseMessage(HttpStatusCode.OK){Content=content});
        }
    }
}
#endif
