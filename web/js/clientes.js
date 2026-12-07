if (Api.protegerPagina()) iniciar();

function iniciar() {
  const form = document.getElementById('form-cliente');
  const cuerpo = document.getElementById('lista-clientes');
  const estado = document.getElementById('estado-cliente');
  const buscador = document.getElementById('filtro');
  const btnGuardar = document.getElementById('btn-guardar');
  const btnCancelar = document.getElementById('btn-cancelar');
  let clientes = [];
  let editandoId = null;

  document.getElementById('nombre-usuario').textContent = Api.usuario().NombreCompleto;
  document.getElementById('btn-salir').addEventListener('click', () => {
    if (!confirm('¿Seguro que desea cerrar sesión?')) return;
    Api.cerrar();
    location.href = 'index.html';
  });

  async function cargar() {
    try {
      clientes = await Api.get('/api/remitentes?soloActivos=false&filtro=' + encodeURIComponent(buscador.value.trim()));
      dibujar();
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  function dibujar() {
    if (!clientes.length) {
      cuerpo.innerHTML = '<tr><td colspan="6">No hay clientes que coincidan. Registre uno con el formulario.</td></tr>';
      return;
    }
    cuerpo.innerHTML = clientes.map(c => `
      <tr>
        <td data-label="Cédula">${Ui.esc(c.Cedula)}</td>
        <td data-label="Nombre">${Ui.esc(c.Nombre + ' ' + c.Apellido)}</td>
        <td data-label="Teléfono">${Ui.esc(c.Telefono)}</td>
        <td data-label="Correo">${Ui.esc(c.Correo || '—')}</td>
        <td data-label="Estado"><span class="chip ${c.Activo ? '' : 'inactivo'}">${c.Activo ? 'Activo' : 'Inactivo'}</span></td>
        <td data-label="Acciones" class="td-acciones">
          <button type="button" class="btn btn-chico" data-accion="editar" data-id="${c.IdRemitente}">Editar</button>
          <button type="button" class="btn btn-chico btn-peligro" data-accion="eliminar" data-id="${c.IdRemitente}">Eliminar</button>
        </td>
      </tr>`).join('');
  }

  function datosDelFormulario() {
    return {
      Cedula: form.cedula.value.trim(), Nombre: form.nombre.value.trim(), Apellido: form.apellido.value.trim(),
      Telefono: form.telefono.value.trim(), Correo: form.correo.value.trim() || null,
      Direccion: form.direccion.value.trim(), Activo: form.activo.checked
    };
  }

  form.addEventListener('submit', async (e) => {
    e.preventDefault();
    if (!form.reportValidity()) return;
    btnGuardar.disabled = true;
    try {
      if (editandoId === null) {
        await Api.post('/api/remitentes', datosDelFormulario());
        Ui.estado(estado, 'Cliente registrado.', 'ok');
      } else {
        await Api.put('/api/remitentes/' + editandoId, datosDelFormulario());
        Ui.estado(estado, 'Cliente actualizado.', 'ok');
      }
      salirDeEdicion(false);
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); }
    finally { btnGuardar.disabled = false; }
  });

  function entrarEnEdicion(c) {
    editandoId = c.IdRemitente;
    form.cedula.value = c.Cedula; form.nombre.value = c.Nombre; form.apellido.value = c.Apellido;
    form.telefono.value = c.Telefono; form.correo.value = c.Correo || ''; form.direccion.value = c.Direccion;
    form.activo.checked = c.Activo;
    document.getElementById('titulo-form').textContent = 'Editar cliente';
    btnGuardar.textContent = 'Guardar cambios';
    btnCancelar.hidden = false;
    Ui.estado(estado, '', 'info');
    form.cedula.focus();
    form.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function salirDeEdicion(limpiarMensaje = true) {
    editandoId = null;
    form.reset();
    document.getElementById('titulo-form').textContent = 'Registrar cliente';
    btnGuardar.textContent = 'Guardar cliente';
    btnCancelar.hidden = true;
    if (limpiarMensaje) Ui.estado(estado, '', 'info');
  }
  btnCancelar.addEventListener('click', () => salirDeEdicion());

  cuerpo.addEventListener('click', async (e) => {
    const boton = e.target.closest('button[data-accion]');
    if (!boton) return;
    const cliente = clientes.find(c => c.IdRemitente === Number(boton.dataset.id));
    if (!cliente) return;
    if (boton.dataset.accion === 'editar') { entrarEnEdicion(cliente); return; }

    if (!confirm('¿Eliminar a ' + cliente.Nombre + ' ' + cliente.Apellido + '?\nSi tiene envíos registrados, se desactivará en lugar de borrarse.')) return;
    try {
      const r = await Api.borrar('/api/remitentes/' + cliente.IdRemitente);
      Ui.estado(estado, (r && r.Mensaje) || 'Cliente eliminado.', 'ok');
      if (editandoId === cliente.IdRemitente) salirDeEdicion(false);
      await cargar();
    } catch (err) { Ui.estado(estado, err.message, 'error'); }
  });

  document.getElementById('form-busqueda').addEventListener('submit', (e) => { e.preventDefault(); cargar(); });
  cargar();
}
