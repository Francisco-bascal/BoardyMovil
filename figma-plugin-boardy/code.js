// Completa la página "Cómo realmente quedó": 7 pantallas pendientes, flechas del flujo,
// centrado del Login y tamaño de la sección. No toca otras páginas.
// Se puede correr más de una vez: saltea pantallas que ya existen y rehace las flechas.

const C = { fondo:'#0B1626', sup:'#12233A', supAlta:'#1A2F4D', borde:'#2A4266', texto:'#E6EBF2', suave:'#9AA8BB', plata:'#C0C8D4', acento:'#4C8DFF', acentoHover:'#6AA2FF', peligro:'#FF6B6B', blanco:'#FFFFFF' };
const hex = h => ({ r: parseInt(h.slice(1,3),16)/255, g: parseInt(h.slice(3,5),16)/255, b: parseInt(h.slice(5,7),16)/255 });
const solid = (h, o) => o === undefined ? { type:'SOLID', color: hex(h) } : { type:'SOLID', color: hex(h), opacity:o };
const FILA = 1000;

async function main() {
  const pagina = figma.root.children.find(p => p.name === 'Cómo realmente quedó');
  if (!pagina) throw new Error('No encontré la página "Cómo realmente quedó".');
  await figma.setCurrentPageAsync(pagina);

  // Todo se busca en la página entera: no importa si algo se movió fuera de su sección.
  const comp = nombre => {
    const n = pagina.findOne(x => (x.type === 'COMPONENT' || x.type === 'COMPONENT_SET') && x.name === nombre);
    if (!n) throw new Error(`No encontré el componente "${nombre}" en la página.`);
    return n;
  };
  const pantallaExistente = nombre => pagina.findOne(x => x.type === 'FRAME' && x.name === nombre && x.parent.type !== 'FRAME' && x.parent.type !== 'COMPONENT');
  // Contenedor de las pantallas: la sección que tiene el Login (si la hay) o la página.
  const loginExistente = pantallaExistente('Login');
  const flujo = loginExistente && loginExistente.parent.type === 'SECTION' ? loginExistente.parent : pagina;
  const origen = flujo === pagina ? { x: 0, y: 0 } : { x: flujo.absoluteBoundingBox.x, y: flujo.absoluteBoundingBox.y };
  const ENC = comp('Encabezado'), CAMPO = comp('Campo'), BOTON = comp('Botón'), BARRA = comp('Barra inferior'), FAB = comp('Botón flotante');

  for (const s of ['Regular','Medium','SemiBold','Bold','Italic']) await figma.loadFontAsync({ family:'Roboto', style:s });

  const prop = (inst, pref) => Object.keys(inst.componentProperties).find(k => k.startsWith(pref));
  const t = (chars, size, style='Regular', color=C.texto) => { const n = figma.createText(); n.fontName = { family:'Roboto', style }; n.characters = chars; n.fontSize = size; n.fills = [solid(color)]; return n; };
  // Frame con auto-layout que se ajusta al contenido (API estándar de plugins).
  const al = (dir = 'HORIZONTAL', props = {}) => {
    const f = figma.createFrame();
    f.layoutMode = dir;
    f.primaryAxisSizingMode = 'AUTO';
    f.counterAxisSizingMode = 'AUTO';
    f.fills = [];
    f.clipsContent = false;
    Object.assign(f, props);
    return f;
  };
  // Una pantalla vacía es el resto de una corrida que falló a mitad: se borra y se vuelve a crear.
  const existe = nombre => {
    const n = pantallaExistente(nombre);
    const vacia = n && (n.children.length === 0 || (n.children.length === 1 && 'children' in n.children[0] && n.children[0].children.length === 0));
    if (vacia) { n.remove(); return false; }
    return !!n;
  };
  // Cada pantalla nueva se ubica relativa a una pantalla existente (ancla), donde sea que esté.
  function pantalla(nombre, ancla, dx, dy) {
    const a = pantallaExistente(ancla);
    if (!a) throw new Error(`No encontré la pantalla "${ancla}" para ubicar "${nombre}".`);
    const f = figma.createFrame(); f.name = nombre; f.resize(390, 844); f.fills = [solid(C.fondo)]; f.clipsContent = true; f.cornerRadius = 28;
    flujo.appendChild(f);
    f.x = a.absoluteBoundingBox.x - origen.x + dx; f.y = a.absoluteBoundingBox.y - origen.y + dy;
    const cont = al('VERTICAL', { name:'Contenido', itemSpacing: 12 }); f.appendChild(cont);
    cont.x = 16; cont.y = 8; cont.resize(358, 10); cont.primaryAxisSizingMode = 'AUTO'; cont.counterAxisSizingMode = 'FIXED';
    return { f, cont };
  }
  const add = (cont, n, fill=true) => { cont.appendChild(n); if (fill) n.layoutSizingHorizontal = 'FILL'; return n; };
  const enc = (cont, titulo) => { const i = ENC.createInstance(); i.setProperties({ [prop(i,'Título')]: titulo, [prop(i,'Volver')]: true }); return add(cont, i); };
  const label = (cont, s) => add(cont, t(s, 13, 'Medium', C.plata));
  const campoN = s => { const i = CAMPO.createInstance(); i.setProperties({ [prop(i,'Texto')]: s }); return i; };
  const campo = (cont, s) => add(cont, campoN(s));
  const btn = (s, estilo='Primario') => { const i = BOTON.children.find(v => v.name === `Estilo=${estilo}`).createInstance(); i.setProperties({ [prop(i,'Texto')]: s }); return i; };
  const boton = (cont, s, estilo='Primario') => add(cont, btn(s, estilo));
  const caja = (cont, gap=10) => { const s = al('VERTICAL', { itemSpacing: gap }); s.fills = [solid(C.sup)]; s.strokes = [solid(C.borde)]; s.strokeWeight = 1; s.cornerRadius = 16; s.paddingLeft = s.paddingRight = s.paddingTop = s.paddingBottom = 14; add(cont, s); return s; };
  const seccion = (cont, titulo) => { const s = caja(cont); const h = t(titulo.toUpperCase(), 12, 'SemiBold', C.plata); h.letterSpacing = { unit:'PERCENT', value: 8 }; s.appendChild(h); return s; };
  const parrafo = (cont, s, size=14, color=C.texto) => { const n = t(s, size, 'Regular', color); add(cont, n); n.textAutoResize = 'HEIGHT'; return n; };
  const pill = (parent, s, color, txt=C.blanco) => { const f = al('HORIZONTAL', { itemSpacing: 6 }); f.paddingLeft = f.paddingRight = 10; f.paddingTop = f.paddingBottom = 4; f.cornerRadius = 999; f.fills = [solid(color)]; f.appendChild(t(s, 12, 'Medium', txt)); parent.appendChild(f); return f; };
  const barra = (f, activo) => { const i = BARRA.children.find(v => v.name === `Activo=${activo}`).createInstance(); i.setProperties({ [prop(i,'Mostrar')]: true }); f.appendChild(i); i.x = 0; i.y = 780; };
  const fab = f => { const i = FAB.createInstance(); f.appendChild(i); i.x = 314; i.y = 700; };
  const avatar = (parent, ini, size=34) => { const a = al('HORIZONTAL'); a.resize(size, size); a.primaryAxisSizingMode = 'FIXED'; a.counterAxisSizingMode = 'FIXED'; a.primaryAxisAlignItems = 'CENTER'; a.counterAxisAlignItems = 'CENTER'; a.cornerRadius = size/2; a.fills = [solid('#2F5FB8')]; a.strokes = [solid(C.borde)]; a.strokeWeight = 1; a.appendChild(t(ini, Math.round(size/2.6), 'SemiBold')); parent.appendChild(a); return a; };

  const creadas = [];

  if (!existe('Nueva tarea')) { const { cont } = pantalla('Nueva tarea', 'Equipo del tablero', 0, FILA); creadas.push('Nueva tarea');
    enc(cont, 'Nueva tarea');
    label(cont, 'Título'); const c = campo(cont, ' '); c.strokes = [solid(C.peligro)];
    add(cont, t('El título es obligatorio', 12, 'Regular', C.peligro));
    label(cont, 'Descripción'); const d = campo(cont, 'Acordar con el equipo las columnas y el flujo.'); d.resize(358, 80);
    label(cont, 'Fecha de vencimiento'); campo(cont, '16/11/2026');
    label(cont, 'Prioridad'); campo(cont, 'Alta  ▾');
    boton(cont, 'Guardar');
  }
  if (!existe('Detalle de tarea')) { const { cont } = pantalla('Detalle de tarea', 'Nueva tarea', 0, FILA); creadas.push('Detalle de tarea');
    enc(cont, 'Detalle de tarea');
    add(cont, t('Implementar el tablero kanban', 20, 'SemiBold'));
    const s1 = seccion(cont, 'Estado y prioridad');
    const r = al('HORIZONTAL', { itemSpacing: 6 }); s1.appendChild(r); r.layoutSizingHorizontal = 'FILL'; r.layoutWrap = 'WRAP'; r.counterAxisSpacing = 6;
    pill(r, 'Prioridad Alta', '#B0702A'); pill(r, 'Lista: En progreso', C.supAlta, C.plata); pill(r, 'Vence 16/11/2026', C.supAlta, C.plata);
    s1.appendChild(t('Estado', 12, 'Medium', C.plata)); const e = campoN('En progreso  ▾'); s1.appendChild(e); e.layoutSizingHorizontal = 'FILL';
    const s2 = seccion(cont, 'Usuarios asignados');
    const ra = al('HORIZONTAL', { itemSpacing: 10 }); s2.appendChild(ra); ra.layoutSizingHorizontal = 'FILL'; ra.counterAxisAlignItems = 'CENTER';
    avatar(ra, 'AP', 32); const nn = t('Ana Prueba', 14); ra.appendChild(nn); nn.layoutGrow = 1; ra.appendChild(btn('Quitar', 'Peligro'));
    const s3 = seccion(cont, 'Etiquetas');
    const re = al('HORIZONTAL', { itemSpacing: 6 }); s3.appendChild(re);
    pill(re, 'Mejora', '#0D6EFD').appendChild(t('×', 12, 'Medium', C.blanco)); pill(re, 'Urgente', '#FD7E14').appendChild(t('×', 12, 'Medium', C.blanco));
    const s4 = seccion(cont, 'Comentarios');
    const rc = al('HORIZONTAL', { itemSpacing: 10 }); s4.appendChild(rc); rc.layoutSizingHorizontal = 'FILL';
    avatar(rc, 'AP', 30); const cc = al('VERTICAL', { itemSpacing: 2 }); rc.appendChild(cc); cc.layoutGrow = 1;
    cc.appendChild(t('Ana Prueba · 10/11 09:12', 12, 'Regular', C.suave)); cc.appendChild(t('Casi finalizado', 14));
    const ca = campoN('Escribí un comentario...'); s4.appendChild(ca); ca.layoutSizingHorizontal = 'FILL';
  }
  if (!existe('Editar tarea')) { const { cont } = pantalla('Editar tarea', 'Detalle de tarea', 700, 0); creadas.push('Editar tarea');
    enc(cont, 'Editar tarea');
    label(cont, 'Título'); campo(cont, 'Implementar el tablero kanban');
    label(cont, 'Descripción'); const d = campo(cont, 'Mostrar listas y tarjetas con su estado actual.'); d.resize(358, 80);
    label(cont, 'Fecha de vencimiento'); campo(cont, '16/11/2026');
    label(cont, 'Prioridad'); campo(cont, 'Alta  ▾');
    boton(cont, 'Guardar'); boton(cont, 'Eliminar tarea', 'Peligro');
  }
  if (!existe('Gestión de usuarios')) { const { f, cont } = pantalla('Gestión de usuarios', 'Panel (admin)', 700, 0); creadas.push('Gestión de usuarios');
    enc(cont, 'Gestión de usuarios');
    campo(cont, 'Buscar usuarios');
    for (const [n, e, ini, tags] of [['Administrador Boardy (Vos)','admin@boardy.local','AB',[['Admin','#3D5F99']]],['Ana Prueba','ana@prueba.com','AP',[]],['Grace Long','gracelong@gmail.com','GL',[['Inactivo','#6B3A3A']]],['John Doe','johndoe12@gmail.com','JD',[]],['Logan Smith','logansmith@gmail.com','LS',[]]]) {
      const row = caja(cont); row.layoutMode = 'HORIZONTAL'; row.counterAxisAlignItems = 'CENTER'; row.itemSpacing = 12;
      avatar(row, ini, 42); const col = al('VERTICAL', { itemSpacing: 2 }); row.appendChild(col); col.layoutGrow = 1;
      col.appendChild(t(n, 15, 'SemiBold')); col.appendChild(t(e, 13, 'Regular', C.suave));
      for (const [tx, c] of tags) pill(row, tx, c);
    }
    fab(f); barra(f, 'Panel');
  }
  if (!existe('Log de errores')) { const { f, cont } = pantalla('Log de errores', 'Gestión de usuarios', 0, FILA); creadas.push('Log de errores');
    enc(cont, 'Log de errores');
    for (const [m, meta, abierto] of [['Object reference not set to an instance of an object.','10/11/2026 00:07 · POST /api/tableros', true],['A network-related or instance-specific error occurred while establishing a connection to SQL Server.','09/11/2026 21:15 · GET /api/tableros', false]]) {
      const c = caja(cont, 6); const mt = t(m, 14, 'Medium'); c.appendChild(mt); mt.layoutSizingHorizontal = 'FILL'; mt.textAutoResize = 'HEIGHT';
      c.appendChild(t(meta, 12, 'Regular', C.suave));
      if (abierto) { const d = t('[Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware]\nSystem.NullReferenceException\n   at TableroService.CrearAsync(...)', 11, 'Regular', C.suave); c.appendChild(d); d.layoutSizingHorizontal = 'FILL'; d.textAutoResize = 'HEIGHT'; }
    }
    barra(f, 'Panel');
  }
  if (!existe('Dar de alta usuario')) { const { cont } = pantalla('Dar de alta usuario', 'Detalle de tarea', 0, FILA); creadas.push('Dar de alta usuario');
    enc(cont, 'Dar de alta usuario');
    label(cont, 'Nombre'); campo(cont, 'John'); label(cont, 'Apellido'); campo(cont, 'Doe');
    label(cont, 'Correo electrónico'); campo(cont, 'johndoe12@gmail.com'); label(cont, 'Contraseña'); campo(cont, '••••••••');
    parrafo(cont, 'Mínimo 6 caracteres, con mayúscula, minúscula, número y símbolo.', 12, C.suave);
    boton(cont, 'Dar de alta');
  }
  if (!existe('Editar usuario')) { const { cont } = pantalla('Editar usuario', 'Dar de alta usuario', 0, FILA); creadas.push('Editar usuario');
    enc(cont, 'Editar usuario');
    label(cont, 'Nombre'); campo(cont, 'Ana'); label(cont, 'Apellido'); campo(cont, 'Prueba');
    label(cont, 'Correo electrónico'); campo(cont, 'ana@prueba.com');
    label(cont, 'Nueva contraseña'); campo(cont, 'Dejala vacía para no cambiarla');
    boton(cont, 'Guardar');
    const s = seccion(cont, 'Acceso');
    for (const [tx, b, e] of [['Cuenta activa','Desactivar','Peligro'],['Usuario común','Hacer admin','Contorno']]) {
      const r = al('HORIZONTAL'); s.appendChild(r); r.layoutSizingHorizontal = 'FILL'; r.counterAxisAlignItems = 'CENTER'; const tt = t(tx, 14); r.appendChild(tt); tt.layoutGrow = 1; r.appendChild(btn(b, e));
    }
  }

  // Login: logo, marca y textos centrados.
  const login = pantallaExistente('Login');
  const contLogin = login && login.children.find(n => n.name === 'Contenido');
  if (contLogin) contLogin.counterAxisAlignItems = 'CENTER';

  // Flechas: se borran las anteriores y se dibujan de nuevo (codo horizontal-vertical-horizontal).
  for (const n of pagina.findAll(n => n.name.startsWith('Flecha ') || n.name.startsWith('Nota flecha '))) n.remove();
  // El nodo Layout se busca también por prefijo, por si se renombró.
  const nodo = nombre => pantallaExistente(nombre) || (nombre.startsWith('Layout') ? pagina.findOne(x => x.type === 'FRAME' && x.name.startsWith('Layout')) : null);
  const omitidas = [];
  const aristas = [
    ['Login','Registro'], ['Login','Servidor'], ['Login','Layout (sesión iniciada)'],
    ['Layout (sesión iniciada)','Mis tableros'], ['Layout (sesión iniciada)','Invitaciones'], ['Layout (sesión iniciada)','Perfil'], ['Layout (sesión iniciada)','Panel (admin)', 'solo admin'],
    ['Perfil','Servidor'],
    ['Mis tableros','Nuevo tablero'], ['Mis tableros','Detalle del tablero'],
    ['Detalle del tablero','Editar tablero'], ['Detalle del tablero','Nueva / editar lista'], ['Detalle del tablero','Etiquetas'], ['Detalle del tablero','Estados de tarea'],
    ['Detalle del tablero','Auditoría'], ['Detalle del tablero','Equipo del tablero'], ['Detalle del tablero','Nueva tarea'], ['Detalle del tablero','Detalle de tarea'],
    ['Detalle de tarea','Editar tarea'],
    ['Panel (admin)','Gestión de usuarios'], ['Panel (admin)','Log de errores'],
    ['Gestión de usuarios','Dar de alta usuario'], ['Gestión de usuarios','Editar usuario']
  ];
  let flechas = 0;
  for (const [desde, hasta, nota] of aristas) {
    const na = nodo(desde), nb = nodo(hasta);
    if (!na || !nb) { omitidas.push(`${desde} → ${hasta}`); continue; }
    // Coordenadas absolutas pasadas al sistema del contenedor (sección o página).
    const a = { x: na.absoluteBoundingBox.x - origen.x, y: na.absoluteBoundingBox.y - origen.y, width: na.width, height: na.height };
    const b = { x: nb.absoluteBoundingBox.x - origen.x, y: nb.absoluteBoundingBox.y - origen.y, width: nb.width, height: nb.height };
    const haciaAtras = b.x < a.x;
    const x1 = haciaAtras ? a.x : a.x + a.width, y1 = a.y + a.height / 2;
    const x2 = haciaAtras ? b.x + b.width : b.x, y2 = b.y + b.height / 2;
    const xm = haciaAtras ? x1 - (x1 - x2) / 2 : x1 + (x2 - x1) / 2;
    const ox = Math.min(x1, x2), oy = Math.min(y1, y2);
    const v = figma.createVector();
    v.name = `Flecha ${desde} → ${hasta}`;
    v.strokes = [solid(C.acentoHover)]; v.strokeWeight = 3; v.fills = [];
    await v.setVectorNetworkAsync({
      vertices: [
        { x: x1 - ox, y: y1 - oy, strokeCap: 'ROUND' },
        { x: xm - ox, y: y1 - oy, strokeCap: 'NONE' },
        { x: xm - ox, y: y2 - oy, strokeCap: 'NONE' },
        { x: x2 - ox, y: y2 - oy, strokeCap: 'ARROW_EQUILATERAL' }
      ],
      segments: [{ start: 0, end: 1 }, { start: 1, end: 2 }, { start: 2, end: 3 }]
    });
    flujo.insertChild(0, v);
    v.x = ox; v.y = oy;
    if (nota) {
      const n = t(nota, 16, 'Medium', C.acentoHover); n.name = `Nota flecha ${desde} → ${hasta}`;
      flujo.appendChild(n); n.x = xm + 10; n.y = y2 - 30;
    }
    flechas++;
  }

  // Margen y tamaño de la sección para que contenga todo (solo si las pantallas están en una sección).
  const margen = 120;
  if (flujo !== pagina) {
  const minX = Math.min(...flujo.children.map(n => n.x));
  const minY = Math.min(...flujo.children.map(n => n.y));
  if (minX < margen || minY < margen) for (const n of flujo.children) { n.x += margen - minX; n.y += margen - minY; }
  const maxX = Math.max(...flujo.children.map(n => n.x + n.width));
  const maxY = Math.max(...flujo.children.map(n => n.y + n.height));
  flujo.resizeWithoutConstraints(maxX + margen, maxY + margen);
  }

  figma.viewport.scrollAndZoomIntoView(flujo === pagina ? pagina.children : [flujo]);
  const aviso = omitidas.length ? ` Flechas omitidas (pantalla no encontrada): ${omitidas.join(', ')}.` : '';
  return `Listo: ${creadas.length} pantallas nuevas, ${flechas} flechas.${aviso}`;
}

main()
  .then(mensaje => figma.closePlugin(mensaje))
  .catch(error => figma.closePlugin(`Error: ${error.message}`));
