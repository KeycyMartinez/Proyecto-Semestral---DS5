const listaSucursales = document.getElementById('lista-sucursales');
const estadoSucursales = document.getElementById('estado-sucursales');

async function cargarSucursales() {
  try {
    const respuesta = await fetch(`${API_URL}/api/sucursales/publicas`);
    if (!respuesta.ok) {
      throw new Error(`La API respondió con el error ${respuesta.status}.`);
    }

    const sucursales = await respuesta.json();
    if (!Array.isArray(sucursales)) {
      throw new Error('La API devolvió un formato de sucursales inválido.');
    }

    listaSucursales.replaceChildren();
    for (const sucursal of sucursales) {
      const elemento = document.createElement('li');
      const nombre = document.createElement('strong');
      const detalle = document.createElement('span');

      nombre.textContent = sucursal.Nombre;
      detalle.textContent = [
        sucursal.Direccion,
        sucursal.Provincia
      ].filter(Boolean).join(' · ');
      if (sucursal.Telefono) {
        detalle.append(document.createTextNode(' · '));
        const telefono = document.createElement('a');
        telefono.textContent = sucursal.Telefono;
        const numero = String(sucursal.Telefono).replace(/\D/g, '');
        if (numero) {
          telefono.href = `tel:${numero}`;
        } else {
          telefono.removeAttribute('href');
        }
        detalle.append(telefono);
      }

      elemento.append(nombre, detalle);
      listaSucursales.append(elemento);
    }

    estadoSucursales.textContent = sucursales.length
      ? ''
      : 'No hay sucursales activas disponibles en este momento.';
  } catch (error) {
    listaSucursales.replaceChildren();
    const detalle = error instanceof TypeError
      ? 'No se pudo conectar con la API. Verifica que esté activa y que CORS permita el origen de esta página.'
      : error.message;
    estadoSucursales.textContent = `No se pudieron cargar las sucursales. ${detalle}`;
    console.error('Error al cargar las sucursales públicas.', error);
  }
}

cargarSucursales();
