using System.Collections.Generic;
using UnityEngine;

// DIEGETIC STATIONS — the touchscreens.js idea rebuilt physical: the screen
// is world geometry, its buttons are plates on the glass, your crosshair is
// the pointer. Aim at a button and it lights; click (or E) presses it.
// Aiming at a screen never falls through to the gun.
public class ScreenButton : MonoBehaviour
{
    public string id;
    public Station station;
    public TextMesh label;
    Renderer plate;
    Material normal, hot;

    public void Init(Station st, string bid, Renderer r, TextMesh tm, Color accent)
    {
        station = st; id = bid; plate = r; label = tm;
        normal = DeckBuilder.Mat(new Color(0.10f, 0.13f, 0.16f), 0.3f, 0.5f);
        hot = DeckBuilder.Glow(Color.Lerp(accent, Color.black, 0.55f), 1.1f);
        plate.sharedMaterial = normal;
    }
    public void SetHot(bool on) { plate.sharedMaterial = on ? hot : normal; }
}

public class Station : MonoBehaviour
{
    public static readonly List<Station> All = new();
    public string kind;
    readonly List<ScreenButton> buttons = new();
    Color accent;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    static readonly (string id, string name, int max)[] SKILLS = {
        ("plating", "ABLATIVE PLATING", 2), ("frame", "REINFORCED FRAME", 2),
        ("servos", "SERVO LEGS", 2), ("optics", "OVERCLOCK OPTICS", 2),
        ("drills", "WEAPON DRILLS", 2), ("nanorepair", "NANO-REPAIR", 2),
    };

    public static Station Build(Transform parent, string kind, string title, Vector3 pos, float yawDeg, Color accent)
    {
        var root = new GameObject("station_" + kind);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        var st = root.AddComponent<Station>();
        st.kind = kind; st.accent = accent;

        string[] ids = kind == "armory" ? new[] { "stim", "chip", "plate" }
            : kind == "med" ? new[] { "repair" }
            : kind == "comms" ? new[] { "host", "join", "status" }
            : System.Array.ConvertAll(SKILLS, s => s.id);

        // backboard sized to the button stack
        float bh = 1.0f + ids.Length * 0.5f + 0.5f;
        var board = DeckBuilder.Box(root.transform, "board", Vector3.zero, new Vector3(3.1f, bh, 0.14f), DeckBuilder.Mat(new Color(0.08f, 0.10f, 0.13f), 0.4f, 0.55f));
        board.transform.localPosition = new Vector3(0, 1.45f, 0);
        var trim = DeckBuilder.Box(root.transform, "trim", Vector3.zero, new Vector3(3.1f, 0.06f, 0.16f), DeckBuilder.Glow(accent, 2f));
        Object.Destroy(trim.GetComponent<BoxCollider>());
        trim.transform.localPosition = new Vector3(0, 1.45f + bh / 2 - 0.03f, 0);
        Text(root.transform, title, accent, new Vector3(0, 1.45f + bh / 2 - 0.28f, 0.09f), 0.75f);

        float y = 1.45f + bh / 2 - 0.75f; // second row lands at standing eye height
        foreach (var id in ids)
        {
            var plate = DeckBuilder.Box(root.transform, "btn_" + id, Vector3.zero, new Vector3(2.7f, 0.42f, 0.10f), null);
            plate.transform.localPosition = new Vector3(0, y, 0.06f);
            var tm = Text(root.transform, "", Color.white, new Vector3(0, y, 0.13f), 0.4f);
            var b = plate.AddComponent<ScreenButton>();
            b.Init(st, id, plate.GetComponent<Renderer>(), tm, accent);
            st.buttons.Add(b);
            y -= 0.5f;
        }
        st.Refresh();
        return st;
    }

    static TextMesh Text(Transform parent, string text, Color c, Vector3 localPos, float size)
    {
        var g = new GameObject("txt");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        // TextMesh reads correctly only when its forward points AWAY from the
        // viewer — the player stands on this station's +z side
        g.transform.localRotation = Quaternion.Euler(0, 180, 0);
        var tm = g.AddComponent<TextMesh>();
        tm.text = text; tm.color = c;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.characterSize = 0.1f * size; tm.fontSize = 48;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font) { tm.font = font; g.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
        return tm;
    }

