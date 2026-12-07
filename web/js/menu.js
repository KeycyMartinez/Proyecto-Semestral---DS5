(function () {
  const nav = document.querySelector('.encabezado nav');
  const lista = nav && nav.querySelector('ul');
  if (!lista) return;
  const fila = nav.closest('.fila');
  const sesion = fila && fila.querySelector('.sesion');

  const boton = document.createElement('button');
  boton.type = 'button';
  boton.className = 'hamburguesa';
  boton.setAttribute('aria-controls', 'menu-principal');
  boton.setAttribute('aria-expanded', 'false');
  boton.setAttribute('aria-label', 'Abrir menú');
  boton.innerHTML = '<span></span><span></span><span></span>';
  lista.id = 'menu-principal';
  nav.insertBefore(boton, lista);

  const breakpointMovil = window.matchMedia('(max-width: 859px)');
  let elementoSesion = null;

  function ajustarUbicacionSesion() {
    if (!sesion || !fila) return;

    if (breakpointMovil.matches) {
      if (!elementoSesion) {
        elementoSesion = document.createElement('li');
        elementoSesion.className = 'sesion-menu';
      }
      elementoSesion.append(sesion);
      lista.append(elementoSesion);
    } else if (elementoSesion) {
      fila.insertBefore(sesion, nav.nextSibling);
      elementoSesion.remove();
      elementoSesion = null;
    }
  }

  function cambiar(abrir) {
    nav.classList.toggle('abierto', abrir);
    boton.setAttribute('aria-expanded', String(abrir));
    boton.setAttribute('aria-label', abrir ? 'Cerrar menú' : 'Abrir menú');
  }
  ajustarUbicacionSesion();
  breakpointMovil.addEventListener('change', ajustarUbicacionSesion);
  boton.addEventListener('click', () => cambiar(!nav.classList.contains('abierto')));
  lista.addEventListener('click', (e) => { if (e.target.closest('a')) cambiar(false); });
  document.addEventListener('keydown', (e) => { if (e.key === 'Escape') cambiar(false); });
})();