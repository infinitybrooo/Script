using CheatGuys.Script;
if(args.Length!=2||args[0] is not ("inventory" or "draft" or "delivery-pilot"))throw new ArgumentException("inventory <folder> | draft <folder> | delivery-pilot <folder>");
try{if(args[0]=="inventory")await WorkflowOperations.Inventory(args[1]);else if(args[0]=="delivery-pilot")await WorkflowOperations.DeliveryPilot(args[1]);else await WorkflowOperations.Draft(args[1]);}catch(Exception ex){Console.Error.WriteLine(ex.Message);Environment.ExitCode=1;}
