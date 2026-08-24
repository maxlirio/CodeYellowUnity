using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Headless still of the generated world (no playmode) — the fast visual
// check between full WebGL-probe rounds. Run WITHOUT -nographics:
//   Unity -batchmode -projectPath . -executeMethod Snapshot.Shot -quit -logFile -
public static class Snapshot
{
    public static void Shot()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Bootstrap.BuildWorld();

        var cam = new GameObject("snapcam").AddComponent<Camera>();
        cam.transform.position = new Vector3(6f, 9f, -13f);
        cam.transform.LookAt(new Vector3(0, 0.5f, 0));

        var eye = new GameObject("eyecam").AddComponent<Camera>();
        eye.transform.position = new Vector3(0, 1.65f, -5f);
        eye.transform.LookAt(new Vector3(0, 1.2f, 8f)); // facing the RED north pillar

        Save(cam, "snapshot_wide.png");
        Save(eye, "snapshot_eye.png");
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
