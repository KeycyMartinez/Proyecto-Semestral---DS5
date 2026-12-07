const listaSucursales = document.getElementById('lista-sucursales');
const estadoSucursales = document.getElementById('estado-sucursales');

function corregirTildes(texto) {
  if (!texto) return texto;
  return String(texto)
    .replace(/\bPanama\b/g, 'Panamá')
    .replace(/Arraijan/g, 'Arraiján')
    .replace(/Colon/g, 'Colón')
    .replace(/Chiriqui/g, 'Chiriquí')
    .replace(/Diaz/g, 'Díaz')
    .replace(/Cedeno/g, 'Cedeño')
    .replace(/Obaldia/g, 'Obaldía')
    .replace(/Via /g, 'Vía ')
    .replace(/Americas/g, 'Américas')
    .replace(/Bario/g, 'Barrio')
    .replace(/Hector/g, 'Héctor')
    .replace(/Duran/g, 'Durán')
    .replace(/Pinzon/g, 'Pinzón')
    .replace(/Oceano/g, 'Océano')
    .replace(/Cocle/g, 'Coclé')
    .replace(/Penonome/g, 'Penonomé');
}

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

      nombre.textContent = corregirTildes(sucursal.Nombre);
      detalle.textContent = [
        corregirTildes(sucursal.Direccion),
        corregirTildes(sucursal.Provincia)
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
