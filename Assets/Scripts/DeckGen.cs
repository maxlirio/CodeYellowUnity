using System.Collections.Generic;
using UnityEngine;

// SHIP DECK generator — structural port of ship.js generateShipDeck:
// BSP the deck into 4-8 LARGE holds split by 3-cell bulkheads, connect them
// with WIDE breaches (never corridors), seal a hold or two as dead void,
// chamfer the hull corners, give each hold a ROLE that fills it with cover,
// raise catwalks and balconies, and place the hull-breach SPAWN nearest a
// corner with the GRAV LIFT on the farthest hold's far wall.
// Enemies/loot/traps/boardships come in later phases.
public static class DeckGen
{
    public const int SOLID = 0, FLOOR = 1, STAIRS = 3, RAMP = 6, MOUTH = 7;
    public const float CELL = 4f, PLATFORM_H = 4f;
    public const int HANGAR_FLOOR = 2; // THE SPACE PORT (missions will move it later)
    public const float PLANET_Y = -300f; // the world below — landfall is ELEVATION, not a mode

    public class Hold { public int x, y, w, h, cx, cy; public string role; public bool tall; }
    public struct RampDir { public int dx, dy; }
    public class Decor
    {
        public string kind; public float x, z, w, d, h, yaw;
        public bool stacked, lit; public int tone;
    }
    public class Platform { public List<Vector2Int> cells = new(); public List<Vector2Int> rampCells = new(); }
    public class SpawnPoint { public string type; public float x, z, y; public bool elite; }

    public class DeckData
    {
        public int floor, w, h;
        public byte[] cells, elev, tall;
        public Dictionary<int, RampDir> ramps = new();
        public List<Hold> holds;
        public List<Decor> decor = new();
        public List<Platform> platforms = new();
        public List<Vector3> gravlifts = new(); // x, top, z
        public Vector2 spawn; public float spawnYawDeg;
        public Vector2Int stairsCell, portalDir;
        public DeckTheme theme;
        public List<SpawnPoint> enemySpawns = new();
        public bool isHangar;
        public float mouthZ, mouthX0, mouthX1; // the wall open to space
        public List<Vector3> fighterPads = new();
        public Vector3 lz; // landing zone on the planet below
        public List<Building> buildings = new();

        public byte At(int x, int y) { return (x < 0 || y < 0 || x >= w || y >= h) ? (byte)SOLID : cells[y * w + x]; }
        public bool Walkable(int x, int y) { byte c = At(x, y); return c == FLOOR || c == STAIRS || c == RAMP; }
        public Vector3 CellWorld(int x, int y, float yv = 0) { return new Vector3(x * CELL, yv, y * CELL); }
    }
    public class Building { public float x, z, w, d, h, yaw; public int kind; }

    static void GeneratePlanet(DeckData d, Rng rng)
    {
        float cx = (d.mouthX0 + d.mouthX1) / 2;
        d.lz = new Vector3(cx, PLANET_Y, d.mouthZ + 190f);
        // the district: city blocks ringing the LZ, streets between them
        for (int i = 0; i < 26; i++)
        {
            float ang = rng.Next() * Mathf.PI * 2f;
            float r = 34f + rng.Next() * 110f;
            float bx = d.lz.x + Mathf.Cos(ang) * r;
            float bz = d.lz.z + Mathf.Sin(ang) * r * 0.8f;
            d.buildings.Add(new Building
            {
                x = bx, z = bz,
                w = 8f + rng.Next() * 9f, d = 8f + rng.Next() * 9f,
                h = 10f + rng.Next() * 26f,
                yaw = rng.Int(0, 3) * 90f, kind = rng.Int(0, 5),
            });
        }
        // the Brood holds the district
        string[] brood = { "skitter", "skitter", "spitter", "broodguard" };
        for (int i = 0; i < 9; i++)
        {
            float ang = rng.Next() * Mathf.PI * 2f;
            float r = 16f + rng.Next() * 70f;
            d.enemySpawns.Add(new SpawnPoint
            {
                type = rng.Pick(brood),
                x = d.lz.x + Mathf.Cos(ang) * r, z = d.lz.z + Mathf.Sin(ang) * r,
                y = PLANET_Y, elite = rng.Chance(0.1f),
            });
        }
    }

    // DECK 0 — THE BRIDGE: the safe command deck. One hand-shaped hall (no
    // BSP, no hostiles): stations along the south wall, the void beyond the
    // north windows, the grav lift down on the east wall.
    public static DeckData GenerateBridge()
    {
        int w = 28, h = 14;
        var d = new DeckData { floor = 0, w = w, h = h, theme = DeckTheme.For(8) }; // command palette
        d.cells = new byte[w * h];
        d.elev = new byte[w * h];
        d.tall = new byte[w * h];
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
                d.cells[y * w + x] = FLOOR;
        d.holds = new List<Hold> { new Hold { x = 1, y = 1, w = w - 2, h = h - 2, cx = w / 2, cy = h / 2, role = "bridge" } };
        d.stairsCell = new Vector2Int(w - 2, h / 2);
        d.cells[(h / 2) * w + (w - 2)] = STAIRS;
        d.portalDir = new Vector2Int(1, 0);
        d.spawn = new Vector2(4 * CELL, (h / 2) * CELL);
        d.spawnYawDeg = 90f;
        return d;
    }

