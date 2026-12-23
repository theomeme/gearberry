using Godot;
using System;

// Pequenos sinais sonoros sintetizados localmente, sem arquivos de áudio externos.
public sealed class Sons
{
    private readonly AudioStreamPlayer _motor, _toque;
    private readonly AudioStreamWav _chamada = Notas(.12f, 784, 1046);
    private readonly AudioStreamWav _tigela = Notas(.1f, 660, 880);
    private readonly AudioStreamWav _nhac = Notas(.09f, 330, 440, 555);
    private readonly AudioStreamWav _final = Notas(.15f, 523, 659, 784, 1046);
    private readonly AudioStreamWav _clique = Notas(.055f, 220, 175);
    private readonly AudioStreamWav _agrado = Notas(.13f, 587, 740, 880);
    private readonly AudioStreamWav _gota = Notas(.05f, 880, 1320, 1175);

    public Sons(Node pai)
    {
        _toque = new AudioStreamPlayer { VolumeDb = -14 };
        _motor = new AudioStreamPlayer { VolumeDb = -26 };
        var som = Notas(.18f, 110, 123);
        som.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        som.LoopEnd = som.Data.Length / 2;
        _motor.Stream = som;
        pai.AddChild(_motor);
        pai.AddChild(_toque);
    }

    private static AudioStreamWav Notas(float duracao, params int[] frequencias)
    {
        const int hz = 22050;
        int n = (int)(hz * duracao);
        byte[] dados = new byte[n * 2 * frequencias.Length];
        for (int j = 0; j < frequencias.Length; j++)
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double ganho = Math.Sin(Math.PI * t) * Math.Exp(-2 * t);
                short v = (short)(30000 * ganho * Math.Sin(Math.Tau * frequencias[j] * i / hz));
                int k = 2 * (j * n + i);
                dados[k] = (byte)v;
                dados[k + 1] = (byte)(v >> 8);
            }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = hz, Data = dados };
    }

    public void Atualizar(Lanche estado, bool cheiaAntes, int comeuAntes, bool? emProducao = null)
    {
        bool ligado = emProducao ?? estado.Movendo;
        if (ligado != _motor.Playing)
        {
            if (ligado) _motor.Play();
            else _motor.Stop();
        }
        if (estado.Comeu != comeuAntes) Tocar(estado.Terminou ? _final : _nhac);
        else if (!cheiaAntes && estado.TigelaCheia) Tocar(_tigela);
    }
    public void Producao(bool ligado, bool serviu)
    {
        if (ligado && !_motor.Playing) _motor.Play();
        if (!ligado && _motor.Playing) _motor.Stop();
        if (serviu) Tocar(_nhac);
    }
    public void SilenciarMotor() => _motor.Stop();
    public void Chamar() => Tocar(_chamada);
    public void Clicar() => Tocar(_clique);
    public void Pingar() => Tocar(_gota);
    public void Agradar() => Tocar(_agrado);
    private void Tocar(AudioStreamWav som)
    {
        _toque.Stream = som;
        _toque.Play();
    }
}
