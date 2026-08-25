using UnityEngine;

// The planet is a PLACE, not a green slab: a mountain ring on the horizon,
// alien groves and glowing flora, crop fields at the city's edge — and the
// district itself is sci-fi architecture (tapered towers with neon bands,
// spires, domes, megablocks on pillars), never 20th-century boxes.
public static class PlanetKit
{
    static Mesh coneMesh;
    static Mesh Cone()
    {
        if (coneMesh) return coneMesh;
        const int SEG = 9;
        var verts = new Vector3[SEG + 2];
        verts[0] = new Vector3(0, 1, 0);           // apex
        verts[SEG + 1] = Vector3.zero;             // base center
        for (int i = 0; i < SEG; i++)
        {
            float a = i / (float)SEG * Mathf.PI * 2;
            verts[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        }
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i < SEG; i++)
        {
            int a = 1 + i, b = 1 + (i + 1) % SEG;
            tris.AddRange(new[] { 0, b, a });          // side
            tris.AddRange(new[] { SEG + 1, a, b });    // base
        }
        coneMesh = new Mesh { vertices = verts, triangles = tris.ToArray() };
        coneMesh.RecalculateNormals();
        return coneMesh;
    }

    static GameObject ConeObj(Transform parent, Vector3 pos, float r, float h, Material m)
    {
        var g = new GameObject("cone");
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(r, h, r);
        g.AddComponent<MeshFilter>().sharedMesh = Cone();
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    public static void BuildTerrain(Transform t, DeckGen.DeckData d)
    {
        var rng = new Rng(Game.SEED + ":planet");
        float PY = DeckGen.PLANET_Y;
        var lz = d.lz;

        // ground: layered tones so it reads as land, not a slab
        var g0 = DeckBuilder.Box(t, "pl_ground", new Vector3(lz.x, PY - 0.55f, lz.z), new Vector3(980, 1, 980), DeckBuilder.Mat(new Color(0.30f, 0.36f, 0.22f), 0.05f, 0.1f));
        for (int i = 0; i < 26; i++) // meadow patches
        {
            float ang = rng.Next() * Mathf.PI * 2, r = rng.Next() * 300f;
            var patch = DeckBuilder.Box(t, "pl_meadow",
                new Vector3(lz.x + Mathf.Cos(ang) * r, PY - 0.02f, lz.z + Mathf.Sin(ang) * r),
                new Vector3(18f + rng.Next() * 34f, 0.06f, 14f + rng.Next() * 30f),
                DeckBuilder.Mat(new Color(0.32f + rng.Next() * 0.12f, 0.42f + rng.Next() * 0.1f, 0.2f + rng.Next() * 0.08f), 0.05f, 0.1f), rng.Next() * 180f);
            DeckBuilder.Kill(patch.GetComponent<BoxCollider>());
        }
        // crop fields at the district's edge — long banded rectangles
        for (int i = 0; i < 8; i++)
        {
            float ang = rng.Next() * Mathf.PI * 2, r = 150f + rng.Next() * 90f;
            float fx = lz.x + Mathf.Cos(ang) * r, fz = lz.z + Mathf.Sin(ang) * r;
            float fw = 34f + rng.Next() * 30f, fd = 22f + rng.Next() * 18f, fyaw = rng.Int(0, 3) * 45f;
            var tone = rng.Chance(0.5f) ? new Color(0.55f, 0.52f, 0.24f) : new Color(0.42f, 0.5f, 0.2f);
            var field = DeckBuilder.Box(t, "pl_field", new Vector3(fx, PY + 0.02f, fz), new Vector3(fw, 0.1f, fd), DeckBuilder.Mat(tone, 0.05f, 0.12f), fyaw);
            DeckBuilder.Kill(field.GetComponent<BoxCollider>());
            for (int row = 1; row < 4; row++) // crop rows
            {
                var strip = DeckBuilder.Box(t, "pl_row", new Vector3(fx, PY + 0.1f, fz), new Vector3(fw * 0.96f, 0.14f, 0.5f), DeckBuilder.Mat(tone * 0.8f, 0.05f, 0.1f), fyaw);
                DeckBuilder.Kill(strip.GetComponent<BoxCollider>());
                strip.transform.position += strip.transform.forward * (row - 2) * fd * 0.25f;
            }
        }

        // the mountain ring on the horizon (outside the battlefield)
        var rockM = DeckBuilder.Mat(new Color(0.34f, 0.3f, 0.3f), 0.1f, 0.2f);
        var snowM = DeckBuilder.Mat(new Color(0.82f, 0.85f, 0.9f), 0.05f, 0.3f);
        for (int i = 0; i < 15; i++)
        {
            float ang = (i / 15f + rng.Next() * 0.04f) * Mathf.PI * 2;
            float r = 330f + rng.Next() * 120f;
            float mx = lz.x + Mathf.Cos(ang) * r, mz2 = lz.z + Mathf.Sin(ang) * r;
            float mh = 60f + rng.Next() * 90f, mr = 45f + rng.Next() * 55f;
            ConeObj(t, new Vector3(mx, PY, mz2), mr, mh, rockM);
            ConeObj(t, new Vector3(mx, PY + mh * 0.62f, mz2), mr * 0.34f, mh * 0.4f, snowM); // snowcap
            if (rng.Chance(0.6f)) ConeObj(t, new Vector3(mx + mr * 0.7f, PY, mz2 + rng.Next() * 20 - 10), mr * 0.55f, mh * 0.5f, rockM);
        }

        // alien groves: pale trunks, luminous stacked canopies
        var trunkM = DeckBuilder.Mat(new Color(0.75f, 0.72f, 0.66f), 0.1f, 0.25f);
        Material[] canopyM = {
            DeckBuilder.Glow(new Color(0.25f, 0.75f, 0.62f), 0.55f),
            DeckBuilder.Glow(new Color(0.5f, 0.4f, 0.75f), 0.5f),
            DeckBuilder.Mat(new Color(0.3f, 0.55f, 0.4f), 0.1f, 0.2f),
        };
        for (int grove = 0; grove < 9; grove++)
        {
            float ang = rng.Next() * Mathf.PI * 2, r = 120f + rng.Next() * 170f;
            float gx = lz.x + Mathf.Cos(ang) * r, gz = lz.z + Mathf.Sin(ang) * r;
            int n = rng.Int(4, 9);
            for (int i = 0; i < n; i++)
            {
                float tx = gx + rng.Next() * 26 - 13, tz = gz + rng.Next() * 26 - 13;
                float th = 4.5f + rng.Next() * 5f;
                var trunk = DeckBuilder.Box(t, "pl_trunk", new Vector3(tx, PY + th / 2, tz), new Vector3(0.45f, th, 0.45f), trunkM);
                var cm = canopyM[rng.Int(0, canopyM.Length - 1)];
                for (int c = 0; c < 2; c++)
                {
                    var can = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    DeckBuilder.Kill(can.GetComponent<SphereCollider>());
                    can.name = "pl_canopy";
                    can.transform.SetParent(t, false);
                    can.transform.position = new Vector3(tx + rng.Next() * 1.2f - 0.6f, PY + th + c * 1.6f, tz + rng.Next() * 1.2f - 0.6f);
                    can.transform.localScale = Vector3.one * (2.6f + rng.Next() * 2f - c * 0.9f);
                    can.GetComponent<Renderer>().sharedMaterial = cm;
                }
            }
        }
        // glowing flora bulbs scattered in the grass
        var bulbM = DeckBuilder.Glow(new Color(0.45f, 0.95f, 0.75f), 1.6f);
        for (int i = 0; i < 40; i++)
        {
            float ang = rng.Next() * Mathf.PI * 2, r = 30f + rng.Next() * 260f;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DeckBuilder.Kill(bulb.GetComponent<SphereCollider>());
            bulb.name = "pl_flora";
            bulb.transform.SetParent(t, false);
            bulb.transform.position = new Vector3(lz.x + Mathf.Cos(ang) * r, PY + 0.35f, lz.z + Mathf.Sin(ang) * r);
            bulb.transform.localScale = Vector3.one * (0.3f + rng.Next() * 0.5f);
            bulb.GetComponent<Renderer>().sharedMaterial = bulbM;
        }
    }

    // sci-fi district architecture — six silhouettes, all primitives
    public static void BuildBuilding(Transform t, DeckGen.Building b)
    {
        float PY = DeckGen.PLANET_Y;
        var rng = new Rng(Game.SEED + ":bld:" + (int)b.x + ":" + (int)b.z);
        var hullM = DeckBuilder.Mat(new Color(0.30f, 0.33f, 0.39f), 0.55f, 0.6f);
        var darkM = DeckBuilder.Mat(new Color(0.20f, 0.22f, 0.27f), 0.5f, 0.55f);
        Color[] neons = { new Color(0.2f, 0.9f, 0.85f), new Color(0.95f, 0.35f, 0.75f), new Color(1f, 0.72f, 0.25f), new Color(0.55f, 0.6f, 1f) };
        var neon = DeckBuilder.Glow(neons[rng.Int(0, neons.Length - 1)], 1.9f);

        GameObject B(Vector3 pos, Vector3 size, Material m, float yaw = 0)
        { return DeckBuilder.Box(t, "bldpart", pos, size, m, yaw); }
        void NoCol(GameObject g) { DeckBuilder.Kill(g.GetComponent<BoxCollider>()); }

        var basePos = new Vector3(b.x, PY, b.z);
        switch (b.kind % 6)
        {
            case 0: // tapered stack with neon bands, each tier twisted
            {
                int tiers = 3 + rng.Int(0, 2);
                float y = 0, tw = b.w, td = b.d;
                for (int i = 0; i < tiers; i++)
                {
                    float th = b.h / tiers;
                    B(basePos + new Vector3(0, y + th / 2, 0), new Vector3(tw, th, td), i % 2 == 0 ? hullM : darkM, b.yaw + i * 11f);
                    NoCol(B(basePos + new Vector3(0, y + th, 0), new Vector3(tw * 0.92f, 0.22f, td * 0.92f), neon, b.yaw + i * 11f));
                    y += th; tw *= 0.78f; td *= 0.78f;
                }
                break;
            }
            case 1: // spire + antenna + beacon
                B(basePos + new Vector3(0, b.h * 0.5f, 0), new Vector3(b.w * 0.55f, b.h, b.d * 0.55f), hullM, b.yaw + 45f);
                B(basePos + new Vector3(0, b.h * 0.25f, 0), new Vector3(b.w, b.h * 0.5f, b.d), darkM, b.yaw);
                NoCol(B(basePos + new Vector3(0, b.h + 2.6f, 0), new Vector3(0.35f, 5.2f, 0.35f), darkM));
                var tip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                DeckBuilder.Kill(tip.GetComponent<SphereCollider>());
                tip.transform.SetParent(t, false);
                tip.transform.position = basePos + new Vector3(0, b.h + 5.4f, 0);
                tip.transform.localScale = Vector3.one * 0.9f;
                tip.GetComponent<Renderer>().sharedMaterial = neon;
                break;
            case 2: // dome hub with a glow ring
            {
                B(basePos + new Vector3(0, b.h * 0.18f, 0), new Vector3(b.w, b.h * 0.36f, b.d), hullM, b.yaw);
                var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                DeckBuilder.Kill(dome.GetComponent<SphereCollider>());
                dome.transform.SetParent(t, false);
                dome.transform.position = basePos + new Vector3(0, b.h * 0.3f, 0);
                dome.transform.localScale = new Vector3(b.w * 0.95f, b.h * 0.7f, b.d * 0.95f);
                dome.GetComponent<Renderer>().sharedMaterial = darkM;
                NoCol(B(basePos + new Vector3(0, b.h * 0.36f, 0), new Vector3(b.w * 1.04f, 0.25f, b.d * 1.04f), neon, b.yaw));
                break;
            }
            case 3: // megablock on pillars, underglow
                B(basePos + new Vector3(0, b.h * 0.65f, 0), new Vector3(b.w, b.h * 0.7f, b.d), hullM, b.yaw);
                for (int px = -1; px <= 1; px += 2)
                    for (int pz = -1; pz <= 1; pz += 2)
                        B(basePos + new Vector3(px * b.w * 0.32f, b.h * 0.15f, pz * b.d * 0.32f), new Vector3(1.3f, b.h * 0.3f, 1.3f), darkM, b.yaw);
                NoCol(B(basePos + new Vector3(0, b.h * 0.3f, 0), new Vector3(b.w * 0.9f, 0.2f, b.d * 0.9f), neon, b.yaw));
                break;
            case 4: // twin slabs + skybridge
                B(basePos + new Vector3(-b.w * 0.3f, b.h / 2, 0), new Vector3(b.w * 0.34f, b.h, b.d * 0.8f), hullM, b.yaw);
                B(basePos + new Vector3(b.w * 0.3f, b.h * 0.4f, 0), new Vector3(b.w * 0.34f, b.h * 0.8f, b.d * 0.8f), darkM, b.yaw);
                B(basePos + new Vector3(0, b.h * 0.62f, 0), new Vector3(b.w * 0.5f, 1.4f, 2.6f), darkM, b.yaw);
                NoCol(B(basePos + new Vector3(0, b.h * 0.62f, 0), new Vector3(b.w * 0.52f, 0.16f, 2.8f), neon, b.yaw));
                break;
            default: // banded cylinder tower
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                if (!cyl.TryGetComponent<CapsuleCollider>(out _)) cyl.AddComponent<CapsuleCollider>();
                cyl.transform.SetParent(t, false);
                cyl.transform.position = basePos + new Vector3(0, b.h / 2, 0);
                cyl.transform.localScale = new Vector3(b.w * 0.8f, b.h / 2, b.w * 0.8f);
                cyl.GetComponent<Renderer>().sharedMaterial = hullM;
                for (int i = 1; i <= 3; i++)
                {
                    var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    DeckBuilder.Kill(band.GetComponent<CapsuleCollider>());
                    band.transform.SetParent(t, false);
                    band.transform.position = basePos + new Vector3(0, b.h * i / 3.4f, 0);
                    band.transform.localScale = new Vector3(b.w * 0.84f, 0.12f, b.w * 0.84f);
                    band.GetComponent<Renderer>().sharedMaterial = neon;
                }
                break;
            }
        }
    }
}
