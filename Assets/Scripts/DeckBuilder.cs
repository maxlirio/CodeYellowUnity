using System.Collections.Generic;
using UnityEngine;

// Turns DeckData into world geometry: run-merged floors/ceilings/walls (one
// box per contiguous strip, not one per cell), catwalk plates with rails and
// ramps, semantic decor as tinted boxes (the art pass replaces these), grav
// beams, and the GRAV LIFT LOBBY with physical sliding doors.
public static class DeckBuilder
{
    const float CELL = DeckGen.CELL, PLAT_H = DeckGen.PLATFORM_H;
    const float WALL_H = 12f, CEIL_LOW = 7.2f, CEIL_TALL = 12f;

    // edit-mode safe destroy (the Snapshot tool builds decks outside playmode)
    public static void Kill(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

    static Material baseLit;
    public static Material Mat(Color c, float metal = 0.15f, float smooth = 0.4f)
    {
        if (!baseLit) baseLit = Resources.Load<Material>("BaseLit");
        var m = baseLit ? new Material(baseLit) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", smooth);
        return m;
    }
    static Material baseGlow;
    public static Material Glow(Color c, float intensity = 2f)
    {
        // instance the Resources glow material — its baked-in emission keyword
        // keeps the _EMISSION variant alive in stripped player builds
        if (!baseGlow) baseGlow = Resources.Load<Material>("BaseGlow");
        var m = baseGlow ? new Material(baseGlow) : Mat(Color.black);
        m.color = Color.black;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * intensity);
        return m;
    }

