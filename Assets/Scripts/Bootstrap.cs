using UnityEngine;

// World-from-code, same philosophy as the three.js game: no hand-authored
// scenes, everything is generated. Phase 0: a graybox deck to walk around.
// Colored landmarks are deliberate — north pillar RED, east crate BLUE —
// so orientation is verifiable from a single screenshot.
public class Bootstrap : MonoBehaviour
{
    void Start()
    {
        BuildWorld();
        var player = new GameObject("player");
        player.transform.position = new Vector3(0, 0.1f, -5f);
        player.AddComponent<PlayerController>();
        InvokeRepeating(nameof(PushProbe), 0.5f, 0.5f);
    }

    static Material Mat(Color c, float metal = 0.1f)
    {
        // Shader.Find returns null in player builds — the base material asset
        // in Resources/ is what forces URP/Lit into the build
        var baseMat = Resources.Load<Material>("BaseLit");
        var m = baseMat ? new Material(baseMat) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", 0.35f);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        // explicit BoxCollider reference — engine stripping removes the class
        // otherwise and CreatePrimitive silently yields collider-less walls
        if (!g.TryGetComponent<BoxCollider>(out _)) g.AddComponent<BoxCollider>();
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    // static so the editor Snapshot tool can build the same world without playmode
    public static GameObject BuildWorld()
    {
        var root = new GameObject("world");
        var t = root.transform;

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.35f, 0.42f, 0.46f);
        RenderSettings.ambientEquatorColor = new Color(0.22f, 0.26f, 0.29f);
        RenderSettings.ambientGroundColor = new Color(0.10f, 0.12f, 0.13f);

        var sun = new GameObject("sun").AddComponent<Light>();
        sun.transform.SetParent(t, false);
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(55f, -35f, 0);
        sun.intensity = 1.4f;
        sun.shadows = LightShadows.Soft;

        var hull = Mat(new Color(0.45f, 0.48f, 0.52f));
        var deck = Mat(new Color(0.30f, 0.33f, 0.36f));
        var crate = Mat(new Color(0.55f, 0.50f, 0.38f));

        const float W = 24f, D = 16f, H = 3.2f;
        Box(t, "floor", new Vector3(0, -0.1f, 0), new Vector3(W, 0.2f, D), deck);
        Box(t, "wallN", new Vector3(0, H / 2, D / 2), new Vector3(W, H, 0.3f), hull);
        Box(t, "wallS", new Vector3(0, H / 2, -D / 2), new Vector3(W, H, 0.3f), hull);
        Box(t, "wallE", new Vector3(W / 2, H / 2, 0), new Vector3(0.3f, H, D), hull);
        Box(t, "wallW", new Vector3(-W / 2, H / 2, 0), new Vector3(0.3f, H, D), hull);

        // orientation landmarks (see CodeOrange orientation checklist)
        Box(t, "pillarN_RED", new Vector3(0, 1.4f, D / 2 - 1.2f), new Vector3(0.8f, 2.8f, 0.8f), Mat(new Color(0.8f, 0.2f, 0.2f)));
        Box(t, "crateE_BLUE", new Vector3(W / 2 - 2f, 0.5f, 0), new Vector3(1f, 1f, 1f), Mat(new Color(0.2f, 0.35f, 0.8f)));

        Box(t, "crate1", new Vector3(-4f, 0.5f, 2f), new Vector3(1f, 1f, 1f), crate);
        Box(t, "crate2", new Vector3(-3.2f, 0.4f, 3.1f), new Vector3(0.8f, 0.8f, 0.8f), crate);
        Box(t, "crate3", new Vector3(5f, 0.6f, -3f), new Vector3(1.2f, 1.2f, 1.2f), crate);
        Box(t, "pillar1", new Vector3(-7f, 1.6f, -4f), new Vector3(0.7f, H, 0.7f), hull);
        Box(t, "pillar2", new Vector3(7f, 1.6f, 4f), new Vector3(0.7f, H, 0.7f), hull);

        // a ramp up to a ledge — slope + step handling smoke test
        var ramp = Box(t, "ramp", new Vector3(-9f, 0.5f, 4.5f), new Vector3(4.5f, 0.25f, 2.4f), deck);
        ramp.transform.rotation = Quaternion.Euler(0, 0, 12f);
        Box(t, "ledge", new Vector3(-11.2f, 0.85f, 4.5f), new Vector3(1.4f, 0.35f, 2.4f), deck);

        return root;
    }

    void PushProbe()
    {
        var p = GameObject.Find("player");
        if (!p) return;
        var pos = p.transform.position;
        var world = GameObject.Find("world");
        bool rayHit = Physics.Raycast(new Vector3(0, 5f, -5f), Vector3.down, out RaycastHit hi, 100f);
        var cc = p.GetComponent<CharacterController>();
        ProbeBridge.Push(
            "{\"x\":" + pos.x.ToString("F2") + ",\"y\":" + pos.y.ToString("F2") +
            ",\"z\":" + pos.z.ToString("F2") + ",\"yaw\":" + p.transform.eulerAngles.y.ToString("F1") +
            ",\"fps\":" + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("F0") +
            ",\"t\":" + Time.time.ToString("F1") +
            ",\"objs\":" + (world ? world.transform.childCount : -1) +
            ",\"ray\":" + (rayHit ? hi.point.y.ToString("F2") : "-999") +
            ",\"grounded\":" + ((cc && cc.isGrounded) ? "true" : "false") + "}");
    }
}
