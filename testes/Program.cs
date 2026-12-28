using System.Linq;
using System;
using System.Collections.Generic;
using System.Text.Json;
using Gearberry;

static void Verificar(bool condicao, string mensagem)
{
    if (!condicao) throw new InvalidOperationException(mensagem);
}

foreach (int fps in new[] { 15, 30, 60, 120, 144 })
{
    float dt = 1f / fps;
    var ciclo = new Lanche();
    float inicio = ciclo.FrutaX;
    ciclo.Avancar(dt);
    Verificar(ciclo.FrutaX == inicio, "A fruta andou com o motor desligado.");
    ciclo.AlternarMotor();
    int entregas = 0;
    bool esperou = false;
    int frames = 0;
    for (; frames < 30 * fps; frames++)
    {
        bool cheia = ciclo.TigelaCheia;
        bool bloqueado = ciclo.Bloqueado;
        float curso = ciclo.Deslocamento;
        ciclo.Avancar(dt);
        if (frames == fps - 1)
            Verificar(Math.Abs(ciclo.FrutaX - inicio - 1.12f) < .001f, "Velocidade incorreta.");
        if (!cheia && ciclo.TigelaCheia) entregas++;
        if (bloqueado)
        {
            esperou = true;
            Verificar(ciclo.Deslocamento == curso, "Esteira andou enquanto a tigela estava cheia e a saída ocupada.");
        }
        Verificar(entregas - ciclo.Comeu == (ciclo.TigelaCheia ? 1 : 0), "Perda ou duplicação de maçã.");
        if (ciclo.Terminou) break;
    }
    Verificar(esperou && ciclo.Terminou && entregas == 3 && !ciclo.Ligado, "Ciclo automático incompleto.");
    ciclo.AlternarMotor();
    Verificar(!ciclo.Ligado, "O motor religou depois do fim.");
    Console.WriteLine($"{fps} FPS · 3 maçãs em {(frames+1)*dt:F2}s · fila e retomada OK");
}

var manual = new Lanche();
manual.AlternarMotor();
manual.Avancar(.3f);
manual.AlternarMotor();
float pausada = manual.FrutaX;
manual.Avancar(.3f);
Verificar(manual.FrutaX == pausada, "A fruta não parou.");
manual.Chamar();
manual.AlternarMotor();
for (int i = 0; i < 120 && manual.Queda == 0; i++) manual.Avancar(1f / 60);
Verificar(manual.Queda > 0, "Portinhola não abriu.");
manual.AlternarMotor();
for (int i = 0; i < 120; i++) manual.Avancar(1f / 60);
Verificar(manual.Comeu == 1 && manual.FrutaX == Lanche.Entrada, "Desligar o motor afetou a queda.");
Console.WriteLine("Pausa, chamada e desligamento durante a entrega OK");

var obra = new Montagem();
Verificar(!obra.Conectada && !obra.Desfazer(), "O depósito deve ser o início fixo.");
Verificar(!obra.Adicionar(Montagem.Destino), "Aceitou pular até a tigela.");
Verificar(!obra.Adicionar(new(1, 1)), "Aceitou diagonal.");
Verificar(!obra.Adicionar(new(-1, 0)), "Saiu da varanda.");
Verificar(obra.Adicionar(new(1, 0)), "Recusou o primeiro tubo.");
Verificar(!obra.Adicionar(Montagem.Origem), "Aceitou voltar por cima de um trecho.");
Verificar(obra.Adicionar(new(1, 1)) && obra.Adicionar(new(2, 1)), "Recusou uma curva.");
Verificar(obra.Desfazer() && obra.Refazer() && obra.Trechos == 3, "Erro ao refazer a curva.");
obra.Adicionar(new(3, 1));
obra.Adicionar(new(3, 0));
Verificar(!new Encaixe(4, -1).Disponivel, "Invadiu o espaço do Pingo.");
Verificar(obra.Adicionar(Montagem.Destino) && obra.Conectada, "Não chegou à tigela.");
Verificar(!obra.Adicionar(new(4, 1)), "Continuou depois da tigela.");
var copia = obra.Copiar();
obra.Limpar();
Verificar(copia.Conectada && !obra.Conectada && obra.Trechos == 0, "Editar alterou o projeto anterior.");
Verificar(obra.Adicionar(new(0, 1)) && !obra.Refazer(), "Refazer recuperou uma rota descartada.");
var longa = new Lanche(true);
longa.AlternarMotor();
for (int i = 0; i < 60; i++) longa.Avancar(1f / 60, 8f);
float metros = (longa.FrutaX - Lanche.Entrada) * 8f / (Lanche.Saida - Lanche.Entrada);
Verificar(Math.Abs(metros - 1.12f) < .001f, "O comprimento do tubo alterou a velocidade da fruta.");
Console.WriteLine("Montagem, curvas, edição, encaixes inválidos e velocidade OK");

var elevada = new Montagem();
Verificar(!elevada.Adicionar(new(1, 0, -1)), "Aceitou altura negativa.");
Verificar(!elevada.Adicionar(new(1, 0, 3)), "Aceitou altura fora da grade.");
foreach (int n in new[]{0, 1, 2, 0})
    Verificar(elevada.Adicionar(new(elevada.Trechos + 1, 0, n)), "Falha ao variar a altura.");
Verificar(elevada.Conectada && elevada.Pontos[3].Nivel == 2, "A rota perdeu a altura.");
var alta = new Montagem();
for (int i=1; i<=4; i++) alta.Adicionar(new(i, 0, 2));
Verificar(alta.Conectada, "Não conectou a descida automática a partir de 3,40 m.");

var pasta = System.IO.Directory.CreateTempSubdirectory("fazenda-pets-");
try
{
    var arquivo = new Historico(pasta.FullName, 4);
    arquivo.Salvar(elevada);
    arquivo.Salvar(elevada);
    arquivo.Salvar(alta);
    Verificar(!arquivo.Falhou && arquivo.Total == 2, "Uma repetição consecutiva criou outra cópia.");
    System.IO.File.WriteAllText(System.IO.Path.Combine(pasta.FullName, "V4", "incompleto.json"), "[");
    var reaberto = new Historico(pasta.FullName, 4);
    Verificar(reaberto.Total == 2 && reaberto.Ultima().Ponta.Nivel == 2, "Não reabriu a última montagem.");
    var anterior = reaberto.Ler(0);
    anterior.Limpar();
    Verificar(reaberto.Ler(0).Pontos[2].Nivel == 1, "Editar o histórico alterou a cópia salva.");
    Verificar(new Historico(pasta.FullName, 3).Total == 0, "Misturou as versões.");
}
finally { pasta.Delete(true); }
Console.WriteLine("Alturas, saída alta, histórico, isolamento por versão e reabertura OK");

var maquinas = new Instalacao(new(-1, -1), new(-1, 0), new(3, 1));
Verificar(maquinas.Valida, "Recusou uma saída girada para a frente.");
Verificar(!(maquinas with { Saida = new(-1, 1) }).Valida, "Separou a saída do depósito.");
Verificar(!(maquinas with { Tigela = maquinas.Saida }).Valida, "Aceitou sobreposição.");
Verificar(!(maquinas with { Tigela = new(0, 0) }).Valida, "Faltou espaço para o tubo.");
Verificar(!Instalacao.MotorValido(new(5, 1), new(6, 1)), "A saída ficou fora da grade.");
var movel = new Montagem(maquinas);
Verificar(movel.Ponta == maquinas.Saida && !movel.Adicionar(maquinas.Deposito), "Origem ou bloqueio incorreto.");
Verificar(!movel.Permite(maquinas.Pet with { Nivel = 2 }), "Invadiu a coluna do pet.");
foreach (var ponto in new Encaixe[] { new(0, 0), new(1, 0, 1), new(1, 1, 2), new(2, 1, 2), new(3, 1) })
    Verificar(movel.Adicionar(ponto), "Recusou um trecho entre máquinas reposicionadas.");
Verificar(movel.Conectada && movel.Copiar().Maquinas == maquinas, "A cópia perdeu as máquinas.");
var outra = new Montagem(new Instalacao(new(0, 0), new(-1, 0), new(-2, -2)));
foreach (var ponto in new Encaixe[] { new(-2, 0), new(-2, -1), new(-2, -2, 2) })
    Verificar(outra.Adicionar(ponto), "Recusou um trecho até o gramado.");
var dados = System.IO.Directory.CreateTempSubdirectory("fazenda-movel-");
try
{
    var arquivo = new Historico(dados.FullName, 5);
    arquivo.Salvar(movel);
    arquivo.Salvar(outra);
    arquivo.Salvar(outra.Copiar());
    var reaberto = new Historico(dados.FullName, 5);
    Verificar(reaberto.Total == 2 && reaberto.Ler(0).Maquinas == maquinas, "Perdeu a primeira fazenda.");
    Verificar(reaberto.Ultima().Maquinas == outra.Maquinas && reaberto.Ultima().Ponta.Nivel == 2,
        "Trocou a posição das máquinas ou a altura do tubo.");
    Verificar(new Historico(dados.FullName, 4).Total == 0, "Uma fazenda apareceu como rota da V4.");
}
finally { dados.Delete(true); }
Console.WriteLine("V5 · posição, giro, área do pet, rotas em duas direções e histórico OK");

var base6 = Planta.Inicial();
var linha = base6.Ligar(3, new(2));
Verificar(linha.Tracar(out var caminhos) && linha.Total == 4, "Rota inicial impossível.");
Verificar(!linha.Mover(0, linha.Pet).Tracar(out _) && !linha.Mover(4,0).Tracar(out _), "Faltou espaço para o Pingo.");
Verificar(!linha.Mover(2, linha.Casas[1]).Tracar(out _), "Sobreposição de máquinas.");
var desvio = linha.Mover(0, Planta.Casa(0,1)).Ligar(0,new(3,Planta.Casa(1,4)));
Verificar(desvio.Tracar(out var rotas6) && Array.IndexOf(rotas6[0], Planta.Casa(1,4)) >= 0, "Ignorou o desvio.");
foreach (int fps in new[] {15,60,144})
{
    var ciclo = new Producao(linha);
    int pico = 0;
    for (int t = 0; t < 90 * fps && !ciclo.Fim; t++)
    {
        ciclo.Avancar(1f/fps);
        int macas = ciclo.Estoque + ciclo.Ingredientes + (ciclo.Coleta > 0 ? 1 : 0);
        for (int i=0; i<3; i++) if (ciclo.Curso[i] >= 0) macas++;
        int porcoes = (ciclo.Curso[3] >= 0 ? 1 : 0) + (ciclo.Pet.TigelaCheia ? 1 : 0) + ciclo.Pet.Comeu;
        Verificar(macas + 2*porcoes == ciclo.Colhidas && porcoes == ciclo.Porcoes, "Perdeu ou duplicou recursos.");
        pico = Math.Max(pico, ciclo.Estoque);
        Verificar(pico <= 3 && ciclo.Ingredientes <= 2, "Capacidade excedida.");
    }
    Verificar(ciclo.Fim && ciclo.Colhidas == 6 && pico > 0, "Ciclo V6 incompleto.");
    Console.WriteLine($"V6 · {fps} FPS · {ciclo.Colhidas} maçãs, {ciclo.Pet.Comeu} porções em {ciclo.Tempo:F1}s · estoque máximo {pico}");
}
var pasta6 = System.IO.Directory.CreateTempSubdirectory("fazenda-linha-");
try
{
    var arquivo = new ArquivoLinha(pasta6.FullName);
    Verificar(!arquivo.Salvar(base6) && arquivo.Salvar(linha) && arquivo.Salvar(desvio), "Falha no arquivo V6.");
    var reaberto = new ArquivoLinha(pasta6.FullName);
    Verificar(reaberto.Total == 2 && reaberto.Ler(1).Ligacoes[0] == desvio.Ligacoes[0], "Perdeu o tipo ou a curva.");
}
finally { pasta6.Delete(true); }

var lenta = linha.Ligar(0, new(2)).Ligar(1, new(2)).Ligar(2, new(1, Planta.Casa(0, 5)));
var fila6 = new Producao(lenta);
bool cheio6 = false, esperando6 = false;
for (int i = 0; i < 180 * 30 && !fila6.Fim; i++)
{
    fila6.Avancar(1f / 30);
    cheio6 |= fila6.Estoque == 3;
    esperando6 |= fila6.Curso[1] == 1 && fila6.Estoque == 3;
}
Verificar(cheio6 && esperando6 && fila6.Pet.Comeu == 3, "A linha não esperou o depósito ou não retomou.");
Console.WriteLine("V6 · depósito cheio, espera e retomada até o fim OK");

var pomar = Rede.Exemplo();
Verificar(pomar.Tracar(out var vias,out var motivo), motivo);
Verificar(pomar.Potencial()==60, "A rede de exemplo deve aproveitar 60 maçãs/min.");
var simples = pomar.Desligar(0);
Verificar(simples.Potencial()==30,"Um coletor só deve receber metade da safra.");
Verificar(!pomar.Mover(Rede.Nativa,1).Tracar(out _,out _),"Movimentou a macieira nativa.");
Verificar(!pomar.Adicionar(Rede.Casa(11,0),1).Tracar(out _,out _),"Ocupou o espaço do pet.");
Verificar(!pomar.Ligar(Rede.Nativa,Rede.Casa(4,0),1).Tracar(out _,out _),"Permitiu que o depósito colhesse maçãs.");
Verificar(pomar.Ligar(Rede.Casa(1,1),Rede.Nativa,1).Canais.Length==pomar.Canais.Length,"Duplicou uma conexão.");
foreach(int fps in new[]{15,60,144})
{
    var fabrica=new Fluxo(pomar);
    for(int t=0;t<fps*150;t++)
    {
        fabrica.Avancar(1d/fps);
        int macas=fabrica.Servidas*2;
        foreach(var posto in fabrica.Postos.Values)
        {
            macas+=(posto.Estoque+posto.Reservas)*(posto.Unidade.Tipo==4?2:1)+posto.Prontas*(posto.Unidade.Tipo==3?2:1);
            Verificar(posto.Ocupadas<=posto.Capacidade && posto.Reservas>=0, "Excedeu a capacidade de entrada.");
        }
        Verificar(macas==fabrica.Macas,"Criou ou perdeu maçãs na rede.");
    }
    Verificar(fabrica.UltimoMinuto==30,"Não atingiu a produção esperada.");
    Console.WriteLine($"V7 · {fps} FPS · produção estável de {fabrica.UltimoMinuto} porções/min, sem perda ou duplicação.");
}

int c1=Rede.Casa(1,2), c2=Rede.Casa(1,4), dep=Rede.Casa(4,3), moinho=Rede.Casa(7,3), prato=Rede.Casa(10,3);
var uniao=Rede.Vazia().Adicionar(c1,1).Adicionar(c2,1).Adicionar(dep,2).Adicionar(moinho,3).Adicionar(prato,4)
    .Ligar(Rede.Nativa,c1,2).Ligar(Rede.Nativa,c2,2).Ligar(c1,dep,1).Ligar(c2,dep,1).Ligar(dep,moinho,2).Ligar(moinho,prato,2);
var fusao = new Fluxo(uniao);
fusao.Avancar(180);
Console.WriteLine($"V7 · Dois coletores no mesmo depósito · {fusao.Ramos[2].Enviadas} e {fusao.Ramos[3].Enviadas} maçãs");
Verificar(Math.Abs(fusao.Ramos[2].Enviadas-fusao.Ramos[3].Enviadas)<=2 && fusao.Servidas>0,"Uma entrada ficou sem acesso ao depósito.");
var incompleta = uniao.Remover(prato);
Verificar(incompleta.Canais.Length==5 && incompleta.Potencial()==0,"A remoção deixou um canal inválido.");
var parcial=new Fluxo(incompleta);
parcial.Avancar(90);
Verificar(parcial.Postos[dep].Ocupadas==4 && parcial.Servidas==0, "A rede parcial não esperou na saída.");
var dados7=System.IO.Directory.CreateTempSubdirectory("fazenda-rede-");
try
{
    var arquivo7=new ArquivoRede(dados7.FullName);
    Verificar(arquivo7.Salvar(incompleta) && arquivo7.Salvar(pomar) && arquivo7.Salvar(pomar),"Erro ao salvar a rede.");
    var copia7=new ArquivoRede(dados7.FullName);
    Verificar(copia7.Total==2 && copia7.Ler(0).Canais.Length==5 && copia7.Ler(1).Potencial()==60,"Histórico da rede incorreto.");
}
finally { dados7.Delete(true); }

var sitio = Rede.ExemploCasa();
Verificar(sitio.Tracar(out var trajetos, out var falha), falha);
foreach (var rota in trajetos)
    foreach (int pos in rota)
        Verificar(!Rede.AreaCasa(pos), "Trajeto dentro da casa ou pela porta.");
foreach (var fixa in Rede.Quintal().Unidades)
    Verificar(!sitio.Remover(fixa.Casa).Tracar(out _,out _), "Remoção de uma estação fixa.");
foreach (var arvore in new[]{Rede.Pereira, Rede.Nativa, Rede.Laranjeira})
    Verificar(Rede.Quintal().Adicionar(c1,1).Ligar(arvore,c1,2).Tracar(out _,out _), "Árvore inacessível.");
int poco8=Rede.Casa(1,6), caixa8=Rede.Casa(6,6);
Verificar(!sitio.Adicionar(Rede.Casa(10,2),1).Tracar(out _,out _), "Máquina dentro da casa.");
Verificar(!sitio.Ligar(poco8,caixa8,1).Tracar(out _,out _), "Água em esteira.");
Verificar(!sitio.Ligar(poco8,Rede.Varanda,2).Tracar(out _,out _), "Poço direto na tigela.");
Verificar(sitio.Ligar(Rede.Varanda,caixa8,2).Canais.Length==6,"Duplicou ligação de água.");
var seco=new Fluxo(sitio.Remover(caixa8));
var fome=new Fluxo(sitio.Remover(c1));
seco.Avancar(90); fome.Avancar(90);
Verificar(seco.Servidas==0 && seco.Postos[Rede.Varanda].Estoque==2,"Comeu sem água.");
Verificar(fome.Servidas==0 && fome.Postos[Rede.Varanda].Agua==2,"Consumiu água sem comida.");
foreach(int fps in new[]{15,60,144})
{
    var quintal=new Fluxo(sitio);
    var tigela=quintal.Postos[Rede.Varanda];
    var tanque=quintal.Postos[caixa8];
    var fonte=quintal.Postos[poco8];
    for(int t=0;t<fps*120;t++)
    {
        quintal.Avancar(1d/fps);
        int doses=tigela.Agua+tigela.ReservasAgua;
        Verificar(doses<=2 && tigela.Ocupadas<=2 && tanque.Ocupadas<=4,"Reservas excederam a capacidade.");
        Verificar(fonte.Total==fonte.Prontas+tanque.Ocupadas+doses+quintal.Servidas,"Perda ou duplicação de água.");
    }
    Verificar(quintal.Servidas>0,"A varanda não foi abastecida.");
    Console.WriteLine($"V8 · {fps} FPS · {quintal.Servidas} refeições com água em dois minutos.");
}
var dados8=System.IO.Directory.CreateTempSubdirectory("fazenda-sitio-");
try
{
    var arq=new ArquivoRede(dados8.FullName,true);
    Verificar(arq.Salvar(sitio) && !arq.Salvar(pomar) && new ArquivoRede(dados8.FullName).Total==0,"Misturou montagens.");
    Verificar(new ArquivoRede(dados8.FullName,true).Ler(0).Canais.Length==6,"Falha de leitura da V8.");
}
finally { dados8.Delete(true); }

foreach (int fps in new[]{30,60,120})
{
    var ciclo = new Gearberry.Rotina();
    void Passar(int segundos)
    {
        for(int i=0;i<fps*segundos;i++) ciclo.Avancar(1d/fps);
    }
    Passar(2);
    double parado = ciclo.Tempo;
    ciclo.Alternar();
    Passar(13);
    Verificar(ciclo.Tempo==parado && !ciclo.Comida && ciclo.Refeicoes==0,"O tubo avançou em pausa.");
    ciclo.Alternar();
    Passar(7);
    Verificar(ciclo.Comida && ciclo.Agua,"Entrega incompleta.");
    ciclo.Alternar();
    Passar(3);
    Verificar(!ciclo.Comida && ciclo.Agua,"Pingo deveria estar bebendo.");
    Passar(15);
    Verificar(!ciclo.Agua && ciclo.Refeicoes==1 && ciclo.Tempo==0,"Falha ao concluir a refeição com o tubo parado.");
    ciclo.Alternar();
    Passar(160);
    Verificar(ciclo.Refeicoes==11,"O ciclo mudou com a taxa de quadros.");
    Console.WriteLine($"V0 · {fps} FPS · pausa, retomada e 10 refeições em 160 segundos.");
}

static void Aplicar(string? erro)
{
    if (erro != null) throw new InvalidOperationException(erro);
}

static int Instalar(Fazenda f, Tipo tipo, int casa)
{
    Aplicar(f.Instalar(tipo, casa));
    return f.Em(casa)!.Id;
}

static Fazenda Reabrir(Fazenda f)
{
    var nova = JsonSerializer.Deserialize<Fazenda>(JsonSerializer.Serialize(f))!;
    Verificar(nova.Valida, "A gravação da fazenda não é válida.");
    return nova;
}

foreach (int fps in new[] { 15, 60, 144 })
{
    var f = new Fazenda();
    Verificar(f.Creditos == 45 && f.Em(54)?.Id == 1 && f.Valida, "Partida nova incorreta.");
    Verificar(f.Remover(1) != null && f.Instalar(Tipo.Estufa, 12) != null, "Abrigo removido ou estufa antecipada.");
    int bomba = Instalar(f, Tipo.Bomba, 69);
    Aplicar(f.Mover(1, 0));
    Aplicar(f.Ligar(bomba, 1));
    f.Avancar(8);
    Verificar(f.Agua == 0 && f.Situacao(f.Em(69)!) == "Sem energia", "Produção sem energia.");
    int painel = Instalar(f, Tipo.Painel, 6);
    Verificar(f.Instalar(Tipo.Painel, 7) != null && f.Ligar(bomba, painel) != null &&
        f.Ligar(bomba, 1) != null && f.Mover(painel, 0) != null, "Compra ou ligação inválida.");
    for (int i = 0; i < 24 * fps; i++)
    {
        if (i == fps * 11) Aplicar(f.Mover(bomba, 13));
        f.Avancar(1d / fps);
        Verificar(f.Agua == (i + 1) / (4 * fps), "A vazão mudou ao mover ou variar os quadros.");
    }
    Verificar(f.Etapa == 1 && f.Liberada(Tipo.Cozinha) && !f.Liberada(Tipo.Oficina), "Liberação incorreta.");
    f.Avancar(48);
    Verificar(f.Chuva && f.Agua == 18 && f.Geracao == 0, "Início da chuva.");
    f.Avancar(20);
    Verificar(!f.Chuva && f.Agua == 18 && f.Geracao == 4, "Chuva sem bateria.");
    Aplicar(f.Desligar(bomba, 1));
    f.Avancar(32);
    Verificar(f.Situacao(f.Em(13)!) == "Saída cheia" && f.Consumo == 0, "Estoque ilimitado.");
    int estufa = Instalar(f, Tipo.Estufa, 2);
    Aplicar(f.Ligar(bomba, 1));
    Aplicar(f.Ligar(bomba, estufa));
    Aplicar(f.Alternar(estufa));
    f.Avancar(.25);
    Verificar(f.Agua == 19, "Máquina desligada recebeu insumo.");
    Aplicar(f.Alternar(estufa));
    Aplicar(f.Priorizar(bomba, estufa));
    f.Avancar(8);
    Verificar(f.Agua == 19, "Prioridade ignorada.");
    Aplicar(f.Priorizar(bomba, estufa));
    f.Avancar(16);
    Verificar(f.Agua == 21, "Distribuição desigual entre destinos.");
    Aplicar(f.Remover(bomba));
    Verificar(f.Ligacoes.Count == 0 && f.Creditos == 70, "Remoção perdeu créditos ou deixou ligações.");
}

var fazenda = new Fazenda();
int Montar(Tipo tipo, int casa) => Instalar(fazenda, tipo, casa);
void Subir(int id) => Aplicar(fazenda.Melhorar(id));
void Ligar(int origem, int destino) => Aplicar(fazenda.Ligar(origem, destino));

