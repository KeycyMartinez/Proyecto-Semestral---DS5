#!/bin/bash
# Inicia la API de Envíos Express. Se puede ejecutar con doble clic o desde una terminal.
RUTA="$(readlink -f "$0")"
cd "$(dirname "$RUTA")/api" || exit 1

# Si se abrió con doble clic (sin terminal), se vuelve a abrir dentro de una.
if [ ! -t 0 ]; then
  for t in gnome-terminal x-terminal-emulator xfce4-terminal konsole xterm; do
    if command -v "$t" >/dev/null 2>&1; then
      if [ "$t" = "gnome-terminal" ]; then exec gnome-terminal -- bash "$RUTA"; fi
      exec "$t" -e bash "$RUTA"
    fi
  done
fi

dotnet run
echo
read -r -p "La API se detuvo. Presione Enter para cerrar..." _