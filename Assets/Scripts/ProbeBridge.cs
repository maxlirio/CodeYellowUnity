using System.Runtime.InteropServices;

// WebGL-only bridge that mirrors game state onto window.__probe so the
// Playwright harness can verify the real build, same as the three.js game.
public static class ProbeBridge
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void JSProbe(string json);
    public static void Push(string json) { JSProbe(json); }
#else
    public static void Push(string json) { }
#endif
}
