// Isolated laboratory only. Production CGS/Drive documents are never loaded here.
export type LabState={revision:number;blocks:Array<{id:string;kind:string;text:string;revision:number}>;receipts:Record<string,string>};
export function initialLab():LabState{return {revision:0,blocks:[{id:'action',kind:'Acción',text:'Sala de pruebas. Dos autores preparan una escena.',revision:0},{id:'dialogue',kind:'Diálogo',text:'Este texto es de ensayo; no pertenece al canon.',revision:0}],receipts:{}};}
export function editLab(state:LabState,user:string,op:any):{state:LabState;status:string}{
 if(op?.type!=='edit'||typeof op.opId!=='string'||!/^[a-zA-Z0-9-]{1,80}$/.test(op.opId)||typeof op.text!=='string'||op.text.length>12000||!Number.isSafeInteger(op.base))return {state,status:'invalid'};
 const key=user+':'+op.opId,fingerprint=JSON.stringify([op.block,op.base,op.text]);if(Object.hasOwn(state.receipts,key))return {state,status:state.receipts[key]===fingerprint?'duplicate':'invalid'};
 const block=state.blocks.find(b=>b.id===op.block);if(!block)return {state,status:'invalid'};if(block.revision!==op.base)return {state,status:'conflict'};
 if(Object.keys(state.receipts).length>=1000)return {state,status:'lab_full'};
 const next=structuredClone(state);const target=next.blocks.find(b=>b.id===op.block)!;target.text=op.text;target.revision++;next.revision++;next.receipts[key]=fingerprint;return {state:next,status:'accepted'};
}
export function publicLab(state:LabState){return {revision:state.revision,blocks:state.blocks};}
