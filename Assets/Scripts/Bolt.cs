using UnityEngine;

// Energy bolts — both sides' fire. Manual raycast stepping (no physics
// bodies), first thing hit on the opposing side or the world stops it.
public class Bolt : MonoBehaviour
{
    Vector3 vel; int dmg; bool fromPlayer; float life = 3f;

    public static void Fire(Vector3 from, Vector3 dir, float speed, int dmg, bool fromPlayer, Color c)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = fromPlayer ? "bolt_p" : "bolt_e";
        Object.Destroy(g.GetComponent<SphereCollider>());
        g.transform.position = from;
        g.transform.localScale = Vector3.one * (fromPlayer ? 0.18f : 0.26f);
        g.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Glow(c, 3.2f);
        var b = g.AddComponent<Bolt>();
        b.vel = dir.normalized * speed;
        b.dmg = dmg;
        b.fromPlayer = fromPlayer;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float step = vel.magnitude * dt + 0.05f;
        var hits = Physics.RaycastAll(transform.position, vel.normalized, step);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var h in hits)
        {
            var enemy = h.collider.GetComponentInParent<Enemy>();
            var player = h.collider.GetComponentInParent<PlayerController>();
            if (fromPlayer && enemy) { enemy.TakeDamage(dmg); Impact(h.point); return; }
            if (!fromPlayer && player) { player.TakeDamage(dmg); Impact(h.point); return; }
            if (!enemy && !player) { Impact(h.point); return; } // the world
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
