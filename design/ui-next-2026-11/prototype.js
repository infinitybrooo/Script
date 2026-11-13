'use strict';
(() => {
  const $ = s => document.querySelector(s);
  const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
  const paths = {home:'M3 10 12 3l9 7v11h-6v-7H9v7H3Z',production:'M3 4h5v16H3Zm7 0h5v10h-5Zm7 0h5v13h-5Z',editor:'M6 3h9l4 4v14H6ZM14 3v5h5M9 12h7m-7 4h7',people:'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2m18 0v-2a4 4 0 0 0-3-4M9 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8m8 1a4 4 0 0 1 0 7',sync:'M20 7a8 8 0 0 0-14-2L3 8m0-5v5h5m-4 9a8 8 0 0 0 14 2l3-3m0 5v-5h-5',arrow:'M4 12h15m-6-6 6 6-6 6',search:'M21 21l-5-5M10 3a7 7 0 1 0 0 14 7 7 0 0 0 0-14',scene:'M4 5h16v15H4ZM4 10h16M8 5l4 5m3-5 4 5',undo:'M4 9h10a6 6 0 0 1 0 12M4 9l5-5M4 9l5 5',check:'m5 12 4 4L19 6',account:'M20 21a8 8 0 0 0-16 0M12 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8',compare:'M4 4h6v16H4Zm10 0h6v16h-6Z',keyboard:'M2 5h20v14H2Zm4 4h1m4 0h1m4 0h1m-11 4h1m4 0h1m4 0h1M7 16h10',plus:'M12 4v16M4 12h16'};
  const icon = name => `<svg aria-hidden="true" viewBox="0 0 24 24"><path d="${paths[name] || paths.editor}"/></svg>`;
  const accessibleLabel = text => esc(String(text).replace(/<[^>]*>/g,'').trim());
  const button = (text, action, cls = '', name = '') => `<button type="button" data-action="${action}" aria-label="${accessibleLabel(text)}" class="${cls}">${name ? icon(name) : ''}${text}</button>`;
  const routeButton = (text, route, cls = '', name = '') => `<button type="button" data-route="${route}" aria-label="${accessibleLabel(text)}" class="${cls}">${name ? icon(name) : ''}${text}</button>`;
  const stages = ['Borrador', 'Revisión', 'Preliminar', 'Final'];
  const seeds = () => ({
    route: 'home', device: 'desktop', search: '', stageFilter: 'Todas', role: 'editor', assigned: false,
    document: 0, scene: 0, activeBlock: 1, mode: 'Spoken', keyboard: false, profile: 'scene', character: 'A',
    workflowRevision: 1, scriptRevision: 1, request: null, choice: null, revisionChoice: false, notes: '', history: [], undo: [],
    documents: [
      {title: 'Escena de ensayo', episode: '01', stage: 'Revisión', scenes: 2},
      {title: 'Una pausa', episode: '02', stage: 'Borrador', scenes: 2},
      {title: 'La llamada', episode: '03', stage: 'Preliminar', scenes: 2},
      {title: 'Regreso', episode: '04', stage: 'Final', scenes: 2}
    ],
    scenes: [
      {heading: 'INT. SALA DE ENSAYO — TARDE', blocks: [
        {type: 'Action', text: 'Una mesa, dos sillas y un cuaderno abierto.\nLa luz de la tarde llega hasta el centro de la habitación.'},
        {type: 'Dialogue', character: 'A', mode: 'Spoken', parenthetical: '', text: 'Este parlamento es una muestra para probar la escritura y sus herramientas.'},
        {type: 'Action', text: 'La otra persona deja el cuaderno sobre la mesa.'},
        {type: 'Dialogue', character: 'B', mode: 'Spoken', parenthetical: 'con calma', text: 'Podemos continuar desde aquí.'},
        {type: 'Transition', text: 'CORTE A:'}
      ]},
      {heading: 'EXT. PATIO — CONTINUO', blocks: [
        {type: 'Action', text: 'La puerta queda abierta. En el patio se escucha el viento.'},
        {type: 'Dialogue', character: 'A', mode: 'Spoken', parenthetical: '', text: 'Todavía tenemos tiempo.'}
      ]}
    ]
  });
  let state = seeds();
  const doc = () => state.documents[state.document];
  const scene = () => state.scenes[state.scene];
  const block = () => scene().blocks[state.activeBlock] || scene().blocks[0];
  const capabilities = () => ({edit: state.role === 'administrator' || state.role === 'editor' && (['Borrador','Revisión'].includes(doc().stage) || doc().stage === 'Preliminar' && state.assigned), comment: state.role === 'administrator' || doc().stage !== 'Final' && (doc().stage === 'Preliminar' || state.role !== 'reader'), transition: state.role === 'administrator', request: state.role === 'editor'});
  const capabilityLabel = () => capabilities().edit ? 'Puedes editar' : capabilities().comment ? 'Lectura y comentarios' : 'Solo lectura';
  const badge = stage => `<span class="badge" data-stage="${stage}">${stage}</span>`;
  const heading = (title, sub, actions = '') => `<header class="page-heading"><div><p class="eyebrow">Proyecto de muestra</p><h1>${title}</h1><p>${sub}</p></div>${actions ? `<div class="actions">${actions}</div>` : ''}</header>`;
  const sampleNote = '<p class="sample-note">Simulación visual: las etapas, personas y decisiones de esta maqueta no modifican guiones ni permisos del estudio.</p>';
  const roles = () => `<div class="policy-controls"><label>Ver como <select id="demo-role" aria-label="Rol de muestra">${[['editor','Editor'],['administrator','Administración'],['reader','Lector'],['commenter','Comentarista']].map(([v,n]) => `<option value="${v}" ${v === state.role ? 'selected' : ''}>${n}</option>`).join('')}</select></label><label><input id="demo-assigned" type="checkbox" ${state.assigned ? 'checked' : ''}>Editor asignado al capítulo</label></div>`;
  function navigation() {
    const links = [['home','Inicio','home'],['production','Producción','production'],['editor','Escribir','editor'],['characters','Personajes','people'],['account','Cuenta','account']];
    $('.sidebar').innerHTML = links.map(([route,title,glyph]) => `<button data-route="${route}" aria-label="${title}" title="${title}" ${state.route === route ? 'aria-current="page"' : ''}>${icon(glyph)}<span class="nav-label">${title}</span></button>`).join('') + '<div class="nav-spacer"></div><p class="nav-caption">ESTUDIO</p>' + routeButton('Sincronización','sync','nav-secondary','sync');
  }
  function rows(docs = state.documents) {
    return `<div class="doc-list">${docs.map(d => `<article class="doc-row"><span class="doc-code">01.${d.episode}</span><button class="doc-open" data-open="${state.documents.indexOf(d)}"><span><strong>${esc(d.title)}</strong><span class="small-text">Temporada 01 · ${d.scenes} escenas</span></span></button>${badge(d.stage)}</article>`).join('') || '<p class="empty">No hay guiones con esos filtros.</p>'}</div>`;
  }
  function home() {
    return `<section class="page">${heading('Tu próxima escena empieza aquí.','Continúa escribiendo o entra en una producción.')}
    <article class="continue"><div class="document-symbol">${icon('editor')}</div><div><p class="eyebrow">Continuar donde lo dejaste</p><h2>${esc(doc().title)}</h2><p class="muted small-text">Temporada 01 · Capítulo ${doc().episode} · Escena ${state.scene + 1}</p></div><div class="actions">${routeButton('Continuar escribiendo','editor','primary','arrow')}</div></article>
    <div class="section-heading"><h2>Producciones</h2><span class="muted">1 proyecto de muestra</span></div>
    <article class="project-card"><div class="cover" aria-label="Carátula pendiente del proyecto">${icon('scene')}</div><div class="project-content"><p class="eyebrow">INFINITY BROTHERS</p><h2>Proyecto de muestra</h2><p class="muted">4 guiones · 2 personajes · material de demostración</p><div class="actions">${routeButton('Guiones','library','','editor')}${routeButton('Personajes','characters','','people')}${routeButton('Producción','production','','production')}</div></div></article>
    <div class="section-heading"><h2>Recientes</h2>${routeButton('Ver biblioteca','library')}</div>${rows(state.documents.slice(0,2))}</section>`;
  }
  function library() {
    return `<section class="page">${heading('Guiones','La búsqueda y los filtros se conservan al volver del editor.')}<div class="filterbar"><label class="search">${icon('search')}<input id="library-search" aria-label="Buscar guion por título o código" placeholder="Buscar título o código" value="${esc(state.search)}"></label><select id="library-stage" aria-label="Filtrar por etapa">${['Todas',...stages].map(s => `<option ${s === state.stageFilter ? 'selected' : ''}>${s}</option>`).join('')}</select></div><div id="library-results">${filteredRows()}</div></section>`;
  }
  const filteredRows = () => rows(state.documents.filter(d => (!state.search || `${d.title} 01.${d.episode}`.toLocaleLowerCase().includes(state.search.toLocaleLowerCase())) && (state.stageFilter === 'Todas' || d.stage === state.stageFilter)));
  function production() {
    const request = state.request;
    return `<section class="page">${heading('Producción','Un lugar para ver el avance y las decisiones de cada capítulo.',button(`Solicitudes${request?.status === 'pending' ? ' · 1' : ''}`,'requests','secondary'))}${sampleNote}${roles()}<div class="chips stage-filter" role="group" aria-label="Etapas visibles">${['Todas',...stages].map(s => `<button data-stage-filter="${s}" aria-pressed="${s === state.stageFilter}">${s}</button>`).join('')}</div><div class="board">${stages.filter(s => state.stageFilter === 'Todas' || state.stageFilter === s).map(s => {
      const docs = state.documents.filter(d => d.stage === s);
      return `<section class="stage-column"><div class="column-title"><h2>${s}</h2><span class="count">${docs.length}</span></div>${docs.map(d => `<button class="episode-card" data-episode="${state.documents.indexOf(d)}"><span class="eyebrow">T01 · E${d.episode}</span><h3>${esc(d.title)}</h3><small>${d.stage === 'Preliminar' ? 'Asignación de edición por capítulo' : d.stage === 'Final' ? 'Edición reservada a administración' : 'Edición según permisos del proyecto'}</small>${request?.status === 'pending' && request.document === state.documents.indexOf(d) ? '<small class="pending">Solicitud pendiente de decisión</small>' : ''}</button>`).join('') || '<p class="small-text muted">Sin capítulos</p>'}</section>`;
    }).join('')}</div>${state.history.slice(-3).map(h => `<p class="flow-history">${esc(h)}</p>`).join('')}</section>`;
  }
  const modeLabels = {Spoken:'Voz normal',OffScreen:'O.S.',VoiceOver:'V.O.',Phone:'Teléfono',AudibleThought:'Pensamiento',Singing:'Canto',Written:'Escrito'};
  const typeLabels = {Action:'Acción',Dialogue:'Diálogo',Hud:'HUD',Subjective:'Subjetivo',Screen:'Pantalla',ObjectText:'Texto en objeto',Sound:'Sonido',Note:'Nota interna',Imported:'Importado',Transition:'Transición',SequenceStart:'Inicio de secuencia',SequenceEnd:'Fin de secuencia',Camera:'Cámara'};
  function editor() {
    const c = capabilities();
    return `<section class="editor ${state.keyboard ? 'has-keyboard' : ''}"><header class="editor-header"><div class="editor-title"><p class="eyebrow">T01 · E${doc().episode}</p><h1>${esc(doc().title)}</h1><div class="editor-status">${badge(doc().stage)}<span>${capabilityLabel()}</span>${button('Ver permisos','permissions')}</div></div><div class="editor-tools">${button(`${icon('undo')}<span class="tool-label">Deshacer</span>`,'undo')}${routeButton(`${icon('compare')}<span class="tool-label">Revisar</span>`,'compare')}${button('Entregar','export','secondary')}</div></header>
    ${!c.edit ? `<div class="read-only" style="padding:8px 20px;margin:0">${c.comment ? 'Puedes consultar y comentar. La edición requiere asignación o cambio de etapa.' : 'Esta etapa permite consultar el guion. Administración conserva la edición.'}</div>` : ''}
    <div class="editor-subnav">${button(`Escena ${state.scene + 1} de ${state.scenes.length}`,'scenes','', 'scene')}${button('Ficha','quick-character','','people')}${button('Añadir','add-block','','plus')}${button('Más','editor-actions')}</div>
    <div class="editor-layout"><aside class="scene-rail"><p class="eyebrow">Escenas · ${state.scenes.length}</p>${state.scenes.map((s,i) => `<button data-scene="${i}" aria-current="${i === state.scene}"><strong>01.${String(i+1).padStart(2,'0')}</strong><small>${esc(s.heading)}</small></button>`).join('')}${button('Fusionar siguiente','merge')}</aside>
    <div class="manuscript" id="manuscript"><div class="script-meta"><span>ESCENA ${state.scene+1} / ${state.scenes.length}</span>${button('Opciones de escena','scenes')}</div><h2 class="script-heading">01.${String(state.scene+1).padStart(2,'0')} &nbsp; ${esc(scene().heading)}</h2>${scene().blocks.map((b,i) => `<div class="script-block ${i === state.activeBlock ? 'active' : ''} ${b.type === 'Dialogue' ? 'dialogue-block' : ''}" data-block="${i}">${b.type === 'Dialogue' ? `<p class="speaker">PERSONAJE ${b.character || 'A'}${b.mode !== 'Spoken' ? ' ('+ modeLabels[b.mode] +')' : ''}</p>${b.parenthetical ? `<p class="parenthetical">(${esc(b.parenthetical)})</p>` : ''}` : ''}<textarea aria-label="${typeLabels[b.type]} ${i+1}" data-block-text="${i}" ${c.edit ? '' : 'readonly'} spellcheck="false">${esc(b.text)}</textarea></div>`).join('')}</div>
    <aside class="inspector"><p class="eyebrow">Al escribir</p><h2>Referencia a mano</h2><span class="avatar">P${block().character || 'A'}</span><h3>Personaje ${block().character || 'A'}</h3><p>Voz y actuación consultables sin abandonar tu escena.</p><div class="section"><p class="eyebrow">Voz · temporada 01</p><p>Sin voz definida en esta maqueta. La aplicación mostrará el catálogo aprobado.</p></div>${button('Abrir ficha breve','quick-character')}${routeButton('Ver ficha completa','characters')}</aside></div>
    <div class="contextbar"><label>Tipo<select id="block-type" aria-label="Tipo de bloque" ${c.edit ? '' : 'disabled'}>${Object.entries(typeLabels).map(([v,n]) => `<option value="${v}" ${v === block().type ? 'selected' : ''}>${n}</option>`).join('')}</select></label><label>Personaje<select id="block-character" aria-label="Personaje del bloque" ${c.edit && block().type === 'Dialogue' ? '' : 'disabled'}>${['A','B'].map(v => `<option value="${v}" ${v === block().character ? 'selected' : ''}>Personaje ${v}</option>`).join('')}</select></label><label>Voz<select id="block-mode" aria-label="Modalidad de voz" ${c.edit && block().type === 'Dialogue' ? '' : 'disabled'}>${Object.entries(modeLabels).map(([v,n]) => `<option value="${v}" ${v === block().mode ? 'selected' : ''}>${n}</option>`).join('')}</select></label><button type="button" data-action="parenthetical" ${c.edit && block().type === 'Dialogue' ? '' : 'disabled'}>Acotación${block().parenthetical ? ' · 1' : ''}</button>${button('Añadir bloque','add-block','','plus')}${button('Comentario','comment')}${button('Teclado','keyboard','keyboard-toggle','keyboard')}</div>
    <footer class="savebar"><div class="save-states"><span id="local-save">Local · muestra</span><span>Estudio · sin conexión</span><strong>Drive · sin publicar</strong></div><span class="muted">Prototipo de escritura</span></footer><div class="keyboard ${state.keyboard ? 'visible' : ''}" aria-label="Simulación de espacio del teclado"><button type="button" data-action="keyboard" class="keyboard-label">Ocultar teclado simulado · no es un IME real</button>${['QWERTYUIOP','ASDFGHJKL','ZXCVBNM'].map(row => `<div class="keyboard-row">${[...row].map(k => `<span>${k}</span>`).join('')}</div>`).join('')}</div></section>`;
  }
  function characters() {
    return `<section class="page">${heading('Personajes','La voz y la actuación, antes de los datos administrativos.')}<div class="cast-layout"><aside class="cast-list"><p class="eyebrow">Elenco de muestra</p><div class="people">${['A','B'].map(p => `<button class="cast-person" data-character="${p}" aria-pressed="${state.character === p}"><span class="avatar">P${p}</span><span><strong>Personaje ${p}</strong><small>${p === 'A' ? 'Protagonista' : 'Principal'}</small></span></button>`).join('')}</div></aside><article><header class="cast-header"><div class="portrait">Referencia visual<br>por incorporar</div><div><p class="eyebrow">PERSONAJE ${state.character}</p><h2>Personaje ${state.character}</h2><p>Ficha de muestra · datos por definir</p><div class="reference-controls"><label>Temporada <select aria-label="Temporada de referencia"><option>01</option><option>02</option></select></label></div></div></header><div class="cast-tabs" role="group" aria-label="Secciones de la ficha">${[['scene','En escena'],['appearance','Referencia'],['source','Fuente']].map(([v,n]) => `<button data-profile="${v}" aria-pressed="${v === state.profile}">${n}</button>`).join('')}</div>${profileContent()}</article></div></section>`;
  }
  function profileContent() {
    if(state.profile === 'appearance') return '<section class="profile-section"><h3>Referencia visual y color</h3><p>Se conserva la imagen completa. El color acompaña el nombre y no sustituye su identificación.</p><div class="reference-controls"><label for="character-color">Color de diálogo</label><input type="color" id="character-color" value="#c2acff"><output id="color-value">#C2ACFF</output></div><p class="small-text">Una referencia pendiente se muestra como pendiente; no se genera apariencia canónica.</p></section>';
    if(state.profile === 'source') return '<section class="profile-section"><h3>Fuente y continuidad</h3><p>Personaje creado exclusivamente para esta maqueta. No pertenece al canon de una producción.</p><p>En el editor real se conservarán procedencia, referencias por temporada y cambios del autor.</p></section>';
    return `<section class="profile-section"><h3>Voz y forma de hablar</h3><p>Por definir desde el catálogo aprobado de la producción.</p></section><section class="profile-section"><h3>Personalidad y actuación</h3><p>Por definir. Esta composición da prioridad a intención, forma de hablar y respuesta en escena, sin inventar datos del personaje.</p></section><section class="profile-section"><h3>Notas de trabajo de la maqueta</h3><label for="character-notes">Notas locales de demostración</label><textarea id="character-notes" placeholder="Prueba aquí una nota de trabajo…">${esc(state.notes)}</textarea><p class="small-text">Estas notas no se incorporan a un guion ni a una entrega.</p></section>`;
  }
  function compare() {
    return `<section class="page">${heading('Revisar versiones','Una elección visible por diferencia, con el texto completo disponible.')}<p class="sample-note">Comparación de muestra. Aplicar solo cambia el texto de esta maqueta.</p><div class="comparison">${[['local','Tu copia','Este parlamento es una muestra para probar la escritura y sus herramientas.'],['studio','Versión del estudio','Este parlamento es una muestra para revisar una versión alternativa del texto.']].map(([v,n,t]) => `<article class="version ${state.choice === v ? 'selected' : ''}"><h3>${n}</h3><p>${t}</p><button class="secondary" data-choice="${v}" aria-pressed="${state.choice === v}">${state.choice === v ? 'Elegida' : 'Elegir esta versión'}</button></article>`).join('')}</div><details><summary>Consultar la base anterior</summary><p>Parlamento anterior de demostración. Se conserva para entender el cambio antes de elegir.</p></details><div class="compare-footer"><span class="muted small-text">${state.choice ? '1 de 1 diferencia elegida' : '0 de 1 diferencias elegidas'}</span><div class="actions">${routeButton('Cancelar','editor','secondary')}<button class="primary" data-action="apply-choice" ${state.choice && capabilities().edit ? '' : 'disabled'}>Aplicar elección de muestra</button></div></div>${!capabilities().edit ? '<p class="read-only">Tu rol de muestra no permite editar este capítulo.</p>' : ''}</section>`;
  }
  function sync() {
    return `<section class="page">${heading('Cada copia, con su estado.','El estado de Drive solo puede confirmarse con un recibo del servicio.')}<div class="status-grid"><article class="status-tile"><strong>Local</strong><p>Texto de muestra en memoria. Recargar reinicia el recorrido.</p></article><article class="status-tile"><strong>Colaboración</strong><p>Sin conexión al estudio. No se han enviado operaciones.</p></article><article class="status-tile"><strong>Drive</strong><p>Sin publicar. Esta maqueta no genera recibos de guardado.</p></article></div><article class="account-card"><div class="avatar">01</div><div><h3>${esc(doc().title)}</h3><p>Demostración de una copia con cambios pendientes.</p></div><div class="actions">${routeButton('Revisar versiones','compare','secondary')}</div></article><p class="sample-note">No se usan datos, cuentas ni guiones reales para este recorrido.</p></section>`;
  }
  function account() {
    return `<section class="page">${heading('Tu cuenta y tu trabajo.','Identidad, permisos y sincronización en lugares distintos.')}<article class="account-card"><span class="avatar">IB</span><div><h2>Cuenta de muestra</h2><p>Rol de la maqueta: ${state.role === 'administrator' ? 'Administración' : state.role === 'editor' ? 'Editor' : state.role === 'reader' ? 'Lector' : 'Comentarista'}</p></div></article>${sampleNote}${roles()}<article class="account-card"><div><h3>Permisos del capítulo</h3><p>${esc(doc().title)} · ${doc().stage} · ${capabilityLabel()}</p></div><div class="actions">${button('Ver detalle','permissions','secondary')}</div></article><article class="account-card"><div><h3>Conexión con el estudio</h3><p>Sin sesión real. El prototipo funciona sin servicios externos.</p></div><div class="actions">${routeButton('Ver estados','sync','secondary')}</div></article></section>`;
  }
  function render() {
    navigation();
    const views = {home,library,production,editor,characters,compare,sync,account};
    $('#main').innerHTML = (views[state.route] || home)();
    $('#main').scrollTop = 0;
    document.querySelectorAll('textarea[data-block-text]').forEach(resize);
    document.querySelectorAll('[data-device]').forEach(b => b.setAttribute('aria-pressed', String(b.dataset.device === state.device)));
  }
  function navigate(route) {state.route = route; if(route === 'production') state.stageFilter = 'Todas'; history.replaceState(null,'',`#${route}`);render();}
  function resize(field) {field.style.height='auto';field.style.height=Math.max(48,field.scrollHeight)+'px';}
  function refreshBlockUi() {
    const b=block(), wrapper=document.querySelector(`[data-block="${state.activeBlock}"]`);
    if(!wrapper)return;
    wrapper.classList.toggle('dialogue-block',b.type==='Dialogue');
    wrapper.querySelectorAll('.speaker,.parenthetical').forEach(el=>el.remove());
    if(b.type==='Dialogue'){
      const speaker=document.createElement('p');speaker.className='speaker';speaker.textContent='PERSONAJE '+(b.character||'A')+(b.mode!=='Spoken'?' ('+modeLabels[b.mode]+')':'');wrapper.prepend(speaker);
      if(b.parenthetical){const note=document.createElement('p');note.className='parenthetical';note.textContent='('+b.parenthetical+')';speaker.after(note);}
    }
    const field=wrapper.querySelector('textarea');field.setAttribute('aria-label',typeLabels[b.type]+' '+(state.activeBlock+1));resize(field);
    $('#block-type').value=b.type;$('#block-character').value=b.character||'A';$('#block-mode').value=b.mode||'Spoken';
    $('#block-character').disabled=$('#block-mode').disabled=!capabilities().edit||b.type!=='Dialogue';
    const parenthetical=document.querySelector('[data-action="parenthetical"]');parenthetical.disabled=!capabilities().edit||b.type!=='Dialogue';parenthetical.textContent='Acotación'+(b.parenthetical?' · 1':'');
    const inspector=$('.inspector');if(inspector){inspector.querySelector('.avatar').textContent='P'+(b.character||'A');inspector.querySelector('h3').textContent='Personaje '+(b.character||'A');}
  }
  let noticeTimer;
  function notify(text) {$('#notice').textContent=text;$('#notice').classList.add('visible');clearTimeout(noticeTimer);noticeTimer=setTimeout(()=>$('#notice').classList.remove('visible'),4200);}
  let onConfirm = null, dialogReturn = null;
  function openSheet(title, body, label='', confirm=null) {
    dialogReturn=document.activeElement;
    $('#sheet-title').textContent=title;$('#sheet-body').innerHTML=body;
    $('#sheet-actions').innerHTML='<button value="cancel" class="secondary">Cerrar</button>'+(label ? `<button type="button" class="primary" id="sheet-confirm">${label}</button>` : '');
    onConfirm=confirm;$('#sheet').showModal();
  }
  function closeSheet() {$('#sheet').close(); if(dialogReturn?.isConnected) dialogReturn.focus();}
  function saveUndo() {state.undo.push(JSON.stringify({scenes:state.scenes,scene:state.scene,activeBlock:state.activeBlock})); if(state.undo.length>40)state.undo.shift();}
  function edited() {state.scriptRevision++;doc().scenes=state.scenes.length;}
  function permissions() {
    const c=capabilities();
    openSheet('Permisos de este capítulo',`${sampleNote}<p><strong>${esc(doc().title)} · ${doc().stage}</strong></p><ul class="decision-list"><li>Editar: ${c.edit ? 'permitido en la muestra' : 'no disponible para este rol'}</li><li>Comentar: ${c.comment ? 'permitido en la muestra' : 'no disponible en esta etapa'}</li><li>Cambiar etapa: solo administración.</li></ul><p>Local, colaboración y Drive se consultan por separado.</p>`, c.transition ? 'Cambiar etapa de muestra' : c.request ? 'Solicitar cambio de etapa' : '', () => {closeSheet();stageSheet(c.transition);});
  }
  function stageSheet(administrator) {
    openSheet(administrator ? 'Cambiar etapa de muestra' : 'Solicitar cambio de etapa',`${sampleNote}<p>${esc(doc().title)} · Etapa actual: <strong>${doc().stage}</strong></p><label for="requested-stage">Etapa de destino</label><select id="requested-stage">${stages.filter(s=>s!==doc().stage).map(s=>`<option>${s}</option>`).join('')}</select><label for="request-reason">Motivo</label><textarea id="request-reason" placeholder="Explica el cambio…" required></textarea><p class="small-text muted">${administrator ? 'Preliminar limita la edición a editores asignados; Final reserva la edición a administración y el resto queda en lectura.' : 'La solicitud queda pendiente. Administración es quien decide.'}</p>`,administrator ? 'Aplicar a la muestra' : 'Registrar solicitud de muestra',()=>{
      const target=$('#requested-stage').value, reason=$('#request-reason').value.trim();
      if(!reason){$('#request-reason').focus();notify('Escribe un motivo para registrar la decisión.');return;}
      if(administrator && capabilities().transition){doc().stage=target;state.workflowRevision++;state.history.push(`Administración · ${doc().title}: ${target}. ${reason}`);if(state.request?.status==='pending')state.request.status='superseded';}
      else if(capabilities().request){if(state.request?.status==='pending'){closeSheet();notify('Ya existe una solicitud de muestra pendiente. Revísala o cancélala antes de crear otra.');return;}state.request={target,reason,status:'pending',document:state.document,workflowRevision:state.workflowRevision,scriptRevision:state.scriptRevision};state.history.push(`Editor · solicitud a ${target}, pendiente de administración.`);}
      closeSheet();render();notify(administrator ? 'Etapa de muestra actualizada.' : 'Solicitud de muestra pendiente. La etapa no cambió.');
    });
  }
  function requests() {
    const request=state.request;
    if(!request || request.status!=='pending'){openSheet('Solicitudes',`<p>No hay solicitudes pendientes en esta maqueta.</p>${request?`<p class="muted">Última solicitud: ${esc(request.status)}.</p>`:''}`);return;}
    const isCurrent=request.workflowRevision===state.workflowRevision&&request.scriptRevision===state.scriptRevision;
    openSheet('Solicitud pendiente',`${sampleNote}<p><strong>${esc(state.documents[request.document].title)} → ${request.target}</strong></p><p>${esc(request.reason)}</p><p class="muted">Solicitante: editor de muestra</p>${isCurrent ? '<p>La revisión de muestra sigue vigente.</p>' : '<p class="read-only">La revisión cambió. Es necesario revisar la solicitud; no se puede aplicar esta decisión obsoleta.</p>'}${capabilities().transition ? '<label for="decision-reason">Motivo si se rechaza</label><textarea id="decision-reason" placeholder="Explica la decisión…"></textarea>'+button('Rechazar solicitud de muestra','reject-request','secondary') : capabilities().request ? button('Cancelar mi solicitud de muestra','cancel-request','secondary') : ''}`,capabilities().transition && isCurrent ? 'Aprobar en la muestra' : '',()=>{
      if(!capabilities().transition || !isCurrent)return;
      state.documents[request.document].stage=request.target;request.status='approved';state.workflowRevision++;state.history.push(`Administración · solicitud aprobada para ${state.documents[request.document].title}.`);closeSheet();render();notify('Solicitud aprobada en la muestra.');
    });
  }
  function exportSheet() {
    openSheet('Entrega a producción',`${sampleNote}<p><strong>${esc(doc().title)} · ${doc().stage}</strong></p><p>La entrega Final excluirá notas internas y marcas del programa, conservando el texto cinematográfico.</p><p class="muted">En esta fase puedes descargar un Markdown de muestra. Word y PDF se integrarán con los exportadores nativos en la fase de entrega Final.</p>`,'Descargar Markdown de muestra',()=>{
      const text=['# '+doc().title,'','Proyecto de muestra · T01 · E'+doc().episode,'',...state.scenes.flatMap((s,i)=>['## 01.'+String(i+1).padStart(2,'0')+' '+s.heading,'',...s.blocks.filter(b=>b.type!=='Note').flatMap(b=>[...(b.type==='Dialogue'?['PERSONAJE '+b.character+(b.mode!=='Spoken'?' ('+modeLabels[b.mode]+')':''),...(b.parenthetical?['('+b.parenthetical+')']:[])]:[]),b.text,''])])].join('\n');
      const url=URL.createObjectURL(new Blob([text],{type:'text/markdown;charset=utf-8'}));const a=document.createElement('a');a.href=url;a.download='INFINITY_SCRIPT_EJEMPLO_DE_MAQUETA.md';a.click();setTimeout(()=>URL.revokeObjectURL(url),1000);closeSheet();notify('Markdown de muestra generado. Drive sigue sin publicar.');
    });
  }
  const actions = {
    permissions, requests, export:exportSheet,
    'reject-request':()=>{if(!capabilities().transition||state.request?.status!=='pending')return;const reason=$('#decision-reason')?.value.trim();if(!reason){$('#decision-reason').focus();notify('Indica el motivo del rechazo.');return;}state.request.status='rejected';state.history.push('Administración · solicitud rechazada. '+reason);closeSheet();render();notify('Solicitud rechazada en la muestra.');},
    'cancel-request':()=>{if(!capabilities().request||state.request?.status!=='pending')return;state.request.status='canceled';state.history.push('Editor · solicitud de muestra cancelada.');closeSheet();render();notify('Solicitud de muestra cancelada. La etapa no cambió.');},
    'editor-actions':()=>openSheet('Herramientas de escritura',`<div class="actions">${button('Deshacer','undo','','undo')}${routeButton('Revisar versiones','compare','','compare')}${button('Entregar','export')}${button('Comentario','comment')}${button('Mostrar teclado simulado','keyboard','','keyboard')}</div>`),
    'quick-character':()=>openSheet('Personaje · referencia breve','<p class="eyebrow">EN ESCENA · TEMPORADA 01</p><h3>Personaje '+(block().character||'A')+'</h3><p>Voz: por definir desde el catálogo aprobado.</p><p>Personalidad y actuación: por definir.</p><p class="muted">Consultar esta ficha no reconstruye el texto ni modifica tu escena.</p>','Ver ficha completa',()=>{state.character=block().character||'A';closeSheet();navigate('characters');}),
    parenthetical:()=>openSheet('Acotación del parlamento',`<label for="parenthetical-input">Cómo se dice</label><input id="parenthetical-input" value="${esc(block().parenthetical||'')}" placeholder="con calma">`,'Aplicar a la muestra',()=>{if(!capabilities().edit)return;saveUndo();block().parenthetical=$('#parenthetical-input').value.trim();edited();closeSheet();refreshBlockUi();}),
    scenes:()=>openSheet('Escenas',`${state.scenes.map((s,i)=>`<button type="button" class="secondary" data-scene="${i}" style="display:block;width:100%;margin-bottom:10px">01.${String(i+1).padStart(2,'0')} · ${esc(s.heading)}</button>`).join('')}<div class="actions">${button('Dividir desde el bloque activo','split')}${button('Fusionar con la siguiente','merge')}${button('Comentario','comment')}</div>`),
    'split':()=>{if(!capabilities().edit||state.activeBlock===0){notify('Elige un bloque posterior al primero para dividir.');return;}saveUndo();const blocks=scene().blocks.splice(state.activeBlock);state.scenes.splice(state.scene+1,0,{heading:scene().heading,blocks});state.scene++;state.activeBlock=0;edited();if($('#sheet').open)closeSheet();render();notify('Escena dividida en la muestra. Puedes deshacer.');},
    merge:()=>{if(!capabilities().edit){notify('Este rol de muestra no puede editar.');return;}if(!state.scenes[state.scene+1]){notify('No hay una escena siguiente para fusionar.');return;}saveUndo();scene().blocks.push(...state.scenes.splice(state.scene+1,1)[0].blocks);edited();if($('#sheet').open)closeSheet();render();notify('Escenas fusionadas en la muestra. Puedes deshacer.');},
    'add-block':()=>{if(!capabilities().edit)return;saveUndo();scene().blocks.splice(state.activeBlock+1,0,{type:'Action',text:''});state.activeBlock++;edited();render();document.querySelector(`[data-block-text="${state.activeBlock}"]`)?.focus();},
    undo:()=>{if(!capabilities().edit)return;if(!state.undo.length){notify('Todavía no hay cambios que deshacer en la muestra.');return;}Object.assign(state,JSON.parse(state.undo.pop()));edited();render();notify('Cambio de muestra deshecho.');},
    keyboard:()=>{const manuscript=$('#manuscript'),top=manuscript?.scrollTop;state.keyboard=!state.keyboard;$('.editor').classList.toggle('has-keyboard',state.keyboard);$('.keyboard').classList.toggle('visible',state.keyboard);if(manuscript)manuscript.scrollTop=top;},
    comment:()=>{if(!capabilities().comment){notify('Esta etapa no permite nuevos comentarios para tu rol.');return;}openSheet('Comentario de muestra','<label for="comment-input">Anotación editorial</label><textarea id="comment-input" placeholder="Escribe una observación…"></textarea><p class="muted">No forma parte del texto del guion ni de la entrega.</p>','Añadir a la muestra',()=>{if(!$('#comment-input').value.trim())return;closeSheet();notify('Comentario de muestra añadido. No se ha enviado al estudio.');});},
    'apply-choice':()=>{if(!capabilities().edit||!state.choice)return;saveUndo();state.scenes[0].blocks[1].text=state.choice==='local'?'Este parlamento es una muestra para probar la escritura y sus herramientas.':'Este parlamento es una muestra para revisar una versión alternativa del texto.';edited();navigate('editor');notify('Elección aplicada solo a la maqueta.');}
  };
  document.addEventListener('click',e=>{
    const target=e.target.closest('button,a.brand');if(!target)return;
    if(target.classList.contains('brand')){e.preventDefault();navigate('home');return;}
    if(target.id==='sheet-confirm'){onConfirm?.();return;}
    if(target.id==='reset-demo'){state=seeds();$('.device-shell').dataset.device=state.device;history.replaceState(null,'','#home');render();notify('Recorrido de muestra reiniciado.');return;}
    if(target.dataset.device){state.device=target.dataset.device;$('.device-shell').dataset.device=state.device;document.querySelectorAll('.review-controls [data-device]').forEach(b=>b.setAttribute('aria-pressed',String(b===target)));return;}
    if(target.dataset.route){if($('#sheet').open)closeSheet();navigate(target.dataset.route);return;}
    if(target.dataset.open!=null){state.document=+target.dataset.open;state.scene=0;state.activeBlock=1;navigate('editor');return;}
    if(target.dataset.episode!=null){state.document=+target.dataset.episode;permissions();return;}
    if(target.dataset.scene!=null){if($('#sheet').open)closeSheet();state.scene=+target.dataset.scene;state.activeBlock=Math.min(1,scene().blocks.length-1);render();return;}
    if(target.dataset.stageFilter){state.stageFilter=target.dataset.stageFilter;render();return;}
    if(target.dataset.character){state.character=target.dataset.character;render();return;}
    if(target.dataset.profile){state.profile=target.dataset.profile;render();return;}
    if(target.dataset.choice){state.choice=target.dataset.choice;render();return;}
    if(target.dataset.action){if(target.closest('#sheet')&&['undo','keyboard','add-block'].includes(target.dataset.action))closeSheet();actions[target.dataset.action]?.();}
  });
  document.addEventListener('focusin',e=>{
    const i=e.target.dataset?.blockText;if(i==null)return;
    state.activeBlock=+i;document.querySelectorAll('.script-block').forEach(b=>b.classList.toggle('active',+b.dataset.block===state.activeBlock));
    refreshBlockUi();
  });
  document.addEventListener('beforeinput',e=>{if(e.target.dataset?.blockText!=null && capabilities().edit)saveUndo();});
  document.addEventListener('input',e=>{
    const t=e.target;
    if(t.dataset.blockText!=null){if(!capabilities().edit)return;scene().blocks[+t.dataset.blockText].text=t.value;edited();resize(t);$('#local-save').textContent='Local · modificado en muestra';return;}
    if(t.id==='library-search'){state.search=t.value;$('#library-results').innerHTML=filteredRows();}
    if(t.id==='character-notes')state.notes=t.value;
    if(t.id==='character-color')$('#color-value').textContent=t.value.toUpperCase();
  });
  document.addEventListener('change',e=>{
    const t=e.target;
    if(t.id==='demo-role'){state.role=t.value;render();}
    else if(t.id==='demo-assigned'){state.assigned=t.checked;render();}
    else if(t.id==='library-stage'){state.stageFilter=t.value;$('#library-results').innerHTML=filteredRows();}
    else if(['block-type','block-character','block-mode'].includes(t.id)&&capabilities().edit){saveUndo();if(t.id==='block-type'){block().type=t.value;if(t.value==='Dialogue'){block().character||='A';block().mode||='Spoken';block().parenthetical||='';}}else if(t.id==='block-character')block().character=t.value;else block().mode=t.value;edited();refreshBlockUi();}
  });
  $('#sheet').addEventListener('close',()=>{if(dialogReturn?.isConnected)dialogReturn.focus();});
  addEventListener('hashchange',()=>{const route=location.hash.slice(1);if(['home','library','production','editor','characters','compare','sync','account'].includes(route)&&route!==state.route){state.route=route;render();}});
  const initial=location.hash.slice(1);if(['home','library','production','editor','characters','compare','sync','account'].includes(initial))state.route=initial;
  render();
})();
