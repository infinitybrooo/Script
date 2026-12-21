import { api, element, field, form, group, icon, input, message, notice, paper, rows, select, stages, state, status } from './core.js';
import { editorChoices, listNames } from './labels.js';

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
  api(policyPath).then(value => {
    enabled.checked = value.newDocuments;
    save.disabled = enabled.disabled = false;
  }).catch(error => { if (policy.isConnected) policy.append(element('p', message(error), 'negative')); });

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
  const filter = select('stageFilter', [['', 'Todas las etapas'], ...Object.entries(stages), ['unmanaged', 'Sin incorporar']]);
  const detail = element('div');
  section.append(field('Filtrar etapa', filter), field('Capítulo', chapter), detail);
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
  async function showChapter() {
    const load = ++loadNumber;
    detail.replaceChildren();
    if (!chapter.value) return;
    const path = '/v1/projects/' + project.id + '/documents/' + chapter.value + '/workflow';
    detail.append(element('p', 'Consultando etapa y solicitudes…', 'note'));
    try {
      const [basis, requests, editors] = await Promise.all([
        api(path), api(path + '/requests'), api('/v1/projects/' + project.id + '/workflow-editors'),
      ]);
      if (load !== loadNumber || !detail.isConnected) return;
      detail.replaceChildren();
      renderChapterWorkflow(detail, path, basis, requests, editors, reloadBoard, project);
    } catch (error) {
      if (load === loadNumber && detail.isConnected) detail.replaceChildren(element('p', message(error), 'negative'));
    }
  }
  listChapters();
  filter.addEventListener('change', () => { listChapters(); showChapter(); });
  chapter.addEventListener('change', showChapter);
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
  const selected = select('editor', choices);
  selected.multiple = true;
  for (const option of selected.options) option.selected = saved.includes(option.value);
  let retry;
  async function decide(action, target, reason, request, assigned = Array.from(selected.selectedOptions, option => option.value)) {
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
  const stageFields = [field('Editores asignados', selected)];
  if (stage) stageFields.unshift(field('Etapa de destino', select('stage', Object.entries(stages), stage)));
  const reason = () => Object.assign(element('textarea'), { name: 'reason', maxLength: 3000, rows: 2 });
  form(info, [...stageFields, field('Motivo (opcional)', reason())], stage ? 'Guardar etapa y editores' : 'Incorporar como Borrador', async fields => {
    const target = fields.get('stage') || 'draft';
    const chosen = Array.from(selected.selectedOptions, option => option.value);
    const added = chosen.filter(sub => !saved.includes(sub)), removed = saved.filter(sub => !chosen.includes(sub));
    if (added.length || removed.length) {
      let text = stage === target ? '¿Aplicar asignaciones en ' + stages[target] + '?'
        : '¿Cambiar de ' + (stages[stage] || 'Sin incorporar') + ' a ' + stages[target] + '?';
      if (added.length) text += (added.length === 1 ? '\nSe agrega ' : '\nSe agregan ') + listNames(added.map(sub => names.get(sub)));
      if (added.length) text += '.';
      if (removed.length) text += (removed.length === 1 ? '\nSe quita ' : '\nSe quitan ') + listNames(removed.map(sub => names.get(sub))) + '.';
      if (!chosen.length) text += '\nSin editores asignados.';
      if (!confirm(text)) return;
    }
    await decide(stage ? 'transition' : 'enroll', target, fields.get('reason'));
  });
  const inbox = group(root, 'Solicitudes pendientes');
  const waiting = requests.filter(item => item.status === 'pending');
  if (!waiting.length) inbox.append(element('p', 'No hay solicitudes pendientes.', 'muted'));
  for (const item of waiting) {
    const request = group(inbox, (item.actorName || 'Colaborador') + ' · ' + stages[item.target]);
    request.append(element('p', item.reason));
    const fresh = item.version === basis.workflow?.version && item.revision === basis.revision && item.hash === basis.hash;
    if (fresh) form(request, [], 'Aprobar solicitud', async () => {
      const chosen = Array.from(selected.selectedOptions, option => option.value);
      let text = '¿Aprobar el cambio a ' + stages[item.target] + ' en ' + project.name + '?\n';
      text += !saved.length ? 'Sin editores asignados.'
        : (saved.length === 1 ? 'Se conserva el editor ' : 'Se conservan los editores ') + listNames(saved.map(sub => names.get(sub))) + '.';
      if (chosen.length !== saved.length || chosen.some(sub => !saved.includes(sub))) text += '\nLos cambios de editores sin aplicar no se guardarán.';
      if (confirm(text)) await decide('approve', item.target, undefined, item.id, saved);
    }, 'secondary');
    else request.append(element('p', 'El capítulo cambió desde que se envió la solicitud.', 'muted'));
    const refusal = reason();
    refusal.required = true;
    form(request, [field('Motivo del rechazo', refusal)], 'Rechazar solicitud', async fields => {
      await decide('reject', undefined, fields.get('reason'), item.id);
    }, 'danger');
  }
}
