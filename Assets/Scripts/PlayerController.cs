using System.Collections.Generic;
using UnityEngine;

// First-person controller — the Unity descendant of player.js's movement:
// WASD + mouse look + jump, CharacterController collision, grav beam lift.
public class PlayerController : MonoBehaviour
{
    public float speed = 8.8f, jumpSpeed = 5.5f, gravity = 18f, lookSens = 1.6f;
    public int hp = 115, maxHp = 115;
    public float lastHitTime = -99f;

    CharacterController cc;
    Camera cam;
    float camPitch, vy;
    bool freeLook; // ?probe=1 — headless Chrome can't pointer-lock

    public bool Grounded { get { return cc && cc.isGrounded; } }
    public Camera Cam { get { return cam; } }
    public bool FreeLook { get { return freeLook; } }

    public void TakeDamage(int amount)
    {
        hp -= Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Game.stats.DamageReduction)));
        lastHitTime = Time.time;
        if (hp > 0) return;
        // downed — reprinted at the deck's hull breach
        hp = maxHp;
        var d = Game.Data(Game.floor);
        if (d != null) Teleport(new Vector3(d.spawn.x, 0.1f, d.spawn.y), d.spawnYawDeg);
        Game.Msg("You were downed — reprinted at the breach.");
    }

    void Awake()
    {
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.7f; cc.radius = 0.4f; cc.center = new Vector3(0, 0.85f, 0);
        cc.slopeLimit = 55f; cc.stepOffset = 0.5f;
        cam = new GameObject("eye").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.SetParent(transform, false);
        cam.transform.localPosition = new Vector3(0, 1.55f, 0);
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 900f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.gameObject.AddComponent<AudioListener>();
        freeLook = Application.absoluteURL.Contains("probe=1");
    }

    public void Teleport(Vector3 pos, float yawDeg)
    {
        cc.enabled = false;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0, yawDeg, 0);
        cc.enabled = true;
    }

    float regenAcc;

    void Update()
    {
        // training/purchase-derived stats live on the run, not the prefab
        var s = Game.stats;
        maxHp = s.MaxHp;
        speed = s.Speed;
        if (s.Regen > 0 && hp < maxHp)
        {
            regenAcc += s.Regen * Time.deltaTime;
            if (regenAcc >= 1f) { hp = Mathf.Min(maxHp, hp + (int)regenAcc); regenAcc %= 1f; }
        }
        if (Input.GetKeyDown(KeyCode.Q) && s.stims > 0)
        {
            s.stims--;
            hp = Mathf.Min(maxHp, hp + Mathf.RoundToInt(maxHp * 0.45f));
            Game.Msg("Stim injected.");
        }

        if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
        if (Cursor.lockState == CursorLockMode.Locked || Application.isEditor || freeLook)
        {
            transform.Rotate(0, Input.GetAxis("Mouse X") * lookSens, 0);
            camPitch = Mathf.Clamp(camPitch - Input.GetAxis("Mouse Y") * lookSens, -89f, 89f);
            cam.transform.localEulerAngles = new Vector3(camPitch, 0, 0);
        }
        var wish = new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
        var move = transform.TransformDirection(wish.normalized) * speed;

        // grav beams: step in and the field carries you up
        bool inBeam = false;
        foreach (var b in GravBeam.Active)
        {
            var bp = b.transform.position;
            float dx = transform.position.x - bp.x, dz = transform.position.z - bp.z;
            if (dx * dx + dz * dz < GravBeam.RADIUS * GravBeam.RADIUS && transform.position.y < b.top + 0.15f)
            { inBeam = true; break; }
        }
        if (inBeam) vy = 6f;
        else if (cc.isGrounded) { vy = -1f; if (Input.GetButtonDown("Jump")) vy = jumpSpeed; }
        else vy -= gravity * Time.deltaTime;
        cc.Move((move + Vector3.up * vy) * Time.deltaTime);
    }
}
