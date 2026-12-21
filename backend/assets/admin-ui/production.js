import { api, element, field, form, group, icon, input, message, notice, paper, roles, select, stages, state, status } from './core.js';
import { choiceGroup } from './controls.js';
import { confirmDialog } from './dialog.js';
import { editorChoices, listNames } from './labels.js';
import { confirmDiscard } from './unsaved.js';

// Orden de las etapas en pantalla (vocabulario único): de Borrador a Final.
const stageOrder = ['draft', 'preliminary', 'review', 'final'];

export function productionDetails(project) {
  const root = paper(project.name, 'Etapas y solicitudes de esta producción');
  const policy = group(root, 'Capítulos nuevos');
  const policyPath = '/v1/admin/projects/' + project.id + '/workflow-rollout';
  const toggle = element('label', undefined, 'check');
  const enabled = input('draft', 'on', { type: 'checkbox', required: false });
  toggle.append(enabled, 'Incorporar los próximos capítulos como Borrador');
  const policyForm = form(policy, [toggle], 'Guardar política', async fields => {
    await api(policyPath, 'POST', { newDocuments: fields.has('draft') });
    status('Política de capítulos nuevos guardada.', 'positive');
  });
  const save = policyForm.querySelector('button');
  save.disabled = enabled.disabled = true;
  // Si una lectura se cancela mientras la ficha sigue en pantalla, se repite una vez en vez de dejar el control bloqueado.
  const loadPolicy = (again = true) => api(policyPath).then(value => {
    enabled.checked = value.newDocuments;
    save.disabled = enabled.disabled = false;
  }).catch(error => {
    if (error.code === 'aborted' && again && policy.isConnected) return loadPolicy(false);
    if (error.code !== 'aborted' && policy.isConnected) policy.append(element('p', message(error), 'negative'));
  });
  loadPolicy();

  let chapters, pending;
  function readBoard() {
    chapters = state.data['/v1/production'].filter(chapter => chapter.projectId === project.id);
    pending = new Map();
    for (const item of state.data['/v1/production/requests']) {
      if (item.chapter.projectId === project.id && item.request.status === 'pending') {
        pending.set(item.chapter.documentId, (pending.get(item.chapter.documentId) || 0) + 1);
      }
    }
  }
  readBoard();
  const section = group(root, 'Capítulos');
  if (!chapters.length) {
    section.append(element('p', 'Este proyecto todavía no tiene capítulos en el estudio.', 'muted'));
    return;
  }
  const chapter = select('chapter', []);
  const stageCounts = () => {
    const counts = { '': chapters.length };
    for (const item of chapters) counts[item.stage || 'unmanaged'] = (counts[item.stage || 'unmanaged'] || 0) + 1;
    return counts;
  };
  const filter = choiceGroup({
    name: 'stageFilter', label: 'Filtrar etapa', value: '', className: 'chips',
    options: [{ value: '', label: 'Todas' },
      ...stageOrder.map(key => ({ value: key, label: stages[key], icon: key, stage: key })),
      { value: 'unmanaged', label: 'Sin incorporar', icon: 'none' }].map(option => ({ ...option, count: stageCounts()[option.value] || 0 })),
    onChange: async key => {
      if (!await confirmDiscard(detail)) { filter.set(shownFilter); return; }
      shownFilter = key;
      listChapters();
      shownChapter = '';
      showChapter();
    },
  });
  let shownFilter = '', shownChapter = '';
  const filterBox = element('div', undefined, 'field');
  filterBox.append(element('span', 'Filtrar etapa'), filter);
  const detail = element('div');
  section.append(filterBox, field('Capítulo', chapter), detail);
  let loadNumber = 0;
  function listChapters(keep = '') {
    chapter.replaceChildren(new Option('Elige un capítulo', ''));
    const collator = new Intl.Collator('es', { numeric: true });
    for (const item of chapters.filter(item => !filter.value || (item.stage || 'unmanaged') === filter.value || item.documentId === keep)
      .sort((a, b) => a.season - b.season || collator.compare(a.episode || '', b.episode || '') || collator.compare(a.title, b.title))) {
      const requests = pending.get(item.documentId) || 0;
      chapter.append(new Option(`T${item.season} · ${item.episode || '—'} · ${item.title} · ${stages[item.stage] || 'Sin incorporar'}${requests ? ' · Pendientes: ' + requests : ''}`, item.documentId));
    }
    chapter.value = keep;
  }
  let lastFocus;
  detail.addEventListener('focusin', event => {
    lastFocus = { name: event.target.name || '', text: event.target.tagName === 'BUTTON' ? event.target.textContent : '' };
  });
  // Tras una decisión se vuelve a consultar el tablero para que el selector no muestre datos viejos.
  async function reloadBoard() {
    const keep = chapter.value, focus = lastFocus;
    const [board, requests] = await Promise.allSettled([api('/v1/production'), api('/v1/production/requests')]);
    if (!detail.isConnected) return;
    if (board.status === 'fulfilled' && requests.status === 'fulfilled') {
      state.data['/v1/production'] = board.value;
      state.data['/v1/production/requests'] = requests.value;
      readBoard();
      filter.counts(stageCounts());
      listChapters(keep);
    } else {
      status('La decisión se guardó, pero no se pudo actualizar la lista de capítulos.', 'negative');
    }
    await showChapter();
    if (!detail.isConnected) return;
    const same = control => focus && (focus.name || focus.text) && control.name === focus.name &&
      (control.tagName !== 'BUTTON' || control.textContent === focus.text);
    ([...detail.querySelectorAll('button, select, textarea, input')].find(same) ?? chapter).focus();
  }
  async function showChapter(again = true) {
    const load = ++loadNumber;
    detail.replaceChildren();
    if (!chapter.value) return;
    const path = '/v1/projects/' + project.id + '/documents/' + chapter.value + '/workflow';
    detail.append(element('p', 'Consultando etapa y solicitudes…', 'note'));
    try {
      const [basis, requests, editors] = await Promise.all([
        api(path), api(path + '/requests'), projectEditors(project.id),
      ]);
      if (load !== loadNumber || !detail.isConnected) return;
      detail.replaceChildren();
      renderChapterWorkflow(detail, path, basis, requests, editors, reloadBoard, project);
    } catch (error) {
      if (error.code === 'aborted') {
        if (again && load === loadNumber && detail.isConnected) showChapter(false);
        else if (load === loadNumber && detail.isConnected) detail.replaceChildren(element('p', 'La consulta se interrumpió. Vuelve a elegir el capítulo.', 'negative'));
        return;
      }
      if (load === loadNumber && detail.isConnected) detail.replaceChildren(element('p', message(error), 'negative'));
    }
  }
  listChapters();
  chapter.addEventListener('change', async () => {
    if (!await confirmDiscard(detail)) { chapter.value = shownChapter; return; }
    shownChapter = chapter.value;
    showChapter();
  });
}

