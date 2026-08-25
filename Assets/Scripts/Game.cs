using System.Collections.Generic;
using UnityEngine;

// Floor state — ONE WORLD: built decks stay resident and toggle active, so
// travel is a lift ride between real places, never a load screen.
public static class Game
{
    public const string SEED = "codeyellow";

    class FloorState { public DeckGen.DeckData data; public GameObject root; }
    static readonly Dictionary<int, FloorState> floors = new();
    public static int floor;
    public static PlayerController player;
    public static int credits;
    public static bool liberated, campaignWon;
    public static int broodTotal;
    public static string lastMsg = "";
    static float msgT;

    // the run's meta — skills, purchases, progression (ports config.js SKILLS
    // / SHOP_ITEMS effects and XP_FOR_LEVEL)
    public class RunStats
    {
        public readonly Dictionary<string, int> ranks = new();
        public readonly Dictionary<string, int> buys = new();
        public int stims, xp, level = 1, pts, atkBonus, hpBonus;
        public int Rank(string id) { return ranks.TryGetValue(id, out var r) ? r : 0; }
        public int Bought(string id) { return buys.TryGetValue(id, out var b) ? b : 0; }
        public int MaxHp { get { return 115 + hpBonus + Rank("frame") * 22; } }
        public float Speed { get { return 8.8f + Rank("servos") * 0.5f; } }
        public float Crit { get { return 0.1f + Rank("optics") * 0.06f; } }
        public float DmgMult { get { return 1f + Rank("drills") * 0.09f; } }
        public float DamageReduction { get { return Rank("plating") * 0.08f; } }
        public float Regen { get { return Rank("nanorepair") * 0.5f; } }
        public int RanksTotal { get { int n = 0; foreach (var r in ranks.Values) n += r; return n; } }
    }
    public static RunStats stats = new();

    public static void Reset() { floors.Clear(); floor = 0; credits = 0; stats = new RunStats(); liberated = campaignWon = false; broodTotal = 0; }

    public static void AddCredits(int n) { credits += n; }

    public static int XpFor(int lv) { return Mathf.RoundToInt(45f * Mathf.Pow(lv, 1.35f)); }
    public static void AddXp(int n)
    {
        stats.xp += n;
        while (stats.xp >= XpFor(stats.level))
        {
            stats.xp -= XpFor(stats.level);
            stats.level++;
            stats.pts++;
            Msg("LEVEL " + stats.level + " — +1 training point");
        }
    }

    public static DeckGen.DeckData Data(int n) { return floors.TryGetValue(n, out var f) ? f.data : null; }

    public static LiftLobby Lobby
    {
        get
        {
            if (!floors.TryGetValue(floor, out var f) || !f.root) return null;
            var dr = f.root.GetComponent<DeckRoot>();
            return dr ? dr.lobby : null;
        }
    }

    public static GameObject EnsureBuilt(int n)
    {
        if (floors.TryGetValue(n, out var f) && f.root) return f.root;
        var data = DeckGen.Generate(SEED, n);
        var root = DeckBuilder.Build(data);
        root.SetActive(false);
        floors[n] = new FloorState { data = data, root = root };
        return root;
    }

    public static void SetFloor(int n)
    {
        if (floors.TryGetValue(floor, out var cur) && cur.root) cur.root.SetActive(false);
        var root = EnsureBuilt(n);
        root.SetActive(true);
        floor = n;
        ApplyAtmosphere(floors[n].data.theme);
    }

    static void ApplyAtmosphere(DeckTheme t)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = t.fog;
        RenderSettings.fogDensity = t.density * 1.8f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = t.hemi * 1.15f;
        RenderSettings.ambientEquatorColor = t.amb * 0.85f;
        RenderSettings.ambientGroundColor = t.fog * 3.5f;
        DynamicGI.UpdateEnvironment(); // runtime ambient edits don't apply without this
        if (Camera.main)
        {
            // no skybox anywhere aboard — the void is black, interiors clear to fog
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = t.id == "port" ? new Color(0.008f, 0.01f, 0.02f) : t.fog;
        }
    }

    public static void Msg(string s) { lastMsg = s; msgT = Time.time; }
    public static string CurrentMsg { get { return Time.time - msgT < 3f ? lastMsg : ""; } }
}
