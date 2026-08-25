using UnityEngine;

// Entry point: build deck 1 of the hulk, drop the player at the hull breach,
// and run the lift + HUD. World-from-code, same as the three.js game.
public class Bootstrap : MonoBehaviour
{
    string prompt = "";
    bool probeMode;
    PlayerCombat combat;
    static Texture2D white;
    public static ScreenButton hover; // the station button under the crosshair
    public static bool typingCode;
    public static string codeBuffer = "";
    int stationIdx, broodLeft = -1;

    void Start()
    {
        probeMode = Application.absoluteURL.Contains("probe=1");
        Game.Reset();
        Game.SetFloor(0); // the run starts on the BRIDGE
        var d = Game.Data(0);
        var player = new GameObject("player");
        var pc = player.AddComponent<PlayerController>();
        combat = player.AddComponent<PlayerCombat>();
        Game.player = pc;
        pc.Teleport(new Vector3(d.spawn.x, 0.1f, d.spawn.y), d.spawnYawDeg);
        Game.Msg("The bridge. Gear up at the stations — the grav lift goes DOWN.");
        // joint-ops via URL: ?room=1234&host=1 or ?room=1234&join=1
        var urlq = Application.absoluteURL;
        string roomArg = QueryArg(urlq, "room");
        if (roomArg != "" && urlq.Contains("host=1")) Net.Host(roomArg);
        else if (roomArg != "" && urlq.Contains("join=1")) Net.Join(roomArg);
        InvokeRepeating(nameof(PushProbe), 0.5f, 0.5f);
    }

    static string QueryArg(string url, string key)
    {
        int i = url.IndexOf(key + "=");
        if (i < 0) return "";
        int s0 = i + key.Length + 1, e = s0;
        while (e < url.Length && url[e] != '&' && url[e] != '#') e++;
        return url.Substring(s0, e - s0);
    }

    void Update()
    {
        Lift.Tick(Time.deltaTime);
        Net.Tick(Time.deltaTime);
        prompt = "";
        if (typingCode) // the comms screen asked for a room code
        {
            foreach (char c in Input.inputString)
                if (c >= '0' && c <= '9' && codeBuffer.Length < 4) codeBuffer += c;
            if (Input.GetKeyDown(KeyCode.Return) && codeBuffer.Length == 4)
            { typingCode = false; Net.Join(codeBuffer); }
            if (Input.GetKeyDown(KeyCode.Escape)) typingCode = false;
        }
        var lobby = Game.Lobby;
        var p = Game.player;

        // crosshair-as-pointer over station screens (the touchscreens.js idea)
        ScreenButton newHover = null;
        if (p && Physics.Raycast(p.Cam.transform.position, p.Cam.transform.forward, out var shit, 4.2f))
            newHover = shit.collider.GetComponent<ScreenButton>();
        if (newHover != hover)
        {
            if (hover) hover.SetHot(false);
            hover = newHover;
            if (hover) hover.SetHot(true);
        }
        if (hover)
        {
            prompt = "CLICK / E — " + hover.label.text;
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) hover.station.Press(hover);
        }

        // fighter seat interactions outrank everything else
        var pf = PlayerFighter.Current;
        if (pf)
        {
            if (pf.docking) prompt = "DOCKING ASSIST ACTIVE — hands off";
            else if (pf.landed && pf.Occupied)
            {
                prompt = "E — DISEMBARK";
                if (Input.GetKeyDown(KeyCode.E)) pf.Exit();
            }
            else if (pf.flying)
            {
                float dpad = Vector3.Distance(pf.transform.position, pf.pad);
                bool canDock = dpad < 70f || probeMode;
                if (canDock)
                {
                    prompt = "H — ASSISTED DOCKING";
                    if (Input.GetKeyDown(KeyCode.H)) pf.StartDock();
                }
            }
        }
        else if (!hover && p && p.gameObject.activeInHierarchy)
        {
            foreach (var f in PlayerFighter.All) // walk-up boarding
            {
                if (!f.landed || f.Occupied) continue;
                if (Vector3.Distance(p.transform.position, f.transform.position) < 4.4f)
                {
                    prompt = "E — BOARD FIGHTER";
                    if (Input.GetKeyDown(KeyCode.E)) { f.Board(p); break; }
                }
            }
        }

