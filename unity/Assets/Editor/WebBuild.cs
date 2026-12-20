#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Command-line WebGL build used by the GitHub workflow. The game builds its world from code,
// so the build only needs one empty scene.
public static class WebBuild
{
    public static void Build()
    {
        FreeAssets.Fetch(true);
        var scene =EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // GitHub Pages can't send the right headers
        PlayerSettings.WebGL.decompressionFallback = false;
        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/Main.unity" }, locationPathName = "build/web", target = BuildTarget.WebGL, options = BuildOptions.None });
        if (rep.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
#endif
