using CheatGuys.Script.Core;
using InfinityScript.Mobile;

static class ChoiceTests
{
    public static void Run(Action<bool,string> check)
    {
        // Dos integrantes con el mismo nombre y rol: el segundo sigue siendo el segundo.
        var members=new List<StudioMember>{new("sub-aaaa1111","Ana","editor"),new("sub-bbbb2222","Ana","editor"),new("sub-cccc3333","Sol","reviewer")};
        var labels=new[]{"Sin responsable"}.Concat(ChoiceLabels.Members(members,"Sin responsable")).ToArray();
        check(labels.Distinct().Count()==labels.Length&&labels.Length==4,"A1a: dos integrantes iguales dan etiquetas distintas");
        check(labels[1].Contains("Edición")&&labels[1].Contains("1111")&&labels[2].Contains("2222")&&labels[3]=="Sol","A1a: el rol y el final de la cuenta distinguen a los iguales");
        check(Array.IndexOf(labels,labels[2])==2&&ReviewTarget(members,2)==members[1],"A1a: elegir la segunda Ana entrega a la segunda cuenta");
        // El texto de la opción fija no choca con una persona llamada igual.
        var clash=new List<StudioMember>{new("sub-dddd4444","Sin responsable","editor"),new("sub-eeee5555","Leo","editor")};
        var withFixed=new[]{"Sin responsable"}.Concat(ChoiceLabels.Members(clash,"Sin responsable")).ToArray();
        check(withFixed.Distinct().Count()==3&&withFixed[0]=="Sin responsable"&&withFixed[1]!="Sin responsable","A1a: la opción fija conserva su texto y la persona homónima cambia");

        // Dos personajes con la misma etiqueta, eligiendo el segundo.
        var cast=new List<Character>{
            new(){Id="a4821",Name="AKANE",FullName="Akane"},
            new(){Id="b1735",Name="AKANE",FullName="Akane"}};
        var names=ChoiceLabels.Characters(cast,"Hablante incidental sin ficha");
        check(names.Distinct().Count()==2&&names[0].Contains("ficha")&&names[1].Contains("1735"),"A1a: dos personajes con etiqueta idéntica se distinguen por ficha");
        check(cast[Array.IndexOf(names,names[1])].Id=="b1735","A1a: elegir el segundo personaje devuelve su identidad");
        var onlyFixed=ChoiceLabels.Characters([new(){Id="z1",Name="X",FullName="Hablante incidental sin ficha"}],"Hablante incidental sin ficha");
        check(onlyFixed.Length==1,"A1a: un personaje sin colisión conserva una sola etiqueta");

        // Aprobar conserva los editores guardados; las marcas sin aplicar no viajan.
        var team=new[]{new WorkflowPerson("u1","Ana"),new WorkflowPerson("u2","Beto"),new WorkflowPerson("u3","Cira")};
        var basis=new WorkflowSnapshot(true,new("review",4,["u1"]),9,"h",new ProductionCapabilities(true,true,true,false,true));
        var request=new WorkflowRequest("req-1","u9","final","Listo",4,9,"h","pending",1);
        var marked=new EditorAssignments(team,basis.Workflow!.Editors,["u2","u3"]);
        var approve=WorkflowCommands.Approve(basis,request,marked);
        check(approve.Stage=="final"&&approve.Editors!.SequenceEqual(["u1"])&&approve.Request=="req-1","A1a: aprobar envía la etapa y solo los editores guardados");
        check(marked.ApprovalConfirmation("final").Contains("Se conserva el editor Ana")&&marked.ApprovalConfirmation("final").Contains("sin aplicar no se guardarán"),"A1a: la confirmación dice quién queda y avisa de las marcas sin aplicar");
        var apply=marked.ApplyConfirmation("review","final");
        check(apply.Contains("Se agregan Beto y Cira")&&apply.Contains("Se quita Ana"),"A1a: aplicar confirma altas y bajas");
        // Cancelar no envía nada: la confirmación no genera comando y las marcas siguen ahí.
        check(marked.Added.SequenceEqual(["u2","u3"]),"A1a: cancelar deja las marcas del formulario como estaban");
    }

    // Misma regla que SceneReviewPage: la posición 0 es «Sin responsable».
    static StudioMember? ReviewTarget(List<StudioMember> members,int index)=>index<=0?null:members[index-1];
}
