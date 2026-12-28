using Godot;

namespace Gearberry;

// Todas as teclas do jogo em um quadro só, usado na fazenda e no menu.
sealed partial class Comandos : Panel
{
    static readonly (string Titulo, (string Tecla, string Uso)[] Linhas)[][] colunas =
    [
        [
            ("A pé", [("WASD", "Andar"), ("Shift", "Correr"), ("Mouse", "Olhar"), ("E", "Usar o que está na mira"), ("Q", "Trocar destino ou receita"),
                ("Del", "Desmontar construção"), ("C", "Abaixar ou mergulhar"), ("F", "Jogar a bolinha"), ("Tab", "Esconder a interface")]),
            ("Telas", [("I", "Inventário"), ("U", "Pesquisa"), ("G", "Logística"), ("O", "Encomendas da feira"), ("Espaço", "Pausar o tempo"), ("R", "Acelerar o tempo"), ("Esc", "Fechar ou abrir o menu")])
        ],
        [
            ("Lugares", [("1", "Entrada"), ("2", "Moinho"), ("3", "Celeiro"), ("4", "Lago"), ("5", "Pátio da grade"), ("6", "Sala dos Mochis"), ("7", "Casa"),
                ("8", "Varanda"), ("9", "Poço"), ("0", "Estufa principal"), ("H", "Bancada"), ("M", "Extração, mina e galpões"), ("J", "Última estufa"),
                ("K", "Distribuidor"), ("T", "Torre do moinho")])
        ],
        [
            ("Construir, vista de cima", [("B", "Grade"), ("N", "Obras"), ("P", "Tubos de água"), ("V", "Esteiras da coleta"), ("L", "Esteiras da indústria"),
                ("WASD", "Mover a câmera"), ("Roda", "Aproximar e afastar"), ("Meio", "Arrastar o terreno"), ("E", "Girar a câmera"), ("F", "Centralizar"),
                ("Q", "Trocar a página de obras"), ("1–8", "Escolher a peça"), ("R", "Girar a peça ou a curva"), ("Z", "Desfazer tubo ou esteira"),
                ("O", "Loja de enfeites"), ("Del", "Desmontar ou remover"), ("Esc", "Voltar")])
        ]
    ];

    public static readonly Vector2 Tamanho = new(716, 610);

    public Comandos(Font fonte, Font serifada)
    {
        Name = "Comandos";
        Size = CustomMinimumSize = Tamanho;
        var fundo = DemoSolar.Caixa("102e2bf7", "87ab928c", 15);
        fundo.ShadowColor = new("0c282746");
        fundo.ShadowSize = 5;
        AddThemeStyleboxOverride("panel", fundo);
        Escrever(this, "Comandos", 24, 10, 300, 40, 26, "fff1ce", serifada);
        for (int c = 0; c < colunas.Length; c++)
        {
            float x = 24 + c * 232, y = 60;
            foreach (var (titulo, linhas) in colunas[c])
            {
                Escrever(this, titulo, x, y, 220, 26, 16, "ffd38a", fonte);
                y += 31;
                foreach (var (tecla, uso) in linhas)
                {
                    float largura = Mathf.Max(28, fonte.GetStringSize(tecla, fontSize: 13).X + 14);
                    var capa = new Panel { Position = new(x, y), Size = new(largura, 24), MouseFilter = MouseFilterEnum.Ignore };
                    capa.AddThemeStyleboxOverride("panel", DemoSolar.Caixa("315b50", "789f87", 6));
                    AddChild(capa);
                    Escrever(capa, tecla, 0, 0, largura, 24, 13, "ffd38a", fonte, HorizontalAlignment.Center);
                    // As descrições ficam alinhadas, exceto ao lado das teclas largas.
                    float texto = Mathf.Max(38, largura + 8);
                    Escrever(this, uso, x + texto, y, 224 - texto, 24, 14, "fff2d5", fonte);
                    y += 28;
                }
                y += 14;
            }
        }
    }

    static void Escrever(Control pai, string texto, float x, float y, float largura, float altura, int tamanho, string cor, Font fonte,
        HorizontalAlignment alinhamento = HorizontalAlignment.Left)
    {
        var linha = new Label
        {
            Text = texto, Position = new(x, y), Size = new(largura, altura), VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = alinhamento, MouseFilter = MouseFilterEnum.Ignore
        };
        linha.AddThemeFontOverride("font", fonte);
        linha.AddThemeFontSizeOverride("font_size", tamanho);
        linha.AddThemeColorOverride("font_color", new Color(cor));
        pai.AddChild(linha);
    }
}
