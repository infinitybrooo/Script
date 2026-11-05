import {initialLab,editLab,publicLab,type LabState} from './collaboration-model';
type Member={sub:string;name:string;sessionHash:string};
export class CollaborationLab {
 constructor(private ctx:DurableObjectState,private env:Env){}
 async fetch(request:Request){
  if(request.headers.get('Upgrade')?.toLowerCase()!=='websocket')return new Response('WebSocket required',{status:426});
  if(this.ctx.getWebSockets().length>=8)return new Response('Laboratory full',{status:429});
  const member:Member=JSON.parse(request.headers.get('x-lab-member')!);const pair=new WebSocketPair();const client=pair[0],server=pair[1];this.ctx.acceptWebSocket(server);server.serializeAttachment(member);
  let state=await this.ctx.storage.get<LabState>('state');if(!state){state=initialLab();await this.ctx.storage.put('state',state);}
  server.send(JSON.stringify({type:'snapshot',state:publicLab(state)}));await this.presence();return new Response(null,{status:101,webSocket:client});
 }
 private async presence(){const members=this.ctx.getWebSockets().map(s=>{const m=s.deserializeAttachment() as Member;return {sub:m.sub,name:m.name};});await this.broadcast({type:'presence',members});}
 private async allowed(m:Member){return await this.env.DB.prepare("SELECT u.sub FROM users u JOIN sessions s ON s.user_sub=u.sub WHERE u.sub=? AND u.active=1 AND u.role='administrator' AND s.token_hash=? AND s.expires_at>unixepoch()").bind(m.sub,m.sessionHash).first();}
 private async broadcast(value:unknown){for(const s of this.ctx.getWebSockets())try{if(await this.allowed(s.deserializeAttachment() as Member))s.send(JSON.stringify(value));else s.close(1008,"Session expired or revoked");}catch{/* closed peers are removed by the runtime */}}
 async webSocketMessage(socket:WebSocket,message:string|ArrayBuffer){
  if(typeof message!=='string'||message.length>16000){socket.close(1009,'Message too large');return;}
  const member=socket.deserializeAttachment() as Member;
  const authorized=await this.allowed(member);
  if(!authorized){socket.close(1008,'Session expired or revoked');return;}
  let op:any;try{op=JSON.parse(message);}catch{socket.send(JSON.stringify({type:'error',status:'invalid'}));return;}
  if(op.type==='refresh'){const state=await this.ctx.storage.get<LabState>('state')??initialLab();socket.send(JSON.stringify({type:'snapshot',state:publicLab(state)}));await this.presence();return;}
  let result:{state:LabState;status:string}|undefined;
  await this.ctx.storage.transaction(async tx=>{const state=await tx.get<LabState>('state')??initialLab();result=editLab(state,member.sub,op);if(result.status==='accepted')await tx.put('state',result.state);});
  if(!result)return;socket.send(JSON.stringify({type:'ack',opId:op.opId,status:result.status,state:publicLab(result.state)}));if(result.status==='accepted')await this.broadcast({type:'snapshot',state:publicLab(result.state),author:member.name});
 }
 async webSocketClose(socket:WebSocket,code:number){try{socket.close(code);}catch{}await this.presence();}
 async webSocketError(socket:WebSocket){try{socket.close(1011,'Connection error');}catch{}await this.presence();}
}
