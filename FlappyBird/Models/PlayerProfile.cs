namespace FlappyBird.Models;

/// <summary>Oyuncunun kalıcı verisi: cüzdan, sahip olunan ve kuşanılan görünümler.</summary>
public sealed class PlayerProfile
{
    public int Coins { get; set; }
    public List<string> Owned { get; set; } = new();
    public string Bird { get; set; } = "bird.classic";
    public string Map { get; set; } = "map.day";
    public string Pipe { get; set; } = "pipe.green";

    /// <summary>Ücretsiz olanlar her zaman sahip sayılır.</summary>
    public bool Owns(Cosmetic item) => item.Price == 0 || Owned.Contains(item.Id);

    public bool IsEquipped(Cosmetic item) => item.Id == Bird || item.Id == Map || item.Id == Pipe;

    public void Equip(Cosmetic item)
    {
        if (!Owns(item)) return;
        switch (item.Kind)
        {
            case CosmeticKind.Bird: Bird = item.Id; break;
            case CosmeticKind.Map: Map = item.Id; break;
            default: Pipe = item.Id; break;
        }
    }

    /// <returns>Satın alma gerçekleştiyse true.</returns>
    public bool TryBuy(Cosmetic item)
    {
        if (Owns(item) || Coins < item.Price) return false;
        Coins -= item.Price;
        Owned.Add(item.Id);
        return true;
    }

    /// <summary>Elle bozulmuş veya eski dosyadaki geçersiz değerleri düzeltir.</summary>
    public void Sanitize()
    {
        Coins = Math.Max(0, Coins);
        Owned = (Owned ?? new()).Where(id => id is not null && Catalog.Find(id) is not null).Distinct().ToList();

        var defaults = new PlayerProfile();
        if (!IsValid(Bird, CosmeticKind.Bird)) Bird = defaults.Bird;
        if (!IsValid(Map, CosmeticKind.Map)) Map = defaults.Map;
        if (!IsValid(Pipe, CosmeticKind.Pipe)) Pipe = defaults.Pipe;

        bool IsValid(string id, CosmeticKind kind) =>
            id is not null && Catalog.Find(id) is { } item && item.Kind == kind && Owns(item);
    }
}
