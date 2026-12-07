if (Api.protegerPagina()) iniciar();

function iniciar() {
  function corregirTildes(texto) {
    if (!texto) return texto;
    return String(texto)
      .replace(/Estandar/g, 'Estándar')
      .replace(/Mismo dia/g, 'Mismo día')
      .replace(/En transito/g, 'En tránsito')
      .replace(/Panama/g, 'Panamá')
      .replace(/Arraijan/g, 'Arraiján')
      .replace(/Colon/g, 'Colón')
      .replace(/Chiriqui/g, 'Chiriquí')
      .replace(/Diaz/g, 'Díaz')
      .replace(/Cedeno/g, 'Cedeño')
      .replace(/Obaldia/g, 'Obaldía')
      .replace(/Americas/g, 'Américas')
      .replace(/Via /g, 'Vía ')
      .replace(/Jimenez/g, 'Jiménez')
      .replace(/Lopez/g, 'López')
      .replace(/Veronica/g, 'Verónica')
      .replace(/Tomas/g, 'Tomás')
      .replace(/Barria/g, 'Barría')
      .replace(/Hector/g, 'Héctor')
      .replace(/Duran/g, 'Durán')
      .replace(/Pinzon/g, 'Pinzón')
      .replace(/Oceano/g, 'Océano')
      .replace(/Cocle/g, 'Coclé')
      .replace(/Penonome/g, 'Penonomé');
  }

  const cuerpo = document.getElementById('lista-envios');
  const estado = document.getElementById('estado-envios');
  const filtro = document.getElementById('filtro');
  const selEstado = document.getElementById('estado-filtro');
  const desde = document.getElementById('desde');
  const hasta = document.getElementById('hasta');
  const dialogo = document.getElementById('detalle');
  const contenido = document.getElementById('detalle-contenido');
  const form = document.getElementById('form-envio');
  const estadoReg = document.getElementById('estado-registro');
  const divPaquetes = document.getElementById('paquetes');
  let envios = [];
  let destinatariosCat = [];
  let sucursalesCat = [];
  let serviciosCat = [];
  let idActual = null;

  const dinero = (n) => 'B/. ' + Number(n || 0).toFixed(2);
  const fecha = (f) => f ? new Date(f).toLocaleString('es-PA', { dateStyle: 'medium', timeStyle: 'short' }) : '—';
  const clase = (e) => e === 'Entregado' ? '' : (e === 'Cancelado' ? 'cancelado' : 'proceso');

  document.getElementById('nombre-usuario').textContent = Api.usuario().NombreCompleto;
  document.getElementById('btn-salir').addEventListener('click', () => {
    if (!confirm('¿Seguro que desea cerrar sesión?')) return;
    Api.cerrar();
    location.href = 'index.html';
  });

  function llenar(id, filas, texto, valor) {
    document.getElementById(id).innerHTML = '<option value="">Seleccione…</option>' +
      filas.map(f => `<option value="${f[valor]}">${Ui.esc(corregirTildes(texto(f)))}</option>`).join('');
  }

  async function cargarCatalogos() {
    try {
      const [rem, des, suc, ser] = await Promise.all([
        Api.get('/api/remitentes?soloActivos=true'),
        Api.get('/api/destinatarios?soloActivos=true'),
        Api.get('/api/sucursales?soloActivas=true'),
        Api.get('/api/servicios?soloActivos=true')
      ]);
      destinatariosCat = des.map(d => ({
        ...d,
        Nombre: corregirTildes(d.Nombre),
        Apellido: corregirTildes(d.Apellido),
        Zona: corregirTildes(d.Zona),
        Provincia: corregirTildes(d.Provincia)
      }));
      sucursalesCat = suc.map(s => ({
        ...s,
        Nombre: corregirTildes(s.Nombre),
        Direccion: corregirTildes(s.Direccion),
        Provincia: corregirTildes(s.Provincia),
        Zona: corregirTildes(s.Zona)
      }));
      serviciosCat = ser;
      llenar('remitente', rem, r => `${r.Nombre} ${r.Apellido} (${r.Cedula})`, 'IdRemitente');
      llenar('destinatario', des, d => `${d.Nombre} ${d.Apellido} · ${d.Zona}`, 'IdDestinatario');
      llenar('origen', suc, s => s.Nombre, 'IdSucursal');
      llenar('destino', suc, s => s.Nombre, 'IdSucursal');
      actualizarServicios();
    } catch (e) { Ui.estado(estadoReg, e.message, 'error'); }
  }

  const selDestinatario = document.getElementById('destinatario');
  const selOrigen = document.getElementById('origen');
  const selDestino = document.getElementById('destino');
  const selServicio = document.getElementById('servicio');

  function actualizarServicios() {
    const idOrigen = Number(selOrigen.value);
    const idDestinatario = Number(selDestinatario.value);
    const origen = sucursalesCat.find(s => Number(s.IdSucursal ?? s.idSucursal) === idOrigen);
    const destinatario = destinatariosCat.find(
      d => Number(d.IdDestinatario ?? d.idDestinatario) === idDestinatario
    );
    const sucursalDestino = sucursalesCat.find(
      s => Number(s.IdSucursal ?? s.idSucursal) === Number(selDestino.value)
    );
    const provinciaOrigen = origen?.Provincia ?? origen?.provincia;
    const provinciasDestino = [
      destinatario?.Provincia ?? destinatario?.provincia,
      sucursalDestino?.Provincia ?? sucursalDestino?.provincia
    ].filter(provincia => provincia && String(provincia).trim());
    const hayOtraProvincia = provinciaOrigen && provinciasDestino.some(provincia =>
      String(provinciaOrigen).trim().toLocaleLowerCase() !== String(provincia).trim().toLocaleLowerCase()
    );
    const idServicioActual = selServicio.value;
    const serviciosDisponibles = serviciosCat.filter(s =>
      Number(s.DiasEstimados ?? s.diasEstimados) !== 0 || !hayOtraProvincia
    );

    llenar('servicio', serviciosDisponibles, s => `${s.Nombre} (${s.DiasEstimados} día(s))`, 'IdServicio');
    if (serviciosDisponibles.some(s => String(s.IdServicio) === idServicioActual)) {
      selServicio.value = idServicioActual;
    }
  }

  selDestinatario.addEventListener('change', () => {
    const idDest = Number(selDestinatario.value);
    const dest = destinatariosCat.find(d => Number(d.IdDestinatario ?? d.idDestinatario) === idDest);
    const idZona = dest ? Number(dest.IdZona ?? dest.idZona) : null;

    if (idZona) {
      const sucCoincidente = sucursalesCat.find(
        s => Number(s.IdZona ?? s.idZona) === idZona
      );
      if (sucCoincidente) {
        selDestino.value = String(sucCoincidente.IdSucursal ?? sucCoincidente.idSucursal);
      }
    }

    actualizarServicios();
  });
  selOrigen.addEventListener('change', actualizarServicios);
  selDestino.addEventListener('change', actualizarServicios);

  const btnRegistrar = document.getElementById('btn-registrar');
  const btnAgregar = document.getElementById('btn-agregar');
  const btnQuitar = document.getElementById('btn-quitar');
  const pDesc = document.getElementById('p-desc');
  const pPeso = document.getElementById('p-peso');
  const pValor = document.getElementById('p-valor');
  const pFragil = document.getElementById('p-fragil');
  let paquetes = [];
  let seleccionado = null;

  function datosPaqueteValidos() {
    const peso = Number(pPeso.value);
    return pDesc.value.trim() !== '' && pPeso.value !== '' && peso >= 0.01 && peso <= 9999.99 && Number(pValor.value || 0) >= 0;
  }

  function actualizarBotones() {
    btnQuitar.disabled = seleccionado === null;
  }

  function dibujarPaquetes() {
    if (!paquetes.length) {
      divPaquetes.innerHTML = '<tr><td colspan="5">Aún no hay paquetes. Complete los datos y pulse «Agregar paquete».</td></tr>';
    } else {
      divPaquetes.innerHTML = paquetes.map((p, i) => `
        <tr data-i="${i}">
          <td data-label="Selección"><input type="radio" name="sel-paquete" aria-label="Seleccionar ${Ui.esc(p.Descripcion)}"${seleccionado === i ? ' checked' : ''}></td>
          <td data-label="Descripción">${Ui.esc(p.Descripcion)}</td>
          <td data-label="Peso">${p.PesoKg} kg</td>
          <td data-label="Valor">${dinero(p.ValorDeclarado)}</td>
          <td data-label="Frágil">${p.Fragil ? 'Sí' : 'No'}</td>
        </tr>`).join('');
    }
    actualizarBotones();
  }

  [pDesc, pPeso, pValor].forEach(c => {
    c.addEventListener('input', actualizarBotones);
    c.addEventListener('keydown', (e) => { if (e.key === 'Enter') { e.preventDefault(); btnAgregar.click(); } });
  });

  btnAgregar.addEventListener('click', () => {
    if (!datosPaqueteValidos()) {
      Ui.estado(estadoReg, 'Complete la descripción y un peso válido (mínimo 0.01 kg) antes de agregar el paquete.', 'aviso');
      if (pDesc.value.trim() === '') pDesc.focus();
      else pPeso.focus();
      return;
    }
    Ui.estado(estadoReg, '', 'info');
    paquetes.push({
      Descripcion: pDesc.value.trim(), PesoKg: Number(pPeso.value),
      ValorDeclarado: Number(pValor.value || 0), Fragil: pFragil.checked
    });
    pDesc.value = ''; pPeso.value = ''; pValor.value = '0'; pFragil.checked = false;
    seleccionado = null;
    dibujarPaquetes();
    pDesc.focus();
  });

  divPaquetes.addEventListener('click', (e) => {
    const fila = e.target.closest('tr[data-i]');
    if (!fila) return;

    const idx = Number(fila.dataset.i);
    const radio = fila.querySelector('input[type="radio"]');

    if (seleccionado === idx) {
      seleccionado = null;
      if (radio) radio.checked = false;
    } else {
      seleccionado = idx;
      if (radio) radio.checked = true;
    }

    actualizarBotones();
  });

  btnQuitar.addEventListener('click', () => {
    if (seleccionado === null) return;
    paquetes.splice(seleccionado, 1);
    seleccionado = null;
    dibujarPaquetes();
  });

  function reiniciarPaquetes() {
    paquetes = [];
    seleccionado = null;
    dibujarPaquetes();
  }

  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (!form.reportValidity()) return;
    if (paquetes.length === 0) {
      Ui.estado(estadoReg, 'Debe agregar al menos un paquete antes de registrar el envío.', 'aviso');
      pDesc.focus();
      return;
    }
    btnRegistrar.disabled = true;
    try {
      const r = await Api.post('/api/envios', {
        IdRemitente: Number(form.remitente.value), IdDestinatario: Number(form.destinatario.value),
        IdSucursalOrigen: Number(form.origen.value), IdSucursalDestino: Number(form.destino.value),
        IdServicio: Number(form.servicio.value), MontoContraEntrega: Number(form.contra.value || 0),
        Observaciones: form.obs.value.trim() || null, Paquetes: paquetes
      });
      Ui.estado(estadoReg, `Envío ${r.Guia} registrado. Costo: ${dinero(r.CostoEnvio)}. Entrega estimada: ${fecha(r.FechaEstimada)}.`, 'ok');
      form.reset();
      reiniciarPaquetes();
      await cargar();
    } catch (err) { Ui.estado(estadoReg, err.message, 'error'); }
    finally { btnRegistrar.disabled = false; actualizarBotones(); }
  });

  async function cargarEstados() {
    try {
      const lista = await Api.get('/api/envios/estados');
      selEstado.innerHTML = '<option value="">Todos los estados</option>' +
        lista.map(e => `<option value="${Ui.esc(e)}">${Ui.esc(e)}</option>`).join('');
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  async function cargar() {
    if (desde.value && hasta.value && desde.value > hasta.value) {
      Ui.estado(estado, 'La fecha «Desde» no puede ser posterior a «Hasta».', 'aviso');
      return;
    }
    const q = new URLSearchParams({ filtro: filtro.value.trim() });
    if (selEstado.value) q.set('estado', selEstado.value);
    if (desde.value) q.set('desde', desde.value);
    if (hasta.value) q.set('hasta', hasta.value);
    try {
      envios = await Api.get('/api/envios?' + q.toString());
      Ui.estado(estado, envios.length + ' envío(s) encontrado(s).', 'info');
      dibujar();
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  function dibujar() {
    if (!envios.length) {
      cuerpo.innerHTML = '<tr><td colspan="7">No hay envíos con esos criterios.</td></tr>';
      return;
    }
    cuerpo.innerHTML = envios.map(e => {
      const f = new Date(e.FechaRegistro);
      const bloqueo = e.EstadoActual === 'Registrado' ? '' : ' disabled title="Solo se puede con envíos en estado Registrado"';
      return `
      <tr>
        <td data-label="Guía" class="guia">${Ui.esc(e.Guia)}</td>
        <td data-label="Fecha"><span>${f.toLocaleDateString('es-PA')}<br><small>${f.toLocaleTimeString('es-PA', { hour: '2-digit', minute: '2-digit' })}</small></span></td>
        <td data-label="Remitente">${Ui.esc(e.Remitente)}</td>
        <td data-label="Destinatario">${Ui.esc(e.Destinatario)}</td>
        <td data-label="Costo">${dinero(e.CostoEnvio)}</td>
        <td data-label="Estado"><span class="chip ${clase(e.EstadoActual)}">${Ui.esc(e.EstadoActual)}</span></td>
        <td data-label="Acciones" class="td-acciones">
          <button type="button" class="btn btn-chico" data-id="${e.IdEnvio}">Ver</button>
          <button type="button" class="btn btn-chico" data-id="${e.IdEnvio}"${bloqueo}>Editar</button>
          <button type="button" class="btn btn-chico btn-peligro" data-cancelar-id="${e.IdEnvio}" data-guia="${Ui.esc(e.Guia)}"${bloqueo}>Cancelar</button>
        </td>
      </tr>`;
    }).join('');
  }

  async function verDetalle(id) {
    try {
      const [d, historial] = await Promise.all([
        Api.get('/api/envios/' + id),
        Api.get('/api/envios/' + id + '/historial')
      ]);
      idActual = id;
      const editable = d.EstadoActual === 'Registrado';
      contenido.innerHTML = `
        <p><span class="guia">${Ui.esc(d.Guia)}</span> <span class="chip ${clase(d.EstadoActual)}">${Ui.esc(d.EstadoActual)}</span></p>
        <dl class="datos">
          <dt>Remitente</dt><dd>${Ui.esc(d.Remitente)} (${Ui.esc(d.TelefonoRemitente)})</dd>
          <dt>Destinatario</dt><dd>${Ui.esc(d.Destinatario)} (${Ui.esc(d.TelefonoDestinatario)})</dd>
          <dt>Dirección</dt><dd>${Ui.esc(d.DireccionExacta)}, ${Ui.esc(d.ZonaDestino)}, ${Ui.esc(d.Provincia)}</dd>
          <dt>Ruta</dt><dd>${Ui.esc(d.SucursalOrigen)} a ${Ui.esc(d.SucursalDestino)}</dd>
          <dt>Servicio</dt><dd>${Ui.esc(d.Servicio)} (${d.DiasEstimados} día(s))</dd>
          <dt>Entrega estimada</dt><dd>${fecha(d.FechaEstimada)}</dd>
          <dt>Costo</dt><dd>${dinero(d.CostoEnvio)}</dd>
        </dl>
        <h3>Paquetes</h3>
        <ul>${d.Paquetes.map(p => `<li>${Ui.esc(p.Descripcion)}: ${p.PesoKg} kg${p.Fragil ? ' (frágil)' : ''}</li>`).join('')}</ul>
        <h3>Historial</h3>
        <ol class="historial">${historial.map(m => `
          <li><strong>${Ui.esc(m.Estado)}</strong> en ${Ui.esc(m.Sucursal)}<br>
          <small>${fecha(m.FechaHora)}${m.Nota ? ' · ' + Ui.esc(m.Nota) : ''}</small></li>`).join('')}</ol>
        ${editable ? `
        <h3>Editar envío</h3>
        <form id="form-editar" class="campos">
          <label for="e-monto">Monto contra entrega (B/.)
            <input id="e-monto" type="number" min="0" step="0.01" value="${d.MontoContraEntrega}">
          </label>
          <label for="e-obs">Observaciones
            <input id="e-obs" maxlength="200" value="${Ui.esc(d.Observaciones || '')}">
          </label>
          <div class="acciones ancho">
            <button type="submit" class="btn btn-primario">Guardar cambios</button>
            <button type="button" class="btn btn-peligro" data-cancelar>Cancelar envío</button>
          </div>
        </form>` : '<p class="estado" data-tipo="aviso">Este envío ya no se puede editar ni cancelar.</p>'}`;
      dialogo.showModal();
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  contenido.addEventListener('submit', async (e) => {
    if (e.target.id !== 'form-editar') return;
    e.preventDefault();
    if (!e.target.reportValidity()) return;
    try {
      await Api.put('/api/envios/' + idActual, {
        MontoContraEntrega: Number(document.getElementById('e-monto').value || 0),
        Observaciones: document.getElementById('e-obs').value.trim() || null
      });
      dialogo.close();
      Ui.estado(estado, 'Envío actualizado.', 'ok');
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); dialogo.close(); }
  });

  contenido.addEventListener('click', async (e) => {
    if (!e.target.matches('[data-cancelar]')) return;
    if (!confirm('¿Cancelar este envío? Esta acción no se puede deshacer.')) return;
    try {
      await Api.borrar('/api/envios/' + idActual);
      dialogo.close();
      Ui.estado(estado, 'Envío cancelado.', 'ok');
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); dialogo.close(); }
  });

  cuerpo.addEventListener('click', (e) => {
    const boton = e.target.closest('button[data-id]');
    if (boton) verDetalle(Number(boton.dataset.id));
  });

  cuerpo.addEventListener('click', async (e) => {
    const boton = e.target.closest('button[data-cancelar-id]');
    if (!boton) return;
    if (!confirm('¿Cancelar el envío ' + boton.dataset.guia + '? Esta acción no se puede deshacer.')) return;
    try {
      await Api.borrar('/api/envios/' + boton.dataset.cancelarId);
      Ui.estado(estado, 'Envío ' + boton.dataset.guia + ' cancelado.', 'ok');
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); }
  });

  document.getElementById('form-filtros').addEventListener('submit', (e) => { e.preventDefault(); cargar(); });
  document.getElementById('btn-limpiar').addEventListener('click', () => {
    document.getElementById('form-filtros').reset();
    cargar();
  });
  reiniciarPaquetes();
  cargarCatalogos();
  cargarEstados().then(cargar);
}