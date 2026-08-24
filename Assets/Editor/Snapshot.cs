using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Headless stills of a generated deck (no playmode) — the fast visual check
// between full WebGL-probe rounds. Run WITHOUT -nographics:
//   Unity -batchmode -projectPath . -executeMethod Snapshot.Shot -quit -logFile -
public static class Snapshot
{
    public static void Shot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var d = DeckGen.Generate(Game.SEED, 1);
        var root = DeckBuilder.Build(d);
        root.SetActive(true);
        RenderSettings.fog = false; // stills read better without depth haze
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = d.theme.hemi * 0.5f;
        RenderSettings.ambientEquatorColor = d.theme.amb * 0.4f;
        RenderSettings.ambientGroundColor = d.theme.fog * 2f;

        float cx = d.w * DeckGen.CELL / 2, cz = d.h * DeckGen.CELL / 2;
        var wide = new GameObject("snapwide").AddComponent<Camera>();
        wide.transform.position = new Vector3(cx, 150f, cz - 20f);
        wide.transform.LookAt(new Vector3(cx, 0, cz));
        wide.farClipPlane = 400f;

        var eye = new GameObject("snapeye").AddComponent<Camera>();
        eye.transform.position = new Vector3(d.spawn.x, 1.65f, d.spawn.y);
        eye.transform.rotation = Quaternion.Euler(0, d.spawnYawDeg, 0);
        eye.farClipPlane = 400f;

        // third shot: standing at the lift lobby call point, facing the cab
        var lobby = root.GetComponent<DeckRoot>().lobby;
        var lift = new GameObject("snaplift").AddComponent<Camera>();
        lift.transform.position = lobby.CallPoint + new Vector3(0, 1.65f, 0);
        lift.transform.rotation = Quaternion.Euler(0, lobby.outYawDeg + 180f, 0);
        lift.farClipPlane = 400f;

        Save(wide, "snapshot_wide.png");
        Save(eye, "snapshot_eye.png");
        Save(lift, "snapshot_lift.png");
        Debug.Log("SNAPSHOT OK");
    }

    static void Save(Camera cam, string file)
    {
        const int W = 1280, H = 720;
        var rt = new RenderTexture(W, H, 24);
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req))
            RenderPipeline.SubmitRenderRequest(cam, req);
        else { cam.targetTexture = rt; cam.Render(); }

        RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(rt);
        Debug.Log("wrote " + file);
    }
}
