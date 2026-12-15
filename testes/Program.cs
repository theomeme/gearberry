using System;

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
