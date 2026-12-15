using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Collections.Generic;

// Um arquivo por percurso. Uma revisão nunca substitui outra já gravada.
public sealed class Historico
{
    private sealed record Fazenda(Instalacao Maquinas, Encaixe[] Pontos);
    private readonly string _pasta;
    private readonly int _versao;
    private readonly List<Montagem> _rotas = new();
    public int Total => _rotas.Count;
    public Montagem Ler(int indice) => _rotas[indice].Copiar();
    public Montagem Ultima() => Total == 0 ? new Montagem() : Ler(Total - 1);
    public bool Falhou { get; private set; }

    public Historico(string raiz, int versao)
    {
        _versao = versao;
        _pasta = Path.Combine(raiz, $"V{versao}");
        if (!Directory.Exists(_pasta)) return;
        try
        {
            foreach (string nome in Directory.GetFiles(_pasta, "*.json").OrderBy(n => n, StringComparer.Ordinal))
            {
                try
                {
                    var json = File.ReadAllText(nome);
                    var fazenda = _versao == 5 ? JsonSerializer.Deserialize<Fazenda>(json) : null;
                    if (_versao == 5 && fazenda?.Maquinas.Valida != true) continue;
                    var pontos = fazenda == null ? JsonSerializer.Deserialize<Encaixe[]>(json) : fazenda.Pontos;
                    var rota = new Montagem(fazenda?.Maquinas);
                    if (pontos == null || pontos.Length < 2 || pontos[0] != rota.Inicio) continue;
                    if (pontos.Skip(1).All(p => (_versao >= 4 || p.Nivel == 0) && rota.Adicionar(p)) && rota.Conectada)
                        _rotas.Add(rota);
                }
                catch (JsonException) { /* Uma gravação inválida não impede abrir as outras. */ }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Falhou = true; }
    }

    public void Salvar(Montagem projeto)
    {
        if (!projeto.Conectada || (_versao == 5) != projeto.Maquinas.HasValue || (_versao == 3 && projeto.Pontos.Any(p => p.Nivel != 0)))
            throw new ArgumentException("Percurso inválido para esta versão.");
        if (Total > 0 && _rotas[^1].Maquinas == projeto.Maquinas && _rotas[^1].Pontos.SequenceEqual(projeto.Pontos) && !Falhou) return;
        try
        {
            Directory.CreateDirectory(_pasta);
            string nome = Path.Combine(_pasta, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fffffff}-{Guid.NewGuid():N}.json");
            string dados = projeto.Maquinas is Instalacao m
                ? JsonSerializer.Serialize(new Fazenda(m, projeto.Pontos.ToArray()))
                : JsonSerializer.Serialize(projeto.Pontos);
            File.WriteAllText(nome + ".tmp", dados);
            File.Move(nome + ".tmp", nome);
            _rotas.Add(projeto.Copiar());
            Falhou = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Falhou = true; }
    }
}