void Entregar(int etapa)
{
    Verificar(fazenda.Etapa == etapa, "Pedido inesperado.");
    string nome = fazenda.Objetivo;
    for (int s = 0; s < 300 && fazenda.Etapa == etapa; s++) fazenda.Avancar(1);
    Console.WriteLine($"V0.8 · {fazenda.Tempo}s · {nome} · {fazenda.Refeicoes} rações, {fazenda.Brinquedos} brinquedos · {fazenda.Creditos} créditos");
    Verificar(fazenda.Valida && fazenda.Etapa == etapa + 1, $"Pedido travado em {fazenda.Progresso}");
    if (fazenda.Etapa >= 3 && !fazenda.Concluida)
    {
        var estagnada = Reabrir(fazenda);
        estagnada.Avancar(480);
        Verificar(estagnada.Etapa == fazenda.Etapa, $"A espera sozinha venceu {fazenda.Objetivo}.");
        if (fazenda.Etapa == 3)
            Verificar(estagnada.Refeicoes >= fazenda.Refeicoes + 14 && estagnada.Brinquedos >= fazenda.Brinquedos + 8,
                "O teste de vazão não atingiu as quantidades totais.");
    }
}

int solar = Montar(Tipo.Painel, 2);
int fonteA = Montar(Tipo.Bomba, 12);
Ligar(fonteA, 1);
Entregar(0);
Verificar(fazenda.Tempo == 24, "Seis águas em 24 segundos.");

Aplicar(fazenda.Desligar(fonteA, 1));
int hortaA = Montar(Tipo.Estufa, 22);
int cozinha = Montar(Tipo.Cozinha, 32);
int bateria = Montar(Tipo.Bateria, 3);
Ligar(fonteA, hortaA);
Ligar(hortaA, cozinha);
Ligar(cozinha, 1);
fazenda.Avancar(56);
Verificar(fazenda.Chuva && fazenda.Energia > 0, "Não guardou o excedente.");
int servidas = fazenda.Refeicoes;
fazenda.Avancar(20);
Verificar(fazenda.Refeicoes > servidas, "Reserva não sustentou a cozinha na chuva.");
Entregar(1);

int oficina = Montar(Tipo.Oficina, 36);
Ligar(hortaA, oficina);
Ligar(oficina, 1);
Entregar(2);

Aplicar(fazenda.Desligar(hortaA, oficina));
int fonteB = Montar(Tipo.Bomba, 16);
int hortaB = Montar(Tipo.Estufa, 26);
Ligar(fonteB, hortaB);
Ligar(hortaB, oficina);
Subir(hortaA);
Subir(hortaB);
Subir(solar);
Subir(solar);
Subir(bateria);
Entregar(3);

Subir(fonteA);
Subir(cozinha);
Entregar(4);

int painelB = Montar(Tipo.Painel, 6);
Subir(bateria);
Subir(fonteB);
Subir(hortaB);
Subir(oficina);
Entregar(5);

Subir(hortaA);
fazenda.Avancar(73.37);
var retomada = Reabrir(fazenda);
retomada.Avancar(53);
fazenda.Avancar(53);
Verificar(JsonSerializer.Serialize(retomada) == JsonSerializer.Serialize(fazenda), "A produção divergiu após carregar.");
fazenda = retomada;
Entregar(6);

Subir(painelB);
Subir(cozinha);
Entregar(7);

Subir(fonteB);
Subir(oficina);
int hortaC = Montar(Tipo.Estufa, 27);
Subir(hortaC);
Ligar(fonteB, hortaC);
Ligar(hortaC, oficina);
Subir(painelB);
Montar(Tipo.Bateria, 7);
Entregar(8);

Subir(fonteA);
int hortaD = Montar(Tipo.Estufa, 21);
Ligar(fonteA, hortaD);
Ligar(hortaD, cozinha);
Entregar(9);
Verificar(fazenda.Concluida && fazenda.Tempo is >= 1200 and <= 1800, "Duração fora de 20 a 30 minutos.");
string emProducao = JsonSerializer.Serialize(fazenda);
int saldo = fazenda.Creditos;
fazenda.Avancar(100);
Verificar(fazenda.Creditos == saldo && fazenda.Melhorar(cozinha) != null, "Recompensa repetida ou nível acima de três.");
Aplicar(fazenda.Remover(cozinha));
Verificar(fazenda.Creditos == saldo + 75 && Reabrir(fazenda).Concluida, "Perdeu melhorias ou conclusão.");

static Fazenda Plantar()
{
    var f = new Fazenda();
    f.Horta.UsarEstufa();
    Verificar(f.Horta.Etapa == MontagemRural.Bomba, "Estufa instalada sem tubulação");
    for (int i = 0; i < 3; i++) f.Horta.UsarPoco();
    f.Tubos.Editar(Tubulacao.Tracar(Tubulacao.Poco,Tubulacao.Principal,false));
    f.Esteiras.Importar(f.Linha);
    f.Horta.UsarEstufa();
    f.Horta.UsarEstufa();
    return f;
}

foreach (int fps in new[] { 5, 15, 60, 144 })
{
    var f = Plantar();
    for (int i = 0; i < fps * 100; i++) f.Avancar(1.0 / fps);
    Verificar(f.Horta.Colheitas == 9 && f.Creditos == 54 && f.Horta.Agua == 0 && f.Valida,
        $"Colheita incorreta a {fps} FPS");
}
{
    var f = Plantar();
    f.Avancar(7.75);
    Verificar(f.Horta.Cultivo == 0, "Água ainda em trânsito");
    f = Reabrir(f);
    f.Avancar(1);
    f.Horta.UsarPoco();
    f.Horta.UsarEstufa();
    f = Reabrir(f);
    f.Avancar(11);
    Verificar(f.Horta.Cultivo == 1 && f.Horta.Transporte == .75, "Pausa local perdeu o progresso");
    f.Horta.UsarEstufa();
    f.Horta.AlternarDestino();
    f.Avancar(10);
    Verificar(f.Linha.EmTransito.Count == 1 && f.Horta.Colheitas == 1, "Broto perdido sem consumidor");
    f.Horta.AlternarDestino();
    f.Horta.UsarPoco();
    f.Avancar(18);
    Verificar(f.Horta.Colheitas == 2 && f.Creditos == 46, "Venda duplicada ou ausente");
    f.Horta.UsarEstufa();
    f.Avancar(32);
    Verificar(f.Horta.Agua == 3 && f.Horta.Transporte == 0, "Reservatório transbordou");
    f.Horta.UsarEstufa();
    f.Avancar(20);
    Verificar(f.Horta.Transporte == 0, "Bomba solar funcionou na chuva");
}
{
    var f = Plantar();
    f.Horta.AlternarDestino();
    Instalar(f, Tipo.Painel, 10);
    Aplicar(f.Ligar(Instalar(f, Tipo.Bomba, 11), 1));
    f.Avancar(25);
    int cozinhaRural = Instalar(f, Tipo.Cozinha, 12);
    Aplicar(f.Ligar(cozinhaRural, 1));
    f = Reabrir(f);
    f.Avancar(30);
    Verificar(f.Horta.Enviados >= 2 && f.Refeicoes >= 1 && f.Valida, "A cozinha não recebeu a colheita");
}
Console.WriteLine("V0.15 · irrigação, chuva, pausa, retomada, venda e cozinha OK");
{
    var legado = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(new Fazenda()))!.AsObject();
    legado.Remove("Linha");
    legado.Remove("Horta");
    var antiga = legado.Deserialize<Fazenda>()!;
    Verificar(antiga.Valida && antiga.Horta.Etapa == MontagemRural.Bomba, "Gravação anterior sem horta");
    legado["Horta"] = new System.Text.Json.Nodes.JsonObject { ["Agua"] = 4 };
    Verificar(!legado.Deserialize<Fazenda>()!.Valida, "Reservatório inválido aceito");
}

foreach (int fps in new[] { 5, 15, 60, 144 })
{
    var f = Plantar();
    f.Horta.AlternarDestino();
    for (int i = 0; i < fps * 160; i++) f.Avancar(1.0 / fps);
    Verificar(f.Celeiro.Estoque == 12 && f.Horta.Enviados == 12+f.Linha.EmTransito.Count && f.Linha.NaFila>0, "Celeiro cheio");
    f.Celeiro.Alternar();
    Instalar(f, Tipo.Painel, 10);
    Aplicar(f.Ligar(Instalar(f, Tipo.Bomba, 11), 1));
    f.Avancar(60);
    Aplicar(f.Ligar(Instalar(f, Tipo.Cozinha, 12), 1));
    f = Reabrir(f);
    f.Avancar(4);
    Verificar(f.Celeiro.Estoque == 12 && f.Celeiro.ParaCozinha == 0, "Pausa do celeiro");
    f.Celeiro.Alternar();
    f.Avancar(4.5);
    Verificar(f.Celeiro.Estoque == 12 && f.Celeiro.ParaCozinha==1 && f.Horta.Enviados == 13+f.Linha.EmTransito.Count, "Retomar colheita bloqueada");
    f.Avancar(125);
    Aplicar(f.Ligar(Instalar(f, Tipo.Oficina, 13), 1));
    f = Reabrir(f);
    f.Avancar(150);
    var c = f.Celeiro;
    Verificar(f.Valida && f.Brinquedos > 0 && f.Refeicoes > 6 &&
        c.Estoque + c.ParaCozinha + c.ParaOficina + f.Linha.EmTransito.Count == f.Horta.Enviados, "Distribuição e conservação");
    var json = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    json["Celeiro"]!["Estoque"] = 13;
    Verificar(!json.Deserialize<Fazenda>()!.Valida, "Celeiro inválido aceito");
    json.Remove("Celeiro");
    var antiga = json.Deserialize<Fazenda>()!;
    Verificar(antiga.Valida && antiga.Celeiro.Estoque == 0 && antiga.Horta.EnviarRede, "Migração da V0.15");
}
Console.WriteLine("V0.16 · estoque, retomada, cozinha, oficina e migração OK");
{
    var c = new Celeiro();
    var a = new Maquina { Tipo = Tipo.Cozinha, Entrada = 1 };
    var b = new Maquina { Tipo = Tipo.Cozinha };
    var o = new Maquina { Tipo = Tipo.Oficina };
    var redeRural = new System.Collections.Generic.List<Maquina> { a, b, o };
    for (int i = 0; i < 5; i++) c.Depositar();
    c.Avancar(4, redeRural);
    Verificar(b.Entrada == 1 && a.Entrada == 1, "Deveria preferir a cozinha mais vazia");
    c = JsonSerializer.Deserialize<Celeiro>(JsonSerializer.Serialize(c))!;
    c.Avancar(4, redeRural);
    Verificar(o.Entrada == 1, "A vez da oficina não sobreviveu à gravação");
    a.Ativa = false;
    b.Entrada = 6;
    c.Avancar(4, redeRural);
    Verificar(o.Entrada == 2 && a.Entrada == 1 && b.Entrada == 6, "Destino indisponível recebeu broto");
    o.Ativa = false;
    c.Avancar(4, redeRural);
    Verificar(c.Estoque == 2, "Perda de estoque sem vaga");
    a.Ativa = true;
    c.Avancar(4, redeRural);
    Verificar(c.Estoque == 1 && a.Entrada == 2, "Entrega pendente não retomada");
}

foreach (int fps in new[] { 5, 15, 60, 144 })
{
    var f = Plantar();
    f.Horta.AlternarDestino();
    f.Central.AlternarVenda();
    for (int i = 0; i < fps * 180; i++) f.Avancar(1.0 / fps);
    Verificar(f.Valida && f.Celeiro.Estoque == 12 && f.Central.Vendidos > 0 &&
        f.Creditos == 45 + f.Central.Vendidos && f.Horta.Colheitas == 12 + f.Central.Vendidos,
        $"Venda de excedente a {fps} FPS");
    f.Central.AlternarVenda();
    f.Avancar(20);
    Verificar(f.Linha.NaFila>0, "A esteira deveria acumular brotos");
    f.Central.AlternarVenda();
    int antes = f.Creditos;
    for(int i=0;i<80 && f.Creditos==antes;i++) f.Avancar(.25);
    Verificar(f.Creditos == antes + 1 && f.Horta.Cultivo == 0, "Excedente retido vendido incorretamente");
    f.Central.Priorizar(Prioridade.Oficina);
    f.Central.AlternarRacoes();
    f.Central.MudarMeta();
    f.Central.AlternarEnergia();
    f.Central.MudarReserva();
    f = Reabrir(f);
    Verificar(f.Central.Efetiva() == Prioridade.Cozinha && f.Central.Meta == 1 &&
        f.Central.Reserva == 35 && !f.Central.SuspenderOficinas(f), "Regra sem bateria ou meta incorreta");
    var dadosTorre = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    dadosTorre["Central"]!["Preferencia"] = 9;
    Verificar(!dadosTorre.Deserialize<Fazenda>()!.Valida, "Prioridade inválida");
    dadosTorre.Remove("Central");
    var antiga = dadosTorre.Deserialize<Fazenda>()!;
    Verificar(antiga.Valida && antiga.Central.Efetiva() == Prioridade.Alternar &&
        !antiga.Central.VenderExcedente && !antiga.Central.PouparEnergia, "Migração V0.16");
}
{
    var f = Plantar();
    f.Horta.AlternarDestino();
    Instalar(f, Tipo.Painel, 10);
    Aplicar(f.Ligar(Instalar(f, Tipo.Bomba, 11), 1));
    f.Avancar(25);
    Aplicar(f.Ligar(Instalar(f, Tipo.Cozinha, 12), 1));
    f.Avancar(156);
    int id = Instalar(f, Tipo.Oficina, 13);
    Aplicar(f.Ligar(id, 1));
    f.Central.Priorizar(Prioridade.Oficina);
    Verificar(f.ProximaEntrega()?.Tipo == Tipo.Oficina, "Preferência da oficina");
    f.Central.AlternarRacoes();
    Verificar(f.ProximaEntrega()?.Tipo == Tipo.Cozinha, "Cozinha abaixo da meta");
    f.Central.MudarMeta();
    Verificar(f.ProximaEntrega()?.Tipo == Tipo.Oficina, "Preferência após atender a meta");
    f.Horta.UsarEstufa();
    f.Avancar(90);
    Verificar(f.ProximaEntrega()?.Tipo == Tipo.Cozinha, "Expiração da janela de rações");
    Instalar(f, Tipo.Bateria, 14);
    f.Central.AlternarEnergia();
    f.Central.AlternarRacoes();
    f.Em(13)!.Entrada = 3;
    f = Reabrir(f);
    var maquina = f.Em(13)!;
    double inicio = maquina.Progresso;
    f.Avancar(1);
    Verificar(maquina.Ativa && maquina.Progresso == inicio && f.Situacao(maquina) == "Pausa da torre" &&
        f.ProximaEntrega()?.Tipo == Tipo.Cozinha, "Oficina em pausa automática");
    for(int i=0;i<100 && maquina.Progresso==inicio;i++) f.Avancar(.25);
    Verificar(f.Valida && !f.Central.SuspenderOficinas(f) && maquina.Progresso != inicio, "Retomada com carga");
    Aplicar(f.Alternar(id));
    f.Central.AlternarEnergia();
    Verificar(!maquina.Ativa && f.ProximaEntrega()?.Tipo == Tipo.Cozinha, "Pausa manual perdida");
}
Console.WriteLine("V0.17 · prioridades, meta móvel, reserva, excedentes e gravação OK");

foreach (int fps in new[]{5,15,60,144})
{
    var f=Plantar();
    var b=f.Bolsa;
    Verificar(b.Acionar(Extrator.Serraria)!=null,"Instalação sem bancada");
    Aplicar(b.Coletar(0,Insumo.Madeira,0));
    Aplicar(b.Coletar(1,Insumo.Pedra,0));
    Aplicar(b.Construir());
    Verificar(b.Acionar(Extrator.Pedreira)!=null && b.Quantidade(Insumo.Pedra)==3,"Débito sem tábuas");
    Aplicar(b.Serrar(2));
    Aplicar(b.Acionar(Extrator.Serraria));
    Aplicar(b.Acionar(Extrator.Pedreira));
    Verificar(b.Lotes(Inventario.Estufa)==0,"Sobras da obra");
    for(int i=0;i<fps*6;i++) f.Avancar(1.0/fps);
    Aplicar(b.Acionar(Extrator.Pedreira));
    f=Reabrir(f);
    b=f.Bolsa;
    for(int i=0;i<fps*12;i++) f.Avancar(1.0/fps);
    Verificar(b.Quantidade(Insumo.Tabua)==4 && b.Quantidade(Insumo.Pedra)==0 && b.Pedreira.Progresso==6,"Pausa local "+fps);
    Aplicar(b.Acionar(Extrator.Pedreira));
    for(int i=0;i<fps*6;i++) f.Avancar(1.0/fps);
    Aplicar(f.Expandir(Terreno.Legado(0)));
    Verificar(f.Valida && b.Quantidade(Insumo.Tabua)==4 && b.Quantidade(Insumo.Pedra)==0,"Expansão automática "+fps);
    var legado=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    legado["Bolsa"]!.AsObject().Remove("Serraria");
    legado["Bolsa"]!.AsObject().Remove("Pedreira");
    var anterior=JsonSerializer.Deserialize<Fazenda>(legado.ToJsonString())!;
    Verificar(anterior.Valida && !anterior.Bolsa.Serraria.Instalada && anterior.Bolsa.Quantidade(Insumo.Tabua)==4,"Migração V0.19");
}
Console.WriteLine("V0.20 · extração, pausa e retomada OK");
{
    var f=Plantar();
    Equipar(f);
    var p=new Terreno(-45.25f,6.5f,3);
    Aplicar(f.Expandir(p));
    f=Reabrir(f);
    Verificar(f.Linha.Local(0)==p,"Pose da estufa");
    foreach(var erro in new[]{p,p with {X=-40},p with {Giro=-1},p with {X=float.NaN},p with {Z=-40}})
        Verificar(f.Expandir(erro)!=null && f.Bolsa.Quantidade(Insumo.Tabua)==4 &&
            f.Bolsa.Quantidade(Insumo.Pedra)==5 && f.Linha.Total==2,"Obra inválida debitou materiais");
    Aplicar(f.Expandir(new(-25,0,1)));
    var antigo=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    var lista=antigo["Linha"]!["Modulos"]!.AsArray();
    lista[1]!["Local"]=lista[0]!["Local"]!.DeepClone();
    Verificar(!JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!.Valida,"Módulos sobrepostos no save");
    foreach(var m in lista) m!.AsObject().Remove("Local");
    var legado=JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!;
    Verificar(legado.Valida && legado.Linha.Local(1)==Terreno.Legado(1),"Migração V0.21");
    Console.WriteLine("V0.22 · posição, rotação, colisão, custo e migração OK");
}
static void Equipar(Fazenda f)
{
    var b=f.Bolsa;
    Aplicar(b.Coletar(0,Insumo.Madeira,f.Tempo));
    Aplicar(b.Coletar(1,Insumo.Pedra,f.Tempo));
    Aplicar(b.Construir());
    Aplicar(b.Serrar(2));
    Aplicar(b.Coletar(2,Insumo.Madeira,f.Tempo));
    Aplicar(b.Coletar(3,Insumo.Pedra,f.Tempo));
    Aplicar(b.Serrar(2));
}
{
    var f=new Fazenda();
    Verificar(f.Bolsa.Construir()!=null && f.Bolsa.Serrar(1)!=null,"Bancada sem material");
    Equipar(f);
    Verificar(f.Expandir(Terreno.Legado(0))!=null && f.Bolsa.Quantidade(Insumo.Tabua)==8,"Kit incompleto");
    f=Reabrir(f);
    Verificar(f.Bolsa.Construida && f.Bolsa.Coletar(0,Insumo.Madeira,f.Tempo)!=null && f.Bolsa.Quantidade(Insumo.Madeira)==4,"Reposição após salvar");
    f.Avancar(30);
    Aplicar(f.Bolsa.Coletar(0,Insumo.Madeira,f.Tempo));
    f.Bolsa.Itens[Insumo.Pedra]=-1;
    Verificar(!f.Valida,"Inventário negativo");
    f=Plantar();
    Equipar(f);
    Verificar(f.Expandir(new Terreno(-25,4,4))!=null && f.Bolsa.Quantidade(Insumo.Pedra)==8 && f.Bolsa.Quantidade(Insumo.Tabua)==8,"Débito parcial");
    Aplicar(f.Expandir(Terreno.Legado(0)));
    var antigo=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    antigo.Remove("Bolsa");
    var restaurada=JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!;
    Verificar(restaurada.Valida && !restaurada.Bolsa.Construida && restaurada.Linha.Total==2,"Save anterior à bancada");
    Console.WriteLine("V0.19 · coleta, receitas, reposição e compatibilidade OK");
}
{
    var f = Plantar();
    Verificar(f.Expandir(Terreno.Legado(0))!=null && f.Linha.Total==1 && f.Creditos==45,"Compra sem saldo");
    Equipar(f);
    for(int n=0;n<2;n++) Aplicar(f.Expandir(Terreno.Legado(n)));
    f.Tubos.Importar(f.Linha);
    f.Esteiras.Importar(f.Linha);
    f.Linha.Modulos[0].AlternarModulo();
    f.Avancar(18);
    Verificar(f.Horta.Colheitas==2 && f.Creditos==47,"Pausa individual");
    f.Linha.Modulos[0].AlternarModulo();
    // Estoque de teste para isolar a capacidade da linha.
    f.Bolsa.Itens[Insumo.Pedra]=197*3;
    f.Bolsa.Itens[Insumo.Tabua]=197*4;
    for(int n=2;n<199;n++) Aplicar(f.Expandir(Terreno.Legado(n)));
    f.Tubos.Importar(f.Linha);
    f.Esteiras.Importar(f.Linha);
    f.Avancar(54);
    Verificar(f.Linha.Total==200 && f.Expandir(Terreno.Legado(0))!=null && f.Creditos==45+f.Horta.Colheitas,"Expansão até 200");
    f.Horta.AlternarDestino();
    f.Avancar(4);
    f=Reabrir(f);
    Verificar(f.Linha.EmTransito.Count>0 && f.Celeiro.Estoque==0,"Entrega antecipada");
    f.Avancar(50);
    Verificar(f.Celeiro.Estoque==12 && f.Horta.Enviados==12+f.Linha.EmTransito.Count && f.Linha.NaFila>0 && f.Linha.Pendentes>=130,"Bloqueio sem perda");
    f.Central.AlternarVenda();
    var cronometro=System.Diagnostics.Stopwatch.StartNew();
    f.Avancar(600);
    cronometro.Stop();
    Verificar(f.Valida && f.Central.Vendidos>9000,"Produção de 200 módulos");
    Console.WriteLine($"V0.18 · 600s de simulação em {cronometro.Elapsed.TotalMilliseconds:0.0} ms · {f.Central.Vendidos} excedentes");
}
foreach(int fps in new[]{5,15,60,144})
{
    var f=Plantar();
    Equipar(f);
    for(int n=0;n<2;n++) Aplicar(f.Expandir(Terreno.Legado(n)));
    f.Tubos.Importar(f.Linha);
    f.Esteiras.Importar(f.Linha);
    f.Horta.AlternarDestino();
    for(int i=0;i<fps*27;i++) f.Avancar(1.0/fps);
    Verificar(f.Valida && f.Celeiro.Estoque==1 && f.Linha.EmTransito.Count==2 && f.Horta.Enviados==3,"Vazão a "+fps);
    f.Linha.EmTransito.Add(new(200,27));
    Verificar(!f.Valida,"Origem inválida no save");
}
{
    var c=new Celeiro();
    var a=new Maquina { Id=8,Tipo=Tipo.Cozinha };
    var b=new Maquina { Id=9,Tipo=Tipo.Oficina };
    var consumidores=new System.Collections.Generic.List<Maquina> {a,b};
    for(int i=0;i<7;i++) c.Depositar();
    for(int i=0;i<80;i++) c.Avancar(.25,consumidores,Prioridade.Cozinha,false,Divisao.Proporcional);
    Verificar(a.Entrada==4 && b.Entrada==1,"Proporção 80/20");
    a.Ativa=false;
    c.Avancar(4,consumidores,Prioridade.Cozinha,false,Divisao.Exclusiva);
    Verificar(c.Estoque==2 && c.Alvo==0,"Exclusividade");
    a.Ativa=true;
    c.Avancar(1,consumidores,Prioridade.Cozinha,false,Divisao.Inteligente);
    Verificar(c.Alvo==9 && c.Estoque==2,"Menos receitas disponíveis");
    c.Cancelar(9);
    Verificar(c.Alvo==0 && c.Espera==0 && c.Estoque==2,"Cancelamento sem perda");
}
Console.WriteLine("V0.18 · distribuição e viagem OK");
foreach(int fps in new[]{5,15,60,144})
{
    var f=Plantar();
    Equipar(f);
    Aplicar(f.Expandir(new(-25,8,1)));
    var ramal=Tubulacao.Entrada(f.Linha,1);
    var rede=f.Tubos;
    var t=new Junta(-4,4);
    var trecho=Tubulacao.Tracar(t,ramal,true);
    Verificar(rede.Ligada(f.Linha,0) && !rede.Ligada(f.Linha,1),"Estufa nova já ligada");
    rede.Editar(trecho);
    Verificar(rede.Grau(t)==3 && rede.Ligada(f.Linha,1) && rede.Editar(trecho).Count==0,"Junção e duplicatas");
    for(int i=0;i<8*fps;i++) f.Avancar(1.0/fps);
    Verificar(f.Horta.Cultivo>0 && f.Linha.Modulos[0].Cultivo>0,"Irrigação simultânea");
    var corte=rede.Trecho(trecho[0],new(){Tubulacao.Poco,Tubulacao.Principal,ramal});
    rede.Editar(corte,true);
    f=Reabrir(f);
    Verificar(f.Tubos.Ligada(f.Linha,0) && !f.Tubos.Ligada(f.Linha,1),"Corte desviou o tronco");
    f.Avancar(15);
    Verificar(f.Horta.Cultivo>0 && f.Linha.Modulos[0].Cultivo==0 && f.Linha.Modulos[0].Transporte==0,"Estufa isolada continuou produzindo");
    f.Tubos.Editar(corte);
    f.Tubos.Editar(Tubulacao.Tracar(t,ramal,false));
    f.Tubos.Editar(corte,true);
    Verificar(f.Tubos.Ligada(f.Linha,1),"Caminho alternativo interrompido");
    f.Avancar(8);
    Verificar(f.Linha.Modulos[0].Cultivo>0,"Religação");
    f.Tubos.Editar(new(f.Tubos.Canos),true);
    f=Reabrir(f);
    Verificar(!f.Tubos.Ligada(f.Linha,0),"Rede vazia foi recriada");
    var velho=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    velho.Remove("Tubos");
    var migrado=JsonSerializer.Deserialize<Fazenda>(velho.ToJsonString())!;
    Verificar(migrado.Valida && migrado.Tubos.Ligada(migrado.Linha,1) && migrado.Tubos.Ligada(migrado.Linha,0),"Save anterior");
    migrado.Tubos.Canos.Add(new(new(0,0),new(1,1)));
    Verificar(!migrado.Valida,"Cano diagonal no save");
}
Console.WriteLine("V0.23 · ramais, corte, circuito, retomada e migração OK");

