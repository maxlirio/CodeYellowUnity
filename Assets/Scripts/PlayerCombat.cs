using UnityEngine;

// The trooper's gun: a pulse carbine firing from the crosshair. Hold to
// auto-fire. Stats from config.js CLASSES.trooper (dmg 16, crit 10%).
public class PlayerCombat : MonoBehaviour
{
    public int dmg = 16;
    public float cadence = 0.55f, critChance = 0.1f, boltSpeed = 34f;
    static readonly Color BOLT = new Color(0.55f, 0.95f, 1f);
    PlayerController pc;
    float cd;

    void Awake() { pc = GetComponent<PlayerController>(); }

    void Update()
    {
        cd -= Time.deltaTime;
        if (Bootstrap.hover) return; // aiming at a screen never falls through to the gun
        bool canAim = Cursor.lockState == CursorLockMode.Locked || Application.isEditor || pc.FreeLook;
        if (canAim && Input.GetMouseButton(0) && cd <= 0) { cd = cadence; Fire(); }
    }

    public void Fire()
    {
        var cam = pc.Cam.transform;
        Bolt.Fire(cam.position + cam.forward * 0.6f, cam.forward, boltSpeed, RollDmg(), 0, BOLT, transform);
    }

    // probe aid: one true shot along the real bolt path at the nearest visible
    // hostile — tests damage/death/credits without headless aim wrestling
    public bool FireAtNearest()
    {
        var e = Nearest(out _, true);
        if (!e) e = Nearest(out _);
        if (!e) return false;
        var from = pc.Cam.transform.position;
        var aim = (e.transform.position + Vector3.up * 0.9f * e.def.scale) - from;
        Bolt.Fire(from + aim.normalized * 0.6f, aim, boltSpeed, RollDmg(), 0, BOLT, transform);
        return true;
    }

    public bool CanSee(Enemy e)
    {
        var from = pc.Cam.transform.position;
        var to = e.transform.position + Vector3.up * 0.9f * e.def.scale;
        return Physics.Raycast(from, (to - from).normalized, out var hit, Vector3.Distance(from, to) + 0.5f)
            && hit.collider.GetComponentInParent<Enemy>() == e;
    }

    public Enemy Nearest(out float dist, bool needLOS = false)
    {
        Enemy best = null; dist = 9999f;
        foreach (var e in Enemy.Active)
        {
            float d = Vector3.Distance(transform.position, e.transform.position);
            if (d < dist && (!needLOS || CanSee(e))) { dist = d; best = e; }
        }
        return best;
    }

    int RollDmg()
    {
        var s = Game.stats;
        int baseDmg = Mathf.RoundToInt((dmg + s.atkBonus) * s.DmgMult);
        return Random.value < s.Crit ? baseDmg * 2 : baseDmg;
    }
}
