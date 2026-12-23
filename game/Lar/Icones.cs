using Godot;
using System.Collections.Generic;

namespace Gearberry;

// Desenhos próprios em SVG, em uma malha de 24 pontos. O dobro do tamanho mantém o traço nítido.
static class Icones
{
    static readonly Dictionary<string, ImageTexture> prontos = new();
    const string Traco = "fill='none' stroke='#fff2d5' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'";

    static string Desenho(string nome) => nome switch
    {
        "creditos" => "<circle cx='12' cy='12' r='9' fill='#ffc65c' stroke='#a8661f' stroke-width='1.6'/><circle cx='12' cy='12' r='5.6' fill='none' stroke='#c98230' stroke-width='1.4'/><path d='M12 9v6' stroke='#a8661f' stroke-width='2' stroke-linecap='round'/>",
        "sol" => "<circle cx='12' cy='12' r='5' fill='#ffd257'/><path stroke='#ffd257' stroke-width='2.2' stroke-linecap='round' d='M12 2v2.4M12 19.6V22M2 12h2.4M19.6 12H22M4.9 4.9l1.7 1.7M17.4 17.4l1.7 1.7M4.9 19.1l1.7-1.7M17.4 6.6l1.7-1.7'/>",
        "chuva" => "<path fill='#d5e3ea' d='M7 15a4.2 4.2 0 0 1-.3-8.4 5.6 5.6 0 0 1 10.6 1A3.8 3.8 0 0 1 17 15z'/><path stroke='#6cc6f2' stroke-width='2' stroke-linecap='round' d='M8 18l-1 3M12.5 18l-1 3M17 18l-1 3'/>",
        "agua" => "<path fill='#68cbf5' d='M12 2.5c4 5 6.5 8.2 6.5 11.6a6.5 6.5 0 0 1-13 0C5.500 10.700 8 7.500 12 2.500z'/><path d='M9 14.500a3.200 3.200 0 0 0 2.600 3' stroke='#dff6ff' stroke-width='1.6' fill='none' stroke-linecap='round'/>",
        "racao" => "<g fill='#ffcf7a'><circle cx='8.500' cy='9' r='2.300'/><circle cx='12.500' cy='7.400' r='2.300'/><circle cx='16' cy='9.200' r='2.300'/></g><path fill='#f07f52' d='M2.500 10.500h19c0 5-3 9-6.500 9H9c-3.500 0-6.500-4-6.500-9z'/>",
        "brinquedo" => "<circle cx='12' cy='12' r='8.700' fill='#c795ec'/><path fill='none' stroke='#8a56b5' stroke-width='1.6' stroke-linecap='round' d='M5 8c5-1 10 3 11.500 10M4 13c4-1 8 1 9.500 7M9 4.200c5 1 9 5 10.500 9.500'/>",
        "celeiro" => "<path fill='#b5784a' d='M4 12h16v8H4z'/><path stroke='#7d4a2a' stroke-width='1.4' d='M4 16h16M9 12v8M15 12v8'/><path fill='#8fd061' d='M12 11C6 11 5 6 5 4c5 0 7 2 7 7zM12 11c0-5 2-7 7-7 0 2-1 7-7 7z'/>",
        "madeira" => "<path fill='#a5643a' d='M7 6h12c1.300 0 2.300 2.700 2.300 6s-1 6-2.300 6H7z'/><path stroke='#7f4829' stroke-width='1.300' stroke-linecap='round' d='M12 9h6M13 13h5'/><ellipse cx='7' cy='12' rx='3.800' ry='6' fill='#eac08a'/><ellipse cx='7' cy='12' rx='1.800' ry='3' fill='none' stroke='#b57a45' stroke-width='1.300'/>",
        "pedra" => "<path fill='#93a6b2' d='M3.500 17L6 9l6-4.500L19 9l2 8-5 3.500H8z'/><path fill='#cbd8de' d='M6 9l6-4.500L19 9l-7 3.500z'/><path fill='#7b8f9c' d='M12 12.500L19 9l2 8-5 3.500z'/>",
        "tabua" => "<path fill='#b87a40' d='M3 14l5 3v3l-5-3zM3 7l5 3v3L3 10z'/><path fill='#e6ad6c' d='M3 14l13-4 5 3-13 4zM3 7l13-4 5 3-13 4z'/><path fill='#d0934f' d='M8 17l13-4v3L8 20zM8 10l13-4v3L8 13z'/>",
        "minerio" => "<path fill='#6b7986' d='M3.500 17L6 9l6-4.500L19 9l2 8-5 3.500H8z'/><path fill='#93a1ac' d='M6 9l6-4.500L19 9l-7 3z'/><path fill='#f59a55' d='M7.500 13.500l2.800-1.200 1.200 2.700-2.700 1.200zM14 11.800l2.600-1 .8 2.500-2.500.9zM13 16.700l2.300-.7.700 2-2.300.7z'/>",
        "areia" => "<path fill='#f3d592' d='M2 19.500C5 18.500 7 9 12 9s7 9.500 10 10.500z'/><path fill='#dcb66d' d='M12 9c5 0 7 9.500 10 10.500h-8.500C15.500 16 14 11 12 9z'/><path stroke='#fff3cf' stroke-width='1.600' stroke-linecap='round' d='M9.500 14.500h.01M12 12h.01M7.500 17.500h.01M11.500 17h.01'/>",
        "ferro" => "<path fill='#8b9dab' d='M4 11.500h16l2 7H2z'/><path fill='#bccad4' d='M6.500 7.500h11l2.500 4H4z'/><path stroke='#edf3f6' stroke-width='1.400' stroke-linecap='round' d='M8 9.500h6'/>",
        "vidro" => "<path fill='#8fdde2' fill-opacity='.8' stroke='#e6fcfb' stroke-width='1.500' stroke-linejoin='round' d='M5 3.500h14v17H5z'/><path stroke='#ffffff' stroke-width='1.800' stroke-linecap='round' d='M8.500 11l4.500-4.500M8.500 16.500l7-7'/>",
        "componente" => "<path fill='#f3bb52' d='M10 2h4l1 3 2 1 3-.5 2 4-2 2v2l2 2-2 4-3-1-2 1-1 3h-4l-1-3-2-1-3 1-2-4 2-2v-2l-2-2 2-4 3 .5 2-1z'/><circle cx='12' cy='12' r='3.600' fill='#6d4720'/>",
        "inspiracao" => "<path fill='#f7a8cf' d='M12 2a7 7 0 0 1 4 12.700V17H8v-2.300A7 7 0 0 1 12 2z'/><path fill='none' stroke='#b04f86' stroke-width='1.500' stroke-linecap='round' stroke-linejoin='round' d='M9.700 9.500l2.300 2 2.300-2M12 11.500V17'/><path stroke='#fff2d5' stroke-width='1.900' stroke-linecap='round' d='M9 19.500h6M10.800 22h2.400'/>",
        "coracao" => "<path fill='#ff7d9c' stroke='#fff2d5' stroke-width='1.600' stroke-linejoin='round' d='M12 20.500C5.500 15.800 2.500 12.500 2.500 8.800a4.800 4.800 0 0 1 9.500-1.300 4.800 4.800 0 0 1 9.500 1.300c0 3.700-3 7-9.500 11.700z'/>",
        "mochila" => $"<path {Traco} d='M6 10a6 6 0 0 1 12 0v10H6zM9.500 4.500V3h5v1.500M9 20v-6h6v6M9 10h6'/>",
        "pesquisa" => $"<path {Traco} d='M9 17v-2.300a6.500 6.500 0 1 1 6 0V17zM10 21h4M9.700 9.500l2.300 2 2.300-2M12 11.500V17'/>",
        "logistica" => $"<path {Traco} d='M2.500 12H8l5-6h7.500M8 12l5 6h7.500M17.500 3l3 3-3 3M17.500 15l3 3-3 3'/>",
        "comandos" => $"<path {Traco} d='M2.500 6h19v12h-19zM6.500 10h.01M10.200 10h.01M13.900 10h.01M17.500 10h.01M8 14h8'/>",
        "grade" => $"<path {Traco} d='M4 4h16v16H4zM4 9.300h16M4 14.700h16M9.300 4v16M14.700 4v16'/>",
        "obras" => $"<path {Traco} d='M3 20h18M5 20V10l7-5 7 5v10M9.500 20v-6h5v6'/>",
        "tubos" => $"<path {Traco} d='M3 8h9a4 4 0 0 1 4 4v8M3 4v8M12 20h8'/>",
        "coleta" => $"<path {Traco} d='M3 17h18M6 17v3M18 17v3M8 7h7v7H8z'/><path fill='#fff2d5' d='M20 10l-3-2v4z'/>",
        "mina" => $"<path {Traco} d='M5 20L15 8M8 4c5 0 10 3 12 9M8 4l12 9'/>",
        "ligar" => $"<path {Traco} d='M9 15l6-6M10 6l2-2a4.200 4.200 0 0 1 6 6l-2 2M14 18l-2 2a4.200 4.200 0 0 1-6-6l2-2'/>",
        "curva" => $"<path {Traco} d='M5 20V10a4 4 0 0 1 4-4h10M15 2l4 4-4 4'/>",
        "desfazer" => $"<path {Traco} d='M9 6L4 11l5 5M4 11h10a5.500 5.500 0 0 1 0 11h-3'/>",
        "remover" => $"<path {Traco} d='M4 6h16M9 6V3h6v3M6 6l1 15h10l1-15M10 10v7M14 10v7'/>",
        "destino" => $"<path {Traco} d='M4 11V4h7l9 9-7 7zM8 8h.01'/>",
        "separador" => $"<path {Traco} d='M3 4h18l-7 9v7l-4-2v-5z'/>",
        "elevada" => $"<path {Traco} d='M2 18l5-9h10l5 9M7 9v9M17 9v9M12 9v9'/>",
        _ => $"<path {Traco} d='M4 9V4h5M15 4h5v5M20 15v5h-5M9 20H4v-5'/>"
    };

    public static string De(Insumo tipo) => tipo.ToString().ToLowerInvariant();

    public static ImageTexture Figura(string nome)
    {
        if (!prontos.TryGetValue(nome, out var figura))
            prontos[nome] = figura = ArteMenu.Vetor(72, 72, $"<g transform='scale(3)'>{Desenho(nome)}</g>");
        return figura;
    }
}