foreach(int fps in new[]{5,15,60,144})
{
    var f=Plantar();
    Equipar(f);
    Aplicar(f.Expandir(new(-27,7,2)));
    f.Tubos.Importar(f.Linha);
    f.Horta.AlternarDestino();
    f.Avancar(18.5);
    Verificar(f.Horta.Enviados==1 && f.Linha.Pendentes==1,"Sem rota a colheita deve aguardar");
    var ponta=f.Esteiras.Porta(f.Linha,1);
    var t=new Junta(-8,5);
    var curva=new Junta(-8,10);
    var corte=f.Esteiras.Editar(RedeCampo.Tracar(t,curva,false));
    f.Esteiras.Editar(RedeCampo.Tracar(curva,ponta,false));
    Verificar(f.Esteiras.Grau(t)==3 && f.Esteiras.Proxima(t)==new Junta(-7,5),"Direção do distribuidor");
    f.Avancar(1);
    Verificar(f.Linha.EmTransito.Count==2,"Duas origens");
    f.Esteiras.Editar(corte,true);
    for(int i=0;i<8*fps;i++) f.Avancar(1.0/fps);
    f=Reabrir(f);
    Verificar(f.Celeiro.Estoque==1 && f.Linha.EmTransito.Count==1 && f.Linha.EmTransito[0].Espera==8,"Reserva interrompida");
    f.Esteiras.Editar(corte);
    f.Avancar(15);
    Verificar(f.Celeiro.Estoque>=2 && f.Horta.Enviados==f.Celeiro.Estoque+f.Linha.EmTransito.Count,"Perda no reencaminhamento");
    var antigo=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    antigo.Remove("Esteiras");
    var salvo=JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!;
    Verificar(salvo.Valida && salvo.Esteiras.Ligada(salvo.Linha,1),"Partida anterior sem rotas");
    f.Esteiras.Editar(new(f.Esteiras.Canos),true);
    Verificar(!Reabrir(f).Esteiras.Ligada(f.Linha,0),"Rede removida reapareceu");
}
Console.WriteLine("V0.24 · distribuidor, reserva, reconexão e migração OK");

foreach(int fps in new[]{5,15,60,144})
{
    // A mesma velocidade por metro em uma rota curta e em outra com desvio.
    double Viagem(params Junta[] pontos)
    {
        var f=Plantar();
        f.Horta.AlternarDestino();
        f.Esteiras.Editar(new(f.Esteiras.Canos),true);
        for(int i=1;i<pontos.Length;i++) f.Esteiras.Editar(RedeCampo.Tracar(pontos[i-1],pontos[i],false));
        int metros=f.Esteiras.Distancia(f.Esteiras.Porta(f.Linha,0));
        double inicio=-1;
        for(int i=0;i<90*fps && f.Celeiro.Estoque==0;i++)
        {
            f.Avancar(1.0/fps);
            if(inicio<0 && f.Linha.EmTransito.Count>0) inicio=f.Linha.EmTransito[0].Inicio;
        }
        Verificar(f.Celeiro.Estoque==1,"Rota sem entrega");
        return metros/(f.Tempo-inicio);
    }
    Junta origem=new(-15,5), doca=new(15,-1);
    double ritmoCurto=Viagem(origem,doca), ritmoLongo=Viagem(origem,new(-15,15),new(15,15),doca);
    Verificar(Math.Abs(ritmoCurto-4)<.2 && Math.Abs(ritmoLongo-4)<.2,$"Velocidade {ritmoCurto} e {ritmoLongo}");

    // Dois ramais convergentes e celeiro fechado, conferidos em cada quadro.
    var f=Plantar();
    Equipar(f);
    Aplicar(f.Expandir(new(-27,7,2)));
    f.Tubos.Importar(f.Linha);
    f.Esteiras.Importar(f.Linha);
    f.Horta.AlternarDestino();
    void Conferir()
    {
        var pos=f.Linha.EmTransito.Select(c=>c.Posicao).ToList();
        Verificar(!pos.Contains(null) && pos.Distinct().Count()==pos.Count,"Duas caixas no mesmo metro");
        Verificar(f.Horta.Enviados==f.Celeiro.Estoque+f.Celeiro.ParaCozinha+f.Celeiro.ParaOficina+pos.Count,"Broto perdido ou duplicado");
        foreach(var c in f.Linha.EmTransito)
            if(c.Anterior is {} a && c.Posicao is {} p) Verificar(Math.Abs(p.X-a.X)+Math.Abs(p.Z-a.Z)<=1,"Salto na esteira");
    }
    for(int i=0;i<300*fps && f.Linha.NaFila<8;i++) { f.Avancar(1.0/fps); Conferir(); }
    Verificar(f.Celeiro.Estoque==12 && f.Linha.NaFila>=8,"A fila não se formou");
    var frente=f.Linha.EmTransito.MinBy(c=>f.Esteiras.Distancia(c.Posicao!.Value))!;
    Verificar(f.Esteiras.Distancia(frente.Posicao!.Value)==0 && frente.Parada,"A fila deve começar na doca");
    int fila=f.Linha.NaFila;
    f=Reabrir(f);
    Verificar(f.Linha.NaFila==fila,"O aviso de fila sumiu ao reabrir");

    // Uma vaga anda a fila sem perder caixas.
    Instalar(f,Tipo.Painel,10);
    Aplicar(f.Ligar(Instalar(f,Tipo.Bomba,11),1));
    f.Avancar(60);
    Conferir();
    Aplicar(f.Ligar(Instalar(f,Tipo.Cozinha,12),1));
    for(int i=0;i<20*fps;i++) { f.Avancar(1.0/fps); Conferir(); }
    Verificar(f.Celeiro.ParaCozinha>0,"A fila não voltou a andar");

    // V0.24 gravava apenas o tempo da viagem.
    var antigo=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    foreach(var c in antigo["Linha"]!["EmTransito"]!.AsArray()) { c!.AsObject().Remove("Posicao"); c.AsObject().Remove("Parada"); }
    int cargas=f.Linha.EmTransito.Count;
    f=JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!;
    Verificar(f.Valida && f.Linha.EmTransito.Count==cargas,"Migração da V0.24");
    f.Avancar(60);
    Verificar(f.Valida && f.Horta.Enviados==f.Celeiro.Estoque+f.Celeiro.ParaCozinha+f.Celeiro.ParaOficina+f.Linha.EmTransito.Count,"Saldo após migração");
}
Console.WriteLine("V0.25 · velocidade por metro, junção, fila, retomada e migração OK");

foreach(int fps in new[]{5,15,60,144})
{
    void Passar(Fazenda f,int segundos) { for(int i=0;i<segundos*fps;i++) { f.Avancar(1.0/fps); } }
    void Saldo(Fazenda f,Insumo tipo,int n) => Verificar(f.Bolsa.Quantidade(tipo)==n,$"{tipo} {f.Bolsa.Quantidade(tipo)}, esperado {n} a {fps}");
    MaquinaMina Posicionar(Fazenda f,Extrator tipo,int x,int z,int giro)
    {
        Aplicar(f.Montar(tipo,new(x,z,giro)));
        return f.Industria.Maquinas[^1];
    }
    void Dar(Fazenda f,params (Insumo tipo,int n)[] itens) { foreach(var (tipo,n) in itens) f.Bolsa.Itens[tipo]=n; }
    // Tudo que existe de um material, em qualquer lugar.
    int Total(Fazenda f,Insumo tipo) => f.Bolsa.Quantidade(tipo)+f.Industria.Volumes.Count(v=>v.Tipo==tipo)+
        f.Industria.Maquinas.Sum(m=>m.Guardado(tipo)+(m.Produto.Tipo==tipo ? m.Saida : 0));

    // Construção: jazida, conflitos, custo e devolução.
    var f=Plantar();
    Verificar(f.Montar(Extrator.Perfuratriz,new(-10,16,0))!=null,"Mina sem bancada");
    Equipar(f);
    Dar(f,(Insumo.Tabua,14),(Insumo.Pedra,14));
    Verificar(f.Montar(Extrator.Perfuratriz,new(-30,10,0))!=null,"Perfuratriz fora da jazida");
    Verificar(f.Montar(Extrator.Montadora,new(-8,13,1))!=null && f.Bolsa.Quantidade(Insumo.Tabua)==14,"Débito sem ferro");
    Verificar(f.Montar(Extrator.Forno,new(-15.5f,13,3))!=null,"Posição fora da grade");
    var broca=Posicionar(f,Extrator.Perfuratriz,-10,16,0);
    Verificar(f.Montar(Extrator.Draga,new(-12,16,0))!=null,"Máquinas sobrepostas");
    var draga=Posicionar(f,Extrator.Draga,-13,16,0);
    var forno=Posicionar(f,Extrator.Forno,-15,13,3);
    Saldo(f,Insumo.Tabua,4);
    Saldo(f,Insumo.Pedra,0);
    Verificar(broca.PortaSaida==new Junta(-11,15) && forno.Entradas[0]==new Junta(-14,14) && forno.PortaSaida==new Junta(-14,12),"Portas giradas");
    Verificar(forno.Falta()==Insumo.Minerio,"Forno sem insumo");

    // Sem esteiras a produção para com a saída cheia e pode ser carregada à mão.
    Passar(f,40);
    Verificar(broca.Saida==4 && broca.Cheia && broca.Progresso==0 && f.Industria.Volumes.Count==0,"Saída cheia");
    Verificar(f.Atender(broca.Id)==(4,0),"Recolher à mão");
    Verificar(f.Atender(forno.Id)==(0,4) && forno.Guardado(Insumo.Minerio)==4,"Abastecer à mão");
    Passar(f,12);
    Verificar(forno.Saida==2 && forno.Guardado(Insumo.Minerio)==2,"Lote manual");

    // Trocar a receita devolve o minério e conserva o progresso.
    Passar(f,6);
    double calor=forno.Progresso;
    Aplicar(f.TrocarReceita(forno.Id));
    Verificar(calor>0 && forno.Progresso==calor && forno.Guardado(Insumo.Minerio)==0 && f.Bolsa.Quantidade(Insumo.Ferro)==2,"Troca de receita");
    Aplicar(f.TrocarReceita(forno.Id));

    // Uma esteira até o forno. Sem destino o item não embarca.
    f.Industria.Tracar(broca.PortaSaida,new(-14,15));
    Passar(f,3);
    Verificar(f.Industria.Volumes.Count==0,"Embarque sem destino");
    f.Industria.Tracar(new(-14,15),forno.Entradas[0]);
    int minerio=Total(f,Insumo.Minerio);
    Passar(f,2);
    Verificar(f.Industria.Volumes.Count>0 && Total(f,Insumo.Minerio)==minerio,"Embarque");
    f=Reabrir(f);
    forno=f.Industria.PorId(forno.Id)!;
    Passar(f,60);
    Verificar(forno.Saida==4 && forno.Cheia,"Forno abastecido por esteira");
    // A areia chega à mesma porta, mas ninguém a aceita.
    Verificar(f.Industria.Maquinas[1].Saida==4 && f.Industria.Volumes.All(v=>v.Tipo==Insumo.Minerio) && f.Industria.Parados>0,"Fila e item sem destino");

    // Remover o trecho devolve a carga. Desmontar devolve o custo.
    int naEsteira=f.Industria.Volumes.Count, bolsa=f.Bolsa.Quantidade(Insumo.Minerio);
    f.Industria.Editar(new(f.Industria.Canos),true);
    f.RecolherVolumes();
    Verificar(f.Industria.Volumes.Count(v=>v.Posicao!=broca.PortaSaida && v.Posicao!=f.Industria.Maquinas[1].PortaSaida)==0,"Item no chão");
    Verificar(f.Bolsa.Quantidade(Insumo.Minerio)+f.Industria.Volumes.Count==bolsa+naEsteira,"Carga perdida ao remover");
    foreach(var m in f.Industria.Maquinas.ToList()) Aplicar(f.Desmontar(m.Id));
    Saldo(f,Insumo.Tabua,14);
    Saldo(f,Insumo.Pedra,14);
    Verificar(f.Industria.Volumes.Count==0 && f.Valida,"Desmontagem");
    f=Reabrir(f);
    Verificar(f.Industria.Maquinas.Count==0,"Mina recriada");

    // Cadeia completa. Sem sobra para a bancada, o minério extra entope a linha dividida com a areia.
    int Produzir(bool dobro)
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Tabua,40),(Insumo.Pedra,60),(Insumo.Ferro,4));
        var a=Posicionar(g,Extrator.Perfuratriz,-10,16,0);
        var s=Posicionar(g,Extrator.Draga,-13,16,0);
        var ferro=Posicionar(g,Extrator.Forno,-20,9,0);
        var vidro=Posicionar(g,Extrator.Forno,-25,9,0);
        Aplicar(g.TrocarReceita(vidro.Id));
        var fim=Posicionar(g,Extrator.Montadora,-22,4,0);
        // Minério e areia dividem a mesma esteira. Cada um sai na porta que o aceita.
        g.Industria.Tracar(a.PortaSaida,new(-17,15),new(-17,8),ferro.Entradas[0],vidro.Entradas[0]);
        g.Industria.Tracar(ferro.PortaSaida,new(-21,5),new(-20,5),fim.Entradas[1]);
        g.Industria.Tracar(vidro.PortaSaida,new(-26,2),new(-21,2),fim.Entradas[0]);
        g.Industria.Tracar(fim.PortaSaida,new(-23,1),new(-6,1),Industria.Doca);
        if(dobro)
        {
            var extra=Posicionar(g,Extrator.Perfuratriz,-10,13,0);
            g.Industria.Tracar(extra.PortaSaida,new(-17,12));
        }
        int areia=0;
        for(int i=0;i<240*fps;i++)
        {
            g.Avancar(1.0/fps);
            var p=g.Industria.Volumes.Select(v=>v.Posicao).ToList();
            Verificar(p.Distinct().Count()==p.Count,"Dois itens no mesmo metro");
            foreach(var v in g.Industria.Volumes)
                Verificar(Math.Abs(v.Posicao.X-v.Anterior.X)+Math.Abs(v.Posicao.Z-v.Anterior.Z)<=1,"Salto na esteira");
            areia=Math.Max(areia,Total(g,Insumo.Areia));
        }
        Verificar(g.Valida && s.Tipo==Extrator.Draga && areia>0,"Cadeia inválida");
        return g.Bolsa.Quantidade(Insumo.Componente);
    }
    int uma=Produzir(false), entupida=Produzir(true);
    Verificar(uma>=10 && entupida>0 && entupida<=uma,$"Uma perfuratriz {uma}, duas {entupida}");
    if(fps==60) Console.WriteLine($"V0.27 · cadeia com dois fornos, {uma} componentes em 240 s desde o início");

    // Duplicar o par perfuratriz e forno em uma linha que termina na bancada dobra o ferro.
    int Fundir(int pares)
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Tabua,40),(Insumo.Pedra,60));
        g.Industria.Tracar(new(-9,15),new(-17,15),new(-17,8),new(-30,8),new(-30,2),new(-6,2),Industria.Doca);
        for(int i=0;i<pares;i++)
        {
            Posicionar(g,Extrator.Perfuratriz,-10-3*i,16,0);
            Posicionar(g,Extrator.Forno,-21-4*i,9,0);
        }
        Passar(g,240);
        return g.Bolsa.Quantidade(Insumo.Ferro);
    }
    int um=Fundir(1), dois=Fundir(2);
    Verificar(um>=24 && dois>=1.8*um,$"Ferro com um par {um}, com dois {dois}");

    // Ramal: máquinas têm preferência e a sobra segue para a bancada.
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Tabua,40),(Insumo.Pedra,60));
        var a=Posicionar(g,Extrator.Perfuratriz,-10,16,0);
        var fundir=Posicionar(g,Extrator.Forno,-15,13,3);
        g.Industria.Tracar(a.PortaSaida,new(-14,15),fundir.Entradas[0]);
        g.Industria.Tracar(new(-12,15),new(-12,11),Industria.Doca);
        Passar(g,26);
        Verificar(g.Bolsa.Quantidade(Insumo.Minerio)==0 && Total(g,Insumo.Minerio)>0,"A bancada passou na frente do forno");
        Passar(g,120);
        Verificar(fundir.Cheia && g.Bolsa.Quantidade(Insumo.Minerio)>0,"A sobra não chegou à bancada");
        // Redesenhar no sentido oposto inverte o trecho.
        g.Industria.Tracar(new(-14,15),new(-12,15));
        Verificar(!g.Industria.TemRota(new(-14,15),Insumo.Ferro) || g.Industria.Destino(Cano.Entre(new(-14,15),new(-13,15)))==new Junta(-13,15),"Sentido da esteira");
        // Uma estufa não pode ocupar a linha.
        Verificar(!g.Industria.Livre(new(-12,12,0)) && g.Industria.Livre(new(-30,-10,0)),"Estufa sobre a esteira");
    }

    // Os motores agora vêm da pesquisa.
    Dar(f,(Insumo.Componente,10),(Insumo.Tabua,40),(Insumo.Pedra,40));
    f.Pesquisa.Inspirar(15);
    Aplicar(f.Pesquisar(Descoberta.Motores));
    Saldo(f,Insumo.Componente,0);
    f=Reabrir(f);
    var rapida=Posicionar(f,Extrator.Draga,-13,16,0);
    Passar(f,7);
    Verificar(rapida.Saida==2,"Motores");

    // Partida da V0.26 com a mina fixa.
    var velha=Plantar();
    Equipar(velha);
    Dar(velha,(Insumo.Ferro,6),(Insumo.Vidro,3));
    var no=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(velha))!.AsObject();
    Verificar(no.Remove("Industria"),"Campo Industria ausente");
    foreach(var nome in new[]{"Perfuratriz","Draga","Forno","Montadora"})
        no["Bolsa"]![nome]=System.Text.Json.Nodes.JsonNode.Parse("{\"Instalada\":true,\"Ligada\":true,\"Progresso\":7.5}");
    no["Bolsa"]!["FundirVidro"]=true;
    var nova=JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!;
    Verificar(nova.Valida && nova.Industria.Maquinas.Count==4 && nova.Industria.Maquinas[2].Segunda && nova.Industria.Maquinas[0].Progresso==7.5,"Migração da V0.26");
    Passar(nova,60);
    Verificar(nova.Bolsa.Quantidade(Insumo.Minerio)>0 && Total(nova,Insumo.Vidro)>3,"A mina migrada parou");
    Aplicar(nova.TrocarReceita(nova.Industria.Maquinas[2].Id));
    Passar(nova,120);
    Verificar(nova.Bolsa.Quantidade(Insumo.Componente)>0,"A linha migrada não monta componentes");
    var texto=JsonSerializer.Serialize(nova);
    Verificar(!texto.Contains("FundirVidro") && Reabrir(nova).Industria.Maquinas.Count==4,"Mina antiga gravada de novo");

    // Uma partida da V0.25 não conhece a mina.
    var antigo=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Plantar()))!.AsObject();
    foreach(var campo in new[]{"Motores"}) Verificar(antigo["Bolsa"]!.AsObject().Remove(campo),"Campo ausente "+campo);
    antigo.Remove("Industria");
    antigo["Celeiro"]!.AsObject().Remove("Rapido");
    var migrada=JsonSerializer.Deserialize<Fazenda>(antigo.ToJsonString())!;
    Verificar(migrada.Valida && migrada.Industria.Maquinas.Count==0 && migrada.Industria.Canos.Count==0 && migrada.Celeiro.Intervalo==4,"Migração da V0.25");
}
Console.WriteLine("V0.27 · máquinas, esteiras com sentido, preferência, devolução e migração OK");
{
    // A vazão do celeiro para a cozinha dobra, inclusive com uma caixa no meio do caminho.
    int Entregues(bool rapido)
    {
        var f=Plantar();
        f.Horta.AlternarDestino();
        Instalar(f,Tipo.Painel,10);
        Aplicar(f.Ligar(Instalar(f,Tipo.Bomba,11),1));
        f.Avancar(170);
        foreach(int casa in new[]{12,13,14}) Aplicar(f.Ligar(Instalar(f,Tipo.Cozinha,casa),1));
        f.Avancar(2);
        double espera=f.Celeiro.Espera;
        if(rapido)
        {
            f.Bolsa.Itens[Insumo.Componente]=5;
            f.Pesquisa.Inspirar(30);
            Aplicar(f.Pesquisar(Descoberta.SaidaRapida));
            Verificar(espera>0 && f.Celeiro.Espera==espera/2 && f.Valida,"Caixa em viagem na melhoria");
        }
        f.Avancar(20);
        return f.Celeiro.ParaCozinha;
    }
    int vazaoAntes=Entregues(false), vazaoDepois=Entregues(true);
    Verificar(vazaoAntes==5 && vazaoDepois>=10,$"Vazão {vazaoAntes} e {vazaoDepois}");
}
Console.WriteLine("V0.26 · vazão do celeiro OK");

