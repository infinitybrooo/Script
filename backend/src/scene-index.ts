import type {Elements} from './script-model';
export type Scene={Id:string;Blocks:string[]};
type Location={scene:string;index:number;block:Record<string,unknown>};

export function index(values:Elements){
 const layout=JSON.parse(values.layout!.value) as Scene[],meta=JSON.parse(values.metadata!.value);
 const scenes=new Map<string,{heading:string;number:string;index:number}>(),blocks=new Map<string,Location>();
 layout.forEach(({Id,Blocks},index)=>{
  const scene=JSON.parse(values['scene:'+Id]!.value);
  scenes.set(Id,{heading:scene.Heading,number:String(scene.DisplayNumber??(index+1+(meta.SceneNumberOffset??0))),index});
  Blocks.forEach((key,i)=>blocks.set(key,{scene:Id,index:i,block:JSON.parse(values['block:'+key]!.value)}));
 });
 return {scenes,blocks};
}
