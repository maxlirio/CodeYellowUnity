using System.Collections.Generic;
using UnityEngine;

// THE WAR — the ambient battle outside the mouth. It is already happening
// when you arrive and keeps happening whether you join or not: breach-corps
// fighters (team 0, teal) versus the hulk's fleet (team 1, red). The dead
// respawn at the edge of the volume; the war is eternal.
public class WarFighter : MonoBehaviour
{
    public static readonly List<WarFighter> Active = new();
    public int team, hp = 40;
    public WarSim sim;
    float fireCd, retarget;
    Transform tgt;

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void Update()
    {
        if (!sim) return;
        float dt = Time.deltaTime;
        fireCd -= dt; retarget -= dt;
        if (retarget <= 0 || !tgt) { retarget = 0.6f; tgt = PickTarget(); }

        Vector3 aimPos;
        if (Vector3.Distance(transform.position, sim.center) > sim.radius) aimPos = sim.center;
        else if (tgt) aimPos = tgt.position;
        else aimPos = sim.center + Random.insideUnitSphere * 40f;

        var dir = aimPos - transform.position;
        if (dir.sqrMagnitude > 0.1f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 85f * dt);
        transform.position += transform.forward * 20f * dt;

        if (tgt && fireCd <= 0)
        {
            var to = tgt.position - transform.position;
            if (to.magnitude < 55f && Vector3.Angle(transform.forward, to) < 12f)
            {
                fireCd = 0.55f + Random.value * 0.4f;
                var col = team == 0 ? new Color(0.55f, 0.95f, 1f) : new Color(1f, 0.35f, 0.25f);
                Bolt.Fire(transform.position + transform.forward * 3.4f, transform.forward, 48f, 6, team, col, transform);
            }
        }
    }

    Transform PickTarget()
    {
        Transform best = null; float bd = 9999f;
        foreach (var w in Active)
        {
            if (w.team == team || w.hp <= 0) continue;
            float d = Vector3.Distance(transform.position, w.transform.position);
            if (d < bd) { bd = d; best = w.transform; }
        }
        // the hulk's fleet hunts the player's fighter too — but the war is a
        // SPACE battle: below the cloud line the planet belongs to the Brood
        var pf = PlayerFighter.Current;
        if (team == 1 && pf && pf.flying && pf.transform.position.y > -80f)
        {
            float d = Vector3.Distance(transform.position, pf.transform.position);
            if (d < bd) best = pf.transform;
        }
        return best;
    }

    public void TakeDamage(int n)
    {
        if (hp <= 0) return;
        hp -= n;
        if (hp <= 0) sim.OnKill(this);
    }
}

public class WarSim : MonoBehaviour
{
    public static WarSim ActiveSim;
    public Vector3 center;
    public float radius = 170f;
    public int corpsKills, fleetKills; // kills BY each side

    void OnEnable() { ActiveSim = this; }
    void OnDisable() { if (ActiveSim == this) ActiveSim = null; }

    void Start()
    {
        for (int i = 0; i < 5; i++) Spawn(0);
        for (int i = 0; i < 6; i++) Spawn(1);
    }

    void Spawn(int team)
    {
        var g = new GameObject("war_t" + team);
        g.transform.SetParent(transform, false);
        FighterKit.BuildVisual(g.transform, team == 0 ? new Color(0.18f, 0.84f, 0.78f) : new Color(0.9f, 0.25f, 0.2f));
        var w = g.AddComponent<WarFighter>();
        w.team = team; w.sim = this;
        Reposition(w);
    }

    void Reposition(WarFighter w)
    {
        var dir = Random.onUnitSphere; dir.z = Mathf.Abs(dir.z);
        w.transform.position = center + dir * (radius * (0.35f + Random.value * 0.6f));
        w.transform.rotation = Quaternion.LookRotation((center - w.transform.position).normalized);
        w.hp = 40;
    }

    public void OnKill(WarFighter dead)
    {
        if (dead.team == 1) corpsKills++; else fleetKills++;
        Reposition(dead); // reborn at the edge — the war is eternal
    }

    public int Alive(int team)
    {
        int n = 0;
        foreach (var w in WarFighter.Active) if (w.team == team && w.hp > 0) n++;
        return n;
    }
}