foreach(int fps in new[]{5,15,60,144})
{
    void Dar(Fazenda f,params (Insumo tipo,int n)[] itens) { foreach(var (tipo,n) in itens) f.Bolsa.Itens[tipo]=n; }
    int Pecas(Fazenda f) => f.Bolsa.Quantidade(Insumo.Componente);
    Fazenda Rica()
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Tabua,80),(Insumo.Pedra,90),(Insumo.Componente,90));
        g.Pesquisa.Inspirar(270);
        return g;
    }

    // Dois custos, pré-requisito e débito único.
    var f=Plantar();
    Equipar(f);
    int antes=f.Pesquisa.Inspiracao;
    f.Pesquisa.Inspirar(30-antes);
    Verificar(f.Pesquisar(Descoberta.SaidaRapida)=="Falta 5 componentes." && f.Pesquisa.Inspiracao==30 && !f.Celeiro.Rapido,"Pesquisa sem componentes");
    Dar(f,(Insumo.Componente,60));
    Verificar(f.Pesquisar(Descoberta.PostoTroca)=="Requer saída rápida." && f.Pesquisar(Descoberta.EsteiraElevada)!=null,"Pré-requisito");
    Aplicar(f.Pesquisar(Descoberta.SaidaRapida));
    Verificar(f.Celeiro.Intervalo==2 && f.Pesquisa.Inspiracao==0 && Pecas(f)==55,"Débito da saída rápida");
    Verificar(f.Pesquisar(Descoberta.SaidaRapida)!=null && Pecas(f)==55,"Descoberta repetida");
    Verificar(f.Pesquisar(Descoberta.Motores)=="Falta 15 de inspiração." && Pecas(f)==55,"Pesquisa sem inspiração");
    f=Reabrir(f);
    Verificar(f.Pesquisa.Tem(Descoberta.SaidaRapida) && f.Pesquisa.Total==1,"Descoberta não gravada");

    // Tudo cabe em uma partida e os totais batem com a tabela.
    var tudo=Rica();
    int sobra=tudo.Pesquisa.Inspiracao-270;
    foreach(var d in Pesquisa.Todas) Aplicar(tudo.Pesquisar(d));
    Verificar(tudo.Pesquisa.Inspiracao==sobra && Pecas(tudo)==0 && Reabrir(tudo).Pesquisa.Total==6,"Soma da árvore");

    // Entregas geram inspiração e o brinquedo mecânico rende o triplo.
    foreach(bool mecanico in new[]{false,true})
    {
        // A campanha concluída tem cozinhas e oficinas em produção.
        var g=JsonSerializer.Deserialize<Fazenda>(emProducao)!;
        g.Pesquisa.Inspirar(-g.Pesquisa.Inspiracao+30);
        if(mecanico) { Dar(g,(Insumo.Componente,13)); Aplicar(g.Pesquisar(Descoberta.BrinquedoMecanico)); }
        else g.Pesquisa.Inspirar(-30);
        int jaBrinquedos=g.Brinquedos, jaRacoes=g.Refeicoes;
        for(int i=0;i<180*fps;i++) { g.Avancar(1.0/fps); if(i==40*fps) g=Reabrir(g); }
        int feitos=g.Brinquedos-jaBrinquedos, racoes=g.Refeicoes-jaRacoes;
        Verificar(feitos>=4 && racoes>=4,"A campanha parou");
        // Três peças viram três mecânicos. Sem peças a oficina segue com o comum.
        int espera=racoes*2+feitos*3+(mecanico ? 3*6 : 0);
        Verificar(g.Pesquisa.Inspiracao==espera && g.Valida,$"Inspiração {g.Pesquisa.Inspiracao}, esperada {espera}");
        Verificar(!mecanico || Pecas(g)==0,"Componente do brinquedo");
    }

    // Posto de troca: só os vendidos contam e o crédito some na mesma proporção.
    var posto=Rica();
    Aplicar(posto.Pesquisar(Descoberta.SaidaRapida));
    Aplicar(posto.Pesquisar(Descoberta.PostoTroca));
    int pecas=Pecas(posto), creditos=posto.Creditos, brotos=0;
    if(posto.Horta.EnviarRede) posto.Horta.AlternarDestino();
    while(brotos<30 && posto.Tempo<4000)
    {
        int c=posto.Horta.Colheitas;
        posto.Avancar(.25);
        brotos+=posto.Horta.Colheitas-c;
        if(posto.Tempo%50==0) posto=Reabrir(posto);
    }
    int recebidos=(Pecas(posto)-pecas)*12+posto.Pesquisa.Brotos;
    Verificar(brotos>=30 && recebidos==brotos && posto.Creditos==creditos,$"Troca de {brotos}, contados {recebidos}");
    posto.Pesquisa.AlternarTroca();
    Verificar(!posto.Pesquisa.Trocar && Reabrir(posto).Valida,"Troca desligada");

    // Separador: o portão reserva a saída para um tipo e recusa os outros.
    {
        var g=Rica();
        Aplicar(g.Pesquisar(Descoberta.Motores));
        Verificar(Reabrir(g).Valida,"Partida sem separador");
        Aplicar(g.Pesquisar(Descoberta.Separador));
        g.Industria.Tracar(new(-20,12),new(-16,12),new(-16,11),Industria.Doca);
        g.Industria.Tracar(new(-16,12),new(-16,13),new(-6,13),Industria.Doca);
        var norte=Cano.Entre(new(-16,12),new(-16,13));
        g.Industria.Filtrar(norte,Insumo.Vidro);
        Verificar(g.Industria.Filtrado(norte)==Insumo.Vidro,"Filtro");
        void Soltar(Insumo t) => g.Industria.Volumes.Add(new(t) { Posicao=new(-20,12), Anterior=new(-20,12) });
        for(int i=0;i<6;i++)
        {
            Soltar(i%2==0 ? Insumo.Vidro : Insumo.Ferro);
            for(int k=0;k<4;k++)
            {
                g.Avancar(1);
                foreach(var v in g.Industria.Volumes)
                {
                    if(v.Posicao.Z==13) Verificar(v.Tipo==Insumo.Vidro,"Ferro passou pelo portão de vidro");
                    if(v.Posicao.Z==11 && v.Posicao.X<-6) Verificar(v.Tipo==Insumo.Ferro,"Vidro desviou do portão");
                }
            }
        }
        g=Reabrir(g);
        Verificar(g.Industria.Filtrado(norte)==Insumo.Vidro,"Filtro não gravado");
        int vidro=g.Bolsa.Quantidade(Insumo.Vidro)+g.Industria.Volumes.Count(v=>v.Tipo==Insumo.Vidro);
        Verificar(vidro==3,$"Vidro perdido {vidro}");
        g.Industria.Editar([norte],true);
        Verificar(g.Industria.Filtros.Count==0,"Filtro sem esteira");
    }

    // Esteira elevada: duas linhas no mesmo metro, sem trocar carga.
    {
        var g=Rica();
        Aplicar(g.Pesquisar(Descoberta.BrinquedoMecanico));
        Aplicar(g.Pesquisar(Descoberta.EsteiraElevada));
        // A linha do chão termina longe da bancada. A de cima cruza e segue até a doca.
        g.Industria.Tracar(new(-14,7),new(-14,16));
        g.Industria.Tracar(new(-20,11),new(-16,11));
        g.Industria.Tracar(new(-12,11),Industria.Doca);
        Verificar(g.Industria.Elevar(new(-16,11),new(-15,11))!=null && g.Industria.Elevar(new(-16,11),new(-12,12))!=null &&
            g.Industria.Elevar(new(-20,11),new(-6,11))!=null && g.Industria.Elevar(new(-16,11),new(-13,11))!=null,"Medidas da elevada");
        Aplicar(g.Industria.Elevar(new(-16,11),new(-12,11)));
        Verificar(g.Industria.Elevar(new(-14,9),new(-14,13))!=null,"Elevadas cruzadas");
        Aplicar(g.Industria.Elevar(new(-12,11),new(-16,11)));
        Verificar(g.Industria.Elevadas.Count==1 && !g.Industria.TemRota(new(-20,11),Insumo.Ferro),"Redesenhar inverte a elevada");
        Aplicar(g.Industria.Elevar(new(-16,11),new(-12,11)));
        Verificar(g.Industria.TemRota(new(-20,11),Insumo.Ferro) && !g.Industria.TemRota(new(-14,7),Insumo.Ferro),"Rota pela elevada");
        // Um item parado no chão, no metro do cruzamento, não atrapalha quem passa por cima.
        g.Industria.Volumes.Add(new(Insumo.Vidro) { Posicao=new(-14,11), Anterior=new(-14,11) });
        for(int i=0;i<3;i++)
            g.Industria.Volumes.Add(new(Insumo.Ferro) { Posicao=new(-20+i,11), Anterior=new(-20+i,11) });
        bool cruzou=false;
        for(int i=0;i<20*fps;i++)
        {
            g.Avancar(1.0/fps);
            cruzou|=g.Industria.Volumes.Count(v=>v.Posicao==new Junta(-14,11))==2;
            if(i==7*fps) { Verificar(g.Industria.Volumes.Any(v=>v.Alto),"Ninguém subiu"); g=Reabrir(g); }
        }
        Verificar(cruzou && g.Bolsa.Quantidade(Insumo.Ferro)==3,$"Ferro entregue {g.Bolsa.Quantidade(Insumo.Ferro)}");
        Verificar(g.Industria.Volumes.Count==1 && !g.Industria.Volumes[0].Alto,"O vidro do chão se moveu");
        // Remover a elevada devolve o que estava em cima.
        g.Industria.Volumes.Add(new(Insumo.Ferro) { Posicao=new(-14,11), Anterior=new(-14,11), Alto=true });
        g.Industria.Baixar(g.Industria.Elevadas[0]);
        g.RecolherVolumes();
        Verificar(g.Bolsa.Quantidade(Insumo.Ferro)==4 && g.Industria.Volumes.Count==1 && g.Valida,"Carga da elevada");
        var guardada=g.Industria.Copiar();
        Aplicar(g.Industria.Elevar(new(-16,11),new(-12,11)));
        g.Industria.Repor(guardada);
        Verificar(g.Industria.Elevadas.Count==0,"Desfazer elevada");
    }

    // Uma partida da V0.27 guarda as melhorias compradas e recebe até 60 pelas entregas antigas.
    foreach(bool melhorada in new[]{false,true})
    {
        var velha=Plantar();
        Equipar(velha);
        if(melhorada)
        {
            Dar(velha,(Insumo.Componente,15));
            velha.Pesquisa.Inspirar(60);
            Aplicar(velha.Pesquisar(Descoberta.SaidaRapida));
            Aplicar(velha.Pesquisar(Descoberta.Motores));
        }
        int entregas=velha.Refeicoes*2+velha.Brinquedos*3;
        var no=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(velha))!.AsObject();
        Verificar(no.Remove("Pesquisa") && no["Industria"]!.AsObject().Remove("Filtros") && no["Industria"]!.AsObject().Remove("Elevadas"),"Campos da V0.28");
        foreach(var m in no["Maquinas"]!.AsArray()) m!.AsObject().Remove("Mecanicos");
        var nova=JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!;
        Verificar(nova.Valida && nova.Pesquisa.Total==(melhorada ? 2 : 0) && nova.Pesquisa.Inspiracao==Math.Min(60,entregas),"Migração da V0.27");
        no["Refeicoes"]=9999;
        nova=JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!;
        Verificar(nova.Pesquisa.Inspiracao==60 && Reabrir(nova).Pesquisa.Inspiracao==60,"Teto das entregas antigas");
    }

    // Arquivos incoerentes são recusados.
    void Recusar(string motivo,Action<System.Text.Json.Nodes.JsonObject> estragar)
    {
        var no=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(Plantar()))!.AsObject();
        estragar(no);
        bool aceita;
        try { aceita=JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!.Valida; }
        catch(JsonException) { aceita=false; }
        Verificar(!aceita,"Gravação aceita: "+motivo);
    }
    Recusar("inspiração negativa",n=>n["Pesquisa"]!["Inspiracao"]=-1);
    Recusar("segunda descoberta sem a primeira",n=>n["Pesquisa"]!["Feitas"]=System.Text.Json.Nodes.JsonNode.Parse("[3]"));
    Recusar("motores sem efeito",n=>n["Pesquisa"]!["Feitas"]=System.Text.Json.Nodes.JsonNode.Parse("[2]"));
    Recusar("troca sem o posto",n=>n["Pesquisa"]!["Trocar"]=true);
    Recusar("pesquisa nula",n=>n["Pesquisa"]=null);
    Recusar("elevada sem pesquisa",n=>n["Industria"]!["Elevadas"]=System.Text.Json.Nodes.JsonNode.Parse("[{\"De\":{\"X\":-16,\"Z\":11},\"Para\":{\"X\":-12,\"Z\":11}}]"));
}
Console.WriteLine("V0.28 · dois custos, pré-requisitos, troca, brinquedo mecânico, separador, elevada e migração OK");

// Água da casa: a tigela enche pelo poço ou pela bomba da grade, e cinco Mochis se revezam.
static List<Cano> RamalDaCasa() => [.. Tubulacao.Tracar(Tubulacao.Poco, Tubulacao.Casa with { Z = Tubulacao.Poco.Z }, false),
    .. Tubulacao.Tracar(Tubulacao.Casa with { Z = Tubulacao.Poco.Z }, Tubulacao.Casa, true)];

foreach (int fps in new[] { 5, 15, 60, 144 })
{
    var f = Plantar();
    // O último quadro completa o tempo pedido, qualquer que seja a taxa.
    void Rodar(double segundos)
    {
        int quadros = (int)(segundos * fps);
        for (int i = 0; i < quadros; i++) f.Avancar(1.0 / fps);
        f.Avancar(segundos - quadros / (double)fps);
    }
    Rodar(10);
    Verificar(!Bebedouro.Ligado(f) && f.Bebedouro is { Agua: 0, Goles: 0, Transporte: 0 } && f.Horta.Cultivo > 0, "Casa abastecida sem tubo");
    f.Tubos.Editar(RamalDaCasa());
    Verificar(Bebedouro.Ligado(f) && f.Tubos.Ligada(f.Linha, 0) && f.Tubos.Grau(Tubulacao.Poco) == 2, "Ramal da casa");
    Rodar(7.75);
    Verificar(f.Bebedouro is { Agua: 0, Transporte: 7.75 }, "Água na tigela antes de percorrer o tubo");
    f = Reabrir(f);
    Rodar(.25);
    Verificar(f.Bebedouro is { Agua: 1, Transporte: 0, Goles: 0 }, "Primeira porção");
    // A sede espera em 11 s com a tigela vazia. Faltam os 9 s da visita.
    Verificar(f.Bebedouro.Espera == Bebedouro.Sede - Bebedouro.Visita, $"Espera {f.Bebedouro.Espera}");
    Rodar(8.75);
    Verificar(f.Bebedouro is { Goles: 0, Agua: 2, Vez: 0 }, "Bebeu antes de chegar");
    f = Reabrir(f);
    Rodar(.25);
    Verificar(f.Bebedouro is { Goles: 1, Agua: 1, Espera: 0, Vez: 1 }, "Primeiro gole");

    // Cortar o ramal esvazia o cano. O que já chegou continua servindo.
    f.Tubos.Editar(Tubulacao.Tracar(Tubulacao.Casa, Tubulacao.Casa with { Z = 3 }, true), true);
    Rodar(.25);
    Verificar(!Bebedouro.Ligado(f) && f.Bebedouro is { Transporte: 0, Agua: 1 }, "Cano cortado");
    Rodar(60);
    Verificar(f.Bebedouro is { Goles: 2, Agua: 0 } && f.Bebedouro.Espera == 11 && f.Valida, "Mochi bebeu de tigela vazia");
}
foreach (int fps in new[] { 5, 15, 60, 144 })
{
    // Um ciclo inteiro de tempo: a tigela cheia atravessa os 20 s de chuva.
    var f = Plantar();
    f.Tubos.Editar(RamalDaCasa());
    int cheia = 0;
    for (int i = 1; i <= 80 * fps; i++)
    {
        f.Avancar(1.0 / fps);
        cheia = Math.Max(cheia, f.Bebedouro.Agua);
    }
    int antes = f.Bebedouro.Agua, goles = f.Bebedouro.Goles, ideias = f.Pesquisa.Inspiracao;
    Verificar(f.Chuva && antes == Bebedouro.Capacidade - 1 && cheia == Bebedouro.Capacidade && goles == 4 && ideias == 0, $"Tigela {antes}/{cheia}, {goles} goles a {fps} FPS");
    for (int i = 0; i < 20 * fps; i++) f.Avancar(1.0 / fps);
    // Sem sol nada chega, e o quinto gole fecha a rodada.
    Verificar(!f.Chuva && f.Bebedouro.Goles == 5 && f.Bebedouro.Agua == antes - 1 && f.Bebedouro.Vez == 0, "Chuva encheu a tigela");
    Verificar(f.Pesquisa.Inspiracao == Pesquisa.PorRodada && f.Refeicoes == 0 && f.Valida, "Inspiração da rodada");
    // Desligada, a bomba guarda o lote que estava no caminho.
    f.Avancar(3);
    double caminho = f.Bebedouro.Transporte;
    f.Horta.UsarPoco();
    f = Reabrir(f);
    f.Avancar(10);
    Verificar(caminho > 0 && f.Bebedouro.Transporte == caminho && !f.Bebedouro.Enchendo(f, false), "Bomba desligada");
}
{
    // A bomba da grade enche a mesma tigela pelo abrigo. O excesso não transborda.
    var f = new Fazenda();
    Instalar(f, Tipo.Painel, 10);
    Aplicar(f.Ligar(Instalar(f, Tipo.Bomba, 11), 1));
    f.Avancar(18);
    Verificar(f.Agua == 4 && f.Bebedouro is { Agua: 4, Goles: 0 } && !Bebedouro.Ligado(f), "Abrigo sem água na tigela");
    f.Avancar(42);
    Verificar(f.Agua == 15 && f.Bebedouro is { Agua: 4, Goles: 3, Recebida: 7 } && Reabrir(f).Bebedouro.Recebida == 7, "Tigela transbordou");

    // A V0.28 não gravava a tigela. Ela começa vazia e sem ligação.
    var no = System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
    Verificar(no.Remove("Bebedouro"), "Campo da V0.29");
    var velha = JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!;
    Verificar(velha.Valida && velha.Bebedouro is { Agua: 0, Goles: 0 } && velha.Agua == 15, "Migração da V0.28");

    void Recusar(string motivo, string bebedouro)
    {
        no["Bebedouro"] = System.Text.Json.Nodes.JsonNode.Parse(bebedouro);
        bool aceita;
        try { aceita = JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!.Valida; }
        catch (JsonException) { aceita = false; }
        Verificar(!aceita, "Gravação aceita: " + motivo);
    }
    Recusar("tigela nula", "null");
    Recusar("tigela além da borda", "{\"Agua\":5}");
    Recusar("água negativa", "{\"Agua\":-1}");
    Recusar("goles negativos", "{\"Goles\":-1}");
    Recusar("cano além do percurso", "{\"Transporte\":8}");
    Recusar("sede vencida", "{\"Agua\":1,\"Espera\":20}");
    Recusar("visita à tigela vazia", "{\"Espera\":12}");
}

