using UnityEngine;

// Energy bolts — everyone's fire. Team 0 = the breach corps (player, war
// friendlies), team 1 = the hulk and its fleet. Manual raycast stepping;
// first opposing thing or the world stops it. `owner` is never hit.
public class Bolt : MonoBehaviour
{
    Vector3 vel; int dmg, team; Transform owner; float life = 3f;

    public static void Fire(Vector3 from, Vector3 dir, float speed, int dmg, int team, Color c, Transform owner = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "bolt_t" + team;
        Object.Destroy(g.GetComponent<SphereCollider>());
        g.transform.position = from;
        g.transform.localScale = Vector3.one * (team == 0 ? 0.18f : 0.26f);
        g.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Glow(c, 3.2f);
        var b = g.AddComponent<Bolt>();
        b.vel = dir.normalized * speed;
        b.dmg = dmg; b.team = team; b.owner = owner;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float step = vel.magnitude * dt + 0.05f;
        var hits = Physics.RaycastAll(transform.position, vel.normalized, step);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            if (owner && h.collider.transform.IsChildOf(owner)) continue;
            var enemy = h.collider.GetComponentInParent<Enemy>();
            if (enemy) { if (team == 0) { enemy.TakeDamage(dmg); Impact(h.point); return; } continue; }
            var wf = h.collider.GetComponentInParent<WarFighter>();
            if (wf) { if (wf.team != team) { wf.TakeDamage(dmg); Impact(h.point); return; } continue; }
            var pf = h.collider.GetComponentInParent<PlayerFighter>();
            if (pf) { if (team == 1 && pf.flying) { pf.TakeDamage(dmg); Impact(h.point); return; } continue; }
            var player = h.collider.GetComponentInParent<PlayerController>();
            if (player) { if (team == 1) { player.TakeDamage(dmg); Impact(h.point); return; } continue; }
            Impact(h.point); return; // the world
        }
        transform.position += vel * dt;
        life -= dt;
        if (life <= 0) Destroy(gameObject);
    }

    void Impact(Vector3 at)
    {
        transform.position = at;
        vel = Vector3.zero;
        transform.localScale *= 1.8f;
        Destroy(gameObject, 0.06f);
    }
}
