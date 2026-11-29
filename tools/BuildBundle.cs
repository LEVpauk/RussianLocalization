// Положить в Assets/Editor проекта Unity 2018.4.34f1 (TextMeshPro 1.4.x).
// Шрифт NotoSans-Russian SDF должен иметь метку AssetBundle: russianlocalization.
using System.IO;
using UnityEditor;

public static class BuildBundle
{
    [MenuItem("Tools/Build Russian Bundle")]
    public static void Build()
    {
        string dir = "AssetBundles";
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        BuildPipeline.BuildAssetBundles(dir, BuildAssetBundleOptions.None, BuildTarget.StandaloneWindows64);
        AssetDatabase.Refresh();
    }
}
