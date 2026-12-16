import {rpcError,canEdit,canComment,type Role} from './security';
export const stages=['draft','review','preliminary','final'] as const;
export type ProductionStage=typeof stages[number];
export type WorkflowState={stage:ProductionStage;version:number;editors:string[]};
export type WorkflowAction='edit'|'comment'|'publish';
export function isStage(value:unknown):value is ProductionStage{return stages.includes(value as ProductionStage);}
export function capabilities(role:Role|null,sub:string,state:WorkflowState|null){
 const admin=role==='administrator',editor=role==='editor';
 return {read:role!==null,edit:!!role&&(admin||editor&&(!state||state.stage!=='final'&&(state.stage!=='preliminary'||state.editors.includes(sub)))),comment:!!role&&(admin||(!state?canComment(role):state.stage==='final'?false:state.stage==='preliminary'?true:canComment(role))),request:admin||editor,admin};
}
export function authorizeWorkflow(role:Role|null,sub:string,state:WorkflowState|null,action:WorkflowAction,expected:unknown){
 if(!role)throw rpcError(403,'project_not_authorized');
 const allowed=capabilities(role,sub,state);
 if(!(action==='comment'?allowed.comment:allowed.edit))throw rpcError(403,state?'workflow_'+(action==='comment'?'comment':'edit')+'_forbidden':action==='comment'?'commenter_required':'editor_required');
 if(state){
  if(!Number.isSafeInteger(expected)||Number(expected)<1)throw rpcError(409,'workflow_protocol_required');
  if(expected!==state.version)throw rpcError(409,'workflow_changed');
  // Final publication is admin-only; D1 additionally requires a server-generated clean receipt.
 }
}
