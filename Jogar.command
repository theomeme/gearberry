#!/bin/zsh
set -eu
cd "${0:A:h}"
localtools="$PWD/.tools"
if [[ -x "$localtools/dotnet/dotnet" ]]; then
    export DOTNET_ROOT="$localtools/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
    export DOTNET_CLI_HOME="$localtools/home"
    export NUGET_PACKAGES="$localtools/home/packages"
    export DOTNET_CLI_TELEMETRY_OPTOUT=1
fi
godot="$localtools/Godot_mono.app/Contents/MacOS/Godot"
if [[ ! -x "$godot" ]]; then
    godot="/Applications/Godot_mono.app/Contents/MacOS/Godot"
fi
if [[ ! -x "$godot" ]] || ! command -v dotnet >/dev/null; then
    echo "Confira as instruções de instalação no README.md."
    exit 1
fi
if [[ "${1:-}" == "--versao" ]]; then
    versao="${2:-}"
    if [[ ! "$versao" =~ ^V[1-9][0-9]*$ || ! -f "versoes/$versao.zip" ]]; then
        echo "Use ./Jogar.command --versao V3 ou outra versão disponível em versoes/."
        exit 1
    fi
    shift 2
    # O arquivo original fica intacto. Só a cópia local recebe a compilação.
    destino="$localtools/comparacao/$versao"
    mkdir -p "$destino"
    unzip -oq "versoes/$versao.zip" 'game/*' -d "$destino"
    cd "$destino/game"
else
    cd game
fi
dotnet build --nologo --verbosity quiet --disable-build-servers
exec "$godot" --path . "$@"