// Planta da casa: da porta da frente se chega a todos os cômodos, à varanda e ao quintal.
{
    const float passo = .05f;
    static (int, int) Casa(float x, float z) => ((int)MathF.Round(x / passo), (int)MathF.Round(z / passo));
    var vistos = new HashSet<(int, int)>();
    var fila = new Queue<(int X, int Z)>();
    void Visitar((int X, int Z) c)
    {
        if (PlantaBaixa.Livre(c.X * passo, c.Z * passo) && vistos.Add(c)) fila.Enqueue(c);
    }
    Visitar(Casa(PlantaBaixa.Passagem, 4.3f));
    while (fila.TryDequeue(out var c))
        foreach (var (x, z) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Visitar((c.X + x, c.Z + z));
    foreach (var (nome, x, z) in new[] { ("sala", .68f, 3.22f), ("retomada da partida", -.87f, 3.26f), ("cozinha", -3, 0f), ("passagem do quarto", 4.6f, 0),
        ("quarto dos Mochis", 7.6f, 0), ("lado do bebedouro", 7.4f, -2.4f), ("porta dos fundos", 1.8f, -4), ("varanda", 1.8f, -5.7f),
        ("canto da varanda", -3.2f, -5.9f), ("quintal", 1.8f, -7) })
        Verificar(vistos.Contains(Casa(x, z)), "Sem caminho até " + nome);

    // Posições que a V0.28 podia gravar dentro de casa.
    static bool Antiga(float x, float z)
    {
        if (z > 4 || z < -6.32f) return false;
        if (z < -3.64f) return z > -4.36f ? x > 1.14f && x < 2.46f : MathF.Abs(x) < 4.1f && (z > -5.45f || MathF.Abs(x) < 3.41f);
        if (z > 3.61f) return MathF.Abs(x - 1.8f) < .66f;
        if (x < -4.16f || x > 12.14f) return false;
        return MathF.Abs(x - 4.6f) >= .42f || MathF.Abs(z) < .94f;
    }
    int lidas = 0;
    for (float x = -5; x <= 13; x += .07f)
        for (float z = -7; z <= 4.4f; z += .07f)
        {
            if (!Antiga(x, z)) continue;
            lidas++;
            Verificar(PlantaBaixa.Dentro(x, z), $"Gravação antiga recusada em {x}, {z}");
            // Onde agora existe um móvel, o jogador aparece ao lado dele.
            Verificar(PlantaBaixa.MaisPerto(x, z, PlantaBaixa.Livre) is {} perto && PlantaBaixa.Livre(perto.X, perto.Z) &&
                MathF.Sqrt((perto.X - x) * (perto.X - x) + (perto.Z - z) * (perto.Z - z)) < 1.7f, $"Preso no móvel em {x}, {z}");
        }
    Verificar(lidas > 10000 && PlantaBaixa.MaisPerto(.68f, 3.22f, PlantaBaixa.Livre) == (.68f, 3.22f), "Varredura da planta");
    Verificar(PlantaBaixa.MaisPerto(0, 0, (_, _) => false) == null, "Lugar livre inventado");
}
Console.WriteLine("V0.29 · água da casa, rodízio, chuva, grade, migração e planta da casa OK");

foreach(int fps in new[]{5,15,60,144})
{
    void Passar(Fazenda f,int segundos) { for(int i=0;i<segundos*fps;i++) f.Avancar(1.0/fps); }
    void Dar(Fazenda f,params (Insumo tipo,int n)[] itens) { foreach(var (tipo,n) in itens) f.Bolsa.Itens[tipo]=n; }
    int Tem(Fazenda f,Insumo tipo) => f.Bolsa.Quantidade(tipo);
    Fazenda Rica()
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Tabua,200),(Insumo.Pedra,200),(Insumo.Ferro,200),(Insumo.Vidro,200),(Insumo.Componente,60));
        return g;
    }
    MaquinaMina Por(Fazenda f,Extrator tipo,Terreno t,bool segunda=false)
    {
        Aplicar(f.Montar(tipo,t));
        var m=f.Industria.Maquinas[^1];
        if(segunda) Aplicar(f.TrocarReceita(m.Id));
        return m;
    }
    // Um tipo em qualquer lugar da fazenda, inclusive no gancho da ponte.
    int Total(Fazenda f,Insumo tipo) => Tem(f,tipo)+f.Industria.Volumes.Count(v=>v.Tipo==tipo)+f.Mesa.Quantidade(tipo)+
        f.Industria.Maquinas.Append(f.Industria.Moinho).Sum(m=>m.Armazena ? m.Guardado(tipo) : m.Guardado(tipo)+(m.Produto.Tipo==tipo ? m.Saida : 0))+
        f.Industria.Galpoes.Sum(g=>g.Quantidade(tipo)+(g.Ponte is { Carga: >0 } v && v.Tipo==tipo ? v.Carga : 0))+
        (tipo==Insumo.Trigo ? f.Industria.Lavouras.Sum(l=>l.Saida) : 0);

    // Galpão: custo, espaço, vagas e desmontagem.
    var f=Rica();
    Verificar(f.PodeMontar(Extrator.Padaria,new(-40,0,0))!=null,"Padaria ao ar livre");
    Aplicar(f.Erguer(new(-40,0,0)));
    var g=f.Industria.Galpoes[0];
    Verificar(Tem(f,Insumo.Tabua)==188 && Tem(f,Insumo.Vidro)==188 && Tem(f,Insumo.Ferro)==192,"Custo do galpão");
    Verificar(g.Entrada==new Junta(-33,-6) && g.Saida==new Junta(-47,-6),"Portas do galpão");
    Verificar(f.PodeErguer(new(-52,8,0))!=null && f.PodeErguer(new(-60,0,0))==null && f.PodeExpandir(new(-40,6,0))!=null,"Espaço do galpão");
    Verificar(f.PodeMontar(Extrator.Forno,new(-33,-7,0))!=null && f.PodeMontar(Extrator.Forno,new(-40,0,0))!=null,"Máquina na porta ou no corredor");
    var forno=Por(f,Extrator.Forno,new(g.Vaga(4).X,g.Vaga(4).Z,0));
    Verificar(forno.Galpao==g.Id && forno.Local==g.Vaga(4) && forno.Local.Giro==2 && forno.Portas.Length==0,"A vaga define a posição");
    Verificar(f.Montar(Extrator.Forno,g.Vaga(4))!=null && f.Montar(Extrator.Silo,g.Vaga(0))!=null,"Vaga ocupada ou tipo errado");
    Verificar(f.Demolir(g.Id)!=null,"Galpão com máquinas");
    Aplicar(f.Desmontar(forno.Id));
    Aplicar(f.Demolir(g.Id));
    Verificar(Tem(f,Insumo.Vidro)==200 && f.Industria.Galpoes.Count==0 && Reabrir(f).Valida,"Devolução do galpão");
    foreach(int giro in new[]{0,1,2,3})
    {
        var h=new Galpao { Id=1,Local=new(-60,-5,giro) };
        for(int i=0;i<Galpao.Vagas;i++)
        {
            var m=new MaquinaMina { Id=2+i,Tipo=Extrator.Montadora,Local=h.Vaga(i),Galpao=1 };
            Verificar(h.Planta.Tem(m.Planta.X0,m.Planta.Z0) && h.Planta.Tem(m.Planta.X1,m.Planta.Z1),"Vaga fora do galpão");
        }
        Verificar(!h.Planta.Tem(h.Entrada) && !h.Planta.Tem(h.Saida) && h.Planta.Tem(h.Entrada,1.1f) && h.Planta.Tem(h.Saida,1.1f),"Porta longe da parede");
    }

    // A ponte liga as máquinas: minério e areia entram pela mesma esteira e saem componentes.
    int Fabricar(bool reabrir)
    {
        var j=Rica();
        Aplicar(j.Erguer(new(-40,0,0)));
        var casa=j.Industria.Galpoes[0];
        Por(j,Extrator.Forno,casa.Vaga(0));
        Por(j,Extrator.Forno,casa.Vaga(1),true);
        Por(j,Extrator.Forno,casa.Vaga(2));
        Por(j,Extrator.Montadora,casa.Vaga(3));
        j.Industria.Tracar(new(-20,-6),casa.Entrada);
        j.Industria.Tracar(casa.Saida,new(-50,-6));
        j.Industria.Tracar(new(-50,-6),new(-50,11),Industria.Doca);
        int minerio=0, areia=0, antes=Tem(j,Insumo.Componente);
        for(int s=0;s<300;s++)
        {
            // Um item por segundo, dois de minério para cada um de areia.
            var tipo=s%3==2 ? Insumo.Areia : Insumo.Minerio;
            var inicio=new Junta(-20,-6);
            if(!j.Industria.Volumes.Exists(v=>v.Posicao==inicio))
            {
                j.Industria.Volumes.Add(new(tipo) { Posicao=inicio,Anterior=inicio });
                if(tipo==Insumo.Areia) areia++; else minerio++;
            }
            Passar(j,1);
            if(reabrir && s%7==0) j=Reabrir(j);
            casa=j.Industria.Galpoes[0];
            // Nada se perde: cada minério vira um ferro e cada areia vira um vidro.
            var montadora=j.Industria.Maquinas[3];
            int componentes=Total(j,Insumo.Componente)-antes;
            Verificar(Total(j,Insumo.Minerio)+Total(j,Insumo.Ferro)-(200-8-4)+2*componentes==minerio,$"Ferro perdido no galpão em {s} s");
            Verificar(Total(j,Insumo.Areia)+Total(j,Insumo.Vidro)-(200-12)+componentes==areia,$"Vidro perdido no galpão em {s} s");
            Verificar(casa.Ponte is not {} p || p.Carga<=Galpao.Carga,"Carga da ponte");
        }
        Verificar(j.Industria.Parados==0,"A linha mista travou");
        return Tem(j,Insumo.Componente)-antes;
    }
    int feitos=Fabricar(false);
    Verificar(feitos>=14 && feitos==Fabricar(true),$"Componentes do galpão {feitos}");
    if(fps==60) Console.WriteLine($"V0.30 · galpão com quatro máquinas, {feitos} componentes em 300 s");

    // Sem lugar no balcão, a sobra vai para o inventário e a linha não para.
    {
        var j=Rica();
        Aplicar(j.Erguer(new(-40,0,0)));
        Por(j,Extrator.Forno,j.Industria.Galpoes[0].Vaga(0));
        j.Industria.Tracar(new(-30,-6),j.Industria.Galpoes[0].Entrada);
        for(int s=0;s<120;s++)
        {
            j.Industria.Volumes.Add(new(Insumo.Minerio) { Posicao=new(-30,-6),Anterior=new(-30,-6) });
            Passar(j,1);
        }
        Verificar(j.Industria.Parados==0 && Tem(j,Insumo.Minerio)>30 && j.Industria.Galpoes[0].Quantidade(Insumo.Minerio)>=8,"Sobra do galpão");
        Verificar(!j.Industria.TemRota(new(-30,-6),Insumo.Areia),"O galpão aceitou um item que ninguém usa");
        // Desmontar a máquina no meio de uma viagem não perde a carga.
        int viagem=0;
        while(j.Industria.Galpoes[0].Ponte is not { Carga: >0 } && viagem++<2000) j.Avancar(1.0/fps);
        int antes=Total(j,Insumo.Minerio);
        Aplicar(j.Desmontar(j.Industria.Maquinas[0].Id));
        Passar(j,10);
        Verificar(viagem<2000 && Total(j,Insumo.Minerio)==antes && j.Industria.Galpoes[0].Ponte==null && Reabrir(j).Valida,"Carga perdida na viagem");
    }

    // Torre: usa apenas o que a grade jogaria fora. A grade não muda em nada.
    {
        var sem=JsonSerializer.Deserialize<Fazenda>(emProducao)!;
        var com=JsonSerializer.Deserialize<Fazenda>(emProducao)!;
        foreach(var x in new[]{sem,com})
        {
            if(!x.Bolsa.Construida) Equipar(x);
            Dar(x,(Insumo.Vidro,60),(Insumo.Ferro,60),(Insumo.Componente,0));
            if(x.Pesquisa.Trocar) x.Pesquisa.AlternarTroca();
        }
        Dar(com,(Insumo.Componente,12));
        for(int i=0;i<3;i++) Por(com,Extrator.Torre,new(-40-6*i,-10,0));
        for(int i=0;i<240*fps;i++)
        {
            sem.Avancar(1.0/fps);
            com.Avancar(1.0/fps);
            Verificar(sem.Energia==com.Energia && sem.Refeicoes==com.Refeicoes && sem.Brinquedos==com.Brinquedos && sem.Agua==com.Agua,"A torre tirou energia da grade");
        }
    }
    {
        var j=Rica();
        var torre=Por(j,Extrator.Torre,new(-40,0,0));
        Verificar(torre.PortaSaida==new Junta(-40,-2) && j.PodeMontar(Extrator.Forno,new(-40,-3,0))!=null,"Saída da torre");
        Passar(j,60);
        Verificar(torre.Progresso==0 && torre.Saida==0 && j.Industria.Luz==0,"Torre sem painel");
        Aplicar(j.Instalar(Tipo.Painel,0));
        while(j.Tempo%100!=0) j.Avancar(.25);
        // Segundos de luz que uma torre já recebeu.
        double Recebeu(MaquinaMina m) => m.Saida/4*24+m.Progresso;
        foreach(var m in j.Industria.Maquinas) j.Atender(m.Id);
        double p=Recebeu(torre);
        Passar(j,24);
        Verificar(torre.Saida==4 && Math.Abs(Recebeu(torre)-p-24)<.001 && j.Industria.Luz==1,"Uma torre por painel");
        // Duas torres dividem a mesma sobra.
        var vizinha=Por(j,Extrator.Torre,new(-46,0,0));
        j.Atender(torre.Id);
        double q=Recebeu(torre);
        Passar(j,12);
        Verificar(Math.Abs(Recebeu(vizinha)-6)<.001 && Math.Abs(Recebeu(torre)-q-6)<.001,"Divisão da sobra");
        while(!j.Chuva) j.Avancar(.25);
        q=vizinha.Progresso;
        Passar(j,15);
        Verificar(vizinha.Progresso==q && Reabrir(j).Valida,"A torre cresceu na chuva");
    }

    // Trigo: cresce, o pórtico colhe e espera com a caçamba cheia.
    {
        var j=Rica();
        Verificar(j.PodePlantar(new Lavoura { X=-60,Z=-10,Largura=4,Fundura=8 })!=null && j.PodePlantar(new Lavoura { X=-60,Z=-10,Largura=17,Fundura=8 })!=null &&
            j.PodePlantar(new Lavoura { X=10,Z=10,Largura=16,Fundura=8 })!=null,"Medidas do campo");
        Aplicar(j.Plantar(new Lavoura { X=-60,Z=-10,Largura=12,Fundura=8 }));
        var campo=j.Industria.Lavouras[0];
        Verificar(campo.Graos==24 && campo.Porta==new Junta(-47,-2) && Tem(j,Insumo.Tabua)==188 && Tem(j,Insumo.Ferro)==196,"Custo e porta do campo");
        Verificar(j.PodePlantar(new Lavoura { X=-50,Z=-4,Largura=6,Fundura=6 })!=null && j.PodeMontar(Extrator.Silo,new(-47,-2,0))!=null && j.PodeExpandir(new(-57,-12,0))!=null,"Campo sobreposto");
        while(j.Tempo%100!=0) j.Avancar(.25);
        campo=j.Industria.Lavouras[0];
        double cresceu=campo.Crescimento;
        Passar(j,5);
        Verificar(campo.Crescimento==cresceu+5,"Crescimento ao sol");
        while(!campo.Maduro) { if(!j.Chuva) j.Avancar(.25); else break; }
        // Sem esteira, só a caçamba enche. O pórtico fica no meio do campo.
        while(!campo.Esperando) j.Avancar(.25);
        Passar(j,30);
        j=Reabrir(j);
        campo=j.Industria.Lavouras[0];
        Verificar(campo.Saida==Lavoura.Cacamba && campo.Esperando && campo.Colhido is >5 and <7,$"Caçamba {campo.Saida} em {campo.Colhido}");
        Verificar(j.Colher(campo.Id)==12 && Tem(j,Insumo.Trigo)==12 && j.Colher(campo.Id)==0,"Colheita à mão");
        while(campo.Colhido>0) j.Avancar(.25);
        Verificar(campo.Volta && campo.Saida==12 && campo.Crescimento<=.5,"Fim da colheita");
        // A chuva dobra o crescimento.
        j.Colher(campo.Id);
        while(!j.Chuva || campo.Maduro || campo.Colhido>0) j.Avancar(.25);
        cresceu=campo.Crescimento;
        Passar(j,4);
        Verificar(campo.Crescimento==Math.Min(Lavoura.Crescer,cresceu+8),"Crescimento na chuva");
        Aplicar(j.Arrancar(campo.Id));
        Verificar(Tem(j,Insumo.Tabua)==200 && Tem(j,Insumo.Ferro)==200 && Reabrir(j).Valida,"Devolução do campo");
        foreach(int canto in new[]{0,1,2,3})
        {
            var l=new Lavoura { Id=1,X=-60,Z=-10,Largura=8,Fundura=6,Canto=canto };
            Verificar(!l.Planta.Tem(l.Porta) && l.Planta.Tem(l.Porta,.4f),"Porta do campo");
        }
        // A saída sugerida fica do lado de quem recebe o trigo.
        var r=j.Industria;
        Verificar(r.MelhorCanto(new Lavoura { X=-40,Z=-24,Largura=8,Fundura=6 })==0 && r.MelhorCanto(new Lavoura { X=-40,Z=0,Largura=8,Fundura=6 })==1,"Canto virado para o moinho");
        Por(j,Extrator.Silo,new(-70,-10,2));
        Verificar(r.MelhorCanto(new Lavoura { X=-60,Z=-2,Largura=8,Fundura=6 })==2,"Canto virado para o silo");
    }

    // Do campo ao moinho, com o silo no caminho.
    int Moer(bool reabrir)
    {
        var j=Rica();
        Aplicar(j.Plantar(new Lavoura { X=-45,Z=-26,Largura=12,Fundura=8 }));
        var silo=Por(j,Extrator.Silo,new(-26,-20,2));
        var r=j.Industria;
        Verificar(r.Moinho.Entradas[0]==new Junta(-16,-8) && r.Moinho.PortaSaida==new Junta(-16,-6) && r.PorId(0)==null && j.Desmontar(0)!=null,"O moinho é fixo");
        Verificar(j.PodeMontar(Extrator.Silo,new(-16,-7,0))!=null && j.Montar(Extrator.Moinho,new(-40,0,0))!=null,"Portas do moinho");
        r.Tracar(r.Lavouras[0].Porta,silo.Entradas[0]);
        r.Tracar(silo.PortaSaida,new(-18,-18),new(-18,-8),r.Moinho.Entradas[0]);
        r.Tracar(r.Moinho.PortaSaida,new(-20,-6),new(-20,11),Industria.Doca);
        for(int s=0;s<400;s++)
        {
            Passar(j,1);
            if(reabrir && s%11==0) j=Reabrir(j);
        }
        return Tem(j,Insumo.Farinha);
    }
    int farinha=Moer(false);
    Verificar(farinha>=30 && farinha==Moer(true),$"Farinha {farinha}");
    if(fps==60) Console.WriteLine($"V0.30 · campo de 12 por 8, {farinha} farinhas em 400 s");

    // À mão: o moinho e o silo também atendem quem chega a pé.
    {
        var j=Rica();
        Dar(j,(Insumo.Trigo,20));
        Verificar(j.Atender(j.Industria.Moinho)==(0,12) && Tem(j,Insumo.Trigo)==8,"Moinho à mão");
        Passar(j,12);
        Verificar(j.Atender(j.Industria.Moinho)==(3,6) && Tem(j,Insumo.Farinha)==3,"Farinha à mão");
        var silo=Por(j,Extrator.Silo,new(-40,0,0));
        silo.Saida=9;
        Verificar(j.Atender(silo.Id)==(9,0) && silo.Saida==0 && Tem(j,Insumo.Trigo)==11,"Silo à mão");
        // No balcão do galpão, E completa a matéria-prima e leva o que ficou pronto.
        Aplicar(j.Erguer(new(-60,0,0)));
        var casa=j.Industria.Galpoes[0];
        Verificar(j.Manual(casa)==(0,0) && j.Industria.VagaPerto(-55,-4)==casa.Vaga(5) && j.Industria.VagaPerto(-67.5f,4)==casa.Vaga(0) && j.Industria.VagaPerto(-40,0)==null,"Galpão vazio e vaga mais próxima");
        Por(j,Extrator.Forno,casa.Vaga(0));
        Dar(j,(Insumo.Minerio,40));
        int minerio=Tem(j,Insumo.Minerio), ferro=Tem(j,Insumo.Ferro);
        Verificar(j.Atender(casa)==(0,Galpao.Limite) && Tem(j,Insumo.Minerio)==minerio-Galpao.Limite && j.Manual(casa)==(0,0),"Balcão abastecido à mão");
        Passar(j,60);
        var (pronto,falta)=j.Manual(casa);
        Verificar(pronto>=4 && falta>=8 && j.Atender(casa)==(pronto,falta) && Tem(j,Insumo.Ferro)==ferro+pronto && Reabrir(j).Valida,$"Produto do balcão {pronto} e {falta}");
        Verificar(j.Industria.Circulam().SequenceEqual([Insumo.Ferro,Insumo.Trigo,Insumo.Farinha]),"Itens em circulação");
        // Sem saída ligada, ele enche até 60 e a fila espera na esteira.
        var chegada=silo.Entradas[0];
        j.Industria.Tracar(chegada+new Junta(6,0),chegada);
        for(int s=0;s<80;s++)
        {
            if(!j.Industria.Volumes.Exists(v=>v.Posicao==chegada+new Junta(6,0)))
                j.Industria.Volumes.Add(new(Insumo.Trigo) { Posicao=chegada+new Junta(6,0),Anterior=chegada+new Junta(6,0) });
            Passar(j,1);
        }
        Verificar(silo.Saida==MaquinaMina.Silo && silo.Cheia && j.Industria.Parados>0,$"Silo cheio {silo.Saida}");
        j.Industria.Tracar(silo.PortaSaida,new(silo.PortaSaida.X,-8));
        j.Industria.Tracar(new(silo.PortaSaida.X,-8),new(-16,-8));
        Passar(j,45);
        j=Reabrir(j);
        Verificar(j.Industria.PorId(silo.Id)!.Saida<MaquinaMina.Silo && j.Industria.Moinho.Guardado(Insumo.Trigo)>0,"Silo aberto");
    }

    // Mesa: o lanche espera todos em casa, segura a sede e serve um pouco de cada comida.
    {
        var j=Rica();
        Passar(j,40);
        Verificar(j.Mesa.Lanches==0 && !j.Mesa.Servindo && j.Mesa.Proxima!.Nome=="Primeiro lanche","Lanche sem comida");
        Dar(j,(Insumo.Morango,5),(Insumo.Pao,20));
        Verificar(j.PodeServir()==17 && j.Servir()==17 && Tem(j,Insumo.Pao)==8 && j.PodeServir()==0,"Servir à mão");
        int ideias=j.Pesquisa.Inspiracao, creditos=j.Creditos-j.Horta.Colheitas, rodadas=0;
        bool serviu=false, reaberta=false;
        for(int i=0;i<60*fps;i++)
        {
            bool antes=j.Mesa.Servindo;
            int goles=j.Bebedouro.Goles;
            j.Avancar(1.0/fps);
            // Reaberta no meio da refeição, a partida continua do mesmo ponto.
            if(!reaberta && j.Mesa.Relogio>=Mesa.Duracao/2)
            {
                double relogio=j.Mesa.Relogio;
                j=Reabrir(j);
                reaberta=true;
                Verificar(j.Mesa.Servindo && j.Mesa.Relogio==relogio,"Lanche interrompido ao reabrir");
            }
            serviu|=j.Mesa.Servindo;
            if(!antes && j.Mesa.Servindo) Verificar(j.Bebedouro.Relogio(j)<=Bebedouro.Sede-Bebedouro.Visita+.001,"Lanche com alguém na água");
            Verificar(!antes || !j.Mesa.Servindo || j.Bebedouro.Goles==goles,"Gole durante o lanche");
            if(j.Bebedouro.Goles>goles && j.Bebedouro.Vez==0) rodadas++;
        }
        Verificar(serviu && reaberta && j.Mesa.Lanches==1 && j.Mesa.Total==0 && j.Mesa.Feitas==2,$"Lanche {j.Mesa.Lanches}, metas {j.Mesa.Feitas}");
        int colhidos=j.Horta.EnviarRede ? 0 : j.Horta.Colheitas;
        Verificar(j.Pesquisa.Inspiracao==ideias+5+12*2+rodadas && j.Creditos-colhidos==creditos+60+80,$"Prêmio do lanche {j.Pesquisa.Inspiracao-ideias} {j.Creditos-colhidos-creditos}");
        // Metas seguintes, uma por vez.
        Dar(j,(Insumo.Morango,12),(Insumo.Pao,12),(Insumo.Torta,12));
        j.Servir();
        Passar(j,120);
        Verificar(j.Mesa.Feitas==Mesa.Metas && j.Mesa.Proxima==null && j.Mesa.Lanches==2,"Metas da mesa");
        // A comida chega pela fachada e a sobra não trava a linha.
        j.Industria.Tracar(new(3,6),Mesa.Porta);
        for(int s=0;s<40;s++)
        {
            j.Industria.Volumes.Add(new(s%2==0 ? Insumo.Pao : Insumo.Torta) { Posicao=new(3,6),Anterior=new(3,6) });
            Passar(j,1);
        }
        Verificar(j.Industria.Parados==0 && j.Mesa.Total>0 && !j.Industria.TemRota(new(3,6),Insumo.Farinha) && Reabrir(j).Valida,"Entrada da mesa");
    }

    // Uma partida da V0.29 não conhece nada disso.
    {
        var velha=Rica();
        Por(velha,Extrator.Forno,new(-40,0,0),true);
        var no=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(velha))!.AsObject();
        Verificar(no.Remove("Mesa"),"Campo Mesa ausente");
        foreach(var campo in new[]{"Galpoes","Lavouras","Moinho"}) Verificar(no["Industria"]!.AsObject().Remove(campo),"Campo ausente "+campo);
        Verificar(no["Industria"]!["Maquinas"]![0]!["Vidro"]!.GetValue<bool>() && no["Industria"]!["Maquinas"]![0]!["Galpao"]==null,"Nome antigo da receita");
        var nova=JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!;
        Verificar(nova.Valida && nova.Industria.Maquinas[0].Segunda && nova.Industria.Galpoes.Count==0 && nova.Industria.Lavouras.Count==0 &&
            nova.Industria.Moinho.Saida==0 && nova.Mesa.Total==0 && nova.Creditos==velha.Creditos,"Migração da V0.29");
    }
}
Console.WriteLine("V0.30 · galpão, ponte rolante, torre, trigo, silo, moinho, padaria, mesa e migração OK");

// --- V0.31 · som ---
{
    static string Pasta([System.Runtime.CompilerServices.CallerFilePath] string aqui="") => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(aqui)!,"..","game","Sons");
    // Cada som da mesa tem o arquivo dele, e nenhum arquivo sobra. Só os contínuos trazem os pontos da volta.
    HashSet<string> usados=[];
    foreach(var som in Mistura.Todos)
    {
        Verificar(Mistura.Todos[som.Numero]==som,$"Número de {som.Nome}");
        for(int i=0;i<som.Arquivos;i++)
        {
            string arquivo=System.IO.Path.Combine(Pasta(),som.Arquivo(i)+".wav");
            Verificar(System.IO.File.Exists(arquivo) && usados.Add(som.Arquivo(i)),$"Arquivo de {som.Arquivo(i)}");
            bool volta=System.IO.File.ReadAllBytes(arquivo).AsSpan().IndexOf("smpl"u8)>0;
            Verificar(volta==som.Repete,$"Volta de {som.Arquivo(i)}");
        }
        bool lugar=som.Pista!=Pista.Interface && !(som.Repete && som.Longe==0);
        Verificar(lugar ? som.Perto>0 && som.Longe>som.Perto : som.Longe==0,$"Alcance de {som.Nome}");
        if(som.Longe==0) continue;
        Verificar(som.Ganho(0)==1 && som.Ganho(som.Perto)==1 && som.Ganho(som.Longe)==0,$"Pontas de {som.Nome}");
        for(float d=0;d<som.Longe;d+=.1f) Verificar(som.Ganho(d)>som.Ganho(d+.1f) || d<=som.Perto,$"{som.Nome} cresce com a distância");
    }
    int gravados=System.IO.Directory.GetFiles(Pasta(),"*.wav").Length;
    Verificar(usados.Count==gravados,$"{gravados} arquivos para {usados.Count} sons");
    foreach(var tipo in Enum.GetValues<Extrator>())
        Verificar(Mistura.Trabalho(tipo)?.Nome==(tipo==Extrator.Silo ? null : tipo.ToString().ToLowerInvariant()),$"Som de {tipo}");
    Console.WriteLine($"V0.32 · {Mistura.Todos.Count} sons em {gravados} arquivos, todos com volume, pista e alcance");
}

// O que toca muito perde volume e o recupera no silêncio.
{
    var habito=new Habito();
    for(int i=0;i<2;i++) habito.Tocar();
    Verificar(habito.Db==0,"Hábito cedo demais");
    for(int i=0;i<20;i++) habito.Tocar();
    Verificar(habito.Db==-10,"Hábito sem limite");
    habito.Passar(60);
    Verificar(habito.Db==0,"Hábito sem volta");
}

