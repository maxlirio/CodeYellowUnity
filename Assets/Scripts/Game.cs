using System.Collections.Generic;
using UnityEngine;

// Floor state — ONE WORLD: built decks stay resident and toggle active, so
// travel is a lift ride between real places, never a load screen.
public static class Game
{
    public const string SEED = "codeyellow";

    class FloorState { public DeckGen.DeckData data; public GameObject root; }
    static readonly Dictionary<int, FloorState> floors = new();
    public static int floor = 1;
    public static PlayerController player;
    public static int credits;
    public static string lastMsg = "";
    static float msgT;

    public static void Reset() { floors.Clear(); floor = 1; credits = 0; }

    public static void AddCredits(int n) { credits += n; }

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
        if (Camera.main) Camera.main.backgroundColor = t.fog;
    }

    public static void Msg(string s) { lastMsg = s; msgT = Time.time; }
    public static string CurrentMsg { get { return Time.time - msgT < 3f ? lastMsg : ""; } }
}
