import type {User} from './administration';
import {visitSeason,type SeasonPage} from './editorial-search';
import {fingerprintElements} from './drive-checkpoint';
import {scriptCharacterResolver,projectCharacters} from './script-characters';
import {calculateStatistics,hasDialogue,type CharacterStats} from './script-statistics';
import {ApiError} from './security';

export type UsageArgs={season:number;cursor?:SeasonPage['next']};
export type EpisodeUsage={
 documentOffset:number;documentId:string;season:number;episode:string;fingerprint:string;
 rows:(CharacterStats&{localOnly:boolean})[];
 sceneSpeakers:{sceneId:string;characterIds:string[]}[];
};
export type UsagePage=Pick<SeasonPage,'next'|'skipped'>&{totalDocuments:number;episodes:EpisodeUsage[]};

export async function usagePage(env:Env,user:User,token:string,project:string,args:UsageArgs,http:typeof fetch):Promise<UsagePage>{
 const cursor=args?.cursor;
 if(!Number.isSafeInteger(args?.season)||args.season<1||Object.keys(args).some(k=>!['season','cursor'].includes(k))||
    cursor!=null&&(!Number.isSafeInteger(cursor.documentOffset)||cursor.documentOffset<0||cursor.matchOffset!==0||
    Object.keys(cursor).some(k=>!['documentOffset','matchOffset'].includes(k))))throw new ApiError(400,'invalid_filter');
 const episodes:EpisodeUsage[]=[];
 const result=await visitSeason(env,user,token,project,'usage',args.season,0,cursor?.documentOffset??0,http,async({doc,state,documentId,shared,i})=>{
  const catalog=scriptCharacterResolver(doc,shared).catalog().map(entry=>entry.character);
  const globalIds=new Set([...projectCharacters(project),...shared].map(c=>c.Id));
  const rows=calculateStatistics(doc,catalog).map(row=>({...row,localOnly:!globalIds.has(row.characterId)}));
  const sceneSpeakers=doc.Scenes.map((scene:{Id:string;Blocks:Record<string,any>[]})=>({
   sceneId:scene.Id,characterIds:[...new Set(scene.Blocks.filter(hasDialogue).map(b=>b.CharacterId).filter(Boolean))]
  }));
  episodes.push({documentOffset:i,documentId,season:doc.Season,episode:String(doc.Episode),
   fingerprint:await fingerprintElements(state.values),rows,sceneSpeakers});
 });
 return {...result,episodes};
}
