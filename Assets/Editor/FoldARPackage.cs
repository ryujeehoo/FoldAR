using UnityEditor;

// 제출용 UnityPackage 만들기 (Assets 폴더 전체: 스크립트, 씬, 소리, 폰트, 머티리얼, AR 설정)
// 실행: Unity.exe -batchmode -nographics -projectPath ... -executeMethod FoldARPackage.Export -packageOut 파일.unitypackage
public static class FoldARPackage
{
    [MenuItem("FoldAR/Export UnityPackage")]
    public static void Export()
    {
        string output = "FoldAR.unitypackage";
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-packageOut") output = args[i + 1];
        AssetDatabase.ExportPackage("Assets", output, ExportPackageOptions.Recurse);
        UnityEngine.Debug.Log("FoldAR: package " + output);
        if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(0);
    }
}
