(() => {
  // Producto: agregar filas de variantes
  const lista = document.querySelector('[data-variantes]');
  document.querySelector('[data-otra-variante]')?.addEventListener('click', () => {
    const i = lista.children.length;
    const nueva = document.createElement('div');
    nueva.innerHTML = document.querySelector('#plantilla-variante').innerHTML.replaceAll('__i__', i);
    const fila = nueva.firstElementChild;
    lista.append(fila);
    fila.querySelector('input:not([type=hidden])').focus();
  });

  // Movimiento de inventario: pedir solo lo que aplica al producto y al tipo
  const mov = document.querySelector('[data-movimiento]');
  if (mov) {
    const ajustar = () => {
      const v = mov.VarianteId.selectedOptions[0]?.dataset ?? {};
      const tipo = mov.Tipo.value;
      const entra = tipo === 'Entrada' || tipo === 'Sobrante';
      const ver = (id, si) => {
        const el = mov.querySelector(`[data-parte="${id}"]`);
        el.hidden = !si;
        el.querySelectorAll('input, select, textarea').forEach(c => { c.disabled = !si; });
      };
      ver('costo', tipo === 'Entrada');
      ver('lote-nuevo', v.lotes === '1' && entra);
      ver('lote', v.lotes === '1' && !entra);
      ver('seriales', v.seriales === '1');
      mov.Cantidad.step = v.medida ? '0.001' : '1';
      mov.Cantidad.min = v.medida ? '0.001' : '1';
      mov.Motivo.required = tipo !== 'Entrada';
      for (const o of mov.LoteId.options) o.hidden = o.disabled = o.value !== '' && o.dataset.variante !== mov.VarianteId.value;
      if (mov.LoteId.selectedOptions[0]?.disabled) mov.LoteId.value = '';
    };
    mov.addEventListener('change', ajustar);
    ajustar();
  }

  // Apariencia: vista previa en vivo. Los colores los calcula el servidor, igual que en la tienda.
  const apariencia = document.querySelector('[data-apariencia]');
  if (apariencia) {
    const muestra = document.querySelector('[data-muestra]');
    const anuncio = muestra.querySelector('[data-m-anuncio]');
    const aviso = apariencia.querySelector('[data-contraste]');
    const valor = nombre => {
      const campos = [...apariencia.elements].filter(c => c.name === nombre && !c.disabled);
      return (campos[0]?.type === 'radio' ? campos.find(c => c.checked) : campos[0])?.value ?? '';
    };
    let espera, pedido = 0;
    const colores = async () => {
      const mio = ++pedido;
      const q = new URLSearchParams({ fondo: valor('Fondo'), colorFondo: valor('ColorFondo'), acento: valor('Acento'), colorAcento: valor('ColorAcento') });
      const r = await fetch(`${apariencia.dataset.muestraUrl}?${q}`, { headers: { Accept: 'application/json' } });
      if (!r.ok || mio !== pedido) return;
      const d = await r.json();
      // Se aplica con CSSOM: la política de seguridad no permite estilos escritos en el HTML
      for (const [k, v] of Object.entries(d.colores)) muestra.style.setProperty(`--${k}`, v);
      muestra.style.colorScheme = d.claro ? 'light' : 'dark';
      const bien = d.problemas.length === 0;
      aviso.className = `contraste ${bien ? 'bien' : 'mal'}`;
      aviso.textContent = bien
        ? `Contraste del acento: ${String(d.contraste).replace('.', ',')} a 1. Se lee bien.`
        : d.problemas.join(' ');
    };
    const actualizar = e => {
      muestra.dataset.fuente = valor('Fuente');
      muestra.dataset.esquinas = valor('Esquinas');
      muestra.dataset.vista = valor('Vista');
      anuncio.textContent = valor('Anuncio');
      anuncio.hidden = anuncio.textContent.trim() === '';
      // Esperar a que data-si habilite el campo de color antes de leerlo
      clearTimeout(espera);
      espera = setTimeout(colores, e?.type === 'input' ? 120 : 0);
    };
    apariencia.addEventListener('input', actualizar);
    apariencia.addEventListener('change', actualizar);
    actualizar();
  }

  // Sugiere el enlace del negocio a partir del nombre
  const enlace = document.querySelector('[data-enlace]');
  if (enlace) {
    let propio = enlace.value !== '';
    enlace.addEventListener('input', () => { propio = true; });
    enlace.form.Nombre.addEventListener('input', e => {
      if (!propio) enlace.value = e.target.value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 40);
    });
  }
})();
