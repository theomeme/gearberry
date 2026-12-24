using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using Gearberry.Sonoplastia;

// dotnet run -- <pasta>                  gera e mede todos os sons do pedido
// dotnet run -- <pasta> ver a b c ...    gera e desenha só os nomes que começam assim
string pasta = args.Length > 0 ? args[0] : "saida";
string[]? ver = args.Length > 1 && args[1] == "ver" ? args[2..] : null;
Directory.CreateDirectory(pasta);
foreach (string falha in Prova.Falhas()) { Console.WriteLine("PROVA: " + falha); return 2; }

var pecas = Assembly.GetExecutingAssembly().GetTypes().Select(t => t.GetMethod("Pecas", BindingFlags.Public | BindingFlags.Static))
    .Where(m => m != null).SelectMany(m => (IEnumerable<Peca>)m!.Invoke(null, null)!)
    .Where(p => ver == null || ver.Length == 0 || ver.Any(n => p.Nome.StartsWith(n))).ToList();
var medidas = new ConcurrentBag<Regua.Medida>();
int erros = 0;
Parallel.ForEach(pecas, new ParallelOptions { MaxDegreeOfParallelism = 4 }, p =>
{
    try { medidas.Add(Regua.Gravar(p, pasta)); }
    catch (Exception e) { Console.WriteLine($"ERRO {p.Nome}: {e.Message}"); System.Threading.Interlocked.Increment(ref erros); }
});
var ordem = medidas.OrderBy(m => m.Nome, StringComparer.Ordinal).ToList();

// O pedido lista nome, classe, duração mínima e máxima e canal, um som por linha. A descrição vem depois da barra.
var feitos = ordem.ToDictionary(m => m.Nome);
foreach (var campos in File.ReadLines("pedido.txt").Where(l => l.Trim() != "" && l[0] != '#').Select(l => l.Split('|')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)))
{
    if (!feitos.Remove(campos[0], out var m))
    {
        if (ver == null) { Console.WriteLine($"FALTA {campos[0]}"); erros++; }
        continue;
    }
    if (m.Classe.ToString() != campos[1]) m.Fora.Add($"classe pedida {campos[1]}");
    if (m.Estereo != (campos[4] == "s")) m.Fora.Add(campos[4] == "s" ? "o pedido é estéreo" : "o pedido é mono");
    if (m.Segundos < double.Parse(campos[2]) - .005 || m.Segundos > double.Parse(campos[3]) + .005) m.Fora.Add($"duração pedida de {campos[2]} a {campos[3]} s");
}
foreach (var sobra in feitos.Values) sobra.Fora.Add("não está no pedido");

// Variações iguais não ajudam quem ouve o mesmo passo cem vezes.
var bytes = ordem.ToDictionary(m => m.Nome, m => File.ReadAllBytes(Path.Combine(pasta, m.Nome + ".wav")));
foreach (var grupo in ordem.GroupBy(m => m.Nome.TrimEnd("0123456789".ToCharArray())).Where(g => g.Count() > 1))
    foreach (var (a, b) in grupo.Zip(grupo.Skip(1)))
        if (bytes[a.Nome].Length == bytes[b.Nome].Length && Math.Abs(a.Centro - b.Centro) < .5) b.Fora.Add("igual a " + a.Nome);

Console.WriteLine($"{"nome",-20}{"classe",-9}{"s",6}{"Hz",7} {"pico",6}{"nível",7}{"mov",5}{"centro",7}{">5k",6}{"KB",6}");
foreach (var m in ordem)
    Console.WriteLine($"{m.Nome,-20}{m.Classe,-9}{m.Segundos,6:0.00}{m.Taxa,7}{(m.Estereo ? "s" : " ")}{m.Pico,6:0.0}{m.Nivel,7:0.0}{m.Movimento,5:0.0}{m.Centro,7:0}{m.Agudos,5:0}%{m.Bytes / 1024,6}  {(m.Fora.Count == 0 ? "OK" : "FORA: " + string.Join("; ", m.Fora))}");
int ruins = ordem.Count(m => m.Fora.Count > 0) + erros;
var soma = SHA256.HashData(ordem.SelectMany(m => SHA256.HashData(bytes[m.Nome])).ToArray());
Console.WriteLine($"{ordem.Count} sons, {ordem.Sum(m => m.Bytes) / 1024} KB, {ruins} fora, soma {Convert.ToHexString(soma)[..12]}");

// A página ouvir.html toca os sons fora do jogo. Ela mostra as variações de um mesmo gesto em uma linha só.
if (ver == null)
{
    var linhas = new List<(string Grupo, string Classe, string Texto, List<string> Arquivos)>();
    string grupo = "";
    foreach (string l in File.ReadLines("pedido.txt").Where(l => l.Trim() != ""))
    {
        if (l[0] == '#') { grupo = l[1..].Trim(); continue; }
        var campos = l.Split('|');
        var antes = campos[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string texto = campos[1].Trim();
        if (texto.StartsWith("Variação") || texto.StartsWith("O mesmo")) linhas[^1].Arquivos.Add(antes[0]);
        else linhas.Add((grupo, antes[1], texto, [antes[0]]));
    }
    var json = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    var lista = linhas.Select(l => "  " + JsonSerializer.Serialize(new
    {
        grupo = l.Grupo, nome = l.Arquivos.Count > 1 ? l.Arquivos[0].TrimEnd("0123456789".ToCharArray()) : l.Arquivos[0],
        continuo = l.Classe is "Leito" or "Maquina", arquivos = l.Arquivos, texto = l.Texto
    }, json));
    var pagina = File.ReadAllText("ouvir.html").Split("// <lista>", 2);
    File.WriteAllText("ouvir.html", $"{pagina[0]}// <lista>\nconst sons = [\n{string.Join(",\n", lista)}\n];\n// </lista>{pagina[1].Split("// </lista>", 2)[1]}");
}
else
    for (int i = 0; i * 16 < ordem.Count; i++)
    {
        string folha = Path.Combine(pasta, $"_folha{i + 1}.png");
        Regua.Folha(folha, ordem.Skip(16 * i).Take(16).Select(m => Path.Combine(pasta, m.Nome + ".wav")).ToList());
        Console.WriteLine(folha);
    }
return ruins == 0 ? 0 : 1;
