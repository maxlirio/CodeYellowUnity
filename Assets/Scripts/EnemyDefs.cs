using System.Collections.Generic;
using UnityEngine;

// The hulk's crew manifest — stats ported straight from config.js ENEMIES
// (the non-boss types the floor pools deal). Behaviors are melee / ranged /
// flyer / exploder; summons, splits and ghosts are later-phase debts.
public class EnemyDef
{
    public string id, name;
    public int hp, dmg; public float speed, range, attackTime, aggro;
    public int goldMin, goldMax, xp;
    public bool ranged, fly, trio;
    public float explode;       // bomber blast radius (0 = none)
    public float boltSpeed = 26;
    public Color tint = new Color(0.6f, 0.62f, 0.66f), bolt = new Color(0.5f, 1f, 0.8f);
    public float scale = 1f;    // capsule size multiplier

    static Color Hex(int v) { return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f); }

    public static readonly Dictionary<string, EnemyDef> ALL = new();
    static void D(EnemyDef e) { ALL[e.id] = e; }

    static EnemyDef()
    {
        D(new EnemyDef { id = "minion", name = "Scrap Drone", hp = 32, dmg = 9, speed = 4.8f, range = 2.2f, xp = 12, goldMin = 2, goldMax = 7, attackTime = 0.9f, aggro = 11, scale = 0.8f, tint = Hex(0x4aa8ff) });
        D(new EnemyDef { id = "rogue", name = "Scuttle Unit", hp = 26, dmg = 7, speed = 6.6f, range = 2.1f, xp = 15, goldMin = 3, goldMax = 8, attackTime = 0.7f, aggro = 13, scale = 0.7f, tint = Hex(0x2fe8d0) });
        D(new EnemyDef { id = "warrior", name = "Warframe", hp = 62, dmg = 12, speed = 3.9f, range = 12, xp = 24, goldMin = 5, goldMax = 12, attackTime = 1.3f, aggro = 12, scale = 1.25f, ranged = true, bolt = Hex(0x7fffd0), boltSpeed = 27, tint = Hex(0x8899aa) });
        D(new EnemyDef { id = "bomber", name = "Volatile Cell", hp = 24, dmg = 22, speed = 6.6f, range = 1.8f, xp = 20, goldMin = 4, goldMax = 9, attackTime = 0.4f, aggro = 13, scale = 0.65f, tint = Hex(0x8aff2e), explode = 3.6f });
        D(new EnemyDef { id = "berserker", name = "Feral Husk", hp = 44, dmg = 11, speed = 5.6f, range = 2.2f, xp = 36, goldMin = 8, goldMax = 16, attackTime = 0.55f, aggro = 14, scale = 1f, tint = Hex(0xffb4a4) });
        D(new EnemyDef { id = "brute", name = "Loader Frame", hp = 55, dmg = 15, speed = 4.0f, range = 2.4f, xp = 30, goldMin = 7, goldMax = 14, attackTime = 1.1f, aggro = 11, scale = 1.35f, tint = Hex(0xb8a888) });
        D(new EnemyDef { id = "goblin", name = "Scuttle Swarm", hp = 20, dmg = 6, speed = 6.8f, range = 1.9f, xp = 10, goldMin = 2, goldMax = 5, attackTime = 0.7f, aggro = 13, scale = 0.55f, tint = Hex(0xd6ff2e), trio = true });
        D(new EnemyDef { id = "orcwar", name = "Vault Scavenger", hp = 55, dmg = 13, speed = 5.2f, range = 2.4f, xp = 26, goldMin = 6, goldMax = 12, attackTime = 0.95f, aggro = 12, scale = 1.05f, tint = Hex(0xc8b890) });
        D(new EnemyDef { id = "mage", name = "Hull Raider", hp = 38, dmg = 11, speed = 3.6f, range = 14, xp = 26, goldMin = 6, goldMax = 12, attackTime = 1.4f, aggro = 15, scale = 1f, ranged = true, bolt = Hex(0xff5533), boltSpeed = 30, tint = Hex(0xaa6655) });
        D(new EnemyDef { id = "frostmage", name = "Cryo Raider", hp = 40, dmg = 9, speed = 3.4f, range = 14, xp = 30, goldMin = 7, goldMax = 14, attackTime = 1.5f, aggro = 15, scale = 1f, ranged = true, bolt = Hex(0x77ddff), boltSpeed = 28, tint = Hex(0x88aacc) });
        D(new EnemyDef { id = "sniper", name = "Marksman Unit", hp = 26, dmg = 13, speed = 4.5f, range = 18, xp = 34, goldMin = 8, goldMax = 15, attackTime = 1.7f, aggro = 20, scale = 1f, ranged = true, bolt = Hex(0xffe14d), boltSpeed = 34, tint = Hex(0x999977) });
        D(new EnemyDef { id = "necromancer", name = "Fabricator Unit", hp = 46, dmg = 10, speed = 3.2f, range = 13, xp = 42, goldMin = 10, goldMax = 20, attackTime = 1.5f, aggro = 15, scale = 1.1f, ranged = true, bolt = Hex(0xbb66ff), boltSpeed = 26, tint = Hex(0xddaaff) });
        D(new EnemyDef { id = "plaguebearer", name = "Blight Drifter", hp = 38, dmg = 8, speed = 4.4f, range = 2.2f, xp = 38, goldMin = 9, goldMax = 17, attackTime = 0.95f, aggro = 12, scale = 0.9f, fly = true, tint = Hex(0xc0f0b0) });
        D(new EnemyDef { id = "juggernaut", name = "Siegewalker", hp = 120, dmg = 18, speed = 2.7f, range = 2.6f, xp = 55, goldMin = 14, goldMax = 26, attackTime = 1.3f, aggro = 10, scale = 1.6f, tint = Hex(0xb8b8cc) });
        D(new EnemyDef { id = "ogre", name = "Wrecking Frame", hp = 140, dmg = 24, speed = 3.4f, range = 2.9f, xp = 60, goldMin = 15, goldMax = 28, attackTime = 1.5f, aggro = 11, scale = 1.7f, tint = Hex(0xcc9977) });
        D(new EnemyDef { id = "imp", name = "Gun Drone", hp = 30, dmg = 10, speed = 5.5f, range = 9, xp = 28, goldMin = 7, goldMax = 13, attackTime = 1.3f, aggro = 15, scale = 0.7f, fly = true, ranged = true, bolt = Hex(0x88ccff), boltSpeed = 26, tint = Hex(0x7799bb) });
        D(new EnemyDef { id = "slime", name = "Nanite Mass", hp = 40, dmg = 8, speed = 3.4f, range = 2.0f, xp = 24, goldMin = 5, goldMax = 10, attackTime = 1.0f, aggro = 11, scale = 0.9f, tint = Hex(0x35e8d8) });
        D(new EnemyDef { id = "drake", name = "Plasma Wraith", hp = 90, dmg = 18, speed = 6.0f, range = 10, xp = 70, goldMin = 20, goldMax = 35, attackTime = 1.4f, aggro = 18, scale = 1.3f, fly = true, ranged = true, bolt = Hex(0xff6633), boltSpeed = 22, tint = Hex(0xffc0b0) });
        D(new EnemyDef { id = "glub", name = "Void Drifter", hp = 34, dmg = 11, speed = 4.6f, range = 2.2f, xp = 30, goldMin = 8, goldMax = 14, attackTime = 1.0f, aggro = 15, scale = 0.85f, fly = true, tint = Hex(0xbfd4ff) });
        // THE BROOD — the occupation on the planet (config.js Brood entries)
        D(new EnemyDef { id = "skitter", name = "Skitterling", hp = 30, dmg = 9, speed = 6.8f, range = 2.2f, xp = 18, goldMin = 3, goldMax = 8, attackTime = 0.75f, aggro = 14, scale = 0.7f, fly = true, tint = Hex(0x7a5c8f) });
        D(new EnemyDef { id = "spitter", name = "Bile Spitter", hp = 44, dmg = 12, speed = 4.6f, range = 13, xp = 34, goldMin = 7, goldMax = 14, attackTime = 1.4f, aggro = 15, scale = 1.0f, fly = true, ranged = true, bolt = Hex(0x8aff5c), boltSpeed = 21, tint = Hex(0x6f8f5c) });
        D(new EnemyDef { id = "broodguard", name = "Broodguard", hp = 120, dmg = 20, speed = 4.4f, range = 2.8f, xp = 60, goldMin = 14, goldMax = 26, attackTime = 1.15f, aggro = 13, scale = 1.6f, tint = Hex(0x8f6c5c) });
    }

    // floor pools — port of config.js enemyPool
    public static string[] Pool(int floor)
    {
        if (floor == 1) return new[] { "minion", "minion", "goblin", "goblin", "rogue" };
        if (floor == 2) return new[] { "minion", "goblin", "rogue", "warrior", "bomber", "slime", "orcwar" };
        if (floor <= 4) return new[] { "minion", "goblin", "rogue", "warrior", "mage", "bomber", "brute", "orcwar", "slime", "imp" };
        if (floor <= 6) return new[] { "minion", "goblin", "rogue", "warrior", "warrior", "mage", "bomber", "frostmage", "brute", "berserker", "sniper", "plaguebearer", "orcwar", "orcwar", "imp", "ogre" };
        return new[] { "rogue", "warrior", "warrior", "mage", "mage", "bomber", "frostmage", "berserker", "juggernaut", "plaguebearer", "sniper", "necromancer", "brute", "orcwar", "ogre", "imp", "drake", "glub" };
    }
    public static readonly string[] ARCHERS = { "mage", "frostmage", "sniper", "sniper" };
    public static float EliteChance(int floor) { return Mathf.Min(0.25f, 0.04f + floor * 0.025f); }
    public static int ScaleHp(int hp, int floor) { return Mathf.RoundToInt(hp * (1 + 0.22f * (floor - 1))); }
    public static int ScaleDmg(int dmg, int floor) { return Mathf.RoundToInt(dmg * (1 + 0.13f * (floor - 1))); }
}
