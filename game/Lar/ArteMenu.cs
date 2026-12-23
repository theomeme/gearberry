using Godot;

namespace Gearberry;

static class ArteMenu
{
    internal static ImageTexture Vetor(int largura, int altura, string desenho)
    {
        using var imagem = new Image();
        imagem.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' width='{largura}' height='{altura}'>{desenho}</svg>");
        return ImageTexture.CreateFromImage(imagem);
    }

    public static ImageTexture Emblema() => Vetor(280, 79, """
        <path stroke="#deb36d" fill="none" d="M12 46h77m102 0h77"/>
        <g fill="#f5c880">
          <path d="M80 46l7-4 7 4-7 4zM186 46l7-4 7 4-7 4zM8 46l3-3 3 3-3 3zM266 46l3-3 3 3-3 3z"/>
          <path d="M110 25l6-6 6 4 7-3 1-7h18l1 7 7 3 6-4 7 8-4 6 3 7 7 1v10l-7 2-3 7 4 6-7 7-7-4-7 3-1 6h-12l-2-6-7-3-6 4-8-7 4-6-3-7-7-2V41l7-1 3-7z"/>
          <circle cx="140" cy="46" r="26" fill="#173633"/>
          <circle cx="140" cy="46" r="22" fill="none" stroke="#c98c48" stroke-width="2"/>
        </g>
        <path fill="#92bd72" stroke="#173633" stroke-width="3" d="M141 30Q112 30 109 5Q137 2 141 30M140 30Q141 2 167 2Q168 26 140 30"/>
        <path stroke="#e1ed9e" fill="none" stroke-width="2" d="M139 29l-19-16m22 15 15-18"/>
        <circle cx="140" cy="46" r="17" fill="#bb463c"/>
        <circle cx="139" cy="43" r="14" fill="#ee7552"/>
        <ellipse cx="133" cy="39" rx="4" ry="3" fill="#ffe3a5"/>
        """);

    public static ImageTexture Icone(string nome)
    {
        string caminho = nome switch
        {
            "Explorar fazenda" or "Jardim de verão" or "Passear pela casa" or "Jogar demo" => "M12 21v-8Q12 3 22 3Q22 13 12 13Q12 5 2 6Q2 15 12 15M6 21H18",
            "Outros modos" => "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z",
            "Comandos" => "M2 6h20v12H2zM6 10h.01M10 10h.01M14 10h.01M18 10h.01M8 14h8",
            "Continuar" => "M3 5v6h6M3 11a9 9 0 1 1 2 7M12 7v5l4 2",
            "Retomar" => "M6 3l14 9-14 9z",
            "Ajustes" => "M10 2h4l1 3 2 1 3-.5 2 4-2 2v2l2 2-2 4-3-1-2 1-1 3h-4l-1-3-2-1-3 1-2-4 2-2v-2l-2-2 2-4 3 .5 2-1zM15.5 12a3.5 3.5 0 1 1-7 0 3.5 3.5 0 1 1 7 0",
            "Salvar" => "M3 3h14l4 4v14H3zM7 3v6h9V3M7 21v-8h10v8",
            "Voltar ao menu" => "M2 11l10-9 10 9M5 9v12h5v-7h4v7h5V9",
            "Sair do jogo" => "M12 2v10M6 5a9 9 0 1 0 12 0",
            _ => "M10 5l-7 7 7 7M3 12h18"
        };
        return Vetor(24, 24, $"<path fill='none' stroke='white' stroke-width='2' stroke-linecap='round' stroke-linejoin='round' d='{caminho}'/>");
    }
}
