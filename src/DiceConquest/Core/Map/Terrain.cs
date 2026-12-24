namespace DiceConquest.Core.Map;

/// <summary>Ground of a territory. Only the defender benefits from it.</summary>
public enum Terrain
{
    /// <summary>Open ground: no bonus.</summary>
    Plains,

    /// <summary>Trees give some cover.</summary>
    Forest,

    /// <summary>High ground.</summary>
    Hills,

    /// <summary>The hardest natural defense.</summary>
    Mountain,
}

/// <summary>Numbers of each terrain, in one place so rules, AI and help screens agree.</summary>
public static class TerrainInfo
{
    /// <summary>Points added to the sum of the defender's dice.</summary>
    /// <param name="terrain">Which terrain.</param>
    public static int DefenseBonus(Terrain terrain) => terrain switch
    {
        Terrain.Forest => 1,
        Terrain.Hills => 2,
        Terrain.Mountain => 3,
        _ => 0,
    };
}
