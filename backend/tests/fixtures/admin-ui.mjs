import { readFileSync } from 'node:fs';
import { extname } from 'node:path';
import { setTimeout as delay } from 'node:timers/promises';

export const origin = 'https://admin.example.test';
const assets = new URL('../../assets/', import.meta.url);
const types = { '.html': 'text/html', '.css': 'text/css', '.js': 'text/javascript', '.png': 'image/png', '.ttf': 'font/ttf' };
const session = { token: 'ensayo', sub: 'admin', name: 'Cuenta de ensayo', expiresAt: 4102444800 };

function readHeaders() {
  const rules = {};
  let current;
  for (const line of readFileSync(new URL('_headers', assets), 'utf8').split(/\r?\n/)) {
    if (!line.trim() || line.trim().startsWith('#')) continue;
    if (line.startsWith('/')) current = rules[line.trim()] = {};
    else {
      const [, name, value] = line.match(/^\s+([^:]+):\s*(.*)$/);
      current[name] = value;
    }
  }
  return rules;
}

export function adminData(empty = false) {
  const workflow = { version: 1, stage: 'draft', editors: ['luz'] };
  const basis = { workflow, revision: 3, hash: 'ensayo-3', capabilities: { admin: true } };
  const chapter = { projectId: 'orbita', documentId: 'cap1', title: 'El faro', season: 1, episode: '01' };
  const request = { id: 'sol1', status: 'pending', target: 'review', reason: 'Listo para revisión.',
    actorName: 'Luz Díaz', version: workflow.version, revision: basis.revision, hash: basis.hash };
  return {
    users: empty ? [] : [
      ...['Luz Díaz', 'Ana Peña'].map((display_name, i) => {
        const sub = i ? 'ana' : 'luz';
        return { sub, display_name, email: sub + '@example.test', active: true, role: 'editor', verified_at: 1797500000 };
      }),
      // Cuenta inactiva y sin rol de editor: sirve para un editor guardado que ya no es editor.
      { sub: 'retirado', display_name: 'Rosa Gil', email: 'rosa@example.test', active: false, role: 'reader', verified_at: 1797500000 },
    ],
    projects: empty ? [] : [{ id: 'orbita', name: 'Órbita', provider: 'GoogleDrive', storage_state: 'ready',
      drive_folder_id: 'carpeta', drive_folder_name: 'Órbita', folders: [{ path: 'Temporada 1' }] }],
    permissions: empty ? [] : [{ project_id: 'orbita', user_sub: 'luz', role: 'editor' }],
    invitations: empty ? [] : [{ email: 'sol@example.test', role: 'reader', status: 'pending',
      created_at: 1797500000, expires_at: 1800092000 }],
    events: empty ? [] : [{ id: 'evt1', action: 'project.registered', actor_sub: 'admin', target_sub: 'orbita', at: 1797500000 }],
    chapters: empty ? [] : [{ chapter, basis, requests: [request] }],
    policies: {}, plans: {},
  };
}

