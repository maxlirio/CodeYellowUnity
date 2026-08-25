using UnityEngine;

// Entry point: build deck 1 of the hulk, drop the player at the hull breach,
// and run the lift + HUD. World-from-code, same as the three.js game.
public class Bootstrap : MonoBehaviour
{
    string prompt = "";
    bool probeMode;
    PlayerCombat combat;
    static Texture2D white;

    void Start()
    {
        probeMode = Application.absoluteURL.Contains("probe=1");
        Game.Reset();
        Game.SetFloor(1);
        var d = Game.Data(1);
        var player = new GameObject("player");
        var pc = player.AddComponent<PlayerController>();
        combat = player.AddComponent<PlayerCombat>();
        Game.player = pc;
        pc.Teleport(new Vector3(d.spawn.x, 0.1f, d.spawn.y), d.spawnYawDeg);
        Game.Msg("Boarding action — clear the deck, find the grav lift.");
        InvokeRepeating(nameof(PushProbe), 0.5f, 0.5f);
    }

    void Update()
    {
        Lift.Tick(Time.deltaTime);
        prompt = "";
        var lobby = Game.Lobby;
        var p = Game.player;
        if (lobby && p && !Lift.Busy)
        {
            var cp = lobby.CallPoint;
            float dx = p.transform.position.x - cp.x, dz = p.transform.position.z - cp.z;
            if (dx * dx + dz * dz < 2.6f * 2.6f)
            {
                prompt = "E — CALL THE GRAV LIFT  (deck " + (Game.floor + 1) + ")";
                if (Input.GetKeyDown(KeyCode.E)) Lift.Summon(Game.floor + 1);
            }
        }
        // probe/dev shortcuts: T = lift lobby, K = near the closest hostile,
        // G = one true aimbot shot (tests the real bolt path headless)
        if ((probeMode || Application.isEditor) && p)
        {
            if (Input.GetKeyDown(KeyCode.T) && lobby)
                p.Teleport(lobby.CallPoint + new Vector3(0, 0.1f, 0), lobby.outYawDeg + 180f);
            if (Input.GetKeyDown(KeyCode.K))
            {
                var e = combat.Nearest(out _, true);
                if (!e) e = combat.Nearest(out _);
                if (e)
                {
                    var ep = e.transform.position;
                    var dir = (p.transform.position - ep).normalized;
                    var spot = ep + dir * 6f + Vector3.up * 0.1f;
                    p.Teleport(new Vector3(spot.x, 0.1f, spot.z), Mathf.Atan2(ep.x - spot.x, ep.z - spot.z) * Mathf.Rad2Deg);
                }
            }
            if (Input.GetKeyDown(KeyCode.G)) combat.FireAtNearest();
        }
    }

    void OnGUI()
    {
        if (!white) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
        var d = Game.Data(Game.floor);
        GUI.color = new Color(0.18f, 0.84f, 0.78f);
        GUI.Label(new Rect(18, 12, 600, 28), "DECK " + Game.floor + " — " + (d != null ? d.theme.name.ToUpper() : ""));
        GUI.color = Color.white;
        var msg = Game.CurrentMsg;
        if (msg != "") GUI.Label(new Rect(18, 36, 700, 28), msg);
        if (prompt != "")
        {
            var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
            GUI.Label(new Rect(Screen.width / 2 - 250, Screen.height - 90, 500, 30), prompt, style);
        }
        GUI.Label(new Rect(Screen.width / 2 - 4, Screen.height / 2 - 8, 10, 16), "·");

        var p = Game.player;
        if (p)
        {
            // hull bar
            float W = 260, H = 16, x0 = 18, y0 = Screen.height - 42;
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(x0 - 2, y0 - 2, W + 4, H + 4), white);
            float frac = Mathf.Clamp01(p.hp / (float)p.maxHp);
            GUI.color = Color.Lerp(new Color(0.85f, 0.25f, 0.2f), new Color(0.25f, 0.85f, 0.5f), frac);
            GUI.DrawTexture(new Rect(x0, y0, W * frac, H), white);
            GUI.color = Color.white;
            GUI.Label(new Rect(x0 + 6, y0 - 1, 200, 20), "HULL " + p.hp + " / " + p.maxHp);
            // credits + hostiles
            GUI.color = new Color(1f, 0.81f, 0.18f);
            GUI.Label(new Rect(Screen.width - 190, 12, 175, 24), Game.credits + " CREDITS");
            GUI.color = new Color(1f, 0.45f, 0.35f);
            GUI.Label(new Rect(Screen.width - 190, 34, 175, 24), Enemy.Active.Count + " HOSTILES");
            GUI.color = Color.white;
            // damage flash
            float since = Time.time - p.lastHitTime;
            if (since < 0.45f)
            {
                GUI.color = new Color(0.9f, 0.1f, 0.1f, 0.35f * (1 - since / 0.45f));
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
                GUI.color = Color.white;
            }
        }
    }

    void PushProbe()
    {
        var p = Game.player;
        if (!p) return;
        var pos = p.transform.position;
        float nd = -1; Enemy near = null;
        if (combat) near = combat.Nearest(out nd);
        ProbeBridge.Push(
            "{\"x\":" + pos.x.ToString("F2") + ",\"y\":" + pos.y.ToString("F2") +
            ",\"z\":" + pos.z.ToString("F2") + ",\"yaw\":" + p.transform.eulerAngles.y.ToString("F1") +
            ",\"floor\":" + Game.floor +
            ",\"lift\":\"" + Lift.State + "\",\"doorK\":" + Lift.DoorK.ToString("F2") +
            ",\"grounded\":" + (p.Grounded ? "true" : "false") +
            ",\"hp\":" + p.hp + ",\"credits\":" + Game.credits +
            ",\"enemies\":" + Enemy.Active.Count +
            ",\"nearDist\":" + (near ? nd.ToString("F1") : "-1") +
            ",\"nearHp\":" + (near ? near.hp : -1) +
            ",\"fps\":" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0") +
            ",\"t\":" + Time.time.ToString("F1") + "}");
    }
}
