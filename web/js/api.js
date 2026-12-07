const Api = {
  token() { return localStorage.getItem('ee_token'); },
  usuario() {
    try { return JSON.parse(localStorage.getItem('ee_usuario')); } catch (e) { return null; }
  },
  guardar(r) {
    localStorage.setItem('ee_token', r.Token);
    localStorage.setItem('ee_usuario', JSON.stringify({ NombreCompleto: r.NombreCompleto, Rol: r.Rol, Expira: r.Expira }));
  },
  cerrar() { localStorage.removeItem('ee_token'); localStorage.removeItem('ee_usuario'); },
  vigente() {
    const u = this.usuario();
    return !!this.token() && !!u && new Date(u.Expira) > new Date();
  },
  protegerPagina() {
    if (this.vigente()) return true;
    this.cerrar();
    location.href = 'login.html';
    return false;
  },
  async pedir(metodo, ruta, cuerpo) {
    const op = { method: metodo, headers: { 'X-Cliente': 'Web' } };
    if (cuerpo !== undefined) {
      op.headers['Content-Type'] = 'application/json';
      op.body = JSON.stringify(cuerpo);
    }
    const token = this.token();
    if (token) op.headers['Authorization'] = 'Bearer ' + token;

    let r;
    try { r = await fetch(API_URL + ruta, op); }
    catch (e) { throw new Error('No se pudo conectar con la API (' + API_URL + '). Verifique que esté en ejecución.'); }

    if (r.status === 401 && token) {
      this.cerrar();
      location.href = 'login.html?expirada=1';
      throw new Error('Su sesión expiró.');
    }
    let datos = null;
    const texto = await r.text();
    if (texto) {
      try {
        datos = JSON.parse(texto);
      } catch {
      }
    }
    if (!r.ok) throw new Error((datos && datos.Mensaje) || 'La API respondió con el error ' + r.status + '.');
    return datos;
  },
  get(ruta) { return this.pedir('GET', ruta); },
  post(ruta, cuerpo) { return this.pedir('POST', ruta, cuerpo); },
  put(ruta, cuerpo) { return this.pedir('PUT', ruta, cuerpo); },
  borrar(ruta) { return this.pedir('DELETE', ruta); }
};
