# Comparar protótipos

Na raiz do projeto, execute `./Jogar.command --versao V8` para abrir a cópia arquivada da V8 com o Godot e o SDK locais. Troque V8 pelo número desejado. O atalho extrai o código em `.tools/comparacao/` e compila ali. Edite o projeto ativo em `game/`.

| Arquivo | Experimento | Origem |
| --- | --- | --- |
| [V1](V1.zip) | Esteira com três coberturas | Modo preservado na V3, configurado para iniciar pela esteira |
| [V2](V2.zip) | Tubo fixo de vidro | Modo preservado na V3, configurado para iniciar pelo tubo |
| [V3](V3.zip) | Montagem vista de cima | Código guardado antes das mudanças da V4 |
| [V4](V4.zip) | Montagem em primeira pessoa e três alturas | Código e testes da V4 |
| [V5](V5.zip) | Posicionar o depósito e o alimentador, girar a saída e ligar os tubos em primeira pessoa | Código e testes da V5 |
| [V6](V6.zip) | Montagem em terceira pessoa na grade, esteiras, tubos e processamento de maçãs | Código e testes da V6 |
| [V7](V7.zip) | Fazenda livre, ramais, proporções de produção e passeio entre os pets | Código e testes da V7 |
| [V8](V8.zip) | Casa com varanda, três árvores nativas e abastecimento automático de comida e água | Código e testes da V8 |

Não havia cópias do código original da V1 e da V2 no controle de versão. Para comparar os enquadramentos iniciais, consulte as capturas da [V1](../docs/varanda-jogavel.png) e da [V2](../docs/varanda-tubo.png).

Cada ZIP inclui o projeto Godot e os testes. As ferramentas de desenvolvimento, caches, referências visuais e montagens pessoais ficam de fora. Para registrar um novo marco, use `python3 versoes/salvar.py V9` na raiz, com o número correspondente. O script recusa sobrescrever uma cópia existente.
