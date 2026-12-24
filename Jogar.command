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
    if [[ ! "$versao" =~ ^V(0|[1-9][0-9]*)([.][1-9][0-9]*)?$ || ! -f "versoes/$versao.zip" ]]; then
        echo "Use ./Jogar.command --versao V3 ou outra versão disponível em versoes/."
        exit 1
    fi
    shift 2
    # O arquivo original fica intacto. Só a cópia local recebe a compilação.
    destino="$localtools/comparacao/$versao"
    mkdir -p "$destino"
    unzip -oq "versoes/$versao.zip" 'game/*' -d "$destino"
    # O painel é adicionado apenas à cópia de execução. O ZIP não muda.
    if [[ "$versao" == V0.12 && -f game/Desempenho.gd ]]; then
        cp game/Desempenho.gd "$destino/game/"
        printf '\n[autoload]\nDesempenho="*res://Desempenho.gd"\n' >> "$destino/game/project.godot"
    fi
    # Na V0.15 original, restaurar a casa no menu recaptura o mouse.
    if [[ "$versao" == V0.15 ]]; then
        sed -i '' '/^        casa\.Restaurar(inicial);$/d' "$destino/game/Lar/Menu.cs"
    fi
    cd "$destino/game"
else
    cd game
fi
dotnet build --nologo --verbosity quiet --disable-build-servers

cena_importada() {
    local -a cenas=(.godot/imported/"${1:t}"-*.scn(N))
    [[ -f "$1.import" ]] && (( ${#cenas} > 0 ))
}

# Uma execução de --import atualiza todos os modelos da versão escolhida.
modelos=(Modelos/**/*.glb(N))
registro=.godot/modelos.importados
importar=0
for modelo in "${modelos[@]}"; do
    if ! cena_importada "$modelo" || [[ ! -f "$registro" || "$modelo" -nt "$registro" || "$modelo.import" -nt "$registro" ]]; then
        importar=1
        break
    fi
done
for foto in Capas/*.png(N); do
    texturas=(.godot/imported/"${foto:t}"-*.ctex(N))
    if [[ ! -f "$foto.import" || ${#texturas} == 0 || "$foto" -nt "$registro" ]]; then
        importar=1
    fi
done
for som in Sons/*.wav(N); do
    amostras=(.godot/imported/"${som:t}"-*.sample(N))
    if [[ ! -f "$som.import" || ${#amostras} == 0 || "$som" -nt "$registro" ]]; then
        importar=1
        break
    fi
done
if (( importar )); then
    "$godot" --headless --path . --import
    for modelo in "${modelos[@]}"; do
        if ! cena_importada "$modelo"; then
            echo "O Godot não conseguiu importar $modelo." >&2
            exit 1
        fi
    done
    touch "$registro"
fi
exec "$godot" --path . "$@"