function respond(data, method, path, body) {
  const { users, projects, permissions, invitations, chapters } = data;
  const user = sub => users.find(u => u.sub === sub);
  const project = id => projects.find(p => p.id === id);
  const action = method + ' ' + path;
  switch (action) {
    case 'GET /v1/admin/users': return users;
    case 'GET /v1/admin/projects': return projects;
    case 'GET /v1/admin/permissions': return permissions.map(p => ({
      ...p, display_name: user(p.user_sub).display_name, email: user(p.user_sub).email, project_name: project(p.project_id).name,
    }));
    case 'GET /v1/admin/invitations': return invitations;
    case 'GET /v1/admin/events': return data.events;
    case 'GET /v1/admin/readiness': return { foundersReady: true, enforcementRequested: true, enforcementAllowed: true };
    case 'GET /v1/admin/drive/status': return { configured: true, connected: true, connection: { email: 'drive@example.test' } };
    case 'GET /v1/production': return chapters.map(({ chapter, basis }) => ({ ...chapter, stage: basis.workflow?.stage }));
    case 'GET /v1/production/requests': return chapters.flatMap(({ chapter, requests }) => requests.map(request => ({ chapter, request })));
    case 'POST /v1/mobile/start':
    case 'POST /v1/admin/drive/authorize': return { id: 'ensayo', url: 'https://accounts.google.com/ensayo' };
    case 'POST /v1/mobile/poll': return { session: session.token, expiresAt: session.expiresAt, user: { sub: session.sub, displayName: session.name } };
    case 'POST /v1/mobile/ack':
    case 'POST /v1/logout': return {};
    case 'PATCH /v1/admin/user-profile': return Object.assign(user(body.sub), { display_name: body.displayName });
    case 'PATCH /v1/admin/user': return Object.assign(user(body.sub), { role: body.role, active: body.active });
    case 'PATCH /v1/admin/project': return Object.assign(project(body.id), { name: body.name });
    case 'PATCH /v1/admin/permission':
      data.permissions = permissions.filter(p => p.project_id !== body.projectId || p.user_sub !== body.sub);
      if (body.role) data.permissions.push({ project_id: body.projectId, user_sub: body.sub, role: body.role });
      return {};
    case 'POST /v1/admin/invitations':
      data.invitations = invitations.filter(i => i.email !== body.email);
      data.invitations.push({ ...body, status: 'pending', created_at: 1797600000, expires_at: 1800192000 });
      return {};
    case 'PATCH /v1/admin/invitation':
      invitations.find(i => i.email === body.email).status = 'revoked';
      return {};
    case 'POST /v1/admin/project-storage/resume':
    case 'POST /v1/admin/project-storage/preview': {
      const projectId = body.id || body.projectId;
      const name = body.name || project(projectId).name;
      const planId = 'plan-' + projectId;
      return data.plans[planId] = { projectId, name, planId, rootName: body.rootName || name, steps: [{ path: 'Temporada 1' }] };
    }
    case 'POST /v1/admin/project-storage/commit': {
      const { projectId, name, rootName, steps } = data.plans[body.planId];
      if (!project(projectId)) projects.push({ id: projectId, name });
      return Object.assign(project(projectId), { storage_state: 'ready', drive_folder_id: 'carpeta',
        drive_folder_name: rootName, folders: steps, provider: 'GoogleDrive' });
    }
  }
  for (const { id } of projects) {
    const policy = '/v1/admin/projects/' + id + '/workflow-rollout';
    if (action === 'POST ' + policy) return data.policies[id] = body;
    if (action === 'GET ' + policy) return data.policies[id] || { newDocuments: true };
    if (action === 'GET /v1/projects/' + id + '/workflow-editors') {
      return users.filter(u => u.active && u.role === 'editor').map(u => ({ sub: u.sub, name: u.display_name }));
    }
  }
  for (const { chapter, basis, requests } of chapters) {
    const base = '/v1/projects/' + chapter.projectId + '/documents/' + chapter.documentId + '/workflow';
    if (action === 'GET ' + base) return basis;
    if (action === 'GET ' + base + '/requests') return requests;
    if (method !== 'POST' || !path.startsWith(base + '/')) continue;
    const decision = path.slice(base.length + 1);
    if (!['reject', 'approve', 'transition', 'enroll'].includes(decision)) break;
    // Validaciones equivalentes a src/workflow-store.ts.
    if (typeof body.requestId !== 'string' || !body.requestId) throw new Error('Falta requestId en ' + decision);
    if (decision === 'reject' && !String(body.reason ?? '').trim()) throw new Error('Rechazo sin motivo');
    if (decision !== 'reject') {
      if (!Array.isArray(body.editors) || new Set(body.editors).size !== body.editors.length) throw new Error('Editores duplicados o ausentes');
      if (!['draft', 'review', 'preliminary', 'final'].includes(body.stage)) throw new Error('Etapa inválida ' + body.stage);
    }
    if (decision === 'approve' || decision === 'reject') {
      const request = requests.find(r => r.id === body.request && r.status === 'pending');
      if (!request) throw new Error('Solicitud no pendiente ' + body.request);
      if (decision === 'approve' && body.stage !== request.target) throw new Error('La etapa aprobada no es la solicitada');
      request.status = decision === 'approve' ? 'approved' : 'rejected';
      if (decision === 'reject') return {};
    }
    basis.workflow = { version: (basis.workflow?.version ?? 0) + 1, stage: body.stage, editors: body.editors };
    return basis;
  }
  throw new Error('Petición inesperada: ' + action);
}

