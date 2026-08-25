using UnityEngine;

// Graybox fighter airframe shared by parked birds, the player's ride, and
// the war outside. Local frame: nose +z. Boxes keep their colliders so
// bolts and boots both find the hull.
public static class FighterKit
{
    public static void BuildVisual(Transform root, Color stripe)
    {
        var hullM = DeckBuilder.Mat(new Color(0.36f, 0.40f, 0.45f), 0.6f, 0.55f);
        var darkM = DeckBuilder.Mat(new Color(0.22f, 0.25f, 0.29f), 0.55f, 0.5f);
        var stripeM = DeckBuilder.Mat(Color.Lerp(stripe, new Color(0.3f, 0.33f, 0.36f), 0.35f), 0.5f, 0.5f);

        void B(string n, Vector3 pos, Vector3 size, Material m)
        {
            var g = DeckBuilder.Box(root, n, Vector3.zero, size, m);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.identity;
        }
        B("fuselage", new Vector3(0, 1.0f, -0.2f), new Vector3(1.5f, 1.1f, 5.2f), hullM);
        B("nose", new Vector3(0, 0.95f, 3.1f), new Vector3(0.7f, 0.6f, 1.9f), darkM);
        B("wingL", new Vector3(-2.2f, 0.8f, -0.9f), new Vector3(3.2f, 0.16f, 1.9f), stripeM);
        B("wingR", new Vector3(2.2f, 0.8f, -0.9f), new Vector3(3.2f, 0.16f, 1.9f), stripeM);
        B("tail", new Vector3(0, 1.9f, -2.3f), new Vector3(0.14f, 1.2f, 1.1f), stripeM);
        B("skidL", new Vector3(-0.8f, 0.25f, 0), new Vector3(0.2f, 0.5f, 2.6f), darkM);
        B("skidR", new Vector3(0.8f, 0.25f, 0), new Vector3(0.2f, 0.5f, 2.6f), darkM);

        var canopy = DeckBuilder.Box(root, "canopy", Vector3.zero, new Vector3(0.9f, 0.5f, 1.5f), DeckBuilder.Glow(new Color(0.55f, 0.9f, 1f), 1.3f));
        canopy.transform.localPosition = new Vector3(0, 1.75f, 0.9f);
        var engine = DeckBuilder.Box(root, "engine", Vector3.zero, new Vector3(1.1f, 0.5f, 0.3f), DeckBuilder.Glow(new Color(1f, 0.62f, 0.2f), 2.4f));
        engine.transform.localPosition = new Vector3(0, 1.0f, -2.95f);
        Object.Destroy(engine.GetComponent<BoxCollider>());
    }
}
