const form = document.getElementById('form-login');
const estado = document.getElementById('estado-login');
const errorUsuario = document.getElementById('error-usuario');
const errorContrasena = document.getElementById('error-contrasena');

if (Api.vigente()) location.href = 'panel.html';
if (new URLSearchParams(location.search).has('expirada')) {
  Ui.estado(estado, 'Su sesión expiró. Ingrese de nuevo.', 'aviso');
}

const tocoCampo = {
  usuario: false,
  contrasena: false
};

function validarCampo(campo, errorEl, valor) {
  const vacio = !valor;
  errorEl.textContent = vacio ? 'Este campo es obligatorio.' : '';
  campo.classList.toggle('input-error', vacio);
  return !vacio;
}

form.usuario.addEventListener('input', () => {
  const val = form.usuario.value.trim();
  if (val) tocoCampo.usuario = true;
  if (tocoCampo.usuario) {
    validarCampo(form.usuario, errorUsuario, val);
  }
});

form.contrasena.addEventListener('input', () => {
  const val = form.contrasena.value;
  if (val) tocoCampo.contrasena = true;
  if (tocoCampo.contrasena) {
    validarCampo(form.contrasena, errorContrasena, val);
  }
});

form.addEventListener('submit', async (e) => {
  e.preventDefault();

  const usuario = form.usuario.value.trim();
  const contrasena = form.contrasena.value;

  tocoCampo.usuario = true;
  tocoCampo.contrasena = true;

  const usuarioOk = validarCampo(form.usuario, errorUsuario, usuario);
  const contrasenaOk = validarCampo(form.contrasena, errorContrasena, contrasena);

  if (!usuarioOk || !contrasenaOk) {
    (!usuarioOk ? form.usuario : form.contrasena).focus();
    return;
  }

  const boton = form.querySelector('button');
  boton.disabled = true;
  Ui.estado(estado, 'Verificando…', 'info');
  try {
    const r = await Api.post('/api/auth/login', { NombreUsuario: usuario, Contrasena: contrasena });
    Api.guardar(r);
    location.href = 'panel.html';
  } catch (err) {
    Ui.estado(estado, err.message, 'error');
    form.contrasena.value = '';
    form.contrasena.focus();
  } finally {
    boton.disabled = false;
  }
});
