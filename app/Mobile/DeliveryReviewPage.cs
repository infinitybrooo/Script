using CheatGuys.Script.Core;

namespace InfinityScript.Mobile;

public partial class WorkbenchPage
{
    Guid? reviewAnchor;

    async Task ReviewStructure()
    {
        if(workspace.Document==null)return;
        var scope=await AskChoice("Revisar estructura","Cancelar",null,"Escena actual","Guion completo");
        if(scope is not ("Escena actual" or "Guion completo"))return;
        var doc=Doc;
        int? range=scope=="Escena actual"?sceneIndex:null;
        var structure=ScriptStructure.Check(doc,range);
        var findings=structure.Select(f=>new DeliveryFinding(f.Scene,f.BlockId,f.Reason+" "+f.Excerpt,false,f.SceneId)).ToList();
        foreach(var issue in ScriptValidation.Check(doc).Concat(ScriptValidation.Technical(doc,DisplayCast)).Where(i=>range==null||i.Scene==range))
            findings.Add(new(issue.Scene,issue.Block==Guid.Empty?null:issue.Block,issue.Message,false,doc.Scenes.ElementAtOrDefault(issue.Scene)?.Id??Guid.Empty));
        await ReviewFindings(doc.Title,findings,false,async finding=>{
            if(workspace.Document?.Id!=doc.Id)return;
            if(CanEdit && structure.Any(f=>f.BlockId==finding.Block && f.Conversion==BlockKind.Transition) &&
               await AskChoice("¿Convertir este corte en transición?","Solo ir al texto",null,"Convertir en transición")=="Convertir en transición" &&
               workspace.Document?.Id==doc.Id)
            {
                var block=Doc.Scenes.FirstOrDefault(s=>s.Id==finding.SceneId)?.Blocks.Find(b=>b.Id==finding.Block);
                if(block!=null)Changed(_=>ScriptStructure.ConvertCut(block),changedBlock:block);
            }
            await GoToDeliveryFinding(finding);
        },"Revisar estructura");
    }

    async Task LocalDeliveryReview()
    {
        if(workspace.Document==null)return;
        var doc=Doc;
        await ReviewFindings(doc.Title,DeliveryReview.Check(doc),false,async finding=>{
            if(workspace.Document?.Id==doc.Id)await GoToDeliveryFinding(finding);
        });
    }

    async Task<bool> ConfirmDeliveryReview(WorkflowChapter chapter,WorkflowSnapshot basis)
    {
        var source=await WorkflowService.ReviewDelivery(chapter.ProjectId,chapter.DocumentId);
        return await ReviewFindings(chapter.Title,source.Check(basis),true,async finding=>{
            if(workspace.Document?.Id.ToString()!=chapter.DocumentId){
                var row=(await api.Documents(chapter.ProjectId)).Single(r=>r.Document_id==chapter.DocumentId);
                if(!await OpenStudioDocument(row))return;
            }else await Navigation.PopToRootAsync();
            await GoToDeliveryFinding(finding);
        });
    }

    async Task GoToDeliveryFinding(DeliveryFinding finding)
    {
        if(finding.Scene<0){await Metadata();return;}
        var index=Doc.Scenes.FindIndex(s=>s.Id==finding.SceneId);
        if(index<0 || (finding.Block is Guid id && !Doc.Scenes[index].Blocks.Any(b=>b.Id==id))){
            await Notice("Revisar entrega","Ese texto cambió. Vuelve a revisar el capítulo.","Aceptar");return;
        }
        sceneIndex=index; selected=finding.Block??Scene.Blocks.FirstOrDefault()?.Id;
        reviewAnchor=selected; RenderEditor();
    }

    async Task<bool> ReviewFindings(string title,List<DeliveryFinding> findings,bool confirm,Func<DeliveryFinding,Task> go,string pageTitle="Revisar entrega")
    {
        var page=OutsidePage(pageTitle);
        var body=Stack(OutsideText(title,22,false,true));body.Padding=20;
        var answer=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool accepted=false;
        body.Add(OutsideText(findings.Count==0?(pageTitle=="Revisar estructura"?"La revisión no encontró puntos pendientes.":"Revisión completa. El guion está listo para generar los archivos."):
            $"{findings.Count} puntos para revisar. Toca uno para ir al texto.",15));
        var list=new CollectionView{ItemsSource=findings,SelectionMode=SelectionMode.Single};
        list.ItemTemplate=new DataTemplate(()=>{
            var label=OutsideText("",15);label.MinimumHeightRequest=44;label.Margin=new Thickness(0,8);
            label.SetBinding(Label.TextProperty,nameof(DeliveryFinding.Label));return label;
        });
        list.SelectionChanged+=async (_,e)=>{
            if(e.CurrentSelection.FirstOrDefault() is not DeliveryFinding finding)return;
            await Run(async()=>{await Navigation.PopAsync();await go(finding);});
        };
        var layout=new Grid{RowDefinitions={new(GridLength.Auto),new(GridLength.Star),new(GridLength.Auto)}};
        layout.Add(body);layout.Add(list,0,1);list.Margin=new Thickness(20,0);
        if(confirm&&!findings.Any(f=>f.BlocksExport))
            layout.Add(OutsideButton(findings.Count==0?"Continuar":"Confirmar pendientes intencionales y continuar",
                async()=>{accepted=true;await Navigation.PopAsync();},null,true),0,2);
        page.Body=layout;
        page.Disappearing+=(_,_)=>answer.TrySetResult(accepted);
        await Navigation.PushAsync(page);
        return await answer.Task;
    }
}