    // THE SPACE PORT — the hangar deck (ship.js hangarMode): service rooms
    // forward, one vast bay aft, and the WHOLE south wall open to space. A
    // force lattice holds the air in; the war outside shows through it.
    public static DeckData GenerateHangar(string seedStr)
    {
        var rng = new Rng(seedStr + ":deck:" + HANGAR_FLOOR);
        int w = 42, h = 34;
        var theme = new DeckTheme
        {
            id = "port", name = "The Space Port",
            fog = new Color(0.04f, 0.055f, 0.075f), density = 0.0012f, // thin — the war must read at range
            hemi = new Color(0.9f, 0.98f, 0.99f), amb = new Color(0.62f, 0.77f, 0.79f),
            accent = new Color(0.18f, 0.84f, 0.78f),
        };
        var d = new DeckData { floor = HANGAR_FLOOR, w = w, h = h, theme = theme, isHangar = true };
        d.cells = new byte[w * h];
        d.elev = new byte[w * h];
        d.tall = new byte[w * h];
        int IdxOf(int x, int y) => y * w + x;

        var rooms = new[]
        {
            new Hold { x = 1, y = 1, w = 12, h = 8 },
            new Hold { x = 16, y = 1, w = 12, h = 8 },
            new Hold { x = 31, y = 1, w = w - 32, h = 8 },
            new Hold { x = 1, y = 12, w = w - 2, h = h - 13, role = "bay", tall = true }, // THE HANGAR
        };
        foreach (var l in rooms)
        {
            l.cx = l.x + l.w / 2; l.cy = l.y + l.h / 2;
            if (l.role == null) l.role = "service";
            for (int y = l.y; y < l.y + l.h; y++)
                for (int x = l.x; x < l.x + l.w; x++)
                {
                    d.cells[IdxOf(x, y)] = FLOOR;
                    if (l.role == "bay") d.tall[IdxOf(x, y)] = 1;
                }
        }
        d.holds = new List<Hold>(rooms);
        // wide breaches from each service room down into the bay
        foreach (var l in rooms)
        {
            if (l.role == "bay") continue;
            for (int y = 9; y < 12; y++)
                for (int x = l.cx - 2; x <= l.cx + 2; x++)
                    d.cells[IdxOf(x, y)] = FLOOR;
        }

        var bay = rooms[3];
        // the fighter row, noses at the mouth
        const int n = 4;
        int rowCy = bay.y + bay.h / 2 + 3;
        int step = (bay.w - 6) / n;
        var occupied = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            int cx = bay.x + 3 + step / 2 + i * step;
            d.fighterPads.Add(new Vector3(cx * CELL, 0, rowCy * CELL));
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) occupied.Add(IdxOf(cx + dx, rowCy + dy));
        }
        // crates as scattered cover in the bay's north half + service rooms
        for (int i = 0; i < 10; i++)
        {
            int x = bay.x + 1 + rng.Int(0, bay.w - 3), y = bay.y + 1 + rng.Int(0, bay.h / 2 - 2);
            if (occupied.Contains(IdxOf(x, y))) continue;
            d.decor.Add(new Decor { kind = "crate", x = x * CELL, z = y * CELL, w = 3.1f, d = 3.1f, h = rng.Chance(0.3f) ? 2f : 1.3f, yaw = rng.Int(0, 3) * 90f });
            occupied.Add(IdxOf(x, y));
        }

        // THE MOUTH: the bay's whole south wall opens onto space
        int my = h - 1;
        for (int x = bay.x + 2; x < bay.x + bay.w - 2; x++) d.cells[IdxOf(x, my)] = MOUTH;
        d.mouthZ = my * CELL - CELL / 2;
        d.mouthX0 = (bay.x + 2) * CELL - CELL / 2;
        d.mouthX1 = (bay.x + bay.w - 2) * CELL - CELL / 2;

        // spawn in the west service room; the lift in the east one
        d.spawn = new Vector2(rooms[0].cx * CELL, rooms[0].cy * CELL);
        d.spawnYawDeg = 180f;
        d.stairsCell = new Vector2Int(rooms[2].cx, 1);
        d.cells[IdxOf(rooms[2].cx, 1)] = STAIRS;
        d.portalDir = new Vector2Int(0, -1);

        // a boarding party holds the deck (pool of floor 2)
        var pool = EnemyDef.Pool(HANGAR_FLOOR);
        for (int i = 0; i < 6; i++)
        {
            int x = bay.x + 2 + rng.Int(0, bay.w - 5), y = bay.y + 1 + rng.Int(0, bay.h - 3);
            if (occupied.Contains(IdxOf(x, y))) continue;
            d.enemySpawns.Add(new SpawnPoint { type = rng.Pick(pool), x = x * CELL, z = y * CELL, y = 0, elite = rng.Chance(0.09f) });
        }
        for (int r = 0; r < 2; r++)
            d.enemySpawns.Add(new SpawnPoint { type = rng.Pick(pool), x = rooms[1].cx * CELL + r * 2 - 1, z = rooms[1].cy * CELL, y = 0, elite = false });

        GeneratePlanet(d, rng); // the world below the mouth — landfall
        return d;
    }

    public static DeckData Generate(string seedStr, int floor)
    {
        if (floor == 0) return GenerateBridge();
        if (floor == HANGAR_FLOOR) return GenerateHangar(seedStr);
        var rng = new Rng(seedStr + ":deck:" + floor);
        int w = 42 + rng.Int(0, 4);
        int h = 34 + rng.Int(0, 4);
        var theme = DeckTheme.For(floor);
        var d = new DeckData { floor = floor, w = w, h = h, theme = theme };
        d.cells = new byte[w * h];
        d.elev = new byte[w * h];
        d.tall = new byte[w * h];
        var cells = d.cells; var elev = d.elev;
        int IdxOf(int x, int y) => y * w + x;
        byte At(int x, int y) => d.At(x, y);
        void Set(int x, int y, byte v) { cells[y * w + x] = v; }
        bool Inb(int x, int y) => x > 0 && y > 0 && x < w - 1 && y < h - 1;

        // section architecture differs structurally, not just in paint
        int[] target; int maxw, maxh; float balcony;
        switch (theme.id)
        {
            case "cargo": target = new[] { 4, 5 }; maxw = 22; maxh = 16; balcony = 0.45f; break;
            case "hab": target = new[] { 7, 8 }; maxw = 12; maxh = 10; balcony = 0.3f; break;
            case "engineering": target = new[] { 4, 6 }; maxw = 20; maxh = 15; balcony = 0.75f; break;
            case "command": target = new[] { 5, 7 }; maxw = 16; maxh = 12; balcony = 0.6f; break;
            default: target = new[] { 5, 7 }; maxw = 18; maxh = 14; balcony = 0.4f; break;
        }

        // ---- BSP into holds ----
        const int MINROOM = 8, WALL = 3;
        var leaves = new List<Hold> { new Hold { x = 1, y = 1, w = w - 2, h = h - 2 } };
        bool CanSplit(Hold l) => l.w >= MINROOM * 2 + WALL || l.h >= MINROOM * 2 + WALL;
        bool Oversized(Hold l) => l.w > maxw || l.h > maxh;
        int targetN = rng.Int(target[0], target[1]);
        for (int guard = 0; guard < 60; guard++)
        {
            bool mustSplit = leaves.Exists(l => Oversized(l) && CanSplit(l));
            if (leaves.Count >= 8 || (leaves.Count >= targetN && !mustSplit)) break;
            leaves.Sort((a, b) => (b.w * b.h).CompareTo(a.w * a.h));
            var l0 = mustSplit ? leaves.Find(x => Oversized(x) && CanSplit(x)) : leaves.Find(CanSplit);
            if (l0 == null) break;
            leaves.Remove(l0);
            bool vertical = l0.w == l0.h ? rng.Chance(0.5f) : l0.w > l0.h;
            if (vertical && l0.w >= MINROOM * 2 + WALL)
            {
                int cut = rng.Int(MINROOM, l0.w - MINROOM - WALL);
                leaves.Add(new Hold { x = l0.x, y = l0.y, w = cut, h = l0.h });
                leaves.Add(new Hold { x = l0.x + cut + WALL, y = l0.y, w = l0.w - cut - WALL, h = l0.h });
            }
            else if (!vertical && l0.h >= MINROOM * 2 + WALL)
            {
                int cut = rng.Int(MINROOM, l0.h - MINROOM - WALL);
                leaves.Add(new Hold { x = l0.x, y = l0.y, w = l0.w, h = cut });
                leaves.Add(new Hold { x = l0.x, y = l0.y + cut + WALL, w = l0.w, h = l0.h - cut - WALL });
            }
            else { leaves.Add(l0); break; }
        }
        foreach (var l in leaves) { l.cx = l.x + l.w / 2; l.cy = l.y + l.h / 2; }

        // ---- adjacency across bulkheads ----
        var adj = new Dictionary<Hold, List<(Hold to, char axis, int from, int lo, int hi)>>();
        foreach (var l in leaves) adj[l] = new();
        for (int i = 0; i < leaves.Count; i++)
            for (int j = i + 1; j < leaves.Count; j++)
            {
                Hold a = leaves[i], b = leaves[j];
                if (b.x == a.x + a.w + WALL || a.x == b.x + b.w + WALL)
                {
                    int y0 = Mathf.Max(a.y, b.y), y1 = Mathf.Min(a.y + a.h, b.y + b.h);
                    if (y1 - y0 >= 3)
                    {
                        int from = Mathf.Min(a.x + a.w, b.x + b.w);
                        adj[a].Add((b, 'v', from, y0, y1)); adj[b].Add((a, 'v', from, y0, y1));
                    }
                }
                if (b.y == a.y + a.h + WALL || a.y == b.y + b.h + WALL)
                {
                    int x0 = Mathf.Max(a.x, b.x), x1 = Mathf.Min(a.x + a.w, b.x + b.w);
                    if (x1 - x0 >= 3)
                    {
                        int from = Mathf.Min(a.y + a.h, b.y + b.h);
                        adj[a].Add((b, 'h', from, x0, x1)); adj[b].Add((a, 'h', from, x0, x1));
                    }
                }
            }

        // ---- seal a hold or two as dead void (never disconnecting the deck) ----
        int sealable = leaves.Count >= 6 ? 2 : leaves.Count == 5 ? rng.Int(1, 2) : 1;
        var sealedH = new HashSet<Hold>();
        for (int i = 0; i < sealable; i++)
        {
            var cand = leaves.FindAll(l => !sealedH.Contains(l) && adj[l].Count <= 2);
            if (cand.Count == 0) cand = leaves.FindAll(l => !sealedH.Contains(l) && adj[l].Count <= 3);
            if (cand.Count == 0) break;
            var pick = rng.Pick(cand);
            sealedH.Add(pick);
            var open = leaves.FindAll(l => !sealedH.Contains(l));
            var seen = new HashSet<Hold> { open[0] };
            var q = new Stack<Hold>(); q.Push(open[0]);
            while (q.Count > 0)
                foreach (var e in adj[q.Pop()])
                    if (!sealedH.Contains(e.to) && seen.Add(e.to)) q.Push(e.to);
            if (seen.Count != open.Count) sealedH.Remove(pick);
        }
        var holds = leaves.FindAll(l => !sealedH.Contains(l));
        d.holds = holds;

        // ---- carve holds with chamfered hull corners ----
        var chamfer = new List<(int cx0, int cy0, int sx, int sy, int s)>();
        foreach (var (cx0, cy0, sx, sy) in new[] { (1, 1, 1, 1), (w - 2, 1, -1, 1), (1, h - 2, 1, -1), (w - 2, h - 2, -1, -1) })
            if (rng.Chance(0.7f)) chamfer.Add((cx0, cy0, sx, sy, rng.Int(4, 9)));
        bool Chamfered(int x, int y) { foreach (var c in chamfer) if ((x - c.cx0) * c.sx + (y - c.cy0) * c.sy < c.s) return true; return false; }
        foreach (var l in holds)
            for (int y = l.y; y < l.y + l.h; y++)
                for (int x = l.x; x < l.x + l.w; x++)
                    if (!Chamfered(x, y)) Set(x, y, FLOOR);

        // ---- structural column-blocks in the mid-size holds ----
        Hold biggest = null;
        foreach (var l in holds) if (biggest == null || l.w * l.h > biggest.w * biggest.h) biggest = l;
        foreach (var l in holds)
        {
            if (l.w < 10 || l.h < 10 || l == biggest) continue;
            int nBlocks = l.w * l.h > 140 ? 2 : 1;
            for (int b = 0; b < nBlocks; b++)
            {
                int bw = rng.Int(2, 3), bh = rng.Int(2, 3);
                int bx = l.x + 2 + rng.Int(0, l.w - bw - 4);
                int by = l.y + 2 + rng.Int(0, l.h - bh - 4);
                for (int y = by; y < by + bh; y++) for (int x = bx; x < bx + bw; x++) Set(x, y, SOLID);
            }
        }

        // ---- breaches: spanning tree, then loops ----
        var breachCells = new List<Vector2Int>();
        bool CarveBreach((Hold to, char axis, int from, int lo, int hi) e, bool openPlan)
        {
            var valid = new List<int>();
            for (int t = e.lo; t < e.hi; t++)
            {
                byte aSide = e.axis == 'v' ? At(e.from - 1, t) : At(t, e.from - 1);
                byte bSide = e.axis == 'v' ? At(e.from + WALL, t) : At(t, e.from + WALL);
                if (aSide == FLOOR && bSide == FLOOR) valid.Add(t);
            }
            var run = new List<int>(); var best = new List<int>();
            for (int i = 0; i < valid.Count; i++)
            {
                if (i > 0 && valid[i] != valid[i - 1] + 1) run = new List<int>();
                run.Add(valid[i]);
                if (run.Count > best.Count) best = new List<int>(run);
            }
            if (best.Count < 2) return false;
            int width = openPlan ? best.Count : Mathf.Min(best.Count, rng.Int(3, 6));
            int start = best[0] + (openPlan ? 0 : rng.Int(0, best.Count - width));
            for (int t = start; t < start + width; t++)
                for (int k = 0; k < WALL; k++)
                {
                    int x = e.axis == 'v' ? e.from + k : t;
                    int y = e.axis == 'v' ? t : e.from + k;
                    if (Inb(x, y) && At(x, y) == SOLID) { Set(x, y, FLOOR); breachCells.Add(new Vector2Int(x, y)); }
                }
            return true;
        }
        var connected = new HashSet<Hold> { holds[0] };
        var treeEdges = new HashSet<(Hold, Hold)>();
        var failed = new HashSet<(Hold, Hold)>();
        while (connected.Count < holds.Count)
        {
            var options = new List<(Hold from, (Hold to, char axis, int from, int lo, int hi) e)>();
            foreach (var l in connected)
                foreach (var e in adj[l])
                    if (!sealedH.Contains(e.to) && !connected.Contains(e.to) && !failed.Contains((l, e.to)))
                        options.Add((l, e));
            if (options.Count == 0) break;
            var pick = rng.Pick(options);
            if (CarveBreach(pick.e, rng.Chance(0.25f))) { connected.Add(pick.e.to); treeEdges.Add((pick.from, pick.e.to)); }
            else failed.Add((pick.from, pick.e.to));
        }
        foreach (var l in holds) // rescue any unreachable hold with a straight two-wide cut
        {
            if (connected.Contains(l)) continue;
            Hold near = null; int nd = int.MaxValue;
            foreach (var c in connected)
            {
                int dd = (c.cx - l.cx) * (c.cx - l.cx) + (c.cy - l.cy) * (c.cy - l.cy);
                if (dd < nd) { nd = dd; near = c; }
            }
            if (near == null) continue;
            int px = l.cx, py = l.cy;
            while (px != near.cx || py != near.cy)
            {
                if (px != near.cx) px += (int)Mathf.Sign(near.cx - px); else py += (int)Mathf.Sign(near.cy - py);
                if (Inb(px, py) && At(px, py) == SOLID) { Set(px, py, FLOOR); breachCells.Add(new Vector2Int(px, py)); }
                if (Inb(px, py + 1) && At(px, py + 1) == SOLID) { Set(px, py + 1, FLOOR); breachCells.Add(new Vector2Int(px, py + 1)); }
            }
            connected.Add(l);
        }
        foreach (var l in holds) // loop connections so the deck fights in circles
            foreach (var e in adj[l])
            {
                if (sealedH.Contains(e.to) || treeEdges.Contains((l, e.to)) || treeEdges.Contains((e.to, l))) continue;
                if (rng.Chance(0.3f)) { CarveBreach(e, false); treeEdges.Add((l, e.to)); }
            }

        // ---- spawn hold (nearest a corner) and lift hold (farthest away) ----
        int CornerD(Hold l) => Mathf.Min(
            Mathf.Min(l.cx * l.cx + l.cy * l.cy, (w - l.cx) * (w - l.cx) + l.cy * l.cy),
            Mathf.Min(l.cx * l.cx + (h - l.cy) * (h - l.cy), (w - l.cx) * (w - l.cx) + (h - l.cy) * (h - l.cy)));
        Hold spawnHold = holds[0];
        foreach (var l in holds) if (CornerD(l) < CornerD(spawnHold)) spawnHold = l;
        Hold liftHold = holds[0]; int bestD = -1;
        foreach (var l in holds)
        {
            int dd = (l.cx - spawnHold.cx) * (l.cx - spawnHold.cx) + (l.cy - spawnHold.cy) * (l.cy - spawnHold.cy);
            if (dd > bestD) { bestD = dd; liftHold = l; }
        }

        var keepClear = new HashSet<int>();
        void ClearAround(int x, int y, int r)
        {
            for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) keepClear.Add(IdxOf(x + dx, y + dy));
        }
        foreach (var b in breachCells) ClearAround(b.x, b.y, 2);

        // ---- hold roles ----
        string[] flavorRoles = theme.id switch
        {
            "cargo" => new[] { "cargo", "cargo", "hangar", "machine", "barracks" },
            "hab" => new[] { "barracks", "barracks", "gantry", "cargo", "machine" },
            "engineering" => new[] { "machine", "machine", "gantry", "cargo", "barracks" },
            _ => new[] { "gantry", "machine", "barracks", "cargo" },
        };
        foreach (var l in holds)
        {
            if (l == spawnHold) l.role = "breach";
            else if (l == biggest && l.w >= 12 && l.h >= 9 && theme.id == "cargo") l.role = "hangar";
            else if (l == biggest && l.w >= 12 && l.h >= 9 && rng.Chance(0.6f)) l.role = "gantry";
            else l.role = rng.Pick(flavorRoles);
        }

        // soaring ceilings for the great holds
        foreach (var l in holds)
        {
            l.tall = l.w * l.h >= 110;
            if (!l.tall) continue;
            for (int y = l.y; y < l.y + l.h; y++) for (int x = l.x; x < l.x + l.w; x++) d.tall[IdxOf(x, y)] = 1;
        }

        // ---- interiors ----
        var occupied = new HashSet<int>();
        bool Free(int x, int y) => Inb(x, y) && At(x, y) == FLOOR && elev[IdxOf(x, y)] == 0 &&
            !occupied.Contains(IdxOf(x, y)) && !keepClear.Contains(IdxOf(x, y));

        bool Crate(int x, int y, bool tallC)
        {
            if (!Free(x, y)) return false;
            float hgt = tallC ? 2.0f : rng.Chance(0.35f) ? 1.5f : 1.2f;
            d.decor.Add(new Decor { kind = "crate", x = x * CELL, z = y * CELL, w = 3.1f, d = 3.1f, h = hgt, yaw = rng.Int(0, 3) * 90f });
            occupied.Add(IdxOf(x, y));
            return true;
        }

        // BALCONIES along one wall of the big holds, served by a grav beam
        foreach (var l in holds)
        {
            if (l.w < 8 || l.h < 8 || !rng.Chance(balcony)) continue;
            bool along = l.w >= l.h;
            int lane = along ? (rng.Chance(0.5f) ? l.y + 1 : l.y + l.h - 2)
                             : (rng.Chance(0.5f) ? l.x + 1 : l.x + l.w - 2);
            int a0 = (along ? l.x : l.y) + 1, a1 = (along ? l.x + l.w : l.y + l.h) - 2;
            var run = new List<Vector2Int>(); var bestRun = new List<Vector2Int>();
            for (int a = a0; a <= a1; a++)
            {
                int x = along ? a : lane, y = along ? lane : a;
                if (At(x, y) == FLOOR && !keepClear.Contains(IdxOf(x, y)) && elev[IdxOf(x, y)] == 0)
                {
                    run.Add(new Vector2Int(x, y));
                    if (run.Count > bestRun.Count) bestRun = new List<Vector2Int>(run);
                }
                else run = new List<Vector2Int>();
            }
            if (bestRun.Count < 5) continue;
            Vector2Int endC;
            if (rng.Chance(0.5f)) { endC = bestRun[^1]; bestRun.RemoveAt(bestRun.Count - 1); }
            else { endC = bestRun[0]; bestRun.RemoveAt(0); }
            var plat = new Platform();
            foreach (var c in bestRun) { elev[IdxOf(c.x, c.y)] = 1; occupied.Add(IdxOf(c.x, c.y)); plat.cells.Add(c); }
            d.platforms.Add(plat);
            for (int ci = 1; ci < bestRun.Count; ci += 3)
                d.decor.Add(new Decor { kind = "pillar", x = bestRun[ci].x * CELL, z = bestRun[ci].y * CELL, w = 1, d = 1, h = PLATFORM_H, yaw = 0 });
            d.gravlifts.Add(new Vector3(endC.x * CELL, PLATFORM_H, endC.y * CELL));
            occupied.Add(IdxOf(endC.x, endC.y));
        }

        foreach (var l in holds)
        {
            var inX = l.x + 1; var inY = l.y + 1; var inW = l.w - 2; var inH = l.h - 2;
            if (l.role == "cargo" || l.role == "breach")
            {
                if (l.role == "cargo" && inW >= 5 && inH >= 5)
                {
                    bool along = inW >= inH;
                    int rows = rng.Int(1, 2);
                    for (int r0 = 0; r0 < rows; r0++)
                    {
                        int lane = (along ? inY : inX) + 1 + r0 * 3 + rng.Int(0, 1);
                        int runN = rng.Int(2, 3);
                        int start = (along ? inX : inY) + 1 + rng.Int(0, 2);
                        for (int i = 0; i < runN; i++)
                        {
                            int cx2 = along ? start + i * 2 : lane, cy2 = along ? lane : start + i * 2;
                            if (!Free(cx2, cy2) || !Free(cx2 + (along ? 1 : 0), cy2 + (along ? 0 : 1))) continue;
                            bool stacked = rng.Chance(0.4f);
                            d.decor.Add(new Decor
                            {
                                kind = "container",
                                x = cx2 * CELL + (along ? CELL / 2 : 0), z = cy2 * CELL + (along ? 0 : CELL / 2),
                                w = along ? 7.2f : 2.9f, d = along ? 2.9f : 7.2f, h = 2.6f, yaw = 0,
                                stacked = stacked, tone = rng.Int(0, 2),
                            });
                            occupied.Add(IdxOf(cx2, cy2)); occupied.Add(IdxOf(cx2 + (along ? 1 : 0), cy2 + (along ? 0 : 1)));
                        }
                    }
                }
                int clusters = l.role == "breach" ? rng.Int(1, 2) : rng.Int(2, Mathf.Min(5, 2 + (l.w * l.h > 140 ? 2 : 1)));
                for (int c = 0; c < clusters; c++)
                {
                    int ox = inX + 1 + rng.Int(0, Mathf.Max(0, inW - 4));
                    int oy = inY + 1 + rng.Int(0, Mathf.Max(0, inH - 4));
                    int cw = rng.Int(2, 3), ch = rng.Int(1, 2);
                    for (int y = oy; y < oy + ch; y++) for (int x = ox; x < ox + cw; x++)
                            if (rng.Chance(0.85f)) Crate(x, y, rng.Chance(0.3f));
                }
                for (int i = 0; i < rng.Int(2, 4); i++)
                    Crate(inX + rng.Int(0, inW - 1), inY + rng.Int(0, inH - 1), false);
            }
            else if (l.role == "hangar")
            {
                bool along = l.w >= l.h;
                float hx = along ? 9 : 5, hz = along ? 5 : 9;
                bool open = true;
                for (int dy = -(int)Mathf.Ceil(hz / CELL); dy <= (int)Mathf.Ceil(hz / CELL); dy++)
                    for (int dx = -(int)Mathf.Ceil(hx / CELL); dx <= (int)Mathf.Ceil(hx / CELL); dx++)
                        if (At(l.cx + dx, l.cy + dy) != FLOOR) open = false;
                if (open)
                {
                    d.decor.Add(new Decor { kind = "shuttle", x = l.cx * CELL, z = l.cy * CELL, w = hx * 2, d = hz * 2, h = 4.2f, yaw = 0 });
                    for (int dy = -(int)Mathf.Ceil(hz / CELL) - 1; dy <= (int)Mathf.Ceil(hz / CELL) + 1; dy++)
                        for (int dx = -(int)Mathf.Ceil(hx / CELL) - 1; dx <= (int)Mathf.Ceil(hx / CELL) + 1; dx++)
                            occupied.Add(IdxOf(l.cx + dx, l.cy + dy));
                }
                for (int i = 0; i < rng.Int(3, 5); i++)
                {
                    int x = inX + rng.Int(0, inW - 1), y = inY + rng.Int(0, inH - 1);
                    if (!Free(x, y)) continue;
                    if (rng.Chance(0.5f)) Crate(x, y, false);
                    else { d.decor.Add(new Decor { kind = "drum", x = x * CELL, z = y * CELL, w = 2, d = 2, h = 1.4f, yaw = 0 }); occupied.Add(IdxOf(x, y)); }
                }
            }
            else if (l.role == "gantry")
            {
                bool along = l.w >= l.h;
                int lanes = (along ? l.h : l.w) >= 9 && rng.Chance(0.4f) ? 2 : 1;
                int mid = along ? l.cy + rng.Int(-1, 1) : l.cx + rng.Int(-1, 1);
                int s0 = along ? l.x + 2 : l.y + 2, s1 = along ? l.x + l.w - 3 : l.y + l.h - 3;
                var run = new List<int>(); var bestRun = new List<int>();
                for (int a = s0; a <= s1; a++)
                {
                    int x = along ? a : mid, y = along ? mid : a;
                    if (At(x, y) == FLOOR) { run.Add(a); if (run.Count > bestRun.Count) bestRun = new List<int>(run); }
                    else run = new List<int>();
                }
                var cellsP = new List<Vector2Int>();
                foreach (var a in bestRun)
                    for (int k = 0; k < lanes; k++)
                    {
                        int x = along ? a : mid + k, y = along ? mid + k : a;
                        if (At(x, y) == FLOOR) cellsP.Add(new Vector2Int(x, y));
                    }
                if (cellsP.Count >= 4 && bestRun.Count >= 4)
                {
                    int r0 = bestRun[0], r1 = bestRun[^1];
                    var ends = along
                        ? new[] { (x: r0 - 1, y: mid, dx: 1, dy: 0), (x: r1 + 1, y: mid, dx: -1, dy: 0) }
                        : new[] { (x: mid, y: r0 - 1, dx: 0, dy: 1), (x: mid, y: r1 + 1, dx: 0, dy: -1) };
                    var okRamps = System.Array.FindAll(ends, r => Inb(r.x, r.y) && At(r.x, r.y) == FLOOR && !keepClear.Contains(IdxOf(r.x, r.y)));
                    if (okRamps.Length > 0)
                    {
                        var plat = new Platform();
                        foreach (var c in cellsP) { elev[IdxOf(c.x, c.y)] = 1; plat.cells.Add(c); }
                        foreach (var r in okRamps)
                        {
                            Set(r.x, r.y, RAMP);
                            d.ramps[IdxOf(r.x, r.y)] = new RampDir { dx = r.dx, dy = r.dy };
                            plat.rampCells.Add(new Vector2Int(r.x, r.y));
                        }
                        d.platforms.Add(plat);
                        for (int ci = 0; ci < cellsP.Count; ci += 3)
                            d.decor.Add(new Decor { kind = "pillar", x = cellsP[ci].x * CELL, z = cellsP[ci].y * CELL, w = 1, d = 1, h = PLATFORM_H, yaw = 0 });
                    }
                }
                for (int i = 0; i < rng.Int(2, 4); i++)
                    Crate(inX + rng.Int(0, inW - 1), inY + rng.Int(0, inH - 1), false);
            }
            else if (l.role == "machine")
            {
                bool along = l.w >= l.h;
                if (theme.id == "engineering" && inW >= 5 && inH >= 5)
                {
                    int n = Mathf.Max(2, (along ? inW : inH) / 4);
                    float th = l.tall ? 11.2f : 6.4f;
                    for (int i = 0; i < n; i++)
                    {
                        int t = (along ? inX : inY) + 2 + i * 4;
                        int cx2 = along ? t : l.cx + rng.Int(-1, 1), cy2 = along ? l.cy + rng.Int(-1, 1) : t;
                        if (!Free(cx2, cy2) || !Free(cx2 + (along ? 1 : 0), cy2 + (along ? 0 : 1))) continue;
                        d.decor.Add(new Decor { kind = "turbine", x = cx2 * CELL, z = cy2 * CELL, w = 4.6f, d = 4.6f, h = th, yaw = 0 });
                        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) occupied.Add(IdxOf(cx2 + dx, cy2 + dy));
                    }
                }
                int aisleLo = (along ? l.cy : l.cx) - 1, aisleHi = (along ? l.cy : l.cx) + 1;
                for (int y = inY + 1; y < inY + inH - 1; y += 2)
                    for (int x = inX + 1; x < inX + inW - 1; x += 2)
                    {
                        int lane = along ? y : x;
                        if (lane >= aisleLo && lane <= aisleHi) continue;
                        if (!Free(x, y) || !rng.Chance(0.7f)) continue;
                        d.decor.Add(new Decor { kind = "machine", x = x * CELL, z = y * CELL, w = 3.4f, d = 3.4f, h = 3, yaw = rng.Int(0, 3) * 90f, lit = rng.Chance(0.5f) });
                        occupied.Add(IdxOf(x, y));
                    }
            }
            else if (l.role == "barracks")
            {
                int n = rng.Int(4, 8);
                for (int i = 0; i < n; i++)
                {
                    int x = inX + rng.Int(0, inW - 1), y = inY + rng.Int(0, inH - 1);
                    if (!Free(x, y)) continue;
                    bool bunk = rng.Chance(0.6f), flip = rng.Chance(0.5f);
                    d.decor.Add(new Decor
                    {
                        kind = bunk ? "bunk" : "table", x = x * CELL, z = y * CELL,
                        w = bunk ? (flip ? 1.8f : 3.2f) : 2f, d = bunk ? (flip ? 3.2f : 1.8f) : 2f,
                        h = bunk ? 0.9f : 1.05f, yaw = 0,
                    });
                    occupied.Add(IdxOf(x, y));
                }
            }
        }

        // ---- spawn: the hull breach, corner-most open cell of the spawn hold ----
        var spawnCell = new Vector2Int(spawnHold.cx, spawnHold.cy);
        {
            var corners = new[] { new Vector2Int(1, 1), new Vector2Int(w - 2, 1), new Vector2Int(1, h - 2), new Vector2Int(w - 2, h - 2) };
            Vector2Int corner = corners[0]; int cd = int.MaxValue;
            foreach (var c in corners)
            {
                int dd = (c.x - spawnHold.cx) * (c.x - spawnHold.cx) + (c.y - spawnHold.cy) * (c.y - spawnHold.cy);
                if (dd < cd) { cd = dd; corner = c; }
            }
            int bd = int.MaxValue;
            for (int y = spawnHold.y; y < spawnHold.y + spawnHold.h; y++)
                for (int x = spawnHold.x; x < spawnHold.x + spawnHold.w; x++)
                {
                    if (At(x, y) != FLOOR || elev[IdxOf(x, y)] != 0 || occupied.Contains(IdxOf(x, y))) continue;
                    int dd = (x - corner.x) * (x - corner.x) + (y - corner.y) * (y - corner.y);
                    if (dd < bd) { bd = dd; spawnCell = new Vector2Int(x, y); }
                }
        }
        ClearAround(spawnCell.x, spawnCell.y, 1);
        d.decor.Add(new Decor { kind = "breach", x = spawnCell.x * CELL, z = spawnCell.y * CELL, w = 6, d = 6, h = 8, yaw = 0 });
        d.spawn = new Vector2(spawnCell.x * CELL, spawnCell.y * CELL);
        d.spawnYawDeg = Mathf.Atan2(spawnHold.cx - spawnCell.x, spawnHold.cy - spawnCell.y) * Mathf.Rad2Deg;

        // ---- the lift cell on the lift hold's far wall ----
        var edgeCands = new List<(int x, int y, int dx, int dy, int d)>();
        for (int y = liftHold.y; y < liftHold.y + liftHold.h; y++)
            for (int x = liftHold.x; x < liftHold.x + liftHold.w; x++)
            {
                if (At(x, y) != FLOOR || elev[IdxOf(x, y)] != 0 || occupied.Contains(IdxOf(x, y))) continue;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    if (At(x + dx, y + dy) == SOLID)
                        edgeCands.Add((x, y, dx, dy, (x - spawnCell.x) * (x - spawnCell.x) + (y - spawnCell.y) * (y - spawnCell.y)));
            }
        edgeCands.Sort((a, b) => b.d.CompareTo(a.d));
        var portal = edgeCands.Count > 0
            ? edgeCands[Mathf.Min(rng.Int(0, 3), edgeCands.Count - 1)]
            : (x: liftHold.cx, y: liftHold.cy, dx: 0, dy: -1, d: 0);
        Set(portal.x, portal.y, STAIRS);
        d.stairsCell = new Vector2Int(portal.x, portal.y);
        d.portalDir = new Vector2Int(portal.dx, portal.dy);

        // ---- enemy spawns (port of ship.js: role-sized packs per hold,
        //      archers on the catwalks, trios spawn two extra members) ----
        var pool = EnemyDef.Pool(floor);
        float eChance = EnemyDef.EliteChance(floor);
        float floorScale = floor == 1 ? 0.55f : floor == 2 ? 0.8f : 1f;
        int BaseFor(Hold l) => Mathf.RoundToInt((l.role switch
        {
            "hangar" => rng.Int(4, 7),
            "cargo" => rng.Int(3, 5),
            "machine" => rng.Int(2, 4),
            _ => rng.Int(2, 3),
        }) * floorScale);
        foreach (var l in holds)
        {
            if (l == spawnHold) continue;
            int n = BaseFor(l);
            for (int i = 0; i < n; i++)
                for (int tries = 0; tries < 8; tries++)
                {
                    int x = rng.Int(l.x, l.x + l.w - 1), y = rng.Int(l.y, l.y + l.h - 1);
                    if (At(x, y) != FLOOR || elev[IdxOf(x, y)] != 0 || occupied.Contains(IdxOf(x, y))) continue;
                    d.enemySpawns.Add(new SpawnPoint { type = rng.Pick(pool), x = x * CELL + rng.Next() * 2 - 1, z = y * CELL + rng.Next() * 2 - 1, y = 0, elite = rng.Chance(eChance) });
                    break;
                }
        }
        foreach (var p in d.platforms) // overwatch on the catwalks
        {
            if (p.cells.Count == 0) continue;
            int nA = rng.Int(1, 2);
            for (int i = 0; i < nA; i++)
            {
                var c = rng.Pick(p.cells);
                d.enemySpawns.Add(new SpawnPoint { type = rng.Pick(EnemyDef.ARCHERS), x = c.x * CELL, z = c.y * CELL, y = PLATFORM_H, elite = rng.Chance(eChance + 0.06f) });
            }
        }
        var packs = new List<SpawnPoint>();
        foreach (var s in d.enemySpawns)
        {
            if (!EnemyDef.ALL.TryGetValue(s.type, out var def) || !def.trio) continue;
            for (int i = 0; i < 2; i++)
            {
                float px2 = s.x + rng.Next() * 3 - 1.5f, pz2 = s.z + rng.Next() * 3 - 1.5f;
                bool ok = At(Mathf.RoundToInt(px2 / CELL), Mathf.RoundToInt(pz2 / CELL)) != SOLID;
                packs.Add(new SpawnPoint { type = s.type, x = ok ? px2 : s.x, z = ok ? pz2 : s.z, y = s.y, elite = false });
            }
        }
        d.enemySpawns.AddRange(packs);
        return d;
    }
}
