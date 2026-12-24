using System;
using System.IO;
using System.Text.Json;

namespace Gearberry;

public sealed record EstadoDosPets(Rotina.Estado Ciclo, float Tempo, float Jogada, int Lado, float Espiral, int Brinquedos = 0);

// Alem conta os metros depois da cerca, no pátio da feira, e Fundo, a descida de quem mergulha. Z para na cerca,
// e por isso uma versão anterior também abre a partida.
public sealed record Caminhada(float X, float Z, float Giro, float Inclinacao, bool Interior, float Alem = 0, float Fundo = 0)
{
    public const float Cerca = 18;

    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valida => X is >= Terreno.LimiteOeste and <= 22 && Z is >= -29 and <= Cerca &&
        Alem is >= 0 and <= 8 && (Alem == 0 || Z == Cerca) && Fundo is >= 0 and <= 3 &&
        float.IsFinite(Giro) && Inclinacao is >= -1.38f and <= 1.38f;
}

public sealed record EstadoSolar(Fazenda Fazenda, bool Grade, int Ritmo, bool Pausada, Caminhada? Passeio = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valido => Fazenda is { Valida: true } && Ritmo is 1 or 3 && Passeio is not { Valida: false };
}

public sealed record Partida(float X, float Y, float Z, float Giro, float Inclinacao, bool Baixo, bool Painel, EstadoDosPets Pets, EstadoSolar? Solar = null)
{
    static readonly JsonSerializerOptions opcoes = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false
    };

    bool Valida() =>
        (Solar == null || Solar.Valido) &&
        float.IsFinite(X) && float.IsFinite(Z) && PlantaBaixa.Dentro(X, Z) && Y is >= .73f and <= 1.56f &&
        float.IsFinite(Giro) && Inclinacao is >= -82 and <= 82 &&
        Pets is { Lado: -1 or 1, Tempo: >= 0 and < float.PositiveInfinity, Jogada: >= 0 and < float.PositiveInfinity } &&
        float.IsFinite(Pets.Espiral) && Pets.Brinquedos >= 0 &&
        Pets.Ciclo is { Refeicoes: >= 0 and < int.MaxValue, Tempo: >= 0 and < Rotina.Duracao };

    public static Partida? Ler(string caminho)
    {
        try
        {
            using var arquivo = File.OpenRead(caminho);
            var partida = JsonSerializer.Deserialize<Partida>(arquivo, opcoes);
            return partida?.Valida() == true ? partida : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public string Serializar() => JsonSerializer.Serialize(this, opcoes);

    public bool Salvar(string caminho)
    {
        if (!Valida()) return false;
        string temporario = caminho + ".tmp";
        try
        {
            File.WriteAllText(temporario, Serializar());
            File.Move(temporario, caminho, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
