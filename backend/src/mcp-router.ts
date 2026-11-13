import {hash} from './security';

export async function forwardMcp(request:Request,env:Env):Promise<Response>{
 const authorization=request.headers.get('Authorization')??'';
 const key=/^Bearer mcp_[a-f0-9]{64}$/.test(authorization)?await hash(authorization):'anonymous';
 return env.MCP_GATEWAYS.getByName(key).fetch(request);
}
