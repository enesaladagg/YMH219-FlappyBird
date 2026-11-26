using FlappyBird.Models;

namespace FlappyBird.Engine;

/// <summary>Aktif güçlendirmelerin kalan sürelerini yönetir.</summary>
public sealed class PowerUps
{
    /// <summary>Kalkan kırıldıktan sonra borulardan hasar alınmayan süre.</summary>
    public const float InvulnerableTime = 1.5f;

    private readonly float[] _remaining = new float[Enum.GetValues<PickupType>().Length];

    public static float DurationOf(PickupType type) => type switch
    {
        PickupType.Shield => 12f,
        PickupType.Magnet => 8f,
        PickupType.Slow => 6f,
        PickupType.Shrink => 8f,
        _ => 0f
    };

    public float Invulnerability { get; private set; }

    public float Remaining(PickupType type) => _remaining[(int)type];

    public bool IsActive(PickupType type) => _remaining[(int)type] > 0;

    /// <summary>Aynı güçlendirme tekrar alınırsa süre yenilenir (üst üste binmez).</summary>
    public void Activate(PickupType type) => _remaining[(int)type] = DurationOf(type);

    public void BreakShield()
    {
        _remaining[(int)PickupType.Shield] = 0;
        Invulnerability = InvulnerableTime;
    }

    public void Update(float deltaTime)
    {
        for (int i = 0; i < _remaining.Length; i++)
            _remaining[i] = Math.Max(0, _remaining[i] - deltaTime);
        Invulnerability = Math.Max(0, Invulnerability - deltaTime);
    }

    public void Clear()
    {
        Array.Clear(_remaining);
        Invulnerability = 0;
    }
}
