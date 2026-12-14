import {ApiError} from './security';

// CharacterDossier.Field in the native editor reads these keys.
// "notes" lives on Character because it can belong to an individual CGS.
export const dossierLabels={
 voice:'Cómo habla',
 personality:'Personalidad',
 motivation:'Motivación',
 acting:'Cómo actúa en escena',
 vulnerability:'Qué le afecta',
 humor:'Su humor',
 limits:'Cuidar la interpretación',
 relationships:'Relaciones',
 physical:'Referencia física',
 appearance:'Aspecto y vestuario',
 variants:'Variantes',
 continuity:'Evolución y etapas',
 objects:'Objetos y continuidad',
 animation:'Actuación y animación',
 notes:'Notas para este guion'
} as const;

const maxDossierFieldLength=40000;
export const dossierSchema={
 type:'object',
 properties:Object.fromEntries(Object.entries(dossierLabels).map(([key,label])=>[key,{
  type:['string','null'],maxLength:maxDossierFieldLength,
  description:key==='notes'?label+'; null vacía las notas.':label+'; null retira la versión editable y recupera la referencia de la ficha.'
 }])),
 minProperties:1,
 additionalProperties:false
};

const object=(value:unknown):value is Record<string,unknown>=>!!value&&typeof value==='object'&&!Array.isArray(value);

export function editDossier<T extends Record<string,unknown>>(profile:T,dossier:unknown,explicit:Record<string,unknown>):T{
 if(dossier===undefined)return profile;
 if(!object(dossier)||!Object.keys(dossier).length|| profile.ProfileFields!==undefined&&!object(profile.ProfileFields))
  throw new ApiError(400,'invalid_character_dossier');
 const overrides={...profile.ProfileFields as Record<string,string>|undefined};
 const result={...profile,ProfileFields:overrides} as T&{Notes?:string};
 for(const [key,value] of Object.entries(dossier)){
  if(!Object.hasOwn(dossierLabels,key)||value!==null&&(typeof value!=='string'||value.length>maxDossierFieldLength))
   throw new ApiError(400,'invalid_character_dossier_field');
  if(key==='notes'){
   if(Object.hasOwn(explicit,'Notes'))throw new ApiError(400,'duplicate_character_dossier_field');
   result.Notes=value??'';
  }else{
   if(object(explicit.ProfileFields)&&Object.hasOwn(explicit.ProfileFields,key))throw new ApiError(400,'duplicate_character_dossier_field');
   if(value===null)delete overrides[key];else overrides[key]=value;
  }
 }
 return result;
}
