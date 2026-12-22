#!/bin/zsh
set -eu
cd "${0:A:h}"
modelo="${1:-Janela}"
if [[ "$modelo" != Janela && "$modelo" != Banco && "$modelo" != Cozinha && "$modelo" != Mochis ]]; then
    echo "Use ./Exportar.command Janela, Banco, Cozinha ou Mochis." >&2
    exit 1
fi
blender="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
if [[ ! -x "$blender" ]]; then
    echo "Defina BLENDER com o caminho do executável do Blender." >&2
    exit 1
fi
exec "$blender" --background --factory-startup "$PWD/$modelo.blend" --python-exit-code 1 --python "$PWD/exportar.py"
