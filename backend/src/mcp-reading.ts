// read_script_page pagina por bytes. read_script conserva la paginación por escenas.
import {ApiError} from './security';

type Values = Record<string,{value:string;revision:number}>;
type Position = [scene:number, block:number, offset:number];
const pageBytes = 10_000;
const encoder = new TextEncoder();

/** Page exact JSON records, including an individually oversized heading or block. */
export function readScriptPage(values:Values, start:number, end:number, revision:string, cursor:unknown) {
 const layout = JSON.parse(values.layout!.value) as {Id:string;Blocks:string[]}[];
 let position:Position = [start,-1,0];
 if(cursor !== undefined) {
  if(typeof cursor !== 'string' || !/^[a-f0-9]{64}:\d+:\d+:\d+:-?\d+:\d+$/.test(cursor))
   throw new ApiError(400,'invalid_pagination');
  const [source,from,to,scene,block,offset] = cursor.split(':');
  if(source !== revision) throw new ApiError(409,'document_changed_read_again');
  if(Number(from)!==start || Number(to)!==end) throw new ApiError(400,'invalid_pagination');
  position = [Number(scene),Number(block),Number(offset)];
 }
 const records:{scene:number;block:number;offset:number;fragment:string;last:boolean}[] = [];
 const stop = Math.min(end,layout.length);
 const [first,firstBlock,firstOffset] = position;
 if(cursor!==undefined && (!position.every(Number.isSafeInteger)||first<start||first>=stop||firstBlock< -1||firstBlock>=layout[first]!.Blocks.length))
  throw new ApiError(400,'invalid_pagination');
 const bytes = (value:unknown) => encoder.encode(JSON.stringify(JSON.stringify(value))).length;
 let used = 1024; // Reserve the envelope and continuation metadata.
 const page = (next:Position|null) => ({totalScenes:layout.length,startScene:start,endSceneExclusive:stop,revision,records,
  nextCursor:next ? [revision,start,end,...next].join(':') : null,complete:next===null});
 for(let scene=first;scene<stop;scene++) {
  const item=layout[scene]!;
  for(let block=scene===first?firstBlock:-1;block<item.Blocks.length;block++) {
   const key=block<0?'scene:'+item.Id:'block:'+item.Blocks[block];
   const entry=values[key]!;
   const value=JSON.parse(entry.value);
   const record=JSON.stringify({...value,key,base:entry.revision});
   const offset=scene===first&&block===firstBlock?firstOffset:0;
   if(offset>=record.length || (offset>0 && /[\uDC00-\uDFFF]/.test(record[offset]!)))
    throw new ApiError(400,'invalid_pagination');
   const row=(limit:number)=>({scene,block,offset,fragment:record.slice(offset,limit),last:limit===record.length});
   let limit=Math.min(record.length,offset+pageBytes-used);
   while(limit>offset) {
    if(limit<record.length && /[\uDC00-\uDFFF]/.test(record[limit]!)) limit--;
    if(limit<=offset) break;
    const part=row(limit);
    const size=bytes(part)+1;
    if(used+size<=pageBytes) {records.push(part);used+=size;break;}
    // Even a fragment made entirely of escaped quotes must advance.
    limit=offset+Math.floor((limit-offset)/2);
   }
   if(limit<=offset) return page([scene,block,offset]);
   if(limit<record.length) return page([scene,block,limit]);
  }
 }
 return page(null);
}
