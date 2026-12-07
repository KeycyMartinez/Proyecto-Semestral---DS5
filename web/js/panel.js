if (Api.protegerPagina()) iniciar();

function iniciar() {
  const estado = document.getElementById('estado-panel');
  const dinero = (n) => 'B/. ' + Number(n || 0).toFixed(2);

  document.getElementById('nombre-usuario').textContent = Api.usuario().NombreCompleto;
  document.getElementById('btn-salir').addEventListener('click', () => {
    if (!confirm('¿Seguro que desea cerrar sesión?')) return;
    Api.cerrar();
    location.href = 'index.html';
  });

  async function cargar() {
    try {
      const [d, alertas] = await Promise.all([Api.get('/api/dashboard'), Api.get('/api/notificaciones')]);

      const cifras = [
        ['Envíos hoy', d.EnviosHoy], ['Pendientes', d.Pendientes], ['Entregados hoy', d.EntregadosHoy],
        ['Intentos fallidos', d.IntentosFallidos], ['Ingresos del mes', dinero(d.IngresosMes)],
        ['Efectivo por liquidar', dinero(d.EfectivoPorLiquidar)]
      ];
      document.getElementById('cifras').innerHTML = cifras.map(c => `<div><dt>${c[0]}</dt><dd>${c[1]}</dd></div>`).join('');

      const mayor = Math.max(1, ...d.PorEstado.map(e => e.Cantidad));
      document.getElementById('barras').innerHTML = d.PorEstado.length
        ? d.PorEstado.map(e => `
            <li>
              <span>${Ui.esc(e.Nombre)}</span>
              <span class="barra" aria-hidden="true"><span style="width:${(e.Cantidad / mayor) * 100}%"></span></span>
              <b>${e.Cantidad}</b>
            </li>`).join('')
        : '<li>Aún no hay envíos registrados.</li>';

      document.getElementById('alertas').innerHTML = alertas.length
        ? alertas.map(a => `
            <li data-nivel="${Ui.esc(a.Nivel)}">
              <strong>${Ui.esc(a.Titulo)}</strong><br>${Ui.esc(a.Mensaje)}
              ${a.Guia ? ` <span class="guia">${Ui.esc(a.Guia)}</span>` : ''}
            </li>`).join('')
        : '<li>No hay alertas por ahora.</li>';
    } catch (e) { Ui.estado(estado, e.message, 'error'); }
  }

  cargar();
}