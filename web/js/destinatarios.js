if (Api.protegerPagina()) iniciar();

function iniciar() {
  function corregirTildes(texto) {
    if (!texto) return texto;
    return String(texto)
      .replace(/Panama/g, 'Panamá')
      .replace(/Arraijan/g, 'Arraiján')
      .replace(/Colon/g, 'Colón')
      .replace(/Chiriqui/g, 'Chiriquí')
      .replace(/Cocle/g, 'Coclé')
      .replace(/Penonome/g, 'Penonomé')
      .replace(/Diaz/g, 'Díaz')
      .replace(/Obaldia/g, 'Obaldía')
      .replace(/Cedeno/g, 'Cedeño')
      .replace(/Jimenez/g, 'Jiménez')
      .replace(/Lopez/g, 'López')
      .replace(/Tomas/g, 'Tomás')
      .replace(/Barria/g, 'Barría')
      .replace(/Bolivar/g, 'Bolívar')
      .replace(/Hector/g, 'Héctor')
      .replace(/Duran/g, 'Durán')
      .replace(/Pinzon/g, 'Pinzón')
      .replace(/Oceano/g, 'Océano')
      .replace(/Americas/g, 'Américas')
      .replace(/Via /g, 'Vía ');
  }

  const form = document.getElementById('form-destinatario');
  const cuerpo = document.getElementById('lista-destinatarios');
  const estado = document.getElementById('estado-destinatario');
  const buscador = document.getElementById('filtro');
  const btnGuardar = document.getElementById('btn-guardar');
  const btnCancelar = document.getElementById('btn-cancelar');
  let destinatarios = [];
  let editandoId = null;

  document.getElementById('nombre-usuario').textContent = Api.usuario().NombreCompleto;
  document.getElementById('btn-salir').addEventListener('click', () => {
    if (!confirm('¿Seguro que desea cerrar sesión?')) return;
    Api.cerrar();
    location.href = 'index.html';
  });

  async function cargarZonas() {
    try {
      const zonas = await Api.get('/api/zonas?soloActivas=true');
      form.zona.innerHTML = '<option value="">Seleccione…</option>' +
        zonas.map(z => {
          const texto = corregirTildes(`${z.Provincia} · ${z.Nombre}`);
          return `<option value="${z.IdZona}">${Ui.esc(texto)}</option>`;
        }).join('');
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  async function cargar() {
    try {
      destinatarios = await Api.get('/api/destinatarios?soloActivos=false&filtro=' + encodeURIComponent(buscador.value.trim()));
      dibujar();
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  function dibujar() {
    if (!destinatarios.length) {
      cuerpo.innerHTML = '<tr><td colspan="6">No hay destinatarios que coincidan. Registre uno con el formulario.</td></tr>';
      return;
    }
    cuerpo.innerHTML = destinatarios.map(d => `
      <tr>
        <td data-label="Nombre">${Ui.esc(corregirTildes(d.Nombre + ' ' + d.Apellido))}</td>
        <td data-label="Teléfono">${Ui.esc(d.Telefono)}</td>
        <td data-label="Zona">${Ui.esc(corregirTildes(d.Provincia + ' · ' + d.Zona))}</td>
        <td data-label="Dirección">${Ui.esc(corregirTildes(d.DireccionExacta))}</td>
        <td data-label="Estado"><span class="chip ${d.Activo ? '' : 'inactivo'}">${d.Activo ? 'Activo' : 'Inactivo'}</span></td>
        <td data-label="Acciones" class="td-acciones">
          <button type="button" class="btn btn-chico" data-accion="editar" data-id="${d.IdDestinatario}">Editar</button>
          <button type="button" class="btn btn-chico btn-peligro" data-accion="eliminar" data-id="${d.IdDestinatario}">Eliminar</button>
        </td>
      </tr>`).join('');
  }

  function datosDelFormulario() {
    return {
      Nombre: form.nombre.value.trim(), Apellido: form.apellido.value.trim(),
      Telefono: form.telefono.value.trim(), IdZona: Number(form.zona.value),
      DireccionExacta: form.direccion.value.trim(), Activo: form.activo.checked
    };
  }

  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (!form.reportValidity()) return;
    btnGuardar.disabled = true;
    try {
      if (editandoId === null) {
        await Api.post('/api/destinatarios', datosDelFormulario());
        Ui.estado(estado, 'Destinatario registrado.', 'ok');
      } else {
        await Api.put('/api/destinatarios/' + editandoId, datosDelFormulario());
        Ui.estado(estado, 'Destinatario actualizado.', 'ok');
      }
      salirDeEdicion(false);
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); }
    finally { btnGuardar.disabled = false; }
  });

  function entrarEnEdicion(d) {
    editandoId = d.IdDestinatario;
    form.nombre.value = d.Nombre; form.apellido.value = d.Apellido; form.telefono.value = d.Telefono;
    form.zona.value = d.IdZona; form.direccion.value = d.DireccionExacta; form.activo.checked = d.Activo;
    document.getElementById('titulo-form').textContent = 'Editar destinatario';
    btnGuardar.textContent = 'Guardar cambios';
    btnCancelar.hidden = false;
    Ui.estado(estado, '', 'info');
    form.nombre.focus();
    form.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function salirDeEdicion(limpiarMensaje = true) {
    editandoId = null;
    form.reset();
    document.getElementById('titulo-form').textContent = 'Registrar destinatario';
    btnGuardar.textContent = 'Guardar destinatario';
    btnCancelar.hidden = true;
    if (limpiarMensaje) Ui.estado(estado, '', 'info');
  }
  btnCancelar.addEventListener('click', () => salirDeEdicion());

  cuerpo.addEventListener('click', async (e) => {
    const boton = e.target.closest('button[data-accion]');
    if (!boton) return;
    const d = destinatarios.find(x => x.IdDestinatario === Number(boton.dataset.id));
    if (!d) return;
    if (boton.dataset.accion === 'editar') { entrarEnEdicion(d); return; }

    if (!confirm('¿Eliminar a ' + d.Nombre + ' ' + d.Apellido + '?\nSi tiene envíos registrados, se desactivará en lugar de borrarse.')) return;
    try {
      const r = await Api.borrar('/api/destinatarios/' + d.IdDestinatario);
      Ui.estado(estado, (r && r.Mensaje) || 'Destinatario eliminado.', 'ok');
      if (editandoId === d.IdDestinatario) salirDeEdicion(false);
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); }
  });

  document.getElementById('form-busqueda').addEventListener('submit', (e) => { e.preventDefault(); cargar(); });
  cargarZonas();
  cargar();
}