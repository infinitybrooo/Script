import { api, button, element, field, find, form, group, input, paper, rows, select, state, status } from './core.js';

export function projectDetails(project) {
  const root = paper(project.name, project.id);
  const info = group(root, 'Información del proyecto');
  const storage = project.storage_state === 'configuring' ? 'Configuración pendiente' : providerName(project.provider);
  rows(info, [['Almacenamiento', storage], ['Carpeta de Drive', project.drive_folder_name]]);
  form(info, [field('Nombre del proyecto', input('name', project.name, { maxLength: 160 }))], 'Guardar nombre', async fields => {
    await api('/v1/admin/project', 'PATCH', { id: project.id, name: fields.get('name'), previousName: project.name });
    return 'Proyecto actualizado.';
  });
  if (project.folders.length) {
    const folders = element('ul', undefined, 'folder-list');
    for (const folder of project.folders) folders.append(element('li', folder.path));
    group(root, 'Carpetas vinculadas').append(folders);
  }
  if (project.storage_state === 'configuring') {
    const setup = group(root, 'Carpetas de Drive');
    form(setup, [], 'Reanudar configuración', async () => {
      const plan = await api('/v1/admin/project-storage/resume', 'POST', { projectId: project.id });
      if (setup.isConnected) showStoragePlan(setup, plan);
    });
  } else if (!project.drive_folder_id) {
    storageSetup(group(root, 'Configurar carpetas de Drive'), project);
  } else {
    const setup = group(root, 'Plantilla de carpetas del editor');
    setup.append(element('p', 'Completa los destinos que faltan en la raíz vinculada. Las carpetas que usa el editor conservan su ruta y su ID.', 'muted'));
    form(setup, [], 'Revisar carpetas faltantes', async () => {
      const plan = await api('/v1/admin/project-storage/preview', 'POST', { id: project.id, applyTemplate: true });
      if (!setup.isConnected) return;
      if (plan.steps.length > 1) showStoragePlan(setup, plan);
      else status('Este proyecto ya tiene todos los destinos de la plantilla.', 'positive');
    });
  }
}

export function providerName(provider) {
  return provider === 'GoogleDrive' ? 'Google Drive' : provider;
}

export function projectForm() {
  storageSetup(group(paper('Nuevo proyecto'), 'Carpetas de Drive'), { id: crypto.randomUUID() });
}

export function storageSetup(root, project) {
  const mode = select('mode', [['new', 'Crear carpeta en Mi unidad'], ['existing', 'Vincular una carpeta existente']]);
  const folderId = input('folderId', '', { maxLength: 160, pattern: '[A-Za-z0-9_\\-]{1,160}', disabled: true });
  const location = field('ID de carpeta de Drive', folderId);
  const projectName = input('name', '', { maxLength: 160 });
  const rootName = input('rootName', defaultFolderName(project.name ?? ''), { maxLength: 100 });
  const newFolder = field('Nombre de la carpeta principal', rootName);
  projectName.addEventListener('input', () => {
    if (!rootName.dataset.edited) rootName.value = defaultFolderName(projectName.value);
  });
  rootName.addEventListener('input', () => { rootName.dataset.edited = 'true'; });
  location.hidden = true;
  mode.addEventListener('change', () => {
    location.hidden = mode.value !== 'existing';
    folderId.disabled = location.hidden;
    newFolder.hidden = !location.hidden;
    rootName.disabled = newFolder.hidden;
  });
  const fields = project.name ? [] : [field('Nombre del proyecto', projectName)];
  const editor = form(root, [...fields, field('Carpeta principal', mode), newFolder, location], 'Revisar carpetas', async values => {
    const name = project.name ?? values.get('name').trim();
    const mode = values.get('mode');
    const plan = await api('/v1/admin/project-storage/preview', 'POST', {
      id: project.id, name, mode, parentId: mode === 'new' ? 'root' : values.get('folderId'),
      rootName: values.get('rootName') ?? '',
    });
    if (!root.isConnected) return;
    editor.hidden = true;
    showStoragePlan(root, plan, editor);
  });
}

export function defaultFolderName(name) {
  return name.replace(/\s*[:/\\*?"<>|]+\s*/g, ' - ').trim().slice(0, 100).replace(/[. ]+$/, '');
}

export function showStoragePlan(root, plan, editor) {
  const review = element('div');
  root.append(review);
  review.append(element('p', 'Drive del estudio / ' + plan.rootName, 'note'));
  const folders = element('ul', undefined, 'folder-list');
  for (const step of plan.steps) {
    folders.append(element('li', (step.path || step.name) + (step.exists ? ' · Se reutiliza' : ' · Se creará')));
  }
  review.append(folders);
  const commit = form(review, [], 'Confirmar y preparar carpetas', async () => {
    for (let attempt = 0; attempt < Math.ceil(plan.steps.length / 3) + 1; attempt++) {
      const result = await api('/v1/admin/project-storage/commit', 'POST', { planId: plan.planId });
      if (result.pending) {
        status('Preparando carpetas de Drive · ' + result.completed + ' de ' + result.total);
        continue;
      }
      if (result.id !== plan.projectId || result.storage_state !== 'ready' || !result.drive_folder_id) break;
      if (state.currentSection === 'projects') {
        state.creating = false;
        state.selected = plan.projectId;
        find('filter').value = '';
      }
      return 'Proyecto listo. Carpetas de Drive vinculadas.';
    }
    throw { code: 'storage_incomplete' };
  });
  if (editor) commit.append(button('Volver', () => {
    if (state.saving) return;
    review.remove();
    editor.hidden = false;
    editor.querySelector('input, select')?.focus();
  }));
  else root.querySelector('form').hidden = true;
  commit.querySelector('button').focus();
  status('Revisa la estructura antes de confirmar.');
}
