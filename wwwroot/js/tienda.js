// Mejora la tienda sin recargar la página. Si no hay JavaScript, los formularios funcionan igual.
(() => {
  let turno = 0;

  async function cambiar(url, opciones) {
    const mio = ++turno;
    const foco = document.activeElement?.dataset?.f;
    const r = await fetch(url, opciones);
    if (!r.ok) throw new Error(r.status);
    const doc = new DOMParser().parseFromString(await r.text(), 'text/html');
    if (mio !== turno) return;
    for (const zona of document.querySelectorAll('[data-zona]')) {
      const nueva = doc.querySelector(`[data-zona="${zona.dataset.zona}"]`);
      if (nueva) zona.replaceWith(document.adoptNode(nueva));
    }
    if (foco) {
      const buscar = f => document.querySelector(`[data-f="${f}"]`);
      (buscar(foco) || buscar(foco.replace('-1:', '1:')))?.focus({ preventScroll: true });
    }
    return r.url;
  }

  // Los cambios del carrito van en fila: cada uno depende de la cookie que dejó el anterior
  let fila = Promise.resolve();
  document.addEventListener('submit', e => {
    const f = e.target;
    if (!f.matches('[data-parcial]')) return;
    e.preventDefault();
    const datos = new FormData(f, e.submitter);
    fila = fila.then(() => cambiar(f.action, { method: 'POST', body: datos })).catch(() => location.reload());
  });

  const busqueda = document.querySelector('[data-busqueda]');
  let espera;
  busqueda?.addEventListener('input', () => {
    clearTimeout(espera);
    espera = setTimeout(async () => {
      const url = new URL(busqueda.form.action);
      url.search = new URLSearchParams(new FormData(busqueda.form));
      try { history.replaceState(null, '', await cambiar(url) || url); } catch { busqueda.form.submit(); }
    }, 250);
  });

  // Muestra u oculta campos según una opción: data-si="nombre=valor"
  function condicionales() {
    for (const el of document.querySelectorAll('[data-si]')) {
      const [nombre, valores] = el.dataset.si.split('=');
      const campos = [...document.getElementsByName(nombre)].filter(c => c.type !== 'hidden');
      const actual = campos[0]?.type === 'radio' ? campos.find(c => c.checked)?.value
        : campos[0]?.type === 'checkbox' ? String(campos[0].checked) : campos[0]?.value;
      const ver = valores.split(',').includes(actual);
      el.hidden = !ver;
      el.querySelectorAll('input, select, textarea').forEach(c => { c.disabled = !ver; });
    }
  }
  document.addEventListener('change', condicionales);
  condicionales();

  document.addEventListener('click', e => {
    if (e.target.closest('[data-imprimir]')) window.print();
  });
  document.addEventListener('submit', e => {
    const texto = e.target.dataset.confirmar;
    if (texto && !confirm(texto)) e.preventDefault();
  });
})();
