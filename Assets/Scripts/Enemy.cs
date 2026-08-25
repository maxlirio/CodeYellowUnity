using System.Collections.Generic;
using UnityEngine;

// One hostile aboard the hulk. Graybox body (tinted capsule + glowing eye),
// real stats from EnemyDefs, behaviors: melee chase, ranged hold-and-fire,
// flyer hover, bomber rush-and-detonate. AI runs only while its deck is the
// active root (inactive decks don't tick).
public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> Active = new();

    public EnemyDef def;
    public int hp, maxHp, dmg;
    public bool elite;
    public int floorNo, netId = -1; // stable across clients (same seed, same order)
    static readonly Dictionary<long, Enemy> byId = new();
    public static Enemy Find(int floor, int id) { return byId.TryGetValue(floor * 100000L + id, out var e) ? e : null; }
    CharacterController cc;
    Transform body;
    float atkCd, vy, fuse = -1f, flashT, bob;
    bool engaged;

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }
    void OnDestroy() { if (netId >= 0) byId.Remove(floorNo * 100000L + netId); }

    public static Enemy Spawn(Transform parent, DeckGen.SpawnPoint s, int floor, int netId = -1)
    {
        if (!EnemyDef.ALL.TryGetValue(s.type, out var def)) return null;
        var g = new GameObject("enemy_" + s.type);
        g.transform.SetParent(parent, false);
        g.transform.position = new Vector3(s.x, s.y + 0.15f, s.z);
        var e = g.AddComponent<Enemy>();
        e.def = def;
        e.elite = s.elite;
        e.floorNo = floor; e.netId = netId;
        if (netId >= 0) byId[floor * 100000L + netId] = e;
        e.maxHp = e.hp = Mathf.RoundToInt(EnemyDef.ScaleHp(def.hp, floor) * (s.elite ? 1.5f : 1f));
        e.dmg = Mathf.RoundToInt(EnemyDef.ScaleDmg(def.dmg, floor) * (s.elite ? 1.2f : 1f));
        float sc = def.scale;
        e.cc = g.AddComponent<CharacterController>();
        e.cc.radius = 0.38f * sc; e.cc.height = 1.7f * sc;
        e.cc.center = new Vector3(0, 0.85f * sc, 0);
        e.cc.slopeLimit = 55f; e.cc.stepOffset = 0.45f * sc;

        var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Object.Destroy(cap.GetComponent<CapsuleCollider>());
        cap.transform.SetParent(g.transform, false);
        cap.transform.localPosition = new Vector3(0, 0.85f * sc, 0);
        cap.transform.localScale = new Vector3(0.76f * sc, 0.85f * sc, 0.76f * sc);
        cap.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Mat(def.tint, 0.3f, 0.45f);
        var eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(eye.GetComponent<BoxCollider>());
        eye.transform.SetParent(g.transform, false);
        eye.transform.localPosition = new Vector3(0, 1.35f * sc, 0.3f * sc);
        eye.transform.localScale = new Vector3(0.4f * sc, 0.1f * sc, 0.12f * sc);
        eye.GetComponent<Renderer>().sharedMaterial = DeckBuilder.Glow(s.elite ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.25f, 0.2f), 2.6f);
        e.body = g.transform.GetChild(0);
        return e;
    }

    void Update()
    {
        var p = Game.player;
        if (!p || hp <= 0) return;
        float dt = Time.deltaTime;
        atkCd -= dt;
        if (flashT > 0) { flashT -= dt; body.localScale = Vector3.one * (1f + flashT * 0.5f); }

        if (!p.gameObject.activeInHierarchy) { Idle(dt); return; } // the pilot's aboard a fighter

        var pp = p.transform.position;
        var pos = transform.position;
        float dist = Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(pp.x, pp.z));
        if (dist < def.aggro) engaged = true;
        if (!engaged) { Idle(dt); return; }

        // face the player
        var flat = new Vector3(pp.x - pos.x, 0, pp.z - pos.z);
        if (flat.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 360 * dt);

        if (def.explode > 0) { BomberTick(p, dist, flat, dt); return; }

        float stopAt = def.ranged ? def.range * 0.75f : def.range * 0.6f;
        bool losOK = !def.ranged || HasLOS(p);
        var move = Vector3.zero;
        // a shooter with no firing line closes in until it has one
        if (dist > stopAt || (def.ranged && !losOK && dist > 2.5f)) move = flat.normalized * def.speed;

        if (def.fly)
        {
            bob += dt * 2.4f;
            float targetY = pp.y + 1.4f + Mathf.Sin(bob) * 0.25f;
            move.y = Mathf.Clamp(targetY - pos.y, -2f, 2f) * 2f;
            cc.Move(move * dt);
        }
        else
        {
            if (cc.isGrounded) vy = -1f; else vy -= 18f * dt;
            cc.Move((move + Vector3.up * vy) * dt);
        }

        if (atkCd > 0) return;
        if (def.ranged)
        {
            if (dist <= def.range && losOK)
            {
                atkCd = def.attackTime;
                var muzzle = pos + new Vector3(0, 1.2f * def.scale, 0);
                var aim = (pp + new Vector3(0, 1.1f, 0)) - muzzle;
                Bolt.Fire(muzzle + aim.normalized * 0.6f, aim, def.boltSpeed, dmg, 1, def.bolt, transform);
            }
        }
        else if (dist <= def.range + 0.3f)
        {
            atkCd = def.attackTime;
            p.TakeDamage(dmg);
        }
    }

    void Idle(float dt)
    {
        if (def.fly) { bob += dt * 2.4f; cc.Move(new Vector3(0, Mathf.Sin(bob) * 0.25f * dt, 0)); }
        else { if (cc.isGrounded) vy = -1f; else vy -= 18f * dt; cc.Move(Vector3.up * vy * dt); }
    }

    void BomberTick(PlayerController p, float dist, Vector3 flat, float dt)
    {
        if (fuse < 0)
        {
            var move = flat.normalized * def.speed;
            if (cc.isGrounded) vy = -1f; else vy -= 18f * dt;
            cc.Move((move + Vector3.up * vy) * dt);
            if (dist <= def.range) fuse = 0.5f; // armed — it blinks and blows
            return;
        }
        fuse -= dt;
        body.localScale = Vector3.one * (1f + Mathf.PingPong(fuse * 6f, 0.5f));
        if (fuse <= 0)
        {
            float d2 = Vector3.Distance(transform.position, p.transform.position);
            if (d2 < def.explode) p.TakeDamage(dmg);
            Die(false);
        }
    }

    bool HasLOS(PlayerController p)
    {
        var from = transform.position + new Vector3(0, 1.2f * def.scale, 0);
        var to = p.transform.position + new Vector3(0, 1.1f, 0);
        if (Physics.Raycast(from, (to - from).normalized, out var hit, Vector3.Distance(from, to) + 0.5f))
            return hit.collider.GetComponentInParent<PlayerController>();
        return false;
    }

    public void TakeDamage(int amount)
    {
        if (hp <= 0) return;
        hp -= amount;
        flashT = 0.25f;
        engaged = true;
        if (hp <= 0) Die(true);
        else if (netId >= 0) Net.SendHit(floorNo, netId, hp);
    }

    public void RemoteSetHp(int newHp)
    {
        if (hp <= 0) return;
        hp = newHp;
        flashT = 0.25f; engaged = true;
        if (hp <= 0) RemoteKill();
    }

    public void RemoteKill() // your wingmate's kill — no double loot
    {
        if (hp > 0) { hp = 0; Destroy(gameObject); }
    }

    void Die(bool loot)
    {
        if (loot && netId >= 0) Net.SendKill(floorNo, netId);
        if (loot)
        {
            int credits = Random.Range(def.goldMin, def.goldMax + 1) * (elite ? 2 : 1);
            Game.AddCredits(credits);
            Game.AddXp(def.xp * (elite ? 2 : 1));
            Game.Msg((elite ? "Elite " : "") + def.name + " down  +" + credits + "c");
        }
        Destroy(gameObject);
    }
}