static Palco PalcoDeTeste() => new() { Bomba=new(5.1f,.5f,3.55f),Estufa=new(-15.9f,1,2.65f),Serraria=new(-2.95f,1,16.1f),Pedreira=new(-6.05f,1,16.1f),Moenda=new(-14.65f,1,-7),
    Celeiro=new(16,1,-3),Distribuidor=new(11.42f,1,-11.1f),Mesa=new(5.8f,.5f,-2.9f),Tigela=new(5.75f,.6f,-7.8f),Celula=c=>new(-60+c%10*3,1,-20+c/10*3),
    Roletes=new(-3.4f,1.8f,19.5f),Balcao=l=>new(-3.15f,1.85f,20.6f+1.4f*l) };
Dictionary<string,int>? eventosDeReferencia=null;
int[]? passosDeReferencia=null;
foreach(int fps in new[]{5,15,30,60,144})
{
    float dt=1f/fps;
    var palco=PalcoDeTeste();

    // Passos: o mesmo número em qualquer taxa de quadros, com passada mais longa na corrida.
    if(fps>=15)
    {
        int Andar(float velocidade,float metros)
        {
            var pes=new Pegadas();
            int n=0, quadros=(int)MathF.Round(metros/velocidade*fps);
            for(int i=0;i<quadros;i++) if(pes.Andar(velocidade*dt,dt)) n++;
            return n;
        }
        int[] passos=[Andar(3.25f,39),Andar(6,42),Andar(3.25f,.5f),Andar(3.25f,.2f)];
        passosDeReferencia??=passos;
        Verificar(passos.Zip(passosDeReferencia).All(p=>Math.Abs(p.First-p.Second)<=1),$"Passos a {fps} FPS: {string.Join(", ",passos)}");
        Verificar(passos[0] is 31 or 32 && passos[1] is 23 or 24 or 25 && passos[2]==1 && passos[3]==0,$"Passadas {string.Join(", ",passos)}");
        // Parar e voltar a andar põe o pé no chão logo no começo.
        var pe=new Pegadas();
        for(int i=0;i<fps;i++) pe.Andar(3.25f*dt,dt);
        for(int i=0;i<fps;i++) Verificar(!pe.Andar(0,dt),"Passo de quem está parado");
        float andado=0;
        do andado+=3.25f*dt; while(!pe.Andar(3.25f*dt,dt));
        Verificar(andado<=Pegadas.Primeiro+3.25f*dt+.001f,$"Primeiro passo em {andado} m");
    }

    void Dar(Fazenda f,params (Insumo tipo,int n)[] itens) { foreach(var (tipo,n) in itens) f.Bolsa.Itens[tipo]=n; }
    Fazenda Rica()
    {
        var g=Plantar();
        Equipar(g);
        Dar(g,(Insumo.Madeira,200),(Insumo.Tabua,200),(Insumo.Pedra,200),(Insumo.Ferro,200),(Insumo.Vidro,200),(Insumo.Componente,60),(Insumo.Minerio,200),(Insumo.Areia,200));
        return g;
    }
    // Conta o que se ouve de um lugar. A fazenda não pode mudar por ser ouvida.
    Dictionary<string,int> Ouvir(Fazenda f,System.Numerics.Vector3 onde,int segundos,string prefixo,Action<Escuta,int>? olhar=null)
    {
        var escuta=new Escuta(palco);
        Dictionary<string,int> total=[];
        escuta.Observar(f,onde,false,dt);
        Verificar(escuta.Eventos.Count==0,"Uma fazenda aberta conta o que já passou");
        for(int i=0;i<segundos*fps;i++)
        {
            f.Avancar(1.0/fps);
            string? antes=i%fps==0 ? JsonSerializer.Serialize(f) : null;
            escuta.Observar(f,onde,false,dt);
            Verificar(antes==null || antes==JsonSerializer.Serialize(f),"A escuta mudou a fazenda");
            foreach(var e in escuta.Eventos) total[prefixo+e.Som.Nome]=total.GetValueOrDefault(prefixo+e.Som.Nome)+1;
            olhar?.Invoke(escuta,i);
        }
        // Parada, a fazenda se cala.
        escuta.Observar(f,onde,true,dt);
        Verificar(escuta.Eventos.Count==0 && escuta.Continuos.Count==0,"Som em uma fazenda parada");
        return total;
    }
    Dictionary<string,int> tudo=[];
    void Juntar(Dictionary<string,int> parte) { foreach(var (nome,n) in parte) tudo.Add(nome,n); }

    // Clareira: doze batidas e um aviso por lote da pedreira. A serraria se cala quando é desligada.
    {
        var f=Rica();
        Aplicar(f.Bolsa.Acionar(Extrator.Serraria));
        Aplicar(f.Bolsa.Acionar(Extrator.Pedreira));
        bool serra=false, desligada=false;
        var c=Ouvir(f,new(-4.5f,1.5f,14),60,"clareira ",(e,i)=>
        {
            bool soa=e.Continuos.Exists(s=>s.Som==Mistura.Serraria);
            Verificar(soa==f.Bolsa.Serraria.Ligada,"A serraria soa sem trabalhar");
            serra|=soa;
            desligada|=!soa;
            if(i==30*fps) Aplicar(f.Bolsa.Acionar(Extrator.Serraria));
            Verificar(e.Continuos.Exists(s=>s.Som==Mistura.Pedreira),"Pedreira calada");
        });
        Verificar(serra && desligada,"Interruptor da serraria");
        Verificar(c["clareira batida"]==60 && c["clareira lote"]==5+2,$"Clareira {c["clareira batida"]} batidas e {c["clareira lote"]} lotes");
        Juntar(c);
    }
    // Galpão: prensa oito vezes por lote, e cada viagem da ponte pega uma vez e solta uma vez.
    {
        var f=Rica();
        Aplicar(f.Erguer(new(-40,0,0)));
        var casa=f.Industria.Galpoes[0];
        foreach(var (tipo,vaga) in new[]{(Extrator.Forno,0),(Extrator.Forno,1),(Extrator.Montadora,2)}) Aplicar(f.Montar(tipo,casa.Vaga(vaga)));
        Aplicar(f.TrocarReceita(f.Industria.Maquinas[1].Id));
        f.Atender(casa);
        int trabalho=0;
        var c=Ouvir(f,new(-40,1.5f,0),120,"galpão ",(e,_)=> { if(e.Continuos.Exists(s=>s.Som==Mistura.Montadora)) trabalho++; });
        Verificar(c["galpão gancho_pega"]-c["galpão gancho_solta"] is 0 or 1 && c["galpão gancho_solta"]>=6,$"Ponte {c["galpão gancho_pega"]} e {c["galpão gancho_solta"]}");
        Verificar(Math.Abs(c["galpão prensa"]-trabalho*dt*8/12)<=1.2,$"Prensa {c["galpão prensa"]} em {trabalho*dt:0.0} s");
        Verificar(!c.ContainsKey("galpão item"),"Item sem esteira");
        Juntar(c);
        foreach(int giro in new[]{0,1,2,3})
        {
            var g=new Galpao { Id=1,Local=new(-60,-5,giro) };
            for(int i=0;i<Galpao.Vagas;i++) Verificar(Escuta.NaParada(g,i) is var p && p.X==g.Vaga(i).X && p.Z==g.Vaga(i).Z,"A ponte soa fora da vaga");
            Verificar(Escuta.NaParada(g,Galpao.Chegada) is var q && System.Numerics.Vector2.Distance(new(q.X,q.Z),new(g.Entrada.X,g.Entrada.Z))<2.8f,"O balcão soa longe da porta");
        }
    }
    // Mina: uma esteira leva minério a um forno. O item soa ao entrar e o separador ao desviar.
    {
        var f=Rica();
        Aplicar(f.Montar(Extrator.Draga,new(-9,14,0)));
        Aplicar(f.Montar(Extrator.Perfuratriz,new(-14,14,0)));
        Aplicar(f.Montar(Extrator.Forno,new(-40,0,0)));
        var forno=f.Industria.Maquinas[2];
        var porta=forno.Entradas[0];
        var inicio=porta+new Junta(10,0);
        f.Industria.Tracar(inicio,porta);
        f.Industria.Filtrar(Cano.Entre(inicio+new Junta(-3,0),inicio+new Junta(-4,0)),Insumo.Minerio);
        for(int i=0;i<4;i++) f.Industria.Volumes.Add(new(Insumo.Minerio) { Posicao=inicio-new Junta(i,0),Anterior=inicio-new Junta(i,0) });
        float menor=100;
        var c=Ouvir(f,new(-34,1.5f,-1),30,"mina ",(e,_)=> { foreach(var s in e.Continuos) if(s.Som==Mistura.Esteira) menor=Math.Min(menor,System.Numerics.Vector3.Distance(s.Onde,new(-34,1.5f,-1))); });
        Verificar(c["mina item"]==4 && c["mina separador"]==4,$"Itens {c["mina item"]} e desvios {c["mina separador"]}");
        Verificar(menor<2,$"A esteira soa a {menor} m");
        Juntar(c);
        // Encher o forno com as mãos já tem o próprio som.
        var escuta=new Escuta(palco);
        escuta.Observar(f,new(-38,1.5f,0),false,dt);
        f.Atender(forno.Id);
        escuta.Abastecer();
        escuta.Observar(f,new(-38,1.5f,0),false,dt);
        Verificar(forno.Guardado(Insumo.Minerio)>0 && !escuta.Eventos.Exists(e=>e.Som==Mistura.Item),"Gesto com som dobrado");
        // Quem sai do alcance e volta não ouve o que perdeu.
        f=Rica();
        Aplicar(f.Montar(Extrator.Draga,new(-9,14,0)));
        escuta.Observar(f,new(-9,1.5f,12),false,dt);
        for(int i=0;i<3*fps;i++) { f.Avancar(1.0/fps); escuta.Observar(f,new(-150,1.5f,0),false,dt); }
        Verificar(escuta.Eventos.Count==0 && escuta.Continuos.Count==0,"Draga ouvida de longe");
        escuta.Observar(f,new(-9,1.5f,12),false,dt);
        Verificar(escuta.Eventos.Count==0 && escuta.Continuos.Exists(s=>s.Som==Mistura.Draga),"Quem volta ouve tudo de uma vez");
        // Sem esteira, a draga enche a saída em dois lotes e para.
        f=Rica();
        Aplicar(f.Montar(Extrator.Draga,new(-9,14,0)));
        c=Ouvir(f,new(-9,1.5f,12),40,"jazida ",(e,i)=>Verificar(e.Continuos.Exists(s=>s.Som==Mistura.Draga)==f.Industria.Maquinas[0].Produzindo,"A draga soa parada"));
        Verificar(c["jazida balde"]==48 && c["jazida lote"]==2,$"Baldes {c["jazida balde"]} e lotes {c["jazida lote"]}");
        Juntar(c);
    }
    // Quintal: colheita, caixa no celeiro, venda e campo de trigo.
    {
        var f=Rica();
        if(!f.Horta.EnviarRede) f.Horta.AlternarDestino();
        while(f.Tempo%100!=0) f.Avancar(.25);
        int colheitas=f.Horta.Colheitas;
        bool rega=false, bomba=false;
        var c=Ouvir(f,new(-12,1.5f,3),60,"estufa ",(e,_)=> { rega|=e.Continuos.Exists(s=>s.Som==Mistura.Aspersor); bomba|=e.Continuos.Exists(s=>s.Som==Mistura.Bomba && s.Fase is >=0 and <4); });
        Verificar(c["estufa colheita"]==f.Horta.Colheitas-colheitas && rega && bomba && !c.ContainsKey("estufa credito"),$"Colheitas {c["estufa colheita"]}");
        Juntar(c);
        int depositados=f.Horta.Enviados-f.Linha.EmTransito.Count;
        c=Ouvir(f,new(12,1.5f,2),60,"celeiro ");
        Verificar(c["celeiro caixa"]==f.Horta.Enviados-f.Linha.EmTransito.Count-depositados,$"Caixas {c["celeiro caixa"]}");
        Juntar(c);
        f.Horta.AlternarDestino();
        colheitas=f.Horta.Colheitas;
        c=Ouvir(f,new(12,1.5f,2),60,"venda ");
        Verificar(c["venda credito"]==f.Horta.Colheitas-colheitas,"Vendas");
        Juntar(c);
        Aplicar(f.Plantar(new Lavoura { X=-60,Z=-10,Largura=12,Fundura=8 }));
        bool portico=false;
        c=Ouvir(f,new(-50,1.5f,-1),70,"campo ",(e,_)=>portico|=e.Continuos.Exists(s=>s.Som==Mistura.Portico));
        Verificar(portico && c["campo graos"]>=10,$"Trigo {c["campo graos"]}");
        Juntar(c);
    }
    // Sala dos Mochis: um sino por lanche, os pratos, as mordidas, os pulos e os goles.
    {
        var f=Rica();
        Dar(f,(Insumo.Morango,5),(Insumo.Pao,5));
        var escuta=new Escuta(palco);
        System.Numerics.Vector3 sala=new(5.8f,1.5f,-5);
        escuta.Observar(f,sala,false,dt);
        f.Servir();
        escuta.Observar(f,sala,false,dt);
        Verificar(escuta.Eventos.Count(e=>e.Som==Mistura.Prato && e.Espera>2)==2,"Dois pratos chegam depois da esteira");
        var c=Ouvir(f,sala,60,"sala ");
        Verificar(c["sala sino"]==1 && c["sala comer"]==6 && c["sala mochi_pulo"]==2 && c["sala mochi_feliz"]==1 && c["sala meta"]==1 && c["sala inspiracao"]>=1,$"Lanche {string.Join(", ",c)}");
        Verificar(!c.ContainsKey("sala beber") || c["sala beber"]%2==0,"Goles pela metade");
        Juntar(c);
    }
    // Feira: a sineta e um oi por freguês, um agradecimento e as moedas por cesta paga, um lamento para quem sai sem nada.
    {
        var f=Rica();
        Aplicar(f.Plantar(new Lavoura { X=-60,Z=-10,Largura=8,Fundura=8 }));
        f.Industria.Tracar(new(-1,8),Feira.Porta);
        System.Numerics.Vector3 patio=new(-1.5f,1.5f,20);
        HashSet<int> chegaram=[], pagos=[], tristes=[];
        Dictionary<int,int> tinha=[];
        int cestas=0;
        var c=Ouvir(f,patio,240,"feira ",(e,i)=>
        {
            // Os itens da esteira chegam com folga entre eles. O terceiro freguês é dispensado assim que encosta no balcão.
            if(i%(2*fps)==0) f.Industria.Volumes.Add(new(Insumo.Farinha) { Posicao=new(-1,8),Anterior=new(-1,8) });
            foreach(var quem in f.Feira.Fregueses)
            {
                if(quem.NoBalcao) chegaram.Add(quem.Numero);
                if(quem.Saida!=null) (quem.Pago>0 ? pagos : tristes).Add(quem.Numero);
                int tem=quem.Itens.Sum(x=>x.Tem);
                if(tem>tinha.GetValueOrDefault(quem.Numero)) cestas++;
                tinha[quem.Numero]=tem;
                if(quem.Numero==3 && quem.NoBalcao) Aplicar(f.Dispensar(3));
            }
        });
        Verificar(chegaram.Count>=5 && pagos.Count==f.Feira.Entregas && pagos.Count>=3 && tristes.SetEquals([3]),$"Freguesia ouvida: {chegaram.Count}, {pagos.Count} e {string.Join(", ",tristes)}");
        Verificar(c["feira sineta"]==chegaram.Count && c["feira fregues_oi"]==chegaram.Count,$"Sineta {c["feira sineta"]} para {chegaram.Count} fregueses");
        Verificar(c["feira venda"]==pagos.Count && c["feira fregues_feliz"]==pagos.Count && c["feira fregues_triste"]==1,$"Despedidas {string.Join(", ",c)}");
        Verificar(c["feira cesta"]==cestas && cestas>=25 && c["feira roletes"]==Feira.Bens.Sum(f.Feira.Chegadas),$"Cestas {c["feira cesta"]} de {cestas}, roletes {c["feira roletes"]}");
        Juntar(c);
        // De longe, só a venda se ouve, porque ela é um aviso. Quem chega depois não ouve a sineta que passou.
        f=Rica();
        Aplicar(f.Plantar(new Lavoura { X=-60,Z=-10,Largura=8,Fundura=8 }));
        f.Avancar(11);
        f.Bolsa.Itens[Insumo.Farinha]=9;
        var escuta=new Escuta(palco);
        List<string> longe=[];
        for(int i=0;i<4*fps;i++)
        {
            f.Avancar(1.0/fps);
            if(i==2*fps) f.Entregar();
            escuta.Observar(f,new(-70,1.5f,-10),false,dt);
            longe.AddRange(escuta.Eventos.Where(e=>e.Som.Nome is not "graos").Select(e=>e.Som.Nome));
        }
        escuta.Observar(f,patio,false,dt);
        Verificar(f.Feira.Entregas==1 && longe.SequenceEqual(["venda"]) && !escuta.Eventos.Exists(e=>e.Som==Mistura.Sineta || e.Som==Mistura.Cesta),$"Feira ouvida de longe: {string.Join(", ",longe)}");
    }
    eventosDeReferencia??=tudo;
    foreach(var (nome,n) in tudo) Verificar(eventosDeReferencia.GetValueOrDefault(nome)==n,$"{nome}: {n} a {fps} FPS e {eventosDeReferencia.GetValueOrDefault(nome)} a 5 FPS");
    Verificar(eventosDeReferencia.Count==tudo.Count,"Sons diferentes entre taxas de quadros");
    if(fps==60) Console.WriteLine($"V0.32 · {tudo.Values.Sum()} eventos iguais de 5 a 144 FPS");

    // Vozes: nunca mais do que o elenco, sem revezar máquinas iguais e sem corte seco.
    {
        var elenco=new Elenco(4,4);
        List<Continuo> fontes=[];
        for(int i=0;i<9;i++) fontes.Add(new(i,Mistura.Draga,default,.5f+(i<4 ? .01f : 0)));
        for(int q=0;q<fps;q++) elenco.Escalar(fontes,dt);
        List<int> Tocando() => [..elenco.Vozes.Where(v=>v.Alvo>0).Select(v=>v.Chave).Order()];
        Verificar(Tocando().SequenceEqual([0,1,2,3]),"As mais fortes entram");
        // As outras ficam um pouco mais altas e ninguém troca de lugar.
        for(int i=4;i<9;i++) fontes[i]=fontes[i] with { Ganho=.7f };
        for(int q=0;q<fps;q++) { elenco.Escalar(fontes,dt); Verificar(elenco.Vozes.All(v=>!v.Estreia),"Vozes se revezando"); }
        fontes[8]=fontes[8] with { Ganho=1 };
        float maior=0;
        var antes=elenco.Vozes.Select(v=>v.Ganho).ToArray();
        for(int q=0;q<fps;q++)
        {
            elenco.Escalar(fontes,dt);
            for(int i=0;i<elenco.Vozes.Length;i++) { maior=Math.Max(maior,Math.Abs(elenco.Vozes[i].Ganho-antes[i])); antes[i]=elenco.Vozes[i].Ganho; }
            Verificar(elenco.Vozes.Count(v=>v.Alvo>0)==4,"Vozes demais");
        }
        Verificar(Tocando().Contains(8) && maior<=dt/.15f+.001f,$"Troca de voz com degrau de {maior}");
        for(int q=0;q<fps;q++) elenco.Escalar([],dt);
        Verificar(elenco.Vozes.All(v=>v.Som==null),"Voz presa");
    }

    // Campo: pássaros só no seco, trovões só na chuva, e quase a mesma quantidade em qualquer taxa de quadros.
    {
        List<System.Numerics.Vector3> arvores=[new(10,4,5),new(-8,4,13),new(-20,4,3),new(3,4,17)];
        foreach(var (molhado,lugar) in new[]{(0f,Lugar.Campo),(1f,Lugar.Campo),(0f,Lugar.Casa)})
        {
            var campo=new Ambiencia(arvores);
            List<Evento> eventos=[];
            for(int i=0;i<600*fps;i++) campo.Avancar(dt,molhado,lugar,new(0,1.5f,8),eventos);
            int De(params Som[] sons) => eventos.Count(e=>sons.Contains(e.Som));
            int passaros=De(Mistura.Passaro,Mistura.Corruira), trovoes=De(Mistura.TrovaoLonge,Mistura.TrovaoPerto);
            Verificar(molhado==0 ? passaros is >60 and <110 && trovoes==0 : passaros==0 && trovoes is >25 and <45,$"{passaros} pássaros e {trovoes} trovões");
            Verificar(De(Mistura.Rajada) is >30 and <50 && De(Mistura.Sapo)>(molhado==0 ? 40 : 120) && (De(Mistura.Estalo)>0)==(lugar==Lugar.Casa),"Rajadas, sapos e estalos");
            Verificar(eventos.All(e=>e.Onde!=null),"Som do campo sem lugar");
        }
    }
}

// Onde se está muda o fundo. Paredes abafam o que vem de fora e a porta aberta deixa entrar.
{
    var f=new Fazenda();
    System.Numerics.Vector3 estufa=new(-15.9f,0,2.65f);
    Lugar Em(float x,float z) => Ambiencia.Onde(x,z,f,estufa);
    Verificar(Em(PlantaBaixa.X+.68f,PlantaBaixa.Z+3.22f)==Lugar.Casa && Em(PlantaBaixa.X+1.8f,PlantaBaixa.Z-5.7f)==Lugar.Varanda && Em(0,11.6f)==Lugar.Campo && Em(-15.9f,2.65f)==Lugar.Estufa,"Lugares");
    f.Industria.Galpoes.Add(new Galpao { Id=1,Local=new(-60,0,1) });
    Verificar(Em(-60,8)==Lugar.Galpao && Em(-52,0)==Lugar.Campo,"Galpão girado");
    Verificar(Ambiencia.Onde(-60,8,null,estufa)==Lugar.Campo,"Sem fazenda");
    Fundo sol=Fundo.De(Lugar.Campo,0,0), chuva=Fundo.De(Lugar.Campo,1,0), casa=Fundo.De(Lugar.Casa,1,0), aberta=Fundo.De(Lugar.Casa,1,1);
    Verificar(sol is { Vento:1,Insetos:1,Chuva:0,Telhado:0,Vidro:0,Abafado:0 } && chuva is { Insetos:0,Chuva:1 },"Céu aberto");
    Verificar(casa is { Telhado:1,Casa:1,Abafado:1,Interno:0 } && sol.Interno==1 && aberta.Abafado is >0 and <1 && Fundo.De(Lugar.Varanda,0,1).Interno<1,"Paredes");
    Verificar(Fundo.Corte(1)<701 && Fundo.Corte(0)==18000 && Fundo.Corte(.45f) is >2000 and <8000 && Fundo.Perda(0)==0 && Fundo.Perda(1)==-8,"Filtro da parede");
    Verificar(Fundo.De(Lugar.Galpao,1,0) is { Vidro:1,Estufa:>0 } && Fundo.De(Lugar.Alto,0,0) is { Abafado:0,Interno:0 },"Vidro e vista aérea");
    // Debaixo d'água, o que vem de cima e de dentro fica abafado, com ou sem chuva. Fora dela, o fundo do lago não se ouve.
    foreach(float molhado in new[]{0f,1f})
    {
        var lago=Fundo.De(Lugar.Submerso,molhado,1);
        Verificar(lago is { Agua:1,Abafado:1,Interno:1,Telhado:0,Vidro:0,Casa:0 } && lago.Vento<.5f && lago.Chuva<=.5f,"Dentro do lago");
        foreach(var lugar in Enum.GetValues<Lugar>()) if(lugar!=Lugar.Submerso) Verificar(Fundo.De(lugar,molhado,1).Agua==0,$"Água em {lugar}");
        var molhada=Fundo.De(Lugar.Campo,molhado,0);
        for(int i=0;i<4;i++) { molhada=molhada.Rumo(lago,.25f); Verificar(Math.Abs(molhada.Agua-.25f*(i+1))<1e-6,"Passagem para a água"); }
        Verificar(molhada==lago,"Fim da passagem para a água");
    }
    var passagem=sol;
    for(int i=0;i<4;i++) passagem=passagem.Rumo(casa,.25f);
    Verificar(passagem==casa,"Passagem entre dois lugares");
    var margem=Ambiencia.Margem(new(0,1.5f,11));
    Verificar(Math.Abs(margem.X-7)<.001f && Ambiencia.Margem(new(13,1.5f,11)).X==13,"Margem do lago");
}
Console.WriteLine("V0.31 · passos, máquinas, ponte, mesa, vozes, campo e paredes OK");

