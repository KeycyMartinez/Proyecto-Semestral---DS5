const Ui = {
  esc(t) {
    return String(t ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  },
  estado(el, mensaje, tipo) {
    el.textContent = mensaje || '';
    el.dataset.tipo = tipo || 'info';
  }
};
