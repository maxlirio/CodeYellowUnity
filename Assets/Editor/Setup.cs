using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// One-shot project setup, CLI-run:
//   Unity -batchmode -projectPath . -executeMethod Setup.All -quit -logFile -
public static class Setup
{
    [MenuItem("CodeYellow/Setup All")]
    public static void All()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

        if (!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/BaseLit.mat"))
        {
            var baseLit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(baseLit, "Assets/Resources/BaseLit.mat");
        }

        var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/URP_Renderer.asset");
        if (!rd)
        {
            rd = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rd, "Assets/Settings/URP_Renderer.asset");
        }
        var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP.asset");
        if (!rp)
        {
            rp = UniversalRenderPipelineAsset.Create(rd);
            AssetDatabase.CreateAsset(rp, "Assets/Settings/URP.asset");
        }
        GraphicsSettings.defaultRenderPipeline = rp;
        QualitySettings.renderPipeline = rp;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("bootstrap").AddComponent<Bootstrap>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };

        PlayerSettings.companyName = "maxlirio";
        PlayerSettings.productName = "CodeYellow";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true; // GitHub Pages sends no Content-Encoding

        AssetDatabase.SaveAssets();
        Debug.Log("SETUP OK");
    }
}