    public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, float yawDeg = 0)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        if (!g.TryGetComponent<BoxCollider>(out _)) g.AddComponent<BoxCollider>(); // engine-stripping guard
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = size;
        if (yawDeg != 0) g.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        if (!g.TryGetComponent<CapsuleCollider>(out _)) g.AddComponent<CapsuleCollider>(); // stripping guard
        g.transform.SetParent(parent, false);
        g.transform.position = pos + new Vector3(0, height / 2, 0);
        g.transform.localScale = new Vector3(radius * 2, height / 2, radius * 2);
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    public static GameObject Build(DeckGen.DeckData d)
    {
        var root = new GameObject("deck" + d.floor);
        var t = root.transform;
        var accent = d.theme.accent;

        var hullM = Mat(new Color(0.34f, 0.37f, 0.41f), 0.4f, 0.45f);
        var floorM = Mat(new Color(0.42f, 0.44f, 0.47f), 0.3f, 0.35f);
        var ceilM = Mat(new Color(0.27f, 0.29f, 0.33f), 0.35f, 0.3f);
        var platM = Mat(new Color(0.44f, 0.46f, 0.49f), 0.45f, 0.4f);
        var railM = Mat(new Color(0.35f, 0.37f, 0.33f), 0.5f, 0.5f);
        var accentGlow = Glow(accent, 2.2f);

        int w = d.w, h = d.h;
        bool Walk(int x, int y) { return d.Walkable(x, y); }
        int Idx(int x, int y) => y * w + x;

        // ---- floors: greedy row-merge over walkable cells (ramps get slopes) ----
        for (int y = 0; y < h; y++)
        {
            int runStart = -1;
            for (int x = 0; x <= w; x++)
            {
                bool flat = x < w && Walk(x, y) && d.At(x, y) != DeckGen.RAMP;
                if (flat && runStart < 0) runStart = x;
                if (!flat && runStart >= 0)
                {
                    float x0 = runStart * CELL - CELL / 2, x1 = x * CELL - CELL / 2;
                    Box(t, "floor", new Vector3((x0 + x1) / 2, -0.1f, y * CELL), new Vector3(x1 - x0, 0.2f, CELL), floorM);
                    runStart = -1;
                }
            }
        }

        // ---- ceilings: row-merge, height by the tall map ----
        for (int y = 0; y < h; y++)
        {
            int runStart = -1; byte runTall = 0;
            for (int x = 0; x <= w; x++)
            {
                bool wk = x < w && Walk(x, y);
                byte tl = wk ? d.tall[Idx(x, y)] : (byte)0;
                bool cont = wk && runStart >= 0 && tl == runTall;
                if (wk && runStart < 0) { runStart = x; runTall = tl; }
                else if (runStart >= 0 && !cont)
                {
                    float ch = runTall == 1 ? CEIL_TALL : CEIL_LOW;
                    float x0 = runStart * CELL - CELL / 2, x1 = x * CELL - CELL / 2;
                    Box(t, "ceil", new Vector3((x0 + x1) / 2, ch + 0.1f, y * CELL), new Vector3(x1 - x0, 0.2f, CELL), ceilM);
                    if (wk) { runStart = x; runTall = tl; } else runStart = -1;
                }
            }
        }

        // ---- walls: SOLID cells adjacent to walkable, row-merged full-height ----
        bool Boundary(int x, int y)
        {
            if (d.At(x, y) != DeckGen.SOLID) return false;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    if (Walk(x + dx, y + dy)) return true;
            return false;
        }
        for (int y = 0; y < h; y++)
        {
            int runStart = -1;
            for (int x = 0; x <= w; x++)
            {
                bool b = x < w && Boundary(x, y);
                if (b && runStart < 0) runStart = x;
                if (!b && runStart >= 0)
                {
                    float x0 = runStart * CELL - CELL / 2, x1 = x * CELL - CELL / 2;
                    Box(t, "wall", new Vector3((x0 + x1) / 2, WALL_H / 2, y * CELL), new Vector3(x1 - x0, WALL_H, CELL), hullM);
                    runStart = -1;
                }
            }
        }

        // ---- catwalk / balcony plates + rails ----
        bool Elevated(int x, int y) { return x >= 0 && y >= 0 && x < w && y < h && d.elev[Idx(x, y)] == 1; }
        foreach (var p in d.platforms)
        {
            foreach (var c in p.cells)
            {
                Box(t, "plat", new Vector3(c.x * CELL, PLAT_H - 0.15f, c.y * CELL), new Vector3(CELL, 0.3f, CELL), platM);
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = c.x + dx, ny = c.y + dy;
                    bool isRamp = p.rampCells.Contains(new Vector2Int(nx, ny));
                    if (d.At(nx, ny) == DeckGen.SOLID || Elevated(nx, ny) || isRamp) continue;
                    Box(t, "rail",
                        new Vector3(c.x * CELL + dx * (CELL / 2 - 0.08f), PLAT_H + 0.55f, c.y * CELL + dy * (CELL / 2 - 0.08f)),
                        new Vector3(dx != 0 ? 0.16f : CELL, 1.1f, dy != 0 ? 0.16f : CELL), railM);
                }
            }
            foreach (var rc in p.rampCells)
            {
                var rd = d.ramps[Idx(rc.x, rc.y)];
                // slope from ground at the ramp cell's outer edge up to the plate
                float len = Mathf.Sqrt(CELL * CELL + PLAT_H * PLAT_H);
                var mid = new Vector3(rc.x * CELL, PLAT_H / 2 - 0.1f, rc.y * CELL);
                var g = Box(t, "ramp", mid, new Vector3(rd.dx != 0 ? len : CELL * 0.96f, 0.25f, rd.dy != 0 ? len : CELL * 0.96f), platM);
                float ang = Mathf.Atan2(PLAT_H, CELL) * Mathf.Rad2Deg;
                // tilt down toward the approach direction (dx,dy points from approach into the plate)
                g.transform.rotation = rd.dx != 0
                    ? Quaternion.Euler(0, 0, rd.dx * ang)
                    : Quaternion.Euler(-rd.dy * ang, 0, 0);
            }
        }

        // ---- grav beams up to the balconies ----
        foreach (var gl in d.gravlifts)
        {
            var beamM = Glow(accent, 1.4f);
            var beam = Cyl(t, "gravbeam", new Vector3(gl.x, 0, gl.z), 0.22f, gl.y + 0.6f, beamM);
            Kill(beam.GetComponent<CapsuleCollider>()); // visual only — the field, not a pole
            var pad = Cyl(t, "gravpad", new Vector3(gl.x, 0, gl.z), 1.15f, 0.12f, accentGlow);
            Kill(pad.GetComponent<CapsuleCollider>());
            var zone = new GameObject("gravzone");
            zone.transform.SetParent(t, false);
            zone.transform.position = new Vector3(gl.x, 0, gl.z);
            var gz = zone.AddComponent<GravBeam>();
            gz.top = gl.y;
        }

        // ---- semantic decor as tinted boxes ----
        var crateM = Mat(new Color(0.42f, 0.38f, 0.30f), 0.2f, 0.35f);
        Color[] tones = {
            Color.Lerp(accent, new Color(0.35f, 0.37f, 0.4f), 0.55f),
            new Color(0.33f, 0.38f, 0.42f),
            new Color(0.45f, 0.40f, 0.30f),
        };
        foreach (var dc in d.decor)
        {
            var pos = new Vector3(dc.x, dc.h / 2, dc.z);
            switch (dc.kind)
            {
                case "crate":
                    Box(t, "crate", pos, new Vector3(dc.w, dc.h, dc.d), crateM, dc.yaw);
                    break;
                case "container":
                    var cm = Mat(tones[dc.tone], 0.35f, 0.45f);
                    Box(t, "container", pos, new Vector3(dc.w, dc.h, dc.d), cm, dc.yaw);
                    if (dc.stacked) Box(t, "container2", pos + new Vector3(0.15f, dc.h, 0.1f), new Vector3(dc.w, dc.h, dc.d), Mat(tones[(dc.tone + 1) % 3], 0.35f, 0.45f), dc.yaw);
                    break;
                case "machine":
                    Box(t, "machine", pos, new Vector3(dc.w, dc.h, dc.d), Mat(new Color(0.24f, 0.27f, 0.30f), 0.5f, 0.5f), dc.yaw);
                    if (dc.lit) Box(t, "machinelamp", pos + new Vector3(0, dc.h / 2 - 0.5f, 0), new Vector3(dc.w * 0.5f, 0.25f, dc.d * 0.5f), accentGlow, dc.yaw);
                    break;
                case "turbine":
                    Cyl(t, "turbine", new Vector3(dc.x, 0, dc.z), dc.w / 2, dc.h, Mat(new Color(0.28f, 0.24f, 0.22f), 0.55f, 0.5f));
                    Cyl(t, "turbineglow", new Vector3(dc.x, dc.h * 0.45f, dc.z), dc.w / 2 + 0.06f, 0.5f, Glow(accent, 2.6f));
                    break;
                case "drum":
                    Cyl(t, "drum", new Vector3(dc.x, 0, dc.z), 1f, dc.h, Mat(new Color(0.5f, 0.32f, 0.2f), 0.4f, 0.45f));
                    break;
                case "bunk":
                    Box(t, "bunk", pos, new Vector3(dc.w, dc.h, dc.d), Mat(new Color(0.3f, 0.33f, 0.38f), 0.2f, 0.3f));
                    break;
                case "table":
                    Box(t, "table", pos, new Vector3(dc.w, dc.h, dc.d), Mat(new Color(0.36f, 0.34f, 0.3f), 0.25f, 0.35f));
                    break;
                case "pillar":
                    Box(t, "pillar", new Vector3(dc.x, dc.h / 2, dc.z), new Vector3(dc.w, dc.h, dc.d), hullM);
                    break;
                case "shuttle":
                    Box(t, "shuttle", pos, new Vector3(dc.w, dc.h, dc.d), Mat(new Color(0.34f, 0.37f, 0.40f), 0.6f, 0.55f), dc.yaw);
                    Box(t, "shuttlefin", pos + new Vector3(0, dc.h * 0.7f, 0), new Vector3(dc.w * 0.3f, dc.h * 0.8f, dc.d * 0.3f), Mat(new Color(0.30f, 0.33f, 0.36f), 0.6f, 0.55f), dc.yaw);
                    break;
                case "breach":
                    // the ragged hull breach you boarded through — a glowing rim
                    var rim = Box(t, "breachrim", new Vector3(dc.x, 0.06f, dc.z), new Vector3(dc.w, 0.12f, dc.d), Glow(new Color(1f, 0.45f, 0.15f), 1.6f));
                    Kill(rim.GetComponent<BoxCollider>());
                    break;
            }
        }

        // per-deck service light: a dim theme-tinted directional carries base
        // readability (runtime ambient is unreliable in WebGL players)
        var sunG = new GameObject("servicelight");
        sunG.transform.SetParent(t, false);
        sunG.transform.rotation = Quaternion.Euler(62f, -38f, 0);
        var sun = sunG.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = Color.Lerp(new Color(0.85f, 0.88f, 0.92f), d.theme.hemi, 0.5f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.None;

        // ---- accent lighting: one point light per hold, plus ambient tune ----
        foreach (var hold in d.holds)
        {
            var lg = new GameObject("holdlight");
            lg.transform.SetParent(t, false);
            lg.transform.position = new Vector3(hold.cx * CELL, (hold.tall ? CEIL_TALL : CEIL_LOW) - 1.6f, hold.cy * CELL);
            var li = lg.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = Color.Lerp(Color.white, accent, 0.35f);
            li.intensity = 40f;
            li.range = Mathf.Max(hold.w, hold.h) * CELL * 0.9f;
            // emissive light strip down the hold ceiling — holds read lit even
            // where the point light's falloff gives out
            float ch2 = (hold.tall ? CEIL_TALL : CEIL_LOW) - 0.12f;
            bool along2 = hold.w >= hold.h;
            var strip = Box(t, "lightstrip",
                new Vector3(hold.cx * CELL, ch2, hold.cy * CELL),
                new Vector3(along2 ? hold.w * CELL * 0.6f : 0.9f, 0.08f, along2 ? 0.9f : hold.h * CELL * 0.6f),
                Glow(new Color(0.85f, 0.93f, 1f), 1.7f));
            Kill(strip.GetComponent<BoxCollider>());
        }

        // ---- THE BRIDGE (deck 0): void windows north, stations south ----
        if (d.floor == 0)
        {
            float innerZ = (h - 2) * CELL + CELL / 2 - 0.2f; // north wall inner face
            var voidM = Glow(new Color(0.05f, 0.09f, 0.16f), 0.9f);
            var win = Box(t, "voidwindow", new Vector3(w * CELL / 2 - CELL, 3.2f, innerZ), new Vector3((w - 6) * CELL, 3.2f, 0.1f), voidM);
            Kill(win.GetComponent<BoxCollider>());
            Box(t, "winsill", new Vector3(w * CELL / 2 - CELL, 1.35f, innerZ - 0.15f), new Vector3((w - 6) * CELL, 0.25f, 0.3f), Mat(new Color(0.3f, 0.33f, 0.38f), 0.5f, 0.5f));
            float sz = 1 * CELL - CELL / 2 + 0.45f; // south wall inner face
            Station.Build(t, "armory", "THE ARMORY", new Vector3(8 * CELL, 0, sz), 0, d.theme.accent);
            Station.Build(t, "training", "TRAINING", new Vector3(14 * CELL, 0, sz), 0, d.theme.accent);
            Station.Build(t, "med", "MED STATION", new Vector3(20 * CELL, 0, sz), 0, d.theme.accent);
            Station.Build(t, "comms", "COMMS — JOINT OPS", new Vector3(25 * CELL, 0, sz), 0, d.theme.accent);
        }

        // ---- THE SPACE PORT: mouth lattice, the void, the war ----
        if (d.isHangar)
        {
            float mx0 = d.mouthX0, mx1 = d.mouthX1, mz = d.mouthZ;
            var mouthC = new Vector3((mx0 + mx1) / 2, 5f, mz);
            var latM = Glow(d.theme.accent, 1.1f);
            for (float x = mx0; x <= mx1; x += 4f)
            {
                var s = Box(t, "lat_v", new Vector3(x, CEIL_TALL / 2, mz), new Vector3(0.07f, CEIL_TALL, 0.07f), latM);
                Kill(s.GetComponent<BoxCollider>()); // you FLY through the field
            }
            for (float y = 1.5f; y < CEIL_TALL; y += 3f)
            {
                var s = Box(t, "lat_h", new Vector3((mx0 + mx1) / 2, y, mz), new Vector3(mx1 - mx0, 0.06f, 0.06f), latM);
                Kill(s.GetComponent<BoxCollider>());
            }
            // knee-high sill keeps boots out of the vacuum; fighters clear it
            var sill = Box(t, "mouthsill", new Vector3((mx0 + mx1) / 2, 0.6f, mz), new Vector3(mx1 - mx0, 1.2f, 0.35f), hullM);
            sill.GetComponent<MeshRenderer>().enabled = false;
            // exterior hull plates framing the mouth (the ship seen from space)
            Box(t, "hull_top", new Vector3((mx0 + mx1) / 2, CEIL_TALL + 3f, mz + 0.8f), new Vector3(mx1 - mx0 + 24, 6f, 1.6f), hullM);
            Box(t, "hull_left", new Vector3(mx0 - 6f, CEIL_TALL / 2 + 1, mz + 0.8f), new Vector3(12f, CEIL_TALL + 8, 1.6f), hullM);
            Box(t, "hull_right", new Vector3(mx1 + 6f, CEIL_TALL / 2 + 1, mz + 0.8f), new Vector3(12f, CEIL_TALL + 8, 1.6f), hullM);
            Box(t, "hull_under", new Vector3((mx0 + mx1) / 2, -2.2f, mz + 0.8f), new Vector3(mx1 - mx0 + 24, 4f, 1.6f), hullM);

            // the stars — a deterministic shell of them beyond the mouth
            var srng = new Rng(Game.SEED + ":stars");
            var space = new GameObject("space");
            space.transform.SetParent(t, false);
            var starM = Glow(new Color(0.92f, 0.95f, 1f), 1.8f);
            for (int i = 0; i < 240; i++)
            {
                var dir = new Vector3(srng.Next() * 2 - 1, srng.Next() * 2 - 1, srng.Next()).normalized;
                float r = 260f + srng.Next() * 240f;
                var star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Kill(star.GetComponent<SphereCollider>());
                star.name = "star";
                star.transform.SetParent(space.transform, false);
                star.transform.position = mouthC + dir * r;
                star.transform.localScale = Vector3.one * (0.7f + srng.Next() * 1.1f);
                star.GetComponent<Renderer>().sharedMaterial = starM;
            }

            // the fighter row: pad rings + boardable birds, noses at the mouth
            foreach (var pad in d.fighterPads)
            {
                var ring = Cyl(t, "padring", pad + new Vector3(0, 0.02f, 0), 2.2f, 0.06f, Glow(d.theme.accent, 1.5f));
                Kill(ring.GetComponent<CapsuleCollider>());
                var fgo = new GameObject("fighter");
                fgo.transform.SetParent(t, false);
                fgo.transform.position = pad;
                FighterKit.BuildVisual(fgo.transform, d.theme.accent);
                var pf = fgo.AddComponent<PlayerFighter>();
                pf.pad = pad;
            }

            // the war, already underway out there
            if (Application.isPlaying)
            {
                var simGo = new GameObject("warsim");
                simGo.transform.SetParent(t, false);
                var sim = simGo.AddComponent<WarSim>();
                sim.center = mouthC + new Vector3(0, 14f, 120f);
                sim.radius = 170f;
            }

            // ---- THE PLANET BELOW — landfall is elevation, not a mode ----
            float PY = DeckGen.PLANET_Y;
            var lz = d.lz;
            PlanetKit.BuildTerrain(t, d);
            Box(t, "lzpad", new Vector3(lz.x, PY + 0.06f, lz.z), new Vector3(17, 0.14f, 17), Mat(new Color(0.34f, 0.36f, 0.4f), 0.4f, 0.4f));
            var lzRing = Cyl(t, "lzring", lz + new Vector3(0, 0.12f, 0), 9.2f, 0.07f, Glow(new Color(0.31f, 0.91f, 0.88f), 1.8f));
            Kill(lzRing.GetComponent<CapsuleCollider>());
            var beacon = Box(t, "lzbeacon", lz + new Vector3(8.2f, 6f, 8.2f), new Vector3(0.3f, 12f, 0.3f), Glow(new Color(0.31f, 0.91f, 0.88f), 2.4f));
            Kill(beacon.GetComponent<BoxCollider>());
            foreach (var b in d.buildings)
            {
                // an invisible collider box guards each block; PlanetKit dresses it
                var box = Box(t, "bld", new Vector3(b.x, PY + b.h / 2, b.z), new Vector3(b.w, b.h, b.d), hullM, b.yaw);
                box.GetComponent<MeshRenderer>().enabled = false;
                PlanetKit.BuildBuilding(t, b);
            }
            if (Application.isPlaying)
            {
                int brood = 0;
                foreach (var s2 in d.enemySpawns) if (s2.y < -100f) brood++;
                Game.broodTotal = brood;
            }
        }

        // ---- THE GRAV LIFT LOBBY (port of the dungeon.js walk-in cab) ----
        var lobby = BuildLiftLobby(t, d, accentGlow);
        root.AddComponent<DeckRoot>().lobby = lobby;

        // ---- the deck's hostiles (runtime only — Snapshot stays lifeless) ----
        if (Application.isPlaying)
        {
            var eRoot = new GameObject("enemies");
            eRoot.transform.SetParent(t, false);
            int nid = 0;
            foreach (var s in d.enemySpawns) Enemy.Spawn(eRoot.transform, s, d.floor, nid++);
        }
        return root;
    }

    static LiftLobby BuildLiftLobby(Transform t, DeckGen.DeckData d, Material accentGlow)
    {
        var stairs = d.CellWorld(d.stairsCell.x, d.stairsCell.y);
        float px = d.portalDir.x, pz = d.portalDir.y;
        float lobbyYaw = Mathf.Atan2(px, pz) * Mathf.Rad2Deg;   // local +z faces the wall
        var lob = new GameObject("liftlobby");
        lob.transform.SetParent(t, false);
        // cab INSIDE the walkable cell, housing back kissing the wall plane
        lob.transform.position = stairs + new Vector3(px, 0, pz) * (CELL / 2 - 2.95f);
        lob.transform.rotation = Quaternion.Euler(0, lobbyYaw, 0);

        var wallM = Mat(new Color(0.137f, 0.165f, 0.2f), 0.4f, 0.35f);
        var leafM = Mat(new Color(0.17f, 0.21f, 0.26f), 0.5f, 0.5f);
        GameObject LB(string name, Material m, float sx, float sy, float sz, float x, float y, float z)
        {
            var g = Box(lob.transform, name, Vector3.zero, new Vector3(sx, sy, sz), m);
            g.transform.localPosition = new Vector3(x, y, z);
            g.transform.localRotation = Quaternion.identity;
            return g;
        }
        LB("postL", wallM, 0.5f, 3.9f, 3.6f, -1.85f, 1.95f, 1.35f);
        LB("postR", wallM, 0.5f, 3.9f, 3.6f, 1.85f, 1.95f, 1.35f);
        LB("header", wallM, 4.2f, 0.55f, 3.6f, 0, 3.62f, 1.35f);
        LB("back", wallM, 4.2f, 3.9f, 0.4f, 0, 1.95f, 3.1f);
        LB("plate", wallM, 3.2f, 0.16f, 3.2f, 0, -0.02f, 1.45f);
        var lampG = LB("cablamp", Glow(new Color(0.75f, 0.91f, 1f), 2.2f), 2.0f, 0.05f, 1.8f, 0, 3.32f, 1.4f);
        Kill(lampG.GetComponent<BoxCollider>());

        var doorL = LB("doorL", leafM, 1.32f, 3.2f, 0.2f, -0.66f, 1.6f, -0.2f);
        var doorR = LB("doorR", leafM, 1.32f, 3.2f, 0.2f, 0.66f, 1.6f, -0.2f);
        // accent trim rides ON the leaves so it slides with them
        foreach (var (leaf, ex) in new[] { (doorL, 0.45f), (doorR, -0.45f) })
        {
            var trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Kill(trim.GetComponent<BoxCollider>());
            trim.name = "trim";
            trim.transform.SetParent(leaf.transform, false);
            trim.transform.localPosition = new Vector3(ex, 0, -0.55f);
            trim.transform.localScale = new Vector3(0.05f, 0.94f, 0.2f);
            trim.GetComponent<Renderer>().sharedMaterial = accentGlow;
        }

        var lobby = lob.AddComponent<LiftLobby>();
        lobby.doorL = doorL.transform;
        lobby.doorR = doorR.transform;
        lobby.floor = d.floor;
        lobby.outYawDeg = Mathf.Atan2(-px, -pz) * Mathf.Rad2Deg;
        // ticker forward must point AWAY from the cab's occupant to read true
        lobby.ticker = MakeText(lob.transform, "DECK " + d.floor, d.theme.accent,
            new Vector3(0, 2.5f, 2.88f), Quaternion.identity, 0.55f);
        MakeText(lob.transform, "GRAV LIFT", d.theme.accent,
            new Vector3(0, 3.75f, -0.46f), Quaternion.identity, 0.62f);
        var plG = new GameObject("liftlight");
        plG.transform.SetParent(lob.transform, false);
        plG.transform.localPosition = new Vector3(0, 2.4f, -1.4f);
        var pl = plG.AddComponent<Light>();
        pl.type = LightType.Point;
        pl.color = d.theme.accent;
        pl.intensity = 3.2f;
        pl.range = 11f;
        return lobby;
    }

    static TextMesh MakeText(Transform parent, string text, Color c, Vector3 localPos, Quaternion localRot, float size)
    {
        var g = new GameObject("text_" + text);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = localRot;
        var tm = g.AddComponent<TextMesh>();
        tm.text = text;
        tm.color = c;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.1f * size;
        tm.fontSize = 64;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font) { tm.font = font; g.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        return tm;
    }
}

// marks a built deck root and carries its lobby reference
public class DeckRoot : MonoBehaviour { public LiftLobby lobby; }

// a grav beam: step in and the field carries you up to `top`
public class GravBeam : MonoBehaviour
{
    public float top;
    public const float RADIUS = 1.3f;
    public static readonly List<GravBeam> Active = new();
    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }
}