    float refreshCd;
    void Update() // comms state changes on its own — keep the screen honest
    {
        if (kind != "comms") return;
        refreshCd -= Time.deltaTime;
        if (refreshCd <= 0) { refreshCd = 0.5f; Refresh(); }
    }

    int Price(string id, int baseP, int grow) { return baseP + Game.stats.Bought(id) * grow; }

    public void Refresh()
    {
        var s = Game.stats;
        foreach (var b in buttons)
        {
            switch (b.id)
            {
                case "stim": b.label.text = "COMBAT STIM  " + Price("stim", 25, 6) + "c  x" + s.stims; break;
                case "chip": b.label.text = "FIRE CHIP +3DMG  " + Price("chip", 40, 22) + "c"; break;
                case "plate": b.label.text = "PLATING +20HP  " + Price("plate", 40, 22) + "c"; break;
                case "repair": b.label.text = "FULL REPAIR  15c"; break;
                case "host":
                    b.label.text = Net.Connected ? "LINKED — OP " + Net.room
                        : Net.State == 1 && Net.hosting ? "HOSTING — CODE " + Net.room
                        : "HOST A JOINT OP";
                    break;
                case "join":
                    b.label.text = Bootstrap.typingCode ? "CODE: " + Bootstrap.codeBuffer + "_  (ENTER)"
                        : "JOIN — TYPE 4-DIGIT CODE";
                    break;
                case "status":
                    b.label.text = Net.Connected ? "WINGMATE ONLINE"
                        : Net.State == 1 ? "LINKING..."
                        : Net.State == 3 ? "LINK ERROR — reload to retry" : "OFFLINE";
                    break;
                default:
                {
                    foreach (var (id, name, max) in SKILLS)
                        if (id == b.id)
                        {
                            int r = s.Rank(id);
                            b.label.text = name + "  " + new string('●', r) + new string('○', max - r) + (r >= max ? "  MAX" : "  1pt");
                        }
                    break;
                }
            }
        }
    }

    public void Press(ScreenButton b)
    {
        var s = Game.stats;
        var p = Game.player;
        switch (b.id)
        {
            case "stim":
            {
                int cost = Price("stim", 25, 6);
                if (Game.credits < cost) { Game.Msg("Not enough credits."); break; }
                Game.credits -= cost; s.buys["stim"] = s.Bought("stim") + 1; s.stims++;
                Game.Msg("Combat Stim stocked — Q to inject.");
                break;
            }
            case "chip":
            {
                int cost = Price("chip", 40, 22);
                if (Game.credits < cost) { Game.Msg("Not enough credits."); break; }
                Game.credits -= cost; s.buys["chip"] = s.Bought("chip") + 1; s.atkBonus += 3;
                Game.Msg("Fire-Control Chip installed: +3 damage.");
                break;
            }
            case "plate":
            {
                int cost = Price("plate", 40, 22);
                if (Game.credits < cost) { Game.Msg("Not enough credits."); break; }
                Game.credits -= cost; s.buys["plate"] = s.Bought("plate") + 1; s.hpBonus += 20;
                if (p) p.hp = Mathf.Min(s.MaxHp, p.hp + 20);
                Game.Msg("Dermal Plating grafted: +20 hull.");
                break;
            }
            case "host":
                if (Net.State == 0) Net.Host(Random.Range(1000, 10000).ToString());
                break;
            case "join":
                if (Net.State == 0) { Bootstrap.typingCode = true; Bootstrap.codeBuffer = ""; }
                break;
            case "status":
                break;
            case "repair":
            {
                if (p && p.hp >= s.MaxHp) { Game.Msg("Hull already at full."); break; }
                if (Game.credits < 15) { Game.Msg("Not enough credits."); break; }
                Game.credits -= 15;
                if (p) p.hp = s.MaxHp;
                Game.Msg("Hull restored.");
                break;
            }
            default:
            {
                foreach (var (id, name, max) in SKILLS)
                    if (id == b.id)
                    {
                        if (s.Rank(id) >= max) { Game.Msg("Already at max rank."); break; }
                        if (s.pts <= 0) { Game.Msg("No training points — earn XP in the field."); break; }
                        s.pts--;
                        s.ranks[id] = s.Rank(id) + 1;
                        Game.Msg(name + " rank " + s.Rank(id) + " trained.");
                    }
                break;
            }
        }
        Refresh();
    }
}
