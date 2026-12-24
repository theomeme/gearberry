"""Arquiva o código de um protótipo sem incluir o SDK, caches ou gravações."""
from pathlib import Path
import re
import sys
from zipfile import ZipFile, ZIP_DEFLATED

raiz = Path(__file__).resolve().parents[1]
if len(sys.argv) != 2 or not re.fullmatch(r"V(0|[1-9][0-9]*)([.][1-9][0-9]*)?", sys.argv[1]):
    sys.exit("Use python3 versoes/salvar.py V0.2")
arquivo = raiz / "versoes" / (sys.argv[1] + ".zip")
if arquivo.exists():
    sys.exit(f"{arquivo.name} já existe. A cópia anterior foi preservada.")
with ZipFile(arquivo, "x", ZIP_DEFLATED) as pacote:
    for pasta in ("game", "testes"):
        for item in sorted((raiz / pasta).rglob("*")):
            caminho = item.relative_to(raiz)
            if item.is_file() and not {".godot", "bin", "obj", ".DS_Store"}.intersection(caminho.parts):
                pacote.write(item, caminho)
    # Fontes dos modelos e dos sons, sem o que elas geram.
    for pasta, tipos in (("modelagem", {".py", ".command", ".blend"}), ("sons", {".cs", ".csproj", ".txt", ".command", ".md", ".html"})):
        for item in sorted((raiz / pasta).glob("*")):
            if item.is_file() and item.suffix in tipos:
                pacote.write(item, item.relative_to(raiz))
    for nome in ("Jogar.command", "README.md", "docs/visao-do-jogo.md", "docs/devlogs/devlog-01.md"):
        pacote.write(raiz / nome, nome)
with ZipFile(arquivo) as pacote:
    assert pacote.testzip() is None and "game/project.godot" in pacote.namelist()
print(arquivo)