// faults admite ruta, "MÉTODO /ruta" o "*" y { status, error, offline, delayMs } por caso.
// errors recoge solo lo inesperado; lo que provocan los faults queda en expected.
export async function installAdmin(page, { empty, data = adminData(empty), faults = {}, errors = [], expected = [] } = {}) {
  const headers = readHeaders();
  const requests = [], dialogs = [], answer = { accept: true };
  page.on('dialog', async dialog => {
    dialogs.push(dialog.message());
    await (answer.accept ? dialog.accept() : dialog.dismiss());
  });
  page.on('console', msg => {
    if (msg.type() !== 'error') return;
    const path = (() => { try { return new URL(msg.location().url).pathname; } catch { return ''; } })();
    const caused = /^Failed to load resource/.test(msg.text()) && expected.some(item => item.path === path);
    (caused ? expected : errors).push(caused ? { console: msg.text(), path } : msg.text());
  });
  page.on('pageerror', error => errors.push(error.message));
  await page.exposeFunction('reportViolation', message => errors.push(message));
  await page.addInitScript(({ origin, session }) => {
    if (location.origin !== origin) return;
    document.addEventListener('securitypolicyviolation', e => window.reportViolation('CSP ' + e.violatedDirective + ' ' + e.blockedURI));
    sessionStorage.setItem('infinity-admin-session', JSON.stringify(session));
  }, { origin, session });
  // El contexto también intercepta la primera navegación de una ventana nueva.
  async function handle(route) {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname, method = request.method();
    try {
      const body = request.headers()['content-type']?.includes('application/json') ? request.postDataJSON() : request.postData();
      requests.push({ method, path, body, url: url.href });
      if (url.origin !== origin) throw new Error('Origen bloqueado: ' + url.href);
      const fault = faults[method + ' ' + path] ?? faults[path] ?? (path.startsWith('/v1/') && faults['*']);
      if (fault?.delayMs) await delay(fault.delayMs);
      if (fault?.offline) {
        expected.push({ path, offline: true });
        return route.abort('internetdisconnected');
      }
      if (fault?.status) {
        const codes = { 401: 'session_required', 403: 'administrator_required', 409: 'workflow_basis_changed', 429: 'too_many_login_attempts' };
        expected.push({ path, status: fault.status });
        return route.fulfill({ status: fault.status, json: { error: fault.error || codes[fault.status] || 'server_error' } });
      }
      if (method === 'GET' && (path === '/admin' || /^\/admin-ui\/[\w./-]+$/.test(path))) {
        const file = path === '/admin' ? 'admin.html' : path.slice(1);
        const rule = path === '/admin' ? path : '/admin-ui/*';
        if (!headers[rule]) throw new Error('Faltan cabeceras para ' + rule);
        return route.fulfill({ headers: headers[rule],
          contentType: types[extname(file)], body: readFileSync(new URL(file, assets)) });
      }
      return route.fulfill({ json: respond(data, method, path, body) });
    } catch (error) {
      errors.push(error.message);
      await route.abort('blockedbyclient');
    }
  }
  await page.context().route('**/*', handle);
  await page.route('**/*', handle);
  await page.context().routeWebSocket('**/*', socket => {
    errors.push('WebSocket bloqueado: ' + socket.url());
    return socket.close();
  });
  return { data, requests, dialogs, answer, errors, expected, faults };
}