// --- V0.32 · feira ---
string? feiraDeReferencia=null;
foreach(int fps in new[]{5,15,30,60,144})
{
    void Passar(Fazenda f,int segundos) { for(int i=0;i<segundos*fps;i++) f.Avancar(1.0/fps); }
    int Tem(Fazenda f,Insumo tipo) => f.Bolsa.Quantidade(tipo);
    Fazenda Rica()
    {
        var g=Plantar();
        Equipar(g);
        foreach(var (tipo,n) in new[]{(Insumo.Tabua,200),(Insumo.Pedra,200),(Insumo.Ferro,200),(Insumo.Vidro,200),(Insumo.Componente,60)}) g.Bolsa.Itens[tipo]=n;
        return g;
    }
    // Uma linha que faz cada bem, sem depender do que ela produz durante o teste.
    void Produzir(Fazenda f,params Insumo[] bens)
    {
        if(bens.Contains(Insumo.Farinha)) Aplicar(f.Plantar(new Lavoura { X=-60,Z=-10,Largura=8,Fundura=8 }));
        if(bens.Contains(Insumo.Morango)) Aplicar(f.Montar(Extrator.Torre,new(-75,0,0)));
        if(!bens.Contains(Insumo.Pao) && !bens.Contains(Insumo.Torta)) return;
        Aplicar(f.Erguer(new(-40,0,0)));
        var casa=f.Industria.Galpoes[^1];
        if(bens.Contains(Insumo.Pao)) Aplicar(f.Montar(Extrator.Padaria,casa.Vaga(0)));
        if(!bens.Contains(Insumo.Torta)) return;
        Aplicar(f.Montar(Extrator.Padaria,casa.Vaga(1)));
        Aplicar(f.TrocarReceita(f.Industria.Maquinas[^1].Id));
    }

    // A feira só abre quando há o que vender, e o primeiro freguês pede farinha.
    var f=Rica();
    Passar(f,60);
    Verificar(!f.Feira.Aberta && f.Feira.Fregueses.Count==0 && f.Feira.Dica.Contains("abre") && f.PodeEntregar()==0,"Feira aberta sem produção");
    Produzir(f,Insumo.Farinha);
    Passar(f,11);
    var primeiro=f.Feira.Fregueses.Single();
    Verificar(f.Feira.Aberta && !primeiro.NoBalcao && primeiro is { Numero: 1,Lugar: 0 } && primeiro.Itens.Single() is { Tipo: Insumo.Farinha,Pede: 9,Tem: 0 },"Primeiro freguês");
    f.Bolsa.Itens[Insumo.Farinha]=20;
    Verificar(f.PodeEntregar()==0 && f.Entregar()==0 && f.Dispensar(1)!=null,"Entrega a quem ainda está na estrada");
    Passar(f,2);
    Verificar(primeiro.NoBalcao && f.PodeEntregar()==9 && Math.Abs(primeiro.Resta-primeiro.Prazo)<1.3,"Chegada ao balcão");

    // À mão, só o que falta. O pagamento sai na hora, com gorjeta dentro do prazo.
    f.Bolsa.Itens[Insumo.Farinha]=4;
    int creditos=f.Creditos;
    Verificar(f.Entregar()==4 && primeiro.Falta==5 && f.Creditos==creditos && f.Feira.Entregas==0 && Tem(f,Insumo.Farinha)==0,"Entrega parcial");
    f=Reabrir(f);
    primeiro=f.Feira.Fregueses.Single();
    f.Bolsa.Itens[Insumo.Farinha]=20;
    Verificar(f.Entregar()==5 && Tem(f,Insumo.Farinha)==15 && f.Creditos==creditos+9+5 && f.Feira is { Entregas: 1,NoPrazo: 1,Ganho: 14 } && !primeiro.NoBalcao && primeiro.Pago==14,"Pagamento com gorjeta");
    Verificar(f.Entregar()==0 && f.Dispensar(1)!=null,"Freguês atendido duas vezes");
    Passar(f,13);
    Verificar(f.Feira.Fregueses.Count==0,"Freguês que não foi embora");
    Passar(f,18);
    Verificar(f.Feira.Fregueses.Count==0,"Freguês cedo demais");
    Passar(f,3);
    Verificar(f.Feira.Fregueses.Single() is { Numero: 2,NoBalcao: false },"Segundo freguês");

    // O atraso custa só a gorjeta.
    Passar(f,150);
    var segundo=f.Feira.Fregueses.Single();
    Verificar(segundo is { NoBalcao: true,Resta: 0,Paciencia: >50 and <70 },"Freguês impaciente");
    int valor=segundo.Valor;
    creditos=f.Creditos;
    f.Bolsa.Itens[Insumo.Farinha]=40;
    f.Entregar();
    Verificar(f.Creditos==creditos+valor && f.Feira is { Entregas: 2,NoPrazo: 1 } && segundo.Pago==valor,"Pagamento em atraso");

    // Dispensar devolve tudo e não paga.
    Passar(f,50);
    f.Bolsa.Itens[Insumo.Farinha]=3;
    f.Entregar();
    creditos=f.Creditos;
    var terceiro=f.Feira.Fregueses.Single();
    Verificar(Tem(f,Insumo.Farinha)==0 && terceiro.Falta==6,"Cesta pela metade");
    Aplicar(f.Dispensar(3));
    Verificar(Tem(f,Insumo.Farinha)==3 && f.Creditos==creditos && f.Feira.Entregas==2 && terceiro is { NoBalcao: false,Pago: 0 } && Reabrir(f).Valida,"Dispensa");

    // Quem nunca é atendido desiste, deixa a cesta e abre o lugar para o próximo.
    int ganho=f.Feira.Ganho;
    Passar(f,45);
    f.Entregar();
    var quarto=f.Feira.Fregueses.Single();
    Verificar(quarto is { Numero: 4,NoBalcao: true,Falta: 6 } && Tem(f,Insumo.Farinha)==0,"Quarto freguês");
    int espera=0;
    while(quarto.NoBalcao && espera<400) { Passar(f,1); espera++; }
    Verificar(espera is >190 and <203 && Tem(f,Insumo.Farinha)==3 && f.Feira.Ganho==ganho && f.Feira.Entregas==2 && f.Valida,$"Desistência em {espera} s");
    Passar(f,34);
    Verificar(f.Feira.Fregueses.Single().Numero==5,"Lugar que não abriu");

    // A freguesia cresce com as entregas e nunca pede o que a fazenda não faz. Com a padaria, a farinha sai da lista.
    var g=Rica();
    Produzir(g,Insumo.Farinha,Insumo.Morango,Insumo.Pao);
    HashSet<Insumo> pedidos=[];
    int maior=0, duplos=0;
    for(int s=0;s<900 && g.Feira.Entregas<14;s++)
    {
        Passar(g,1);
        Verificar(g.Feira.Fregueses.Count<=g.Feira.Lugares && g.Feira.Lugares==(g.Feira.Entregas>=8 ? 3 : g.Feira.Entregas>=3 ? 2 : 1),"Lugares no balcão");
        foreach(var c in g.Feira.Fregueses)
        {
            pedidos.UnionWith(c.Itens.Select(i=>i.Tipo));
            maior=Math.Max(maior,c.Itens.Max(i=>i.Pede));
            if(c.Itens.Count==2) duplos++;
        }
        g.Bolsa.Itens[Insumo.Morango]=g.Bolsa.Itens[Insumo.Pao]=40;
        g.Entregar();
    }
    Verificar(g.Feira.Entregas>=14 && g.Feira.NoPrazo==g.Feira.Entregas && pedidos.SetEquals([Insumo.Morango,Insumo.Pao]) && maior==12 && duplos>0,
        $"Freguesia {g.Feira.Entregas}, {string.Join(", ",pedidos)}, maior {maior}, duplos {duplos}");
    Verificar(g.Feira.ParaOutroLugar==0 && g.Feira.Dica.Contains("gorjeta"),"Dica do balcão completo");

    // Pela esteira, a banca enche até o limite, a sobra vai para o inventário e nada se perde.
    var h=Rica();
    Produzir(h,Insumo.Farinha,Insumo.Pao,Insumo.Torta);
    h.Industria.Tracar(new(-1,8),Feira.Porta);
    foreach(var bem in Feira.Bens) h.Bolsa.Itens[bem]=0;
    int postos=0;
    for(int s=0;s<400;s++)
    {
        var tipo=Feira.Bens[s%4];
        if(s<240) { h.Industria.Volumes.Add(new(tipo) { Posicao=new(-1,8),Anterior=new(-1,8) }); postos++; }
        Passar(h,1);
        if(s==200) h=Reabrir(h);
        Verificar(Feira.Bens.All(b=>h.Feira.Quantidade(b)<=Feira.Limite),"Banca cheia demais");
    }
    int parado=Feira.Bens.Sum(b=>h.Feira.Quantidade(b)+Tem(h,b));
    Verificar(h.Feira.Entregas>=5 && h.Feira.Ganho>0 && h.Industria.Parados==0 && !h.Industria.Volumes.Exists(v=>Feira.Vende(v.Tipo)),
        $"Linha da feira: {h.Feira.Entregas} entregas, {h.Industria.Parados} parados");
    Verificar(h.Valida && !h.Industria.TemRota(new(-1,8),Insumo.Trigo) && h.PodeMontar(Extrator.Silo,new(-1,16,0))!=null,"Porta da feira");

    // O mesmo dia, em qualquer taxa de quadros.
    string resumo=JsonSerializer.Serialize(h.Feira)+$" {parado} de {postos}";
    feiraDeReferencia??=resumo;
    Verificar(resumo==feiraDeReferencia,$"Feira diferente a {fps} FPS:\n{resumo}\n{feiraDeReferencia}");
}

// Nenhum item some entre a esteira, a banca, as cestas, o inventário e quem já levou o pedido.
{
    var f=Plantar();
    Equipar(f);
    f.Industria.Tracar(new(-1,8),Feira.Porta);
    int postos=0, dispensados=0;
    Dictionary<int,int> cestas=[];
    for(int i=0;i<4*600;i++)
    {
        if(i%4==0 && i<4*300) { f.Industria.Volumes.Add(new(Insumo.Morango) { Posicao=new(-1,8),Anterior=new(-1,8) }); postos++; }
        f.Avancar(.25);
        // Um freguês em cada três é dispensado com a cesta pela metade.
        if(f.Feira.Esperando.FirstOrDefault() is {} quem && quem.Numero%3==0 && quem.Itens[0].Tem>=2) { Aplicar(f.Dispensar(quem.Numero)); dispensados++; }
        foreach(var c in f.Feira.Fregueses) cestas[c.Numero]=c.Itens.Sum(x=>x.Tem);
        int total=f.Bolsa.Quantidade(Insumo.Morango)+f.Feira.Quantidade(Insumo.Morango)+cestas.Values.Sum()+f.Industria.Volumes.Count(v=>v.Tipo==Insumo.Morango);
        Verificar(total==postos,$"Morangos {total} de {postos} no passo {i}");
    }
    Verificar(f.Feira.Entregas>=4 && dispensados>=1 && f.Bolsa.Quantidade(Insumo.Morango)>0,$"Feira de morangos: {f.Feira.Entregas} entregas e {dispensados} dispensas");
}

// Pedidos variados, iguais em toda partida e dentro das medidas.
{
    foreach(int lugares in new[]{1,2,3})
    {
        Dictionary<Insumo,int> vezes=[];
        int duplos=0;
        for(int n=1;n<=400;n++)
        {
            var itens=Feira.Montar(n,lugares,[..Feira.Bens]);
            Verificar(itens.Count is 1 or 2 && itens.DistinctBy(i=>i.Tipo).Count()==itens.Count && itens.All(i=>i.Pede is >=4 and <=15 && i.Tem==0),"Pedido fora da medida");
            var c=new Fregues { Numero=n,Itens=itens };
            Verificar(c.Prazo is >= 80 and <= 260 && c.Valor is >= 9 and <= 130 && c.Gorjeta*2-c.Valor is 0 or 1,$"Pedido {n}: {c.Valor} em {c.Prazo} s");
            foreach(var i in itens) vezes[i.Tipo]=vezes.GetValueOrDefault(i.Tipo)+1;
            if(itens.Count==2) duplos++;
        }
        Verificar(vezes[Insumo.Torta]>200 && Feira.Bens.All(b=>vezes[b]>30) && (lugares==1 ? duplos==0 : duplos is >150 and <250),$"Sorteio com {lugares}: {string.Join(", ",vezes)}, {duplos} duplos");
    }
    Verificar(Feira.Bens.All(b=>Feira.Preco(b)==(b==Insumo.Farinha ? 1 : 2*Mesa.Valor(b))),"Preços");
}

// Gravações quebradas são recusadas. A V0.31 não conhece a feira, e a partida dela ganha uma nova.
{
    var f=Plantar();
    Equipar(f);
    foreach(var tipo in new[]{Insumo.Tabua,Insumo.Pedra,Insumo.Ferro}) f.Bolsa.Itens[tipo]=200;
    Aplicar(f.Plantar(new Lavoura { X=-60,Z=-10,Largura=8,Fundura=8 }));
    f.Avancar(30);
    f.Bolsa.Itens[Insumo.Farinha]=5;
    f.Entregar();
    string inteira=JsonSerializer.Serialize(f);
    bool Aceita(Action<System.Text.Json.Nodes.JsonObject> estragar)
    {
        var no=System.Text.Json.Nodes.JsonNode.Parse(inteira)!.AsObject();
        estragar(no["Feira"]!.AsObject());
        try { return JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!.Valida; }
        catch(JsonException) { return false; }
    }
    System.Text.Json.Nodes.JsonObject Primeiro(System.Text.Json.Nodes.JsonObject feira) => feira["Fregueses"]![0]!.AsObject();
    Verificar(Aceita(_=>{}),"Feira em andamento");
    foreach(var (nome,estrago) in new (string,Action<System.Text.Json.Nodes.JsonObject>)[]
    {
        ("banca cheia",n=>n["Banca"]!["Farinha"]=13), ("bem estranho",n=>n["Banca"]!["Madeira"]=1), ("sem lista",n=>n["Fregueses"]=null),
        ("espera longa",n=>n["Espera"]=21), ("fechada com pedidos",n=>n["Aberta"]=false), ("mais entregas que pedidos",n=>n["Entregas"]=9),
        ("mais no prazo que entregas",n=>n["NoPrazo"]=1), ("número futuro",n=>Primeiro(n)["Numero"]=7), ("fora do balcão",n=>Primeiro(n)["Lugar"]=3),
        ("cesta cheia demais",n=>Primeiro(n)["Itens"]![0]!["Tem"]=99), ("pedido vazio",n=>Primeiro(n)["Itens"]=new System.Text.Json.Nodes.JsonArray()),
        ("pedido enorme",n=>Primeiro(n)["Itens"]![0]!["Pede"]=25), ("bem não vendido",n=>Primeiro(n)["Itens"]![0]!["Tipo"]=(int)Insumo.Trigo),
        ("pago sem sair",n=>Primeiro(n)["Pago"]=5), ("saída no futuro",n=>Primeiro(n)["Saida"]=999), ("relógio negativo",n=>Primeiro(n)["Relogio"]=-1),
        ("freguês repetido",n=>n["Fregueses"]!.AsArray().Add(Primeiro(n).DeepClone()))
    })
        Verificar(!Aceita(estrago),$"Aceitou feira com {nome}");
    var velha=System.Text.Json.Nodes.JsonNode.Parse(inteira)!.AsObject();
    Verificar(velha.Remove("Feira"),"Campo Feira ausente");
    var nova=JsonSerializer.Deserialize<Fazenda>(velha.ToJsonString())!;
    Verificar(nova.Valida && !nova.Feira.Aberta && nova.Creditos==f.Creditos,"Migração da V0.31");
    nova.Avancar(15);
    Verificar(nova.Valida && nova.Feira is { Aberta: true,Pedidos: 1 },"Feira na partida antiga");
}

// A linha inteira, do trigo ao balcão: um campo, uma torre e duas padarias em um galpão.
// Na segunda volta, alguém passa pela feira a cada minuto e completa as cestas com o inventário.
foreach(bool visita in new[]{false,true})
{
    var f=Plantar();
    Equipar(f);
    foreach(var tipo in new[]{Insumo.Tabua,Insumo.Pedra,Insumo.Ferro,Insumo.Vidro,Insumo.Componente}) f.Bolsa.Itens[tipo]=200;
    Aplicar(f.Instalar(Tipo.Painel,0));
    Aplicar(f.Plantar(new Lavoura { X=-45,Z=-26,Largura=12,Fundura=8 }));
    var r=f.Industria;
    r.Tracar(r.Lavouras[0].Porta,new(-18,-18),new(-18,-8),r.Moinho.Entradas[0]);
    Aplicar(f.Erguer(new(-28,8,0)));
    var g=r.Galpoes[0];
    Aplicar(f.Montar(Extrator.Padaria,g.Vaga(0)));
    Aplicar(f.Montar(Extrator.Padaria,g.Vaga(1)));
    Aplicar(f.TrocarReceita(r.Maquinas[^1].Id));
    r.Tracar(r.Moinho.PortaSaida,new(-20,-6),new(-20,2),g.Entrada);
    Aplicar(f.Montar(Extrator.Torre,new(-26,-5,2)));
    r.Tracar(r.Maquinas[^1].PortaSaida,new(-20,-3));
    r.Tracar(g.Saida,new(-36,2),new(-36,15),new(-1,15),Feira.Porta);
    int colhidos=f.Horta.Colheitas, creditos=f.Creditos, primeira=0;
    for(int s=1;s<=1500;s++)
    {
        for(int i=0;i<4;i++) f.Avancar(.25);
        if(visita && s%60==0) f.Entregar();
        if(primeira==0 && f.Feira.Entregas>0) primeira=s;
    }
    var bolsa=string.Join(", ",Feira.Bens.Select(b=>$"{f.Bolsa.Quantidade(b)} {b}"));
    Verificar(f.Valida && f.Feira.Entregas>=6 && f.Creditos-creditos-(f.Horta.EnviarRede ? 0 : f.Horta.Colheitas-colhidos)==f.Feira.Ganho,$"Linha completa: {f.Feira.Entregas} entregas, {f.Feira.Ganho} créditos");
    Console.WriteLine($"V0.32 · linha completa em 1.500 s{(visita ? ", com uma visita por minuto" : "")}: {f.Feira.Entregas} de {f.Feira.Pedidos} pedidos, {f.Feira.NoPrazo} no prazo, {f.Feira.Ganho} créditos, primeira entrega aos {primeira} s, sobra de {bolsa}");
}
Console.WriteLine("V0.32 · fregueses, balcão, gorjeta, atraso, dispensa, esteira, sobra, gravação e migração OK");

// --- V0.32 · nado ---
{
    // A margem não muda e o fundo desce sem degraus até passar da altura de uma pessoa.
    double Antigo(double r) { double u=Math.Clamp((r-.75)/.37,0,1); return -.8*(1-u*u*(3-2*u)); }
    for(double r=1;r<2;r+=.01) Verificar(Math.Abs(Nado.Leito(r)-Antigo(r))<1e-9 && (r<1.12 || Nado.Leito(r)==0),$"Margem mudou em {r}");
    for(double r=0;r<1.12;r+=.01) Verificar(Nado.Leito(r)<=Nado.Leito(r+.01)+1e-9 && Nado.Leito(r+.01)-Nado.Leito(r)<.08,$"Degrau no fundo em {r}");
    Verificar(Nado.Leito(0) is < -2.4 and > -2.5 && Nado.Agua(Nado.Leito(0))>2.2 && Nado.Agua(Nado.Leito(1.05))==0,"Profundidade");
    Verificar(Nado.Ritmo(0)==1 && Nado.Ritmo(-2) is > .55 and < .6,"Ritmo");
}
double[]? mergulhos=null;
foreach(int fps in new[]{5,15,30,60,144})
{
    double dt=1.0/fps;
    var corpo=new Nado();
    double x=1.4, anterior=corpo.Olhos(Nado.Leito(x)), maior=0;
    List<double> marcas=[];
    void Passar(double segundos,double rumo,bool mergulhar)
    {
        for(int i=0;i<(int)Math.Round(segundos*fps);i++)
        {
            // No eixo menor do lago, um raio tem 4,5 m.
            x+=rumo*dt*3.25*Nado.Ritmo(Nado.Leito(x))/4.5;
            corpo.Avancar(dt,Nado.Leito(x),mergulhar);
            double olhos=corpo.Olhos(Nado.Leito(x));
            maior=Math.Max(maior,Math.Abs(olhos-anterior)*fps);
            anterior=olhos;
            Verificar(olhos>=Nado.Leito(x)+Nado.Rente-1e-9,"Olhos dentro do fundo");
        }
        marcas.Add(corpo.Olhos(Nado.Leito(x)));
    }
    // Da margem ao meio, sem mergulhar: os olhos nunca entram na água.
    Verificar(corpo.Olhos(0)==1.55 && !corpo.Submerso(0),"Em terra");
    while(x>0) { Passar(dt,-1,false); Verificar(!corpo.Submerso(Nado.Leito(x)),"Afogado sem mergulhar"); }
    marcas.Clear();
    x=0;
    Verificar(Math.Abs(corpo.Olhos(Nado.Leito(0))-(Nado.Nivel+Nado.Tona))<1e-9 && corpo.Flutua(Nado.Leito(0))==1 && corpo.Flutua(0)==0,"Boiando");
    Passar(1,0,true);
    Passar(3,0,true);
    Verificar(corpo.Submerso(Nado.Leito(0)) && marcas[^1]<Nado.Leito(0)+Nado.Rente+.05,"Mergulho até o fundo");
    // Soltar a tecla traz de volta à tona.
    Passar(1,0,false);
    Passar(3,0,false);
    Verificar(!corpo.Submerso(Nado.Leito(0)) && marcas[^1]>Nado.Nivel+Nado.Tona-.02,"Volta à tona");
    // Nadar rente ao fundo até a margem empurra para cima, sem salto, e termina de pé.
    Passar(3,0,true);
    maior=0;
    Passar(3,1,true);
    Verificar(maior<4.5 && x>1.12 && Math.Abs(corpo.Olhos(0)-Nado.Abaixado)<.05,$"Saída da água a {maior} m/s em {x}");
    Passar(1,0,false);
    Verificar(corpo.Olhos(0)==1.55,"De pé na margem");
    // Quem solta a tecla no fundo e nada para fora chega à margem já à tona.
    x=0;
    Passar(3,0,true);
    maior=0;
    Passar(4,1,false);
    Verificar(maior<4.5 && x>1.12 && corpo.Olhos(0)==1.55,$"Subida até a margem a {maior} m/s em {x}");
    // Em terra, abaixar continua imediato.
    corpo.Avancar(dt,0,true);
    Verificar(Math.Abs(corpo.Olhos(0)-Nado.Abaixado)<1e-9,"Abaixar em terra");
    corpo.Avancar(dt,0,false);
    Verificar(corpo.Olhos(0)==1.55,"Levantar em terra");
    // Quem gravou no fundo continua no fundo. Fora da água, a profundidade gravada não vale.
    double fundo=Nado.Leito(.2);
    corpo.Restaurar(fundo,1.1);
    Verificar(corpo.Descida==1.1 && corpo.Submerso(fundo),"Mergulho retomado");
    corpo.Restaurar(fundo,99);
    Verificar(Math.Abs(corpo.Olhos(fundo)-fundo-Nado.Rente)<1e-9,"Mergulho além do fundo");
    corpo.Restaurar(0,1.1);
    Verificar(corpo.Olhos(0)==1.55,"Mergulho em terra");
    double[] parados=[marcas[0],marcas[1],marcas[2],marcas[3]];
    mergulhos??=parados;
    Verificar(parados.Zip(mergulhos).All(p=>Math.Abs(p.First-p.Second)<1e-6),$"Mergulho diferente a {fps} FPS: {string.Join(", ",parados)}");
}
Console.WriteLine("V0.32 · fundo do lago, vau, nado, mergulho, saída e retomada OK");

