namespace FlappyBird.UI;

/// <summary>
/// Ses dosyası gerektirmeyen efektler: örnekler bellekte sentezlenir.
/// Her efekt ayrı kanalda çaldığı için zıplama sesi puan sesini susturmaz.
/// </summary>
public sealed class SoundEffects : IDisposable
{
    private const int SampleRate = 22050;

    private readonly WaveVoice _flap = Create(4200, (380, 620, 0.07f));
    private readonly WaveVoice _score = Create(7500, (988, 988, 0.07f), (1319, 1319, 0.14f));
    private readonly WaveVoice _coin = Create(5200, (1568, 1568, 0.04f), (2093, 2093, 0.09f));
    private readonly WaveVoice _power = Create(6500, (440, 880, 0.12f), (880, 1760, 0.16f));
    private readonly WaveVoice _shield = Create(7000, (700, 180, 0.18f));
    private readonly WaveVoice _crash = Create(7000, (300, 60, 0.28f));

    public bool Muted { get; set; }

    public void PlayFlap() => Play(_flap);
    public void PlayScore() => Play(_score);
    public void PlayCoin() => Play(_coin);
    public void PlayPowerUp() => Play(_power);
    public void PlayShieldBreak() => Play(_shield);
    public void PlayCrash() => Play(_crash);

    /// <summary>Zıplama ve puan sesi aynı anda çalabiliyor mu? (testler için)</summary>
    public (bool Available, bool Overlapping) ProbeOverlap()
    {
        _score.Play();
        _flap.Play();
        return (_score.IsAvailable && _flap.IsAvailable, _score.IsPlaying && _flap.IsPlaying);
    }

    public void Dispose()
    {
        _flap.Dispose();
        _score.Dispose();
        _coin.Dispose();
        _power.Dispose();
        _shield.Dispose();
        _crash.Dispose();
    }

    private void Play(WaveVoice voice)
    {
        if (!Muted) voice.Play();
    }

    /// <summary>Her parça (başlangıç Hz, bitiş Hz, süre sn) olarak tanımlanır.</summary>
    private static WaveVoice Create(int volume, params (float From, float To, float Seconds)[] parts)
    {
        var samples = new List<short>();
        double phase = 0;
        foreach ((float from, float to, float seconds) in parts)
        {
            int count = (int)(SampleRate * seconds);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase += 2 * Math.PI * (from + (to - from) * t) / SampleRate;
                float attack = Math.Min(1f, i / 60f); // başlangıçtaki "tık" sesini önler
                samples.Add((short)(Math.Sin(phase) * (1 - t) * attack * volume));
            }
        }

        return new WaveVoice(samples.ToArray(), SampleRate);
    }
}
