namespace MgzNet.Analysis;

/// <summary>
/// Total resource cost of common technologies, keyed by research id, for the
/// technology sub-score (20% of researched tech cost). Deliberately curated:
/// unknown ids are counted separately rather than guessed.
/// </summary>
internal static class TechCosts
{
    public static readonly IReadOnlyDictionary<int, int> Total = new Dictionary<int, int>
    {
        // Ages & town center
        [101] = 500,   // Feudal Age
        [102] = 1000,  // Castle Age
        [103] = 1800,  // Imperial Age
        [22] = 50,     // Loom
        [8] = 75,      // Town Watch
        [280] = 400,   // Town Patrol
        [213] = 225,   // Wheelbarrow
        [249] = 500,   // Hand Cart

        // Economy
        [202] = 150,   // Double-Bit Axe
        [203] = 250,   // Bow Saw
        [221] = 500,   // Two-Man Saw
        [14] = 150,    // Horse Collar
        [13] = 250,    // Heavy Plow
        [12] = 500,    // Crop Rotation
        [55] = 175,    // Gold Mining
        [182] = 350,   // Gold Shaft Mining
        [278] = 175,   // Stone Mining
        [279] = 350,   // Stone Shaft Mining

        // Blacksmith
        [67] = 150,    // Forging
        [68] = 340,    // Iron Casting
        [75] = 500,    // Blast Furnace
        [199] = 150,   // Fletching
        [200] = 300,   // Bodkin Arrow
        [201] = 500,   // Bracer
        [211] = 100,   // Padded Archer Armor
        [212] = 300,   // Leather Archer Armor
        [219] = 500,   // Ring Archer Armor
        [74] = 100,    // Scale Mail Armor
        [76] = 300,    // Chain Mail Armor
        [77] = 450,    // Plate Mail Armor
        [81] = 150,    // Scale Barding Armor
        [82] = 400,    // Chain Barding Armor
        [80] = 550,    // Plate Barding Armor

        // University
        [50] = 325,    // Masonry
        [51] = 500,    // Architecture
        [194] = 300,   // Fortified Wall
        [45] = 475,    // Ballistics
        [47] = 500,    // Chemistry
        [322] = 300,   // Murder Holes
        [377] = 1100,  // Siege Engineers
        [140] = 350,   // Guard Tower
        [63] = 850,    // Keep
        [380] = 450,   // Heated Shot

        // Market
        [23] = 300,    // Coinage
        [17] = 500,    // Banking
        [48] = 400,    // Caravan
        [15] = 300,    // Guilds

        // Common military upgrades
        [222] = 140,   // Man-at-Arms
        [207] = 265,   // Long Swordsman
        [217] = 400,   // Two-Handed Swordsman
        [264] = 1100,  // Champion
        [197] = 305,   // Pikeman
        [429] = 900,   // Halberdier
        [100] = 200,   // Crossbowman
        [237] = 650,   // Arbalester
        [98] = 360,    // Elite Skirmisher
        [254] = 200,   // Light Cavalry
        [428] = 1100,  // Hussar
        [209] = 600,   // Cavalier
        [265] = 2050,  // Paladin
    };
}
