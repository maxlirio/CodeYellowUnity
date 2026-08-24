using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// CLI builds:
//   Unity -batchmode -projectPath . -executeMethod Builder.Web -quit -logFile -
//   Unity -batchmode -projectPath . -executeMethod Builder.Mac -quit -logFile -
public static class Builder
{
    public static void Mac() { Build(BuildTarget.StandaloneOSX, "Builds/mac/CodeYellow.app"); }
    public static void Web() { Build(BuildTarget.WebGL, "Builds/web"); }

    static void Build(BuildTarget target, string path)
    {
        var report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/Main.unity" }, path, target, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("BUILD FAILED: " + target + " (" + report.summary.totalErrors + " errors)");
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("BUILD OK " + target + " -> " + path + " (" + (report.summary.totalSize / 1048576) + " MB)");
    }
}
