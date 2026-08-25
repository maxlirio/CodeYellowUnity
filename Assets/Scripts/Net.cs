using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;

// JOINT OPS — 2-operative co-op over PeerJS (net.jslib -> the template's
// CYNet). Both clients build the same seeded world, so co-op is presence
// (position/floor/flight at 8Hz) plus enemy hit/kill events by stable id.
public static class NetBridge
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] public static extern void JSNetHost(string code);
    [DllImport("__Internal")] public static extern void JSNetJoin(string code);
    [DllImport("__Internal")] public static extern void JSNetSend(string msg);
    [DllImport("__Internal")] public static extern int JSNetState();
    [DllImport("__Internal")] public static extern string JSNetPoll();
#else
    public static void JSNetHost(string code) { }
    public static void JSNetJoin(string code) { }
    public static void JSNetSend(string msg) { }
    public static int JSNetState() { return 0; }
    public static string JSNetPoll() { return ""; }
#endif
}

public static class Net
{
    public static string room = "";
    public static bool hosting;
    public static int remoteFloor = -99;
    public static Vector3 remotePos;
    public static float remoteYaw;
    public static bool remoteFlying;
    public static float lastHeard = -99f;

    static float sendCd, pollCd;
    static GameObject avatar, remoteFighterGo;

    public static int State { get { return NetBridge.JSNetState(); } }
    public static bool Connected { get { return State == 2; } }
    public static bool RemoteOn { get { return Connected && Time.time - lastHeard < 4f; } }

    public static void Host(string code) { room = code; hosting = true; NetBridge.JSNetHost(code); Game.Msg("HOSTING JOINT OP — code " + code); }
    public static void Join(string code) { room = code; hosting = false; NetBridge.JSNetJoin(code); Game.Msg("Linking to op " + code + "..."); }

    public static void SendKill(int floor, int id) { if (Connected) NetBridge.JSNetSend("k|" + floor + "|" + id); }
    public static void SendHit(int floor, int id, int hp) { if (Connected) NetBridge.JSNetSend("h|" + floor + "|" + id + "|" + hp); }
    public static void SendFlag(string flag) { if (Connected) NetBridge.JSNetSend(flag); }

    static string F(float v) { return v.ToString("F1", CultureInfo.InvariantCulture); }
    static float P(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

    public static void Tick(float dt)
    {
        if (State == 0) { if (avatar) avatar.SetActive(false); if (remoteFighterGo) remoteFighterGo.SetActive(false); return; }

        sendCd -= dt;
        if (Connected && sendCd <= 0)
        {
            sendCd = 0.12f;
            var pf = PlayerFighter.Current;
            bool flying = pf && pf.flying;
            var pos = flying ? pf.transform.position : (Game.player ? Game.player.transform.position : Vector3.zero);
            float yaw = flying ? pf.transform.eulerAngles.y : (Game.player ? Game.player.transform.eulerAngles.y : 0);
            NetBridge.JSNetSend("p|" + Game.floor + "|" + F(pos.x) + "|" + F(pos.y) + "|" + F(pos.z) + "|" + F(yaw) + "|" + (flying ? 1 : 0));
        }

        pollCd -= dt;
        if (pollCd <= 0)
        {
            pollCd = 0.1f;
            var batch = NetBridge.JSNetPoll();
            if (!string.IsNullOrEmpty(batch))
                foreach (var line in batch.Split('\n')) Handle(line);
        }
        UpdateAvatar(dt);
    }

    static void Handle(string line)
    {
        var f = line.Split('|');
        try
        {
            switch (f[0])
            {
                case "p":
                    remoteFloor = int.Parse(f[1]);
                    remotePos = new Vector3(P(f[2]), P(f[3]), P(f[4]));
                    remoteYaw = P(f[5]);
                    remoteFlying = f[6] == "1";
                    lastHeard = Time.time;
                    break;
                case "k":
                {
                    var e = Enemy.Find(int.Parse(f[1]), int.Parse(f[2]));
                    if (e) e.RemoteKill();
                    break;
                }
                case "h":
                {
                    var e = Enemy.Find(int.Parse(f[1]), int.Parse(f[2]));
                    if (e) e.RemoteSetHp(int.Parse(f[3]));
                    break;
                }
                case "lib":
                    if (!Game.liberated) { Game.liberated = true; Game.Msg("Your wing reports: DISTRICT LIBERATED."); }
                    break;
                case "won":
                    if (!Game.campaignWon) { Game.campaignWon = true; Game.Msg("Your wing is home — OPERATION LANDFALL COMPLETE."); }
                    break;
            }
        }
        catch (System.Exception) { /* one bad packet never kills the link */ }
    }

    static void UpdateAvatar(float dt)
    {
        bool show = RemoteOn && remoteFloor == Game.floor && !remoteFlying;
        bool showShip = RemoteOn && remoteFloor == Game.floor && remoteFlying;
        if (show && !avatar)
        {
            avatar = new GameObject("wingmate");
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(cap.GetComponent<CapsuleCollider>());
            cap.transform.SetParent(avatar.transform, false);
            cap.transform.localPosition = new Vector3(0, 0.85f, 0);
            cap.transform.localScale = new Vector3(0.76f, 0.85f, 0.76f);
            cap.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Mat(new Color(1f, 0.63f, 0.16f), 0.3f, 0.45f);
            var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(visor.GetComponent<BoxCollider>());
            visor.transform.SetParent(avatar.transform, false);
            visor.transform.localPosition = new Vector3(0, 1.35f, 0.3f);
            visor.transform.localScale = new Vector3(0.4f, 0.12f, 0.12f);
            visor.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Glow(new Color(0.3f, 0.9f, 1f), 2.4f);
        }
        if (showShip && !remoteFighterGo)
        {
            remoteFighterGo = new GameObject("wingmate_fighter");
            FighterKit.BuildVisual(remoteFighterGo.transform, new Color(1f, 0.63f, 0.16f));
            foreach (var c in remoteFighterGo.GetComponentsInChildren<Collider>()) Object.Destroy(c); // a ghost, not a wall
        }
        if (avatar)
        {
            avatar.SetActive(show);
            if (show)
            {
                avatar.transform.position = Vector3.Lerp(avatar.transform.position, remotePos, 1 - Mathf.Exp(-10f * dt));
                avatar.transform.rotation = Quaternion.Euler(0, remoteYaw, 0);
            }
        }
        if (remoteFighterGo)
        {
            remoteFighterGo.SetActive(showShip);
            if (showShip)
            {
                remoteFighterGo.transform.position = Vector3.Lerp(remoteFighterGo.transform.position, remotePos, 1 - Mathf.Exp(-8f * dt));
                remoteFighterGo.transform.rotation = Quaternion.Euler(0, remoteYaw, 0);
            }
        }
    }
}
