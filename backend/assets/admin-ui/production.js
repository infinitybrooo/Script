import { api, button, find, element, field, form, group, icon, input, message, notice, paper, roles, select, stages, state, status } from './core.js';
import { choiceGroup } from './controls.js';
import { confirmDialog } from './dialog.js';
import { editorChoices, listNames, safeLabel, idSuffixes } from './labels.js';
import { confirmDiscard, hasUnsaved } from './unsaved.js';

// Orden de las etapas en pantalla (vocabulario único): de Borrador a Final.
const stageOrder = ['draft', 'preliminary', 'review', 'final'];

function code(item) {
  const episode = String(item.episode || '—');
  return 'T' + item.season + ' · ' + (/^\d+$/.test(episode) ? 'E' + episode.padStart(2, '0') : episode);
}

function badge(stage) {
  const chip = element('span', undefined, 'stage-chip stage-' + (stage || 'none'));
  chip.append(icon(stage || 'none'), stages[stage] || 'Sin incorporar');
  return chip;
}

export function productionDetails(project) {
  const board = find('board');
  const detail = find('content');
  const root = element('details', undefined, 'rollout');
  const summary = element('summary');
  root.append(summary);
  const heading = element('div', undefined, 'production-title');
  const projectName = state.data.projects.length === 1 ? element('strong', project.name)
    : select('production', state.data.projects.map(item => [item.id, item.name]), project.id);
  projectName.setAttribute('aria-label', 'Producción');
  projectName.addEventListener('change', async () => {
    if (!await confirmDiscard()) { projectName.value = project.id; return; }
    state.selected = projectName.value;
    state.chapter = '';
    productionDetails(state.data.projects.find(item => item.id === state.selected));
    board.querySelector('select').focus();
  });
  const count = element('p', '', 'chapter-count');
  heading.append(icon('folder'), element('small', 'Producción'), projectName, count);
  const search = input('search', '', { type: 'search', required: false, placeholder: 'Buscar capítulo' });
  search.setAttribute('aria-label', 'Buscar capítulo');
  const bar = element('label', undefined, 'chapter-search');
  bar.append(icon('search'), search);
  const rows = element('div', undefined, 'chapter-rows');
  const extra = element('div', undefined, 'chapter-rows');
  board.replaceChildren(heading, bar, rows, root);
  root.append(extra);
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

  const collator = new Intl.Collator('es', { numeric: true });
  let chapters, pending;
  function readBoard() {
    chapters = state.data['/v1/production'].filter(chapter => chapter.projectId === project.id);
    chapters.sort((a, b) => a.season - b.season || collator.compare(a.episode || '', b.episode || '') || collator.compare(a.title, b.title));
    pending = new Map();
    for (const item of state.data['/v1/production/requests']) {
      if (item.chapter.projectId === project.id && item.request.status === 'pending') {
        pending.set(item.chapter.documentId, (pending.get(item.chapter.documentId) || 0) + 1);
      }
    }
  }
  readBoard();
  let selected = chapters.find(item => item.documentId === state.chapter);
  if (!selected && !matchMedia('(max-width:790px)').matches) {
    selected = chapters.find(item => item.stage && pending.has(item.documentId)) || chapters.find(item => item.stage);
  }
  let shownFilter = '';
  const stageCounts = () => {
    const counts = { '': chapters.filter(item => item.stage).length };
    for (const item of chapters) counts[item.stage || 'unmanaged'] = (counts[item.stage || 'unmanaged'] || 0) + 1;
    return counts;
  };
  const filter = choiceGroup({
    name: 'stageFilter', label: 'Filtrar etapa', value: '', className: 'chips',
    options: [{ value: '', label: 'Todas' },
      ...stageOrder.map(key => ({ value: key, label: stages[key] }))].map(option => ({ ...option, count: stageCounts()[option.value] || 0 })),
    onChange: async key => {
      if (!await confirmDiscard(detail)) { filter.set(shownFilter); filter.querySelector('[aria-checked=true]').focus(); return; }
      shownFilter = key;
      selected = null;
      listChapters();
      showChapter();
    },
  });
  bar.after(filter);
  let loadNumber = 0;
  search.addEventListener('input', () => listChapters());
  function listChapters(flash = false) {
    rows.replaceChildren();
    extra.replaceChildren();
    const total = [...pending.values()].reduce((sum, n) => sum + n, 0);
    count.textContent = chapters.length + (chapters.length === 1 ? ' capítulo' : ' capítulos') + ' · ' +
      (!total ? 'sin solicitudes pendientes' : total === 1 ? '1 solicitud pendiente' : total + ' solicitudes pendientes');
    summary.textContent = 'Capítulos nuevos · Sin incorporar (' + (stageCounts().unmanaged || 0) + ')';
    const term = search.value.trim().toLocaleLowerCase();
    for (const item of chapters) {
      const active = item.documentId === selected?.documentId;
      if (item.stage && shownFilter && item.stage !== shownFilter && !active) continue;
      if (!(code(item) + ' ' + item.title).toLocaleLowerCase().includes(term)) continue;
      const row = button(undefined, async () => {
        const same = selected?.documentId === item.documentId;
        if (!same && !await confirmDiscard(detail)) return;
        state.detailOpen = true;
        find('work-area').dataset.view = 'detail';
        find('back-to-list').hidden = false;
        board.querySelector('[aria-current]')?.removeAttribute('aria-current');
        row.setAttribute('aria-current', 'true');
        if (!same || (!hasUnsaved(detail) && !matchMedia('(max-width:790px)').matches)) {
          selected = item;
          showChapter();
        }
        if (matchMedia('(max-width:790px)').matches) detail.focus();
      }, 'chapter');
      row.name = 'chapter';
      row.value = item.documentId;
      if (active) {
        row.setAttribute('aria-current', 'true');
        if (flash) row.classList.add('mv-destello');
        if (!item.stage) root.open = true;
      }
      const n = pending.get(item.documentId);
      const caption = element('small', code(item));
      row.append(caption, element('span', item.title, 'chapter-name'), badge(item.stage));
      if (n) {
        const note = element('span', undefined, 'pending');
        note.append(icon('clock'), n === 1 ? '1 solicitud' : n + ' solicitudes');
        row.append(note);
        const mobileNote = note.cloneNode(true);
        caption.append(mobileNote);
      }
      row.append(icon('forward'));
      (item.stage ? rows : extra).append(row);
    }
    if (!rows.childElementCount) {
      const empty = !chapters.length ? 'Este proyecto todavía no tiene capítulos en el estudio.'
        : !term && !shownFilter ? 'Abre «Sin incorporar» para incorporar capítulos.' : 'Sin resultados';
      rows.append(element('p', empty, 'muted'));
    }
    if (term && extra.childElementCount) root.open = true;
  }
  // Tras una decisión se vuelve a consultar el tablero para que el selector no muestre datos viejos.
  async function reloadBoard() {
    const keep = selected.documentId, focus = document.activeElement;
    const [projection, requests] = await Promise.allSettled([api('/v1/production'), api('/v1/production/requests')]);
    if (!root.isConnected || selected?.documentId !== keep) return;
    if (projection.status === 'fulfilled' && requests.status === 'fulfilled') {
      state.data['/v1/production'] = projection.value;
      state.data['/v1/production/requests'] = requests.value;
      readBoard();
      filter.counts(stageCounts());
      selected = chapters.find(item => item.documentId === keep);
      listChapters(true);
    } else {
      status('La decisión se guardó, pero no se pudo actualizar la lista de capítulos.', 'negative');
    }
    if (state.stale) return;
    await showChapter();
    if (!root.isConnected || selected?.documentId !== keep) return;
    const same = control => control.tagName === focus.tagName && control.name === focus.name &&
      control.textContent === focus.textContent;
    ([...detail.querySelectorAll('button, select, textarea, input')].find(same) ?? (matchMedia('(max-width:790px)').matches ? find('back-to-list') : board.querySelector('[aria-current]')) ?? search).focus();
  }
  async function showChapter(again = true) {
    const load = ++loadNumber;
    detail.replaceChildren();
    detail.scrollTop = 0;
    state.chapter = selected?.documentId;
    if (!selected) return paper(project.name, 'Elige un capítulo.');
    const sheet = paper(selected.title);
    sheet.classList.add('sheet');
    sheet.querySelector('header').prepend(element('small', code(selected)));
    const path = '/v1/projects/' + project.id + '/documents/' + selected.documentId + '/workflow';
    detail.append(element('p', 'Consultando etapa y solicitudes…', 'note'));
    try {
      const [basis, requests, editors] = await Promise.all([
        api(path), api(path + '/requests'), projectEditors(project.id),
      ]);
      if (load !== loadNumber || !sheet.isConnected || state.stale) return;
      detail.lastElementChild.remove();
      renderChapterWorkflow(sheet, path, basis, requests, editors, reloadBoard, project, selected);
    } catch (error) {
      if (error.code === 'aborted') {
        if (again && load === loadNumber && sheet.isConnected) showChapter(false);
        else if (load === loadNumber && sheet.isConnected) detail.replaceChildren(element('p', 'La consulta se interrumpió. Vuelve a elegir el capítulo.', 'negative'));
        return;
      }
      if (load === loadNumber && sheet.isConnected) detail.replaceChildren(element('p', message(error), 'negative'));
    }
  }
  listChapters();
  showChapter();
}

