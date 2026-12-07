const form = document.getElementById('form-rastreo');
const guia = document.getElementById('guia');
const estado = document.getElementById('estado-rastreo');
const resultado = document.getElementById('resultado');

const fecha = (f) => f ? new Date(f).toLocaleString('es-PA', { dateStyle: 'medium', timeStyle: 'short' }) : '—';
const clase = (e) => e === 'Entregado' ? '' : (e === 'Cancelado' ? 'cancelado' : 'proceso');

if (Api.vigente()) {
  document.querySelectorAll('[data-privado]').forEach(e => { e.hidden = false; });
  document.querySelectorAll('[data-publico]').forEach(e => { e.hidden = true; });
  document.getElementById('nombre-usuario').textContent = Api.usuario().NombreCompleto;
  document.getElementById('enlace-sesion').hidden = true;
  const salir = document.getElementById('btn-salir');
  salir.hidden = false;
  salir.addEventListener('click', () => {
    if (!confirm('¿Seguro que desea cerrar sesión?')) return;
    Api.cerrar();
    location.href = 'index.html';
  });
}

async function rastrear(numero) {
  resultado.innerHTML = '';
  Ui.estado(estado, 'Buscando…', 'info');
  try {
    const r = await Api.get('/api/rastreo/' + encodeURIComponent(numero));
    Ui.estado(estado, '', 'info');
    mostrar(r);
  } catch (e) {
    Ui.estado(estado, e.message, 'error');
  }
}

function mostrar(r) {
  resultado.innerHTML = `
    <section class="panel" aria-labelledby="t-resultado">
      <h2 id="t-resultado"><span class="guia">${Ui.esc(r.Guia)}</span> <span class="chip ${clase(r.EstadoActual)}">${Ui.esc(r.EstadoActual)}</span></h2>
      <dl class="datos">
        <dt>Origen</dt><dd>${Ui.esc(r.SucursalOrigen)}</dd>
        <dt>Destino</dt><dd>${Ui.esc(r.Destino)}</dd>
        <dt>Servicio</dt><dd>${Ui.esc(r.Servicio)}</dd>
        <dt>Paquetes</dt><dd>${r.NumPaquetes}</dd>
        <dt>Registrado</dt><dd>${fecha(r.FechaRegistro)}</dd>
        <dt>Entrega estimada</dt><dd>${fecha(r.FechaEstimada)}</dd>
        ${r.FechaEntrega ? `<dt>Entregado</dt><dd>${fecha(r.FechaEntrega)}</dd>` : ''}
      </dl>
      <h3>Historial</h3>
      <ol class="historial">${r.Historial.map(m => `
        <li><strong>${Ui.esc(m.Estado)}</strong> en ${Ui.esc(m.Lugar)}<br><small>${fecha(m.FechaHora)}</small></li>`).join('')}</ol>
    </section>`;
}

form.addEventListener('submit', (e) => {
  e.preventDefault();
  const numero = guia.value.trim();
  if (numero) rastrear(numero);
});

const desdeUrl = new URLSearchParams(location.search).get('guia');
if (desdeUrl) { guia.value = desdeUrl; rastrear(desdeUrl); }