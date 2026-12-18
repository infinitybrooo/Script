import type {Script} from './mcp-documents';

export interface CharacterStats {
  characterId: string;
  name: string;
  spoken: number;
  words: number;
  scenes: number;
  thoughts: number;
  songs: number;
  written: number;
}

// Char.IsWhiteSpace incluye U+0085 y excluye U+FEFF, a diferencia de trim().
const blank = /^\p{White_Space}*$/u;
const word = /[\p{L}\p{N}]+(?:['’\-][\p{L}\p{N}]+)*/gu;

export function hasDialogue(block:Record<string,any>){
  return block.Kind === 'Dialogue' && !!block.Text && !blank.test(block.Text);
}

function wordCount(text: string) {
  // Regex de Core clasifica unidades UTF-16. Cada sustituto separa palabras.
  return text.replace(/[\uD800-\uDFFF]/g, ' ').match(word)?.length ?? 0;
}

function incidentalName(id: string, cue?: string | null) {
  if (id.length > 100 || !/^incidental:[a-z0-9]+(?:-[a-z0-9]+)*$/.test(id) ||
      !cue || cue.length > 100 || /[\x00-\x1f\x7f-\x9f\u2028\u2029]/.test(cue)) return;
  // DialoguePresentation.FromCue elimina puntos y espacios dentro de la modalidad.
  const suffix = /\(([^()]*)\)\p{White_Space}*$/u.exec(cue);
  if (suffix && ['OS','VO','TELÉFONO','TELEFONO','PHONE','CANTO','PENSAMIENTOAUDIBLE','MENSAJEESCRITO']
      .includes(suffix[1].replace(/[. ]/g, '').toUpperCase())) {
    cue = cue.slice(0, suffix.index);
  }
  return cue.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, '') || undefined;
}

// Like Rune.ToUpperInvariant, keep dotless i and avoid multi-character expansions.
function nameKey(name:string){
  return Array.from(name.normalize('NFD').replace(/\p{M}/gu,''),c=>{
    const upper=c.toUpperCase();
    return c==='ı'||[...upper].length!==1?c:upper;
  }).join('');
}
const ordinal=(a:string,b:string)=>a<b?-1:a>b?1:0;

export function calculateStatistics(doc: Script, cast: readonly {Id:string, Name:string}[]): CharacterStats[] {
  const names = new Map(cast.map(c => [c.Id, c.Name]));
  const groups = new Map<string, {row: CharacterStats, scenes: Set<string>}>();
  for (const scene of doc.Scenes) {
    for (const block of scene.Blocks) {
      if (!hasDialogue(block)) continue;
      const id = block.CharacterId ?? '';
      if (!names.has(id)) {
        const cue = incidentalName(id, block.SpeakerCue);
        if (cue) names.set(id, cue);
      }
      let group = groups.get(id);
      if (!group) {
        group = {row: {characterId:id, name:'SIN ASIGNAR', spoken:0, words:0, scenes:0,
          thoughts:0, songs:0, written:0}, scenes:new Set()};
        groups.set(id, group);
      }
      const {row, scenes} = group;
      row.name = names.get(id) ?? 'SIN ASIGNAR';
      switch (block.Mode ?? 'Spoken') {
        case 'Spoken': case 'VoiceOver': case 'OffScreen': case 'Phone':
          row.spoken++;
          row.words += wordCount(block.Text);
          scenes.add(scene.Id);
          row.scenes = scenes.size;
          break;
        case 'AudibleThought': row.thoughts++; break;
        case 'Singing': row.songs++; break;
        case 'Written': row.written++; break;
      }
    }
  }
  // Map y el sort estable conservan la primera aparición si también coincide el nombre.
  return Array.from(groups.values(), ({row}) => ({row,key:nameKey(row.name)})).sort((a,b) =>
    b.row.spoken - a.row.spoken || ordinal(a.key,b.key) || ordinal(a.row.name,b.row.name)).map(x=>x.row);
}
