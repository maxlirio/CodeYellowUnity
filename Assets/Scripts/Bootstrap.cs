using UnityEngine;

// Entry point: build deck 1 of the hulk, drop the player at the hull breach,
// and run the lift + HUD. World-from-code, same as the three.js game.
public class Bootstrap : MonoBehaviour
{
    string prompt = "";
    bool probeMode;

    void Start()
    {
        probeMode = Application.absoluteURL.Contains("probe=1");
        Game.Reset();
        Game.SetFloor(1);
        var d = Game.Data(1);
        var player = new GameObject("player");
        var pc = player.AddComponent<PlayerController>();
        Game.player = pc;
        pc.Teleport(new Vector3(d.spawn.x, 0.1f, d.spawn.y), d.spawnYawDeg);
        Game.Msg("Boarding action — find the grav lift.");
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
        // probe/dev shortcut: jump to the lift lobby (decks are big)
        if (Input.GetKeyDown(KeyCode.T) && (probeMode || Application.isEditor) && lobby && p)
        {
            p.Teleport(lobby.CallPoint + new Vector3(0, 0.1f, 0), lobby.outYawDeg + 180f);
        }
    }

    void OnGUI()
    {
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
    }

    void PushProbe()
    {
        var p = Game.player;
        if (!p) return;
        var pos = p.transform.position;
        ProbeBridge.Push(
            "{\"x\":" + pos.x.ToString("F2") + ",\"y\":" + pos.y.ToString("F2") +
            ",\"z\":" + pos.z.ToString("F2") + ",\"yaw\":" + p.transform.eulerAngles.y.ToString("F1") +
            ",\"floor\":" + Game.floor +
            ",\"lift\":\"" + Lift.State + "\",\"doorK\":" + Lift.DoorK.ToString("F2") +
            ",\"grounded\":" + (p.Grounded ? "true" : "false") +
            ",\"fps\":" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0") +
            ",\"t\":" + Time.time.ToString("F1") + "}");
    }
}
