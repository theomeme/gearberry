using System.Text.Json.Serialization;

namespace Gearberry;

// Cada estufa conectada recebe lotes próprios. A água é reservada ao iniciar o cultivo.
public enum MontagemRural { Bomba, Painel, Tubo, Aspersores, Coletor, Completa }

internal enum DestinoBroto { Aguardar, Venda, Celeiro }

public sealed class Irrigacao
{
    public Terreno? Local { get; init; }
    public const int Capacidade = 3;
    public const double Bombeamento = 4, Percurso = 8, Rega = 2, Crescimento = 8, Ciclo = 10;
    [JsonInclude] public MontagemRural Etapa { get; private set; }
    [JsonInclude] public bool BombaLigada { get; private set; }
    [JsonInclude] public bool CultivoLigado { get; private set; }
    [JsonInclude] public bool EnviarRede { get; private set; }
    [JsonInclude] public bool PausaLocal { get; private set; }
    internal void AlternarModulo() => PausaLocal = !PausaLocal;
    [JsonInclude] public int Agua { get; private set; }
    [JsonInclude] public int Colheitas { get; private set; }
    [JsonInclude] public int Enviados { get; private set; }
    [JsonInclude] public double Transporte { get; private set; }
    [JsonInclude] public double Cultivo { get; private set; }

    [JsonIgnore] public bool Valida =>
        Etapa is >= MontagemRural.Bomba and <= MontagemRural.Completa &&
        Agua is >= 0 and <= Capacidade && Colheitas >= 0 && Enviados >= 0 && Enviados <= Colheitas &&
        Transporte is >= 0 and < Percurso && Cultivo is >= 0 and <= Ciclo &&
        (Etapa >= MontagemRural.Aspersores || (!BombaLigada && Transporte == 0 && Agua == 0)) &&
        (Etapa >= MontagemRural.Coletor || (!CultivoLigado && Cultivo == 0)) &&
        (Etapa == MontagemRural.Completa || (!EnviarRede && Colheitas == 0 && Cultivo <= Crescimento));

    public void UsarPoco()
    {
        if (Etapa < MontagemRural.Aspersores)
        {
            Etapa++;
            BombaLigada = Etapa == MontagemRural.Aspersores;
        }
        else BombaLigada = !BombaLigada;
    }

    public void UsarEstufa()
    {
        if (Etapa < MontagemRural.Aspersores) return;
        if (Etapa < MontagemRural.Completa)
        {
            Etapa++;
            CultivoLigado = true;
        }
        else CultivoLigado = !CultivoLigado;
    }

    public void AlternarDestino()
    {
        if (Etapa == MontagemRural.Completa) EnviarRede = !EnviarRede;
    }

    internal void Avancar(double passo, bool chuva, Fazenda fazenda, int origem)
    {
        if (this != fazenda.Horta)
        {
            if (PausaLocal) return;
            BombaLigada = fazenda.Horta.BombaLigada;
            CultivoLigado = fazenda.Horta.CultivoLigado;
            EnviarRede = fazenda.Horta.EnviarRede;
        }
        if (!fazenda.Tubos.Ligada(fazenda.Linha,origem)) Transporte=0;
        else if (BombaLigada && !chuva && Agua < Capacidade)
        {
            Transporte += passo;
            if (Transporte >= Percurso)
            {
                Agua++;
                Transporte = 0;
            }
        }
        if (!CultivoLigado) return;
        if (Cultivo == 0)
        {
            if (Agua == 0) return;
            Agua--;
        }
        if (Cultivo < Crescimento || Etapa == MontagemRural.Completa && Cultivo < Ciclo)
            Cultivo += passo;
        if (Cultivo < Ciclo) return;
        var destino = fazenda.ReceberBroto(EnviarRede, origem);
        if (destino == DestinoBroto.Aguardar) return;
        fazenda.Horta.Colheitas++;
        if (destino == DestinoBroto.Celeiro) fazenda.Horta.Enviados++;
        Cultivo = 0;
    }
}