// Los editores del proyecto se piden una vez por proyecto y se vuelven a pedir al actualizar o cambiar de acceso.
function projectEditors(id) {
  if (!state.editors.has(id)) {
    const request = api('/v1/projects/' + id + '/workflow-editors').catch(error => { state.editors.delete(id); throw error; });
    state.editors.set(id, request);
  }
  return state.editors.get(id);
}

export function renderChapterWorkflow(root, path, basis, requests, editors, reload, project, chapter) {
  const stage = basis.workflow?.stage;
  const saved = basis.workflow?.editors ?? [];
  const current = element('div', undefined, 'stage-current mv-fundido');
  current.append('Etapa actual', badge(stage));
  root.querySelector('header').append(current);
  if (!basis.capabilities?.admin || !basis.hash) return;
  const info = element('div', undefined, 'assignment');
  root.append(info);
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
    const role = element('span', undefined, team.has(sub) ? 'editor-role' : 'editor-role editor-away');
    if (team.has(sub)) {
      const access = roleOf.get(sub) || 'editor';
      role.textContent = ' · ' + ({ editor: 'edición', reader: 'lectura' }[access] || roles[access]);
    }
    else role.append(icon('away'), 'Ya no está en el equipo');
    text.append(role);
    row.append(box, icon('tick'), text);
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
    if (!root.isConnected || state.stale) return;
    await reload();
    if (state.chapter === chapter.documentId) notice('Decisión de producción confirmada.');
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
  const optional = element('details', undefined, 'optional');
  optional.append(element('summary', 'Motivo opcional'), field('Motivo (opcional)', reason()));
  const dirty = element('span', undefined, 'changes');
  dirty.append(icon('alert'), 'Cambios sin aplicar');
  dirty.hidden = true;
  const assignment = form(info, [...stageFields, dirty], stage ? 'Guardar etapa y editores' : 'Incorporar como Borrador', async fields => {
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
      if (!answer) return false;
    }
    await decide(stage ? 'transition' : 'enroll', target, fields.get('reason'));
  });
  assignment.querySelector('button[type=submit]').prepend(icon('save'));
  assignment.append(optional);
  const changedEditors = () => {
    const checked = chosenNow();
    return checked.length !== saved.length || checked.some(sub => !saved.includes(sub));
  };
  const changedStage = () => stage && assignment.elements.stage.value !== stage;
  function changes() {
    dirty.hidden = !(changedEditors() || changedStage() || assignment.elements.reason.value);
    if (dirty.hidden) state.dirty.delete(assignment);
  }
  assignment.addEventListener('input', changes);
  assignment.addEventListener('change', changes);
  const inbox = element('div', undefined, 'inbox');
  root.append(inbox);
  const waiting = requests.filter(item => item.status === 'pending');
  if (!waiting.length) inbox.append(element('p', 'No hay solicitudes pendientes.', 'muted'));
  for (const item of waiting) {
    const card = element('article', undefined, 'request-card');
    const who = item.actorName || 'Colaborador';
    const title = element('h3');
    title.append(icon('clock'), 'Solicitud pendiente');
    const line = element('p', undefined, 'request-who');
    const editor = editors.some(person => item.actor && item.actor === person.sub);
    line.textContent = who + (editor ? ' · edición' : '') + ' pide pasar a ' + stages[item.target] + '.';
    card.append(title, line);
    if (item.reason) card.append(element('p', 'Motivo: «' + item.reason + '»', 'request-reason'));
    const actions = element('div', undefined, 'request-actions');
    const fresh = item.version === basis.workflow?.version && item.revision === basis.revision && item.hash === basis.hash;
    if (fresh) {
      const approve = form(actions, [], 'Aprobar solicitud', async () => {
        const warning = [];
        if (changedEditors()) warning.push('Tienes cambios de editores sin aplicar; no se guardarán al aprobar.');
        else if (changedStage()) warning.push('Tienes una etapa de destino sin aplicar; no se guardará al aprobar.');
        if (assignment.elements.reason.value) warning.push('El motivo sin aplicar no se guardará.');
        const content = element('div', undefined, 'approval');
        const destination = element('div');
        destination.append(badge(item.target), 'Solo cambia la etapa.');
        content.append(element('p', 'Etapa de destino'), destination,
          element('p', saved.length ? 'Con edición quedan los editores ya guardados' : 'Sin editores asignados.'));
        for (const sub of saved) {
          const person = element('div', undefined, 'saved');
          person.append(icon('user'), names.get(sub) + (team.has(sub) ? ' · edición' : ''));
          if (!team.has(sub)) person.append(element('small', ' · Ya no está en el equipo', 'editor-away'));
          content.append(person);
        }
        const answer = await confirmDialog({
          title: 'Aprobar solicitud de ' + code(chapter), context: project.name, content,
          warning, confirm: 'Aprobar y pasar a ' + stages[item.target], mark: 'next',
        });
        if (answer) await decide('approve', item.target, undefined, item.id, saved);
      }, 'primary');
      approve.querySelector('button').prepend(icon('tick'));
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
  const history = group(inbox, 'Historial de decisiones');
  history.className = 'decisions';
  const decided = requests.filter(item => ['approved', 'rejected'].includes(item.status))
    .sort((a, b) => (b.decidedAt || 0) - (a.decidedAt || 0));
  const users = new Map((state.data.users || []).map(user => [user.sub, safeLabel(user.display_name)]));
  if (!decided.length) history.append(element('p', 'Todavía no hay solicitudes decididas.', 'muted'));
  for (const item of decided) {
    const approved = item.status === 'approved';
    const entry = element('div', undefined, approved ? 'accepted' : 'rejected');
    const actor = users.get(item.decidedBy) || (item.decidedBy ? 'Cuenta no disponible ' + idSuffixes([item.decidedBy])[0] : 'Administración');
    const text = element('p');
    text.append(element('strong', actor), approved ? ' aprobó el paso a ' : ' rechazó la solicitud a ',
      stages[item.target], item.decision ? ': «' + item.decision + '»' : '');
    if (item.decidedAt) {
      const when = new Date(item.decidedAt);
      text.append(element('small', when.toLocaleDateString('es-MX', { day: 'numeric', month: 'short', year: 'numeric' }) +
        ' · ' + when.toLocaleTimeString('es-MX', { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' })));
    }
    entry.append(icon(approved ? 'check' : 'close'), text);
    history.append(entry);
  }
}
