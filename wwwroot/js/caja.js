// La venta en curso vive en esta página. El servidor vuelve a calcular precios, stock y pagos al cobrar.
(() => {
  const raiz = document.querySelector('#caja');
  if (!raiz) return;
  const $ = s => raiz.querySelector(s);
  const { buscar, cobrar, descuento } = raiz.dataset;
  const csrf = document.querySelector('[name=__RequestVerificationToken]').value;
  const pesos = n => (n < 0 ? '−$' : '$') + Math.abs(n).toLocaleString('es-CO', { maximumFractionDigits: 0 });
  const num = n => n.toLocaleString('es-CO', { maximumFractionDigits: 3 });
  const peso = n => Math.round(n + 1e-7);
  const r3 = n => Math.round(n * 1000) / 1000;
  const lineas = new Map();
  let clave = crypto.randomUUID(), hallados = [], pedido = 0, enviando = false;

  const el = (tag, props = {}, ...hijos) => {
    const e = Object.assign(document.createElement(tag), props);
    e.append(...hijos);
    return e;
  };

  const entrada = $('#buscar'), resultados = $('.res');
  let espera;
  async function consultar() {
    const q = entrada.value.trim(), mio = ++pedido;
    if (!q) { hallados = []; resultados.replaceChildren(); return; }
    const r = await fetch(`${buscar}?q=${encodeURIComponent(q)}`);
    if (mio !== pedido) return;
    if (!r.ok) { error('No se pudo buscar. Recarga la página.'); return; }
    hallados = await r.json();
    resultados.replaceChildren(...(hallados.length ? hallados.map(p => {
      const b = el('button', { type: 'button', disabled: libre(p) <= 0, onclick: () => agregar(p) },
        el('span', { textContent: p.nombre }), el('span', { className: 'suave', textContent: `${num(p.disponible)} ${p.medida} disp.` }), el('span', { textContent: pesos(p.precio) }));
      return b;
    }) : [el('p', { className: 'suave', textContent: 'Ningún producto coincide.' })]));
  }
  const libre = p => r3(p.disponible - (lineas.get(p.id)?.cantidad ?? 0));

  entrada.addEventListener('input', () => { clearTimeout(espera); espera = setTimeout(consultar, 150); });
  entrada.addEventListener('keydown', async e => {
    if (e.key === 'Escape') { entrada.value = ''; consultar(); }
    if (e.key !== 'Enter') return;
    e.preventDefault();
    // El lector termina con Enter: se espera la respuesta de este código exacto
    clearTimeout(espera);
    const q = entrada.value.trim();
    if (!q) { $('[data-recibido]')?.focus(); return; }
    await consultar();
    const p = hallados.find(x => x.codigo === q) ?? hallados[0];
    if (p) agregar(p);
  });

  function error(texto) { const e = $('#error'); e.textContent = texto; e.hidden = !texto; }

  function agregar(p) {
    error('');
    const l = lineas.get(p.id) ?? { ...p, cantidad: 0, elegidos: [] };
    if (poner(l, r3(l.cantidad + p.paso))) lineas.set(p.id, l);
    entrada.value = ''; hallados = []; pedido++; resultados.replaceChildren();
    pintar(); entrada.focus();
  }
  function poner(l, q) {
    if (q > l.disponible) { error(`Solo hay ${num(l.disponible)} ${l.medida} disponibles de ${l.nombre}.`); return false; }
    l.cantidad = q; l.elegidos.length = Math.min(l.elegidos.length, q);
    return true;
  }
  function cambiar(l, q) {
    error('');
    if (!(q > 0)) lineas.delete(l.id); else poner(l, l.medida ? r3(q) : Math.floor(q));
    pintar();
  }

  const lista = $('.lineas');
  function pintar() {
    const foco = document.activeElement?.dataset?.f;
    if (!lineas.size) lista.replaceChildren(el('p', { className: 'vacio', textContent: 'Escanea el primer producto para empezar. También puedes escribir su nombre y presionar Enter.' }));
    else lista.replaceChildren(...[...lineas.values()].map(l => {
      const boton = (t, d, nombre) => { const b = el('button', { type: 'button', textContent: t, ariaLabel: `${nombre} ${l.nombre}`, onclick: () => cambiar(l, r3(l.cantidad + d * l.paso)) }); b.dataset.f = t + l.id; return b; };
      const cantidad = el('input', { type: 'number', value: l.cantidad, min: 0, step: l.medida ? '0.001' : '1', ariaLabel: `Cantidad de ${l.nombre}`, onchange: e => cambiar(l, e.target.valueAsNumber) });
      cantidad.dataset.f = 'q' + l.id;
      const fila = el('div', { className: 'linea' },
        el('div', {}, el('strong', { textContent: l.nombre }), el('br'), el('span', { className: 'suave', textContent: pesos(l.precio) + (l.medida ? ` por ${l.medida}` : '') })),
        el('div', { className: 'paso' }, boton('−', -1, 'Quitar'), cantidad, boton('+', 1, 'Agregar')),
        el('b', { textContent: pesos(peso(l.precio * l.cantidad)) }),
        el('button', { type: 'button', className: 'quitar', textContent: '×', ariaLabel: `Quitar ${l.nombre} de la venta`, onclick: () => { lineas.delete(l.id); pintar(); entrada.focus(); } }));
      if (l.seriales) for (let i = 0; i < l.cantidad; i++) {
        const s = el('select', { ariaLabel: `Serial de la unidad ${i + 1}`, onchange: e => { l.elegidos[i] = e.target.value; pintar(); } },
          el('option', { value: '', textContent: `Serial de la unidad ${i + 1}` }),
          ...l.seriales.filter(x => x === l.elegidos[i] || !l.elegidos.includes(x)).map(x => el('option', { value: x, textContent: x, selected: x === l.elegidos[i] })));
        s.dataset.f = `s${l.id}-${i}`;
        fila.append(s);
      }
      return fila;
    }));
    totales();
    if (foco) [...raiz.querySelectorAll('[data-f]')].find(x => x.dataset.f === foco)?.focus();
  }

  const valor = s => Number($(s).value.replace(/\D/g, '')) || 0;
  function calcular() {
    const pct = Math.min(Number($('#descuento')?.value) || 0, Number(descuento));
    const exacto = [...lineas.values()].reduce((s, l) => { const b = peso(l.precio * l.cantidad); return s + b - peso(b * pct / 100); }, 0);
    const tarjeta = valor('#tarjeta'), transferencia = valor('#transferencia'), falta = exacto - tarjeta - transferencia;
    const efectivo = Math.round(falta / 50 + 1e-9) * 50;
    return { pct, exacto, tarjeta, transferencia, falta, efectivo, recibido: valor('#efectivo') };
  }
  function totales() {
    const c = calcular(), hay = lineas.size > 0;
    const pendiente = c.falta > 0 ? c.efectivo - c.recibido : 0;
    $('#total').textContent = pesos(c.falta > 0 ? c.tarjeta + c.transferencia + c.efectivo : c.exacto);
    $('#cambio-texto').textContent = c.falta < 0 ? 'Sobra en tarjeta o transferencia' : pendiente > 0 ? 'Falta' : 'Cambio';
    $('#cambio').textContent = pesos(!hay ? 0 : c.falta < 0 ? -c.falta : c.falta > 0 ? Math.abs(pendiente) : c.recibido);
    const sinSerial = [...lineas.values()].some(l => l.seriales && l.elegidos.filter(Boolean).length < l.cantidad);
    $('#falta-serial').hidden = !sinSerial;
    $('#cobrar').disabled = enviando || !hay || sinSerial || c.falta < 0 || pendiente > 0 && c.falta > 0;
    const sugeridos = hay && c.falta > 0 ? [...new Set([c.efectivo, ...[10000, 50000, 100000].map(b => Math.ceil(c.efectivo / b) * b)])] : [];
    $('.rap').replaceChildren(...sugeridos.map((v, i) => el('button', { type: 'button', textContent: i ? pesos(v) : 'Exacto', onclick: () => { $('#efectivo').value = v.toLocaleString('es-CO'); totales(); $('#cobrar').focus(); } })));
  }

  raiz.addEventListener('input', e => {
    if (e.target.matches('[data-pesos]')) {
      const n = e.target.value.replace(/\D/g, '').slice(0, 10);
      e.target.value = n ? Number(n).toLocaleString('es-CO') : '';
    }
    if (e.target !== entrada) totales();
  });
  for (const b of raiz.querySelectorAll('[data-todo]')) b.addEventListener('click', () => {
    for (const id of ['#efectivo', '#tarjeta', '#transferencia']) $(id).value = '';
    $(b.dataset.todo).value = calcular().exacto.toLocaleString('es-CO');
    totales(); $('#cobrar').focus();
  });
  $('#efectivo').addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); if (!$('#cobrar').disabled) enviar(); } });
  $('#cobrar').addEventListener('click', enviar);
  document.addEventListener('keydown', e => { if (e.key === 'F2') { e.preventDefault(); entrada.focus(); } if (e.key === 'F4') { e.preventDefault(); $('#efectivo').focus(); } });

  async function enviar() {
    if (enviando) return;
    enviando = true; error(''); totales();
    const c = calcular();
    const pagos = [[0, c.falta > 0 ? c.recibido : 0], [1, c.tarjeta], [2, c.transferencia]].filter(p => p[1] > 0 || p[0] === 0 && c.falta > 0).map(([medio, valor]) => ({ medio, valor }));
    const doc = $('#doc').value.trim();
    try {
      const r = await fetch(cobrar, {
        method: 'POST', headers: { 'Content-Type': 'application/json', 'X-CSRF': csrf },
        body: JSON.stringify({
          clave, descuentoPct: c.pct, pagos,
          items: [...lineas.values()].map(l => ({ varianteId: l.id, cantidad: l.cantidad, seriales: l.seriales ? l.elegidos : null })),
          comprador: doc ? { tipoDocumento: $('#tipo-doc').value, documento: doc, nombre: $('#nombre-doc').value, correo: $('#correo-doc').value } : null
        })
      });
      if (r.ok) { lineas.clear(); location.href = (await r.json()).url; return; }
      error((await r.json().catch(() => null))?.error ?? 'No se pudo registrar la venta. Recarga la página e intenta otra vez.');
    } catch {
      // La clave no cambia: si la venta sí entró, repetir devuelve la misma
      error('No hay conexión. Presiona Cobrar otra vez; la venta no se duplicará.');
    }
    enviando = false; totales();
  }

  window.addEventListener('beforeunload', e => { if (lineas.size) e.preventDefault(); });
  pintar(); entrada.focus();
})();