        if (prompt == "" && !hover && lobby && p && !Lift.Busy)
        {
            var cp = lobby.CallPoint;
            float dx = p.transform.position.x - cp.x, dz = p.transform.position.z - cp.z;
            if (dx * dx + dz * dz < 2.6f * 2.6f)
            {
                prompt = "E — CALL THE GRAV LIFT  (deck " + (Game.floor + 1) + ")";
                if (Input.GetKeyDown(KeyCode.E)) Lift.Summon(Game.floor + 1);
            }
        }
        // altitude atmosphere + the landfall objective
        var hd = Game.Data(Game.floor);
        if (hd != null && hd.isHangar)
        {
            var apos = (PlayerFighter.Current && PlayerFighter.Current.flying)
                ? PlayerFighter.Current.transform.position
                : (p ? p.transform.position : Vector3.zero);
            float k = Mathf.InverseLerp(-70f, -230f, apos.y);
            if (Camera.main) Camera.main.backgroundColor = Color.Lerp(new Color(0.008f, 0.01f, 0.02f), new Color(0.63f, 0.7f, 0.56f), k);
            RenderSettings.fogColor = Color.Lerp(hd.theme.fog, new Color(0.58f, 0.64f, 0.5f), k);
            RenderSettings.fogDensity = Mathf.Lerp(0.0022f, 0.0034f, k);

            if (Game.broodTotal > 0)
            {
                int left = 0;
                foreach (var e in Enemy.Active) if (e.transform.position.y < -100f) left++;
                broodLeft = left;
                if (!Game.liberated && left == 0)
                {
                    Game.liberated = true;
                    Game.Msg("DISTRICT LIBERATED — extract and fly home.");
                    Net.SendFlag("lib");
                }
            }
        }
        else broodLeft = -1;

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
                    var spot = ep + dir * 6f;
                    // arrive at the TARGET's altitude — the fight may be on the planet
                    p.Teleport(new Vector3(spot.x, ep.y + 0.1f, spot.z), Mathf.Atan2(ep.x - spot.x, ep.z - spot.z) * Mathf.Rad2Deg);
                }
            }
            if (Input.GetKeyDown(KeyCode.G))
            {
                if (PlayerFighter.Current && PlayerFighter.Current.flying) PlayerFighter.Current.FireAtNearestFoe();
                else combat.FireAtNearest();
            }
            if (Input.GetKeyDown(KeyCode.V)) // straight to the Space Port
            {
                Game.SetFloor(DeckGen.HANGAR_FLOOR);
                var hd2 = Game.Data(DeckGen.HANGAR_FLOOR);
                if (hd2 != null && hd2.fighterPads.Count > 0)
                {
                    var pad = hd2.fighterPads[0];
                    p.Teleport(pad + new Vector3(3.2f, 0.1f, -2f), Mathf.Atan2(-3.2f, 2f) * Mathf.Rad2Deg);
                }
            }
            if (Input.GetKeyDown(KeyCode.B) && Station.All.Count > 0) // cycle station screens
            {
                var st = Station.All[stationIdx++ % Station.All.Count];
                var fwd = st.transform.forward;
                var spot = st.transform.position + fwd * 2.3f;
                p.Teleport(new Vector3(spot.x, 0.1f, spot.z), st.transform.eulerAngles.y + 180f);
            }
            if (Input.GetKeyDown(KeyCode.C)) Game.AddCredits(100);
            if (Input.GetKeyDown(KeyCode.J)) // back to the nearest landed fighter
            {
                PlayerFighter bestF = null; float bfd = 99999f;
                foreach (var f in PlayerFighter.All)
                {
                    if (!f.landed || f.Occupied) continue;
                    float fd = Vector3.Distance(p.transform.position, f.transform.position);
                    if (fd < bfd) { bfd = fd; bestF = f; }
                }
                if (bestF)
                {
                    var fp = bestF.transform.position;
                    p.Teleport(fp + new Vector3(3.2f, 0.1f, 0), 270f);
                }
            }
            var cf = PlayerFighter.Current;
            if (Input.GetKeyDown(KeyCode.L) && cf && cf.flying && hd != null && hd.isHangar)
            {
                cf.transform.position = hd.lz + new Vector3(0, 60f, -70f);
                cf.transform.rotation = Quaternion.LookRotation((hd.lz - cf.transform.position).normalized);
            }
            if (Input.GetKeyDown(KeyCode.M) && cf && cf.flying)
            {
                cf.transform.position = cf.pad + new Vector3(0, 30f, -55f);
                cf.transform.rotation = Quaternion.LookRotation((cf.pad - cf.transform.position).normalized);
            }
            if (Input.GetKeyDown(KeyCode.X)) Game.stats.pts++;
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

        if (Game.floor == DeckGen.HANGAR_FLOOR && !Game.campaignWon)
        {
            GUI.color = new Color(0.55f, 1f, 0.75f);
            string obj = Game.liberated ? "OBJECTIVE: EXTRACT — fly home and dock"
                : broodLeft > 0 ? "OBJECTIVE: PURGE THE DISTRICT — " + broodLeft + " brood left"
                : "OBJECTIVE: OPERATION LANDFALL — descend to the LZ";
            GUI.Label(new Rect(18, 58, 700, 24), obj);
            GUI.color = Color.white;
        }
        var cpf = PlayerFighter.Current;
        if (cpf && cpf.outOfBounds)
        {
            var warn = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 26, fontStyle = FontStyle.Bold };
            GUI.color = new Color(1f, 0.3f, 0.25f);
            GUI.Label(new Rect(0, Screen.height * 0.24f, Screen.width, 40), "RETURN TO THE BATTLEFIELD", warn);
            GUI.Label(new Rect(0, Screen.height * 0.24f + 40, Screen.width, 30), cpf.ObCountdown.ToString("F0"), warn);
            GUI.color = Color.white;
        }
        if (Game.campaignWon)
        {
            var big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 30, fontStyle = FontStyle.Bold };
            GUI.color = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 44), "OPERATION LANDFALL — COMPLETE", big);
            var sub = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            GUI.Label(new Rect(0, Screen.height * 0.3f + 46, Screen.width, 30), "The planet is free.", sub);
            GUI.color = Color.white;
        }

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
            ",\"maxHp\":" + p.maxHp + ",\"stims\":" + Game.stats.stims +
            ",\"xp\":" + Game.stats.xp + ",\"level\":" + Game.stats.level +
            ",\"pts\":" + Game.stats.pts + ",\"ranks\":" + Game.stats.RanksTotal +
            ",\"hover\":\"" + (hover ? hover.id : "") + "\"" +
            SpaceProbe() +
            ",\"fps\":" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0") +
            ",\"t\":" + Time.time.ToString("F1") + "}");
    }

    string SpaceProbe()
    {
        var pf = PlayerFighter.Current;
        var sim = WarSim.ActiveSim;
        var d = Game.Data(Game.floor);
        bool flying = pf && pf.flying;
        // seated (flying OR landed) → report the fighter; afoot → the player
        var pos = pf ? pf.transform.position : (Game.player ? Game.player.transform.position : Vector3.zero);
        bool inSpace = d != null && d.isHangar && pos.z > d.mouthZ;
        int foeHp = -1;
        if (flying)
        {
            float bd = 9999f;
            foreach (var w in WarFighter.Active)
                if (w.team == 1 && w.hp > 0)
                {
                    float dd = Vector3.Distance(pf.transform.position, w.transform.position);
                    if (dd < bd) { bd = dd; foeHp = w.hp; }
                }
        }
        return ",\"flying\":" + (flying ? "true" : "false") +
            ",\"docked\":" + (pf && pf.landed ? "true" : "false") +
            ",\"fhull\":" + (pf ? pf.hull : -1) +
            ",\"inSpace\":" + (inSpace ? "true" : "false") +
            ",\"warF\":" + (sim ? sim.Alive(0) : -1) +
            ",\"warE\":" + (sim ? sim.Alive(1) : -1) +
            ",\"warKills\":" + (sim ? sim.corpsKills + sim.fleetKills : -1) +
            ",\"foeHp\":" + foeHp +
            ",\"alt\":" + pos.y.ToString("F0") +
            ",\"brood\":" + broodLeft +
            ",\"liberated\":" + (Game.liberated ? "true" : "false") +
            ",\"won\":" + (Game.campaignWon ? "true" : "false") +
            ",\"oob\":" + (pf && pf.outOfBounds ? "true" : "false") +
            ",\"net\":" + Net.State +
            ",\"remoteOn\":" + (Net.RemoteOn ? "true" : "false") +
            ",\"remoteFloor\":" + Net.remoteFloor +
            ",\"remoteDist\":" + (Net.RemoteOn ? Vector3.Distance(pos, Net.remotePos).ToString("F1") : "-1");
    }
}
