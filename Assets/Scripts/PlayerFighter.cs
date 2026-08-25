using System.Collections.Generic;
using UnityEngine;

// A boardable fighter. ONE WORLD: you walk up, climb in, and fly out of the
// same hangar you were standing in — the camera changes hands, the world
// never changes. H = assisted docking: a smooth guided glide to your own
// pad, no bumps, no teleports.
public class PlayerFighter : MonoBehaviour
{
    public static readonly List<PlayerFighter> All = new();
    public static PlayerFighter Current;

    public Vector3 pad;
    public bool flying, landed = true, docking;
    public int hull = 100, maxHull = 100;

    public bool outOfBounds;
    float obT;
    public float ObCountdown { get { return outOfBounds ? Mathf.Max(0, 8f - obT) : -1f; } }
    float speed, fireCd, dockT;
    Vector3 dockFrom, dockTarget;
    bool dockAtLZ;
    Quaternion dockFromRot;
    Transform camAnchor;
    PlayerController pilot;
    bool freeLook;

    public bool Occupied { get { return pilot; } }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        var a = new GameObject("camAnchor");
        a.transform.SetParent(transform, false);
        a.transform.localPosition = new Vector3(0, 3.1f, -8.6f);
        a.transform.localRotation = Quaternion.Euler(9f, 0, 0);
        camAnchor = a.transform;
        freeLook = Application.absoluteURL.Contains("probe=1");
    }

    public void Board(PlayerController pc)
    {
        pilot = pc; Current = this;
        var cam = pc.Cam.transform;
        cam.SetParent(camAnchor, false);
        cam.localPosition = Vector3.zero;
        cam.localRotation = Quaternion.identity;
        pc.gameObject.SetActive(false);
        flying = true; landed = false; docking = false; speed = 0;
        Game.Msg("Fighter online — W thrust, S brake, click to fire, H docks.");
    }

    public void Exit()
    {
        var pc = pilot;
        pilot = null; Current = null;
        var cam = pc.Cam.transform;
        cam.SetParent(pc.transform, false);
        cam.localPosition = new Vector3(0, 1.55f, 0);
        cam.localRotation = Quaternion.identity;
        pc.transform.position = transform.position + transform.right * 3.4f + new Vector3(0, 0.1f, 0);
        pc.gameObject.SetActive(true);
        flying = false; landed = true;
    }

    void Update()
    {
        if (!flying) return;
        float dt = Time.deltaTime;
        fireCd -= dt;
        if (docking) { DockTick(dt); return; }

        if (Cursor.lockState == CursorLockMode.Locked || Application.isEditor || freeLook)
        {
            float yawD = Input.GetAxis("Mouse X") * 1.7f;
            float pitchD = Input.GetAxis("Mouse Y") * 1.35f;
            transform.rotation = Quaternion.AngleAxis(yawD, Vector3.up) * transform.rotation;
            transform.rotation = transform.rotation * Quaternion.AngleAxis(-pitchD, Vector3.right);
        }
        float target = Input.GetKey(KeyCode.W) ? 34f : Input.GetKey(KeyCode.S) ? 3f : 12f;
        speed = Mathf.MoveTowards(speed, target, 22f * dt);
        var pos = transform.position + transform.forward * speed * dt;

        // stay inside the flyable volume; keep off the deck plates indoors
        var d = Game.Data(Game.floor);
        if (d != null && d.isHangar)
        {
            if (pos.z < d.mouthZ) // still inside the bay
            {
                pos.y = Mathf.Clamp(pos.y, 1.4f, 10.5f);
                pos.x = Mathf.Clamp(pos.x, d.mouthX0 - 2, d.mouthX1 + 2);
            }
            pos.y = Mathf.Max(pos.y, DeckGen.PLANET_Y + 1.3f);
            if (pos.y < -120f)
            {
                // low atmosphere: battlefield discipline replaces walls —
                // warn, count down, then the autopilot drags you back
                float bf = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(d.lz.x, d.lz.z));
                outOfBounds = bf > 270f;
            }
            else
            {
                outOfBounds = false;
                var mc = new Vector3((d.mouthX0 + d.mouthX1) / 2, 5, d.mouthZ);
                if (Vector3.Distance(pos, mc) > 560f) pos = mc + (pos - mc).normalized * 560f;
            }
            if (outOfBounds)
            {
                obT += dt;
                if (obT > 8f)
                {
                    var home = new Vector3(d.lz.x, pos.y, d.lz.z) - pos;
                    if (home.sqrMagnitude > 1f)
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(home), 130f * dt);
                }
            }
            else obT = 0;
        }
        transform.position = pos;

        if (Input.GetMouseButton(0) && fireCd <= 0)
        {
            fireCd = 0.18f;
            foreach (var wx in new[] { -2.2f, 2.2f })
            {
                var from = transform.TransformPoint(new Vector3(wx, 0.9f, 1.2f));
                Bolt.Fire(from, transform.forward, 60f, 8, 0, new Color(0.55f, 0.95f, 1f), transform);
            }
        }
    }

    // probe aid: one true wing-bolt at the nearest hostile fighter
    public bool FireAtNearestFoe()
    {
        WarFighter best = null; float bd = 9999f;
        foreach (var w in WarFighter.Active)
        {
            if (w.team != 1 || w.hp <= 0) continue;
            float dd = Vector3.Distance(transform.position, w.transform.position);
            if (dd < bd) { bd = dd; best = w; }
        }
        if (!best) return false;
        var from = transform.TransformPoint(new Vector3(0, 0.9f, 2.0f));
        var aim = best.transform.position - from;
        Bolt.Fire(from, aim, 60f, 8, 0, new Color(0.55f, 0.95f, 1f), transform);
        return true;
    }

    public void StartDock()
    {
        if (docking) return;
        var d = Game.Data(Game.floor);
        dockAtLZ = d != null && d.isHangar &&
            Vector3.Distance(transform.position, d.lz) < Vector3.Distance(transform.position, pad);
        dockTarget = dockAtLZ ? d.lz + new Vector3(0, 0.15f, 0) : pad;
        docking = true; dockT = 0;
        dockFrom = transform.position;
        dockFromRot = transform.rotation;
        Game.Msg(dockAtLZ ? "Landing assist engaged — going down." : "Docking assist engaged — hands off.");
    }

    void DockTick(float dt)
    {
        dockT += dt / 3.2f;
        var hover = dockTarget + new Vector3(0, 4.2f, -3.0f);
        if (dockT < 0.7f)
        {
            float k = Mathf.SmoothStep(0, 1, dockT / 0.7f);
            transform.position = Vector3.Lerp(dockFrom, hover, k);
            transform.rotation = Quaternion.Slerp(dockFromRot, Quaternion.identity, k);
        }
        else
        {
            float k = Mathf.SmoothStep(0, 1, (dockT - 0.7f) / 0.3f);
            transform.position = Vector3.Lerp(hover, dockTarget, k);
            transform.rotation = Quaternion.identity;
        }
        if (dockT >= 1f)
        {
            docking = false; flying = false; landed = true; speed = 0;
            transform.position = dockTarget;
            if (dockAtLZ) Game.Msg("Wheels down at the LZ — E out. Purge the district.");
            else if (Game.liberated && !Game.campaignWon)
            {
                Game.campaignWon = true;
                Game.Msg("Wheels down. The planet is free — OPERATION LANDFALL COMPLETE.");
                Net.SendFlag("won");
            }
            else Game.Msg("Wheels down. E to disembark.");
        }
    }

    public void TakeDamage(int n)
    {
        if (!flying) return;
        hull -= n;
        if (hull <= 0) Explode();
    }

    void Explode()
    {
        Game.Msg("Fighter lost — you punch out and reprint on the deck.");
        hull = maxHull;
        docking = false; flying = false; landed = true; speed = 0;
        transform.position = pad;
        transform.rotation = Quaternion.identity;
        if (pilot) Exit();
    }
}
