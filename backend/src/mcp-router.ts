import {hash} from './security';

/** The Free-plan HTTP Worker must not buffer or parse script-sized MCP bodies. */
export async function forwardMcp(request:Request,env:Env):Promise<Response>{
 const authorization=request.headers.get('Authorization')??'';
 // Malformed/anonymous traffic shares a discovery instance; valid-shaped tokens
 // select a stable processor without exposing the token in its object name.
 const key=/^Bearer mcp_[a-f0-9]{64}$/.test(authorization)?await hash(authorization):'anonymous';
 return env.MCP_GATEWAYS.getByName(key).fetch(request);
}
