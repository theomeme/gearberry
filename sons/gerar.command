#!/bin/zsh
# Gera os sons do jogo a partir do código desta pasta.
#   ./gerar.command                 grava todos em game/Sons e mostra a medida de cada um
#   ./gerar.command ver sino lote   desenha a onda e o espectro dos que começam assim em .tools/sons
set -eu
cd "${0:A:h}"
localtools="${PWD:h}/.tools"
if [[ -x "$localtools/dotnet/dotnet" ]]; then
    export DOTNET_ROOT="$localtools/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
    export DOTNET_CLI_HOME="$localtools/home"
    export NUGET_PACKAGES="$localtools/home/packages"
    export DOTNET_CLI_TELEMETRY_OPTOUT=1
fi
dotnet build -c Release --nologo --verbosity quiet --disable-build-servers
pasta=../game/Sons
[[ "${1:-}" == ver ]] && pasta="$localtools/sons"
exec dotnet bin/Release/net10.0/Sons.dll "$pasta" "$@"