// Los editores del proyecto se piden una vez por proyecto y se vuelven a pedir al actualizar o cambiar de acceso.
function projectEditors(id) {
  if (!state.editors.has(id)) {
    const request = api('/v1/projects/' + id + '/workflow-editors').catch(error => { state.editors.delete(id); throw error; });
    state.editors.set(id, request);
  }
  return state.editors.get(id);
}

// Tras aprobar o decidir, la ficha recargada destella la sección de etapa una vez.
let decided = false;
export function renderChapterWorkflow(root, path, basis, requests, editors, reload, project) {
  const stage = basis.workflow?.stage;
  const saved = basis.workflow?.editors ?? [];
  const info = group(root, 'Etapa y editores');
  // La insignia de etapa lleva icono y palabra, y se funde al cambiar; la sección destella una vez tras una decisión.
  const current = element('p');
  const chip = element('span', undefined, 'stage-chip stage-' + (stage || 'none') + ' mv-fundido');
  chip.append(icon(stage || 'none'), stages[stage] || 'Sin incorporar');
  current.append(chip);
  info.append(current);
  if (decided) { decided = false; info.classList.add('mv-destello'); }
  if (!basis.capabilities?.admin || !basis.hash) return;
  const choices = editorChoices(editors, saved, new Map((state.data.users || []).map(user => [user.sub, user.display_name])));
  const names = new Map(choices);
  const team = new Set(editors.map(person => person.sub));
  const roleOf = new Map((state.data.users || []).map(user => [user.sub, user.role]));
  const list = element('fieldset', undefined, 'editor-list');
  list.append(element('legend', 'Editores asignados'), element('p', 'Marca a quién le toca editar este capítulo.', 'note'));
  for (const [sub, name] of choices) {
    const row = element('label', undefined, 'editor-item');
    const box = Object.assign(element('input'), { type: 'checkbox', name: 'editor', value: sub, checked: saved.includes(sub) });
    const text = element('span', undefined, 'editor-text');
    text.append(element('span', name, 'editor-name'));
    const role = element('small', undefined, team.has(sub) ? 'editor-role' : 'editor-role editor-away');
    if (team.has(sub)) role.append(icon('user'), roles[roleOf.get(sub)] || roles.editor);
    else role.append(icon('alert'), 'Ya no está en el equipo');
    text.append(role);
    row.append(box, text);
    list.append(row);
  }
  const chosenNow = () => Array.from(list.querySelectorAll('input:checked'), box => box.value);
  let retry;
  async function decide(action, target, reason, request, assigned = chosenNow()) {
    const command = {
      expectedWorkflowVersion: basis.workflow?.version ?? 0, expectedRevision: basis.revision, expectedHash: basis.hash,
      stage: target, editors: assigned, reason, request,
    };
    const key = JSON.stringify([action, command]);
    if (retry?.key !== key) retry = { key, requestId: crypto.randomUUID() };
    await api(path + '/' + action, 'POST', { ...command, requestId: retry.requestId });
    status('Decisión de producción confirmada.', 'positive');
    decided = true;
    await reload();
    notice('Decisión de producción confirmada.');
  }
  const stageFields = [list];
  if (stage) {
    const destination = element('div', undefined, 'field');
    destination.append(element('span', 'Etapa de destino'), choiceGroup({
      name: 'stage', label: 'Etapa de destino', value: stage, className: 'destination',
      options: stageOrder.map(key => ({ value: key, label: stages[key], icon: key, stage: key, note: key === stage ? 'actual' : undefined })),
    }));
    stageFields.unshift(destination);
  }
  const reason = () => Object.assign(element('textarea'), { name: 'reason', maxLength: 3000, rows: 2 });
  form(info, [...stageFields, field('Motivo (opcional)', reason())], stage ? 'Guardar etapa y editores' : 'Incorporar como Borrador', async fields => {
    const target = fields.get('stage') || 'draft';
    const chosen = chosenNow();
    const added = chosen.filter(sub => !saved.includes(sub)), removed = saved.filter(sub => !chosen.includes(sub));
    if (added.length || removed.length) {
      const lines = [];
      if (added.length) lines.push((added.length === 1 ? 'Se agrega ' : 'Se agregan ') + listNames(added.map(sub => names.get(sub))) + '.');
      if (removed.length) lines.push((removed.length === 1 ? 'Se quita ' : 'Se quitan ') + listNames(removed.map(sub => names.get(sub))) + '.');
      if (!chosen.length) lines.push('Sin editores asignados.');
      const same = stage === target;
      const answer = await confirmDialog({
        title: same ? '¿Aplicar asignaciones en ' + stages[target] + '?' : '¿Cambiar de ' + (stages[stage] || 'Sin incorporar') + ' a ' + stages[target] + '?',
        lines, confirm: same ? 'Aplicar asignaciones' : 'Cambiar a ' + stages[target], mark: 'review',
      });
      if (!answer) return;
    }
    await decide(stage ? 'transition' : 'enroll', target, fields.get('reason'));
  });
  const inbox = group(root, 'Solicitudes pendientes');
  const waiting = requests.filter(item => item.status === 'pending');
  if (!waiting.length) inbox.append(element('p', 'No hay solicitudes pendientes.', 'muted'));
  for (const item of waiting) {
    const card = element('article', undefined, 'request-card');
    const who = item.actorName || 'Colaborador';
    const title = element('h3');
    title.append(icon('clock'), 'Solicitud pendiente');
    const line = element('p', undefined, 'request-who');
    const target = element('span', undefined, 'stage-chip stage-' + item.target);
    target.append(icon(item.target), stages[item.target]);
    line.append(element('strong', who), ' pide pasar a ', target);
    card.append(title, line);
    if (item.reason) card.append(element('p', 'Motivo: «' + item.reason + '»', 'request-reason'));
    const actions = element('div', undefined, 'request-actions');
    const fresh = item.version === basis.workflow?.version && item.revision === basis.revision && item.hash === basis.hash;
    if (fresh) {
      const approve = form(actions, [], 'Aprobar solicitud', async () => {
        const chosen = chosenNow();
        const warning = [];
        if (chosen.length !== saved.length || chosen.some(sub => !saved.includes(sub))) warning.push('Los cambios de editores sin aplicar no se guardarán.');
        const answer = await confirmDialog({
          title: '¿Aprobar el cambio a ' + stages[item.target] + ' en ' + project.name + '?',
          lines: [!saved.length ? 'Sin editores asignados.'
            : (saved.length === 1 ? 'Se conserva el editor ' : 'Se conservan los editores ') + listNames(saved.map(sub => names.get(sub))) + '.'],
          warning, confirm: 'Aprobar y pasar a ' + stages[item.target], mark: 'check',
        });
        if (answer) await decide('approve', item.target, undefined, item.id, saved);
      }, 'primary');
      approve.querySelector('button').prepend(icon('check'));
    } else {
      const stale = element('p', undefined, 'request-stale');
      stale.append(icon('alert'), 'El capítulo cambió desde que se envió la solicitud.');
      card.append(stale);
    }
    const reject = form(actions, [], 'Rechazar con motivo', async () => {
      const answer = await confirmDialog({
        title: '¿Rechazar la solicitud de ' + who + ' para pasar a ' + stages[item.target] + '?',
        lines: [], reason: 'Motivo del rechazo', confirm: 'Rechazar solicitud', tone: 'danger', mark: 'close',
      });
      if (answer) await decide('reject', undefined, answer.reason, item.id);
    }, 'danger');
    reject.querySelector('button').prepend(icon('close'));
    card.append(actions);
    inbox.append(card);
  }
}
