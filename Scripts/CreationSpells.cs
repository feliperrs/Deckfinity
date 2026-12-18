using System;
using System.Linq;

public partial class ScoreChallenge
{
    private Artifact[] SummonPool() => Enum.GetValues<Artifact>()
        .Where(a => !Artifacts.Contains(a) && !(CurrentShop?.Offers.Any(o => !o.Sold && o.Artifact == a) ?? false))
        .ToArray();

    public string CreationBlock(Consumable item, bool stored)
    {
        if (item == Consumable.Summon)
        {
            if (Artifacts.Count >= ArtifactSlots) return "No free Artifact slot";
            return SummonPool().Length == 0 ? "No available Artifact" : null;
        }

        // Using a stored Spell frees its slot before rewards are created.
        int available = ConsumableSlots - Consumables.Count + (stored ? 1 : 0);
        if (item == Consumable.Alchemy && available < 2) return "Requires 2 free consumable slots";
        return available < 1 ? "No free consumable slot" : null;
    }

    private void CreateRewards(Consumable item)
    {
        void AddRandom(bool spells, int limit)
        {
            int count = Math.Min(limit, ConsumableSlots - Consumables.Count);
            var pool = Enum.GetValues<Consumable>().Where(c => c.IsSpell() == spells && c.IncludeInRoll()).ToArray();
            Random.Shared.Shuffle(pool);
            Consumables.AddRange(pool.Take(count));
        }

        switch (item)
        {
            case Consumable.Orbit:
                Consumables.Add(Consumable.Twins);
                break;
            case Consumable.Conjure:
                AddRandom(true, 2);
                break;
            case Consumable.Stargaze:
                AddRandom(false, 2);
                break;
            case Consumable.Alchemy:
                AddRandom(true, 1);
                AddRandom(false, 1);
                break;
            case Consumable.Summon:
                var pool = SummonPool();
                Artifacts.Add(pool[Random.Shared.Next(pool.Length)]);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(item));
        }
    }
}
