using System.Collections.Generic;
using UnityEngine;

// First-person controller — the Unity descendant of player.js's movement:
// WASD + mouse look + jump, CharacterController collision, grav beam lift.
public class PlayerController : MonoBehaviour
{
    public float speed = 6f, jumpSpeed = 5.5f, gravity = 18f, lookSens = 1.6f;

    CharacterController cc;
    Camera cam;
    float camPitch, vy;
    bool freeLook; // ?probe=1 — headless Chrome can't pointer-lock

    public bool Grounded { get { return cc && cc.isGrounded; } }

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

    void Update()
    {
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