// A partida guarda quem está no pátio da feira ou dentro da água. Uma gravação sem esses campos continua valendo.
{
    string arquivo=System.IO.Path.Combine(System.IO.Path.GetTempPath(),$"gearberry-{Guid.NewGuid():N}.json");
    Partida Em(Caminhada onde) => new(0,1.55f,2,0,0,false,false,new(new(false,0,0),0,0,1,0),new(new Fazenda(),false,1,false,onde));
    Partida? Ler(string texto)
    {
        System.IO.File.WriteAllText(arquivo,texto);
        return Partida.Ler(arquivo);
    }
    try
    {
        foreach(var onde in new Caminhada[]{new(0,11.6f,0,0,false),new(-2,18,180,-.1f,false,6.5f),new(13,11,90,.2f,false,0,1.75f)})
        {
            Verificar(Em(onde).Salvar(arquivo) && Partida.Ler(arquivo)?.Solar?.Passeio==onde,$"Ida e volta de {onde}");
        }
        foreach(var onde in new Caminhada[]{new(0,18,0,0,false,8.1f),new(0,18,0,0,false,-1),new(0,12,0,0,false,2),new(13,11,0,0,false,0,3.1f),new(13,11,0,0,false,0,-.1f),
            new(0,18.1f,0,0,false),new(0,18,0,0,false,float.NaN),new(13,11,0,0,false,0,float.NaN)})
        {
            Verificar(!onde.Valida && !Em(onde).Salvar(arquivo),$"Gravou {onde}");
        }
        // A V0.31 não escreve os campos novos, e ignora os que não conhece.
        var no=System.Text.Json.Nodes.JsonNode.Parse(Em(new(4,9,30,0,false)).Serializar())!;
        var passeio=no["Solar"]!["Passeio"]!.AsObject();
        Verificar(passeio.Remove("Alem") && passeio.Remove("Fundo") && Ler(no.ToJsonString())?.Solar?.Passeio==new Caminhada(4,9,30,0,false),"Passeio da V0.31");
        passeio["Alem"]=2;
        Verificar(Ler(no.ToJsonString())==null,"Além da cerca com Z de dentro");
    }
    finally { System.IO.File.Delete(arquivo); }
}
Console.WriteLine("V0.32 · passeio gravado no pátio e na água, e partida anterior OK");

// --- V0.33 · loja de enfeites ---
static Adorno Peca(Enfeite tipo,float x,float z,int giro=0) => new(tipo,new(x,z,giro));
static Fazenda Enfeitada(int cada=20)
{
    var f=Plantar();
    Equipar(f);
    foreach(var tipo in new[]{Insumo.Tabua,Insumo.Pedra,Insumo.Ferro,Insumo.Vidro,Insumo.Componente}) f.Bolsa.Itens[tipo]=300;
    foreach(var tipo in Decoracao.Catalogo)
    {
        f.Premiar(cada*Adorno.Preco(tipo));
        Aplicar(f.Comprar(tipo,cada));
    }
    return f;
}
static int Valor(Decoracao d) => Decoracao.Catalogo.Sum(t=>Adorno.Preco(t)*(d.Quantidade(t)+d.NoTerreno(t)));

// Comprar, devolver e o limite. A loja nunca fica com a diferença.
{
    var f=new Fazenda();
    Verificar(f.Decoracao.Total==0 && f.Valida && Decoracao.Catalogo.Sum(Adorno.Preco)==480,"Loja nova");
    Aplicar(f.Comprar(Enfeite.Banco));
    Verificar(f.Creditos==25 && f.Comprar(Enfeite.Arco)=="Créditos insuficientes." && f.Creditos==25 && f.Decoracao.Quantidade(Enfeite.Arco)==0,"Compra sem créditos");
    Aplicar(f.Comprar(Enfeite.Cerca,4));
    Verificar(f.Creditos==1 && f.Comprar(Enfeite.Pedras)!=null && f.Devolver(Enfeite.Cerca,5)!=null && f.Decoracao.Quantidade(Enfeite.Cerca)==4,"Compra de quatro cercas");
    Aplicar(f.Devolver(Enfeite.Cerca,4));
    Aplicar(f.Devolver(Enfeite.Banco));
    Verificar(f.Creditos==45 && f.Devolver(Enfeite.Banco)!=null && f.Creditos==45 && f.Decoracao.Total==0 && Reabrir(f).Creditos==45,"Devolução");
    f.Premiar(5000);
    Aplicar(f.Comprar(Enfeite.Pedras,Decoracao.Maximo));
    var pedra=Peca(Enfeite.Pedras,-40,0);
    Aplicar(f.Enfeitar(pedra));
    // O que está no terreno conta no limite, então recolher sempre cabe no estoque.
    Verificar(f.Comprar(Enfeite.Pedras)!=null && f.Decoracao.Total==Decoracao.Maximo && f.Valida,"Limite de enfeites");
    Aplicar(f.Recolher(pedra));
    Verificar(f.Recolher(pedra)!=null && f.Decoracao.Quantidade(Enfeite.Pedras)==Decoracao.Maximo && f.Valida,"Recolher");
}

// Encaixes: a cerca continua em linha, faz canto e faz T, mas não atravessa outra nem repete o lugar.
{
    var f=Enfeitada();
    Aplicar(f.Enfeitar(Peca(Enfeite.Cerca,-40,0)));
    foreach(var (nome,x,z,giro,cabe) in new (string,float,float,int,bool)[]
    {
        ("em linha",-38,0,0,true), ("canto",-39,1,1,true), ("canto do outro lado",-41,-1,3,true), ("em T",-40,1,1,true),
        ("cruzada",-40,0,1,false), ("cruzada fora do meio",-40.5f,.5f,1,false), ("no mesmo lugar",-40,0,0,false), ("virada no mesmo lugar",-40,0,2,false), ("pela metade",-39,0,0,false),
        ("ao lado",-40,.5f,0,true)
    })
        Verificar(f.PodeEnfeitar(Peca(Enfeite.Cerca,x,z,giro))==null==cabe,$"Cerca {nome}");
    // Longe da origem, as contas em ponto flutuante continuam fechando.
    for(float x=-160.5f;x<-100;x+=2) Aplicar(f.Decoracao.Quantidade(Enfeite.Cerca)==0 ? f.Comprar(Enfeite.Cerca) : null);
    f.Premiar(2000);
    Aplicar(f.Comprar(Enfeite.Cerca,40));
    for(float x=-160.5f;x<-120;x+=2)
    {
        Aplicar(f.Enfeitar(Peca(Enfeite.Cerca,x,-20.5f)));
        Aplicar(f.Enfeitar(Peca(Enfeite.Cerca,x+1,-19.5f,1)));
    }
    // As pedras passam por baixo de tudo o que está em pé e só disputam lugar entre si.
    Aplicar(f.Enfeitar(Peca(Enfeite.Pedras,-40,0)));
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Pedras,-39.5f,0))!=null && f.PodeEnfeitar(Peca(Enfeite.Pedras,-39,0))==null,"Pedras vizinhas");
    foreach(var tipo in Decoracao.Catalogo)
    {
        var a=Peca(tipo,-60+4*(int)tipo,8);
        Aplicar(f.Enfeitar(a));
        Verificar(f.PodeEnfeitar(a with { Local=a.Local with { Giro=1 } })!=null,$"Dois no mesmo lugar: {tipo}");
        if(tipo!=Enfeite.Pedras) Aplicar(f.Enfeitar(Peca(Enfeite.Pedras,a.Local.X,a.Local.Z)));
        // Quem está em pé segura o jogador. As pedras, não.
        Verificar(a.EmPe==(a.Esbarra(a.Local.X+.95f*(tipo==Enfeite.Arco ? 1 : 0),a.Local.Z,.24f)),$"Corpo de {tipo}");
    }
    // Por dentro do arco dá para passar, e um quarto de volta gira a passagem.
    var arco=Peca(Enfeite.Arco,-40,8);
    Verificar(!arco.Esbarra(-40,8,.24f) && arco.Esbarra(-39.1f,8,.24f) && arco.Esbarra(-40.9f,8.3f,.24f),"Passagem do arco");
    arco=arco with { Local=arco.Local with { Giro=1 } };
    Verificar(!arco.Esbarra(-40,8,.24f) && !arco.Esbarra(-39.1f,8,.24f) && arco.Esbarra(-40,8.9f,.24f) && arco.Esbarra(-40.3f,7.1f,.24f),"Passagem do arco virado");
    foreach(var (nome,a) in new (string,Adorno)[]
    {
        ("fora do encaixe",Peca(Enfeite.Vaso,-40.25f,4)), ("na cerca do sul",Peca(Enfeite.Vaso,-40,17.5f)), ("na cerca do norte",Peca(Enfeite.Vaso,-40,-28.5f)),
        ("a oeste da fazenda",Peca(Enfeite.Vaso,-164,4)), ("a leste da fazenda",Peca(Enfeite.Vaso,21.5f,4)), ("giro",Peca(Enfeite.Vaso,-40,4,4)),
        ("sem número",Peca(Enfeite.Vaso,float.NaN,4)), ("infinito",Peca(Enfeite.Vaso,float.NegativeInfinity,4))
    })
        Verificar(f.PodeEnfeitar(a)=="Fora dos limites da fazenda.",$"Enfeite {nome}");
    Verificar(f.Valida && Reabrir(f).Decoracao.Postos.SequenceEqual(f.Decoracao.Postos),"Gravação do jardim");
    // Sob o cursor, o banco responde antes da pedra embaixo dele.
    Aplicar(f.Enfeitar(Peca(Enfeite.Banco,-90,0)));
    Aplicar(f.Enfeitar(Peca(Enfeite.Pedras,-90,0)));
    Aplicar(f.Enfeitar(Peca(Enfeite.Pedras,-90,1)));
    Verificar(f.Decoracao.Em(-90,.1f)?.Tipo==Enfeite.Banco && f.Decoracao.Em(-90,1.1f)?.Tipo==Enfeite.Pedras && f.Decoracao.Em(-90,3)==null,"Enfeite sob o cursor");
}

// Obras, portas e esteiras. A recusa vale nos dois sentidos.
{
    var f=Enfeitada();
    Aplicar(f.Expandir(new(-60,0,1)));
    // A porta da estufa virada fica a leste, e um vaso na frente dela a fecharia.
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Vaso,-60,0))=="Muito perto de uma estufa." && f.PodeEnfeitar(Peca(Enfeite.Pedras,-60,2))!=null &&
        f.PodeEnfeitar(Peca(Enfeite.Vaso,-57,0))=="Deixe livre a porta da estufa." && f.PodeEnfeitar(Peca(Enfeite.Pedras,-57,0))==null &&
        f.PodeEnfeitar(Peca(Enfeite.Vaso,-57,1.5f))==null && f.PodeEnfeitar(Peca(Enfeite.Vaso,-60,3))==null,"Enfeite perto da estufa");
    Aplicar(f.Erguer(new(-80,0,0)));
    var g=f.Industria.Galpoes[0];
    foreach(var porta in g.Obra.Portas)
        Verificar(f.PodeEnfeitar(Peca(Enfeite.Vaso,porta.X,porta.Z))=="Deixe livre a frente das portas." && f.PodeEnfeitar(Peca(Enfeite.Pedras,porta.X,porta.Z))==null,"Enfeite na porta do galpão");
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Vaso,-80,0))=="Muito perto de uma construção.","Enfeite no galpão");
    foreach(var (porta,nome) in new[]{(Industria.Doca,"bancada"),(Mesa.Porta,"mesa"),(Feira.Porta,"feira"),(new Junta(-16,-8),"moinho"),(new Junta(-16,-6),"moinho")})
        Verificar(f.PodeEnfeitar(Peca(Enfeite.Cerca,porta.X,porta.Z)) is {} recusa && recusa.Contains(nome),$"Enfeite na entrada: {nome}");
    // Nada é construído sobre um enfeite, nem sobre as pedras.
    foreach(var tipo in new[]{Enfeite.Pedras,Enfeite.Vaso})
    {
        var a=Peca(tipo,-100,0);
        Aplicar(f.Enfeitar(a));
        Verificar(f.PodeExpandir(new(-101,1,0))=="Há um enfeite neste lugar." && f.PodeMontar(Extrator.Forno,new(-100,0,0))=="Há um enfeite neste lugar." &&
            f.PodeErguer(new(-104,2,0))=="Há um enfeite neste lugar." && f.PodePlantar(new Lavoura { X=-104,Z=-3,Largura=8,Fundura=6 })=="Há um enfeite neste lugar.",$"Obra sobre {tipo}");
        Aplicar(f.Recolher(a));
        // A saída do forno fica fora da base dele. Só quem está em pé a fecha.
        Aplicar(f.Enfeitar(Peca(tipo,-100.5f,-.5f)));
        Verificar(f.PodeMontar(Extrator.Forno,new(-99,1,0))==(tipo==Enfeite.Pedras ? null : "Há um enfeite neste lugar."),$"{tipo} na porta do forno");
        Aplicar(f.Recolher(Peca(tipo,-100.5f,-.5f)));
        Verificar(f.PodeExpandir(new(-101,1,0))==null && f.PodeMontar(Extrator.Forno,new(-100,0,0))==null,"Lugar devolvido");
    }
    // Uma esteira baixa passa entre os pés do arco e sobre as pedras, e mais nada fica no caminho dela.
    f.Industria.Tracar(new(-120,0),new(-110,0));
    foreach(var tipo in Decoracao.Catalogo)
        Verificar(f.PodeEnfeitar(Peca(tipo,-115,0))==null==(tipo==Enfeite.Pedras),$"{tipo} na esteira");
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Arco,-115,0,1))==null && f.PodeEnfeitar(Peca(Enfeite.Cerca,-114.5f,0,1))!=null && f.PodeEnfeitar(Peca(Enfeite.Cerca,-115,1))==null &&
        f.PodeEnfeitar(Peca(Enfeite.Cerca,-115,.5f))!=null && f.PodeEnfeitar(Peca(Enfeite.Cerca,-108,0))==null,"Cerca e arco junto da esteira");
    Aplicar(f.Industria.Elevar(new(-120,8),new(-112,8)));
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Vaso,-116,8))=="Há uma esteira elevada neste lugar." && f.PodeEnfeitar(Peca(Enfeite.Pedras,-116,8))==null,"Enfeite sob a elevada");
    // Só os altos encontram as esteiras da coleta.
    f.Esteiras.Editar(RedeCampo.Tracar(new(-130,0),new(-122,0),false));
    foreach(var tipo in Decoracao.Catalogo)
        Verificar((f.PodeEnfeitar(Peca(tipo,-126,0))==null)==(tipo is not (Enfeite.Arco or Enfeite.Lampiao)),$"{tipo} sob a coleta");
    Verificar(f.PodeEnfeitar(Peca(Enfeite.Lampiao,-126,1))==null && f.PodeEnfeitar(Peca(Enfeite.Lampiao,-126,.5f))!=null,"Lampião ao lado da coleta");
}

// O que impede um enfeite sobre a esteira é o mesmo que impede a esteira sob o enfeite.
{
    var sorte=new Random(33);
    int barrados=0;
    for(int n=0;n<600;n++)
    {
        var tipo=Decoracao.Catalogo[sorte.Next(8)];
        var a=Peca(tipo,-60+.5f*sorte.Next(-3,4),.5f*sorte.Next(-3,4),sorte.Next(4));
        Junta de=new(-60+sorte.Next(-2,2),sorte.Next(-2,2)), para=de+(sorte.Next(2)==0 ? new Junta(1,0) : new Junta(0,1));
        var f=new Fazenda();
        f.Premiar(300);
        Aplicar(f.Comprar(tipo));
        f.Industria.Tracar(de,para);
        bool cabe=f.PodeEnfeitar(a)==null;
        var g=new Fazenda();
        g.Premiar(300);
        Aplicar(g.Comprar(tipo));
        Aplicar(g.Enfeitar(a));
        var fechados=g.Decoracao.Barrados();
        Verificar(cabe==!(fechados.Contains(de) || fechados.Contains(para)),$"Recusa em um sentido só: {a} e {de}–{para}");
        // Nenhuma esteira aceita encosta no corpo do enfeite.
        for(float u=0;cabe && u<=1;u+=.05f)
            Verificar(!a.Esbarra(de.X+u*(para.X-de.X),de.Z+u*(para.Z-de.Z),.3f),$"Esteira dentro de {a}");
        if(!cabe) barrados++;
    }
    Verificar(barrados is >100 and <500,$"Sorteio com {barrados} recusas");
}

// Dez mil escolhas ao acaso: créditos, estoque e terreno sempre somam o mesmo valor.
{
    var sorte=new Random(1033);
    var f=Plantar();
    f.Premiar(3000);
    int soma=f.Creditos, postos=0;
    for(int n=0;n<10000;n++)
    {
        var tipo=Decoracao.Catalogo[sorte.Next(8)];
        switch(sorte.Next(5))
        {
            case 0: f.Comprar(tipo,sorte.Next(4)==0 ? 5 : 1); break;
            case 1: f.Devolver(tipo,sorte.Next(4)==0 ? 5 : 1); break;
            case 2: case 3: if(f.Enfeitar(Peca(tipo,-60+.5f*sorte.Next(60),-20+.5f*sorte.Next(60),sorte.Next(4)))==null) postos++; break;
            default: if(f.Decoracao.Postos.Count>0) Aplicar(f.Recolher(f.Decoracao.Postos[sorte.Next(f.Decoracao.Postos.Count)])); break;
        }
        Verificar(f.Creditos>=0 && f.Creditos+Valor(f.Decoracao)==soma,$"Créditos perdidos no passo {n}");
        if(n%500==0) f=Reabrir(f);
    }
    Verificar(postos>300 && f.Decoracao.Postos.Count>20,$"Sorteio com {postos} enfeites postos e {f.Decoracao.Postos.Count} no fim");
}

// Um jardim inteiro não muda a produção, em nenhuma taxa de quadros.
{
    string Semear(bool jardim,int fps)
    {
        var f=Enfeitada(0);
        Aplicar(f.Instalar(Tipo.Painel,0));
        Aplicar(f.Plantar(new Lavoura { X=-45,Z=-26,Largura=12,Fundura=8 }));
        var r=f.Industria;
        r.Tracar(r.Lavouras[0].Porta,new(-18,-18),new(-18,-8),r.Moinho.Entradas[0]);
        r.Tracar(r.Moinho.PortaSaida,new(-20,-6),new(-20,15),new(-1,15),Feira.Porta);
        if(jardim)
        {
            f.Premiar(100*Adorno.Preco(Enfeite.Vaso)+40*Adorno.Preco(Enfeite.Chafariz));
            Aplicar(f.Comprar(Enfeite.Vaso,100));
            Aplicar(f.Comprar(Enfeite.Chafariz,40));
            for(int i=0;i<100;i++) Aplicar(f.Enfeitar(Peca(Enfeite.Vaso,-150+i,10)));
            for(int i=0;i<40;i++) Aplicar(f.Enfeitar(Peca(Enfeite.Chafariz,-155+2.5f*i,0)));
        }
        for(int i=0;i<300*fps;i++) f.Avancar(1.0/fps);
        Verificar(f.Valida && f.Feira.Entregas>0,"Fazenda com jardim");
        var no=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(f))!.AsObject();
        no.Remove("Decoracao");
        no.Remove("Fracao");
        return no.ToJsonString();
    }
    foreach(int fps in new[]{5,60,144}) Verificar(Semear(false,fps)==Semear(true,fps),$"O jardim mudou a produção a {fps} FPS");
}

// Gravações quebradas são recusadas. A V0.32 não conhece a loja, e a partida dela ganha uma vazia.
{
    var f=Enfeitada(2);
    Aplicar(f.Enfeitar(Peca(Enfeite.Vaso,-40,0)));
    Aplicar(f.Enfeitar(Peca(Enfeite.Cerca,-40,2,1)));
    string inteira=JsonSerializer.Serialize(f);
    Verificar(inteira.Contains("\"Decoracao\":{\"Estoque\":{\"Pedras\":2,\"Cerca\":1,") && inteira.Contains("\"Postos\":[{\"Tipo\":2,\"Local\":{\"X\":-40,\"Z\":0,\"Giro\":0}},"),"Formato da gravação");
    bool Aceita(Action<System.Text.Json.Nodes.JsonObject> estragar)
    {
        var no=System.Text.Json.Nodes.JsonNode.Parse(inteira)!.AsObject();
        estragar(no["Decoracao"]!.AsObject());
        try { return JsonSerializer.Deserialize<Fazenda>(no.ToJsonString())!.Valida; }
        catch(JsonException) { return false; }
    }
    System.Text.Json.Nodes.JsonObject Primeiro(System.Text.Json.Nodes.JsonObject d) => d["Postos"]![0]!.AsObject();
    Verificar(Aceita(_=>{}),"Jardim gravado");
    foreach(var (nome,estrago) in new (string,Action<System.Text.Json.Nodes.JsonObject>)[]
    {
        ("estoque negativo",n=>n["Estoque"]!["Vaso"]=-1), ("estoque enorme",n=>n["Estoque"]!["Vaso"]=int.MaxValue), ("mais que o limite",n=>n["Estoque"]!["Vaso"]=395),
        ("enfeite desconhecido",n=>n["Estoque"]!["Piscina"]=1), ("enfeite sem nome",n=>n["Estoque"]!["9"]=1), ("sem estoque",n=>n["Estoque"]=null), ("sem lista",n=>n["Postos"]=null),
        ("tipo desconhecido",n=>Primeiro(n)["Tipo"]=8), ("fora do encaixe",n=>Primeiro(n)["Local"]!["X"]=-40.2f), ("fora da fazenda",n=>Primeiro(n)["Local"]!["Z"]=40),
        ("giro",n=>Primeiro(n)["Local"]!["Giro"]=4), ("repetido",n=>n["Postos"]!.AsArray().Add(Primeiro(n).DeepClone()))
    })
        Verificar(!Aceita(estrago),$"Aceitou loja com {nome}");
    var velha=System.Text.Json.Nodes.JsonNode.Parse(inteira)!.AsObject();
    Verificar(velha.Remove("Decoracao"),"Campo Decoracao ausente");
    var nova=JsonSerializer.Deserialize<Fazenda>(velha.ToJsonString())!;
    Verificar(nova.Valida && nova.Decoracao.Total==0 && nova.Creditos==f.Creditos,"Migração da V0.32");
    velha["Decoracao"]=null;
    bool aceitou=true;
    try { JsonSerializer.Deserialize<Fazenda>(velha.ToJsonString()); } catch(JsonException) { aceitou=false; }
    Verificar(!aceitou,"Aceitou loja nula");
}

// Cada chafariz soa de perto, com a chave dele, e se cala com a fazenda parada ou depois de guardado.
{
    var f=Enfeitada(3);
    foreach(var (x,z) in new[]{(-40f,0f),(-40f,3.5f),(-36.5f,0f)}) Aplicar(f.Enfeitar(Peca(Enfeite.Chafariz,x,z)));
    Aplicar(f.Enfeitar(Peca(Enfeite.Vaso,-38,-3)));
    var escuta=new Escuta(PalcoDeTeste());
    int Aguas(float x,float z,bool parada=false)
    {
        escuta.Observar(f,new(x,1.5f,z),parada,.05f);
        var aguas=escuta.Continuos.Where(s=>s.Som==Mistura.AguaNoCano).ToList();
        Verificar(aguas.Select(s=>s.Chave).Distinct().Count()==aguas.Count && aguas.All(s=>s.Ganho is >0 and <=1),"Chafarizes com a mesma voz");
        return aguas.Count;
    }
    Verificar(Aguas(-38.5f,1.5f)==3 && Aguas(-38.5f,1.5f,true)==0 && Aguas(-60,0)==0 && escuta.Eventos.Count==0,"Água do chafariz");
    Aplicar(f.Recolher(Peca(Enfeite.Chafariz,-40,3.5f)));
    Verificar(Aguas(-38.5f,1.5f)==2,"Chafariz guardado ainda soa");
}
Console.WriteLine("V0.33 · compra, devolução, encaixe, portas, esteiras, jardim sem efeito na produção, gravação, migração e som do chafariz OK");
