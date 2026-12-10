using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 자동 테스트 실행: Unity.exe -batchmode -projectPath ... -executeMethod FoldARSelfTestRunner.Run -testOut 결과파일
// 빈 씬으로 플레이 모드에 들어가 FoldARSelfTest를 붙이면, 테스트가 끝나고 결과 파일을 쓰고 에디터를 닫음
[InitializeOnLoad]
public static class FoldARSelfTestRunner
{
    const string Key = "FoldARSelfTestOut";

    static FoldARSelfTestRunner()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            if (EditorPrefs.HasKey(Key))
            {
                FoldARSelfTest.resultPath = EditorPrefs.GetString(Key);
                EditorPrefs.DeleteKey(Key);
                new GameObject("SelfTest").AddComponent<FoldARSelfTest>();
            }
            else if (EditorPrefs.HasKey(ShotKey))
            {
                FoldARScreenshots.outDir = EditorPrefs.GetString(ShotKey);
                EditorPrefs.DeleteKey(ShotKey);
                new GameObject("Screenshots").AddComponent<FoldARScreenshots>();
            }
        };
    }

    const string ShotKey = "FoldARScreenshotOut";

    // 화면 캡처: -executeMethod FoldARSelfTestRunner.RunScreens -testOut 폴더 (-nographics 없이 실행해야 그려짐)
    public static void RunScreens()
    {
        string output = "Screens";
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-testOut") output = args[i + 1];
        EditorPrefs.SetString(ShotKey, System.IO.Path.GetFullPath(output));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    [MenuItem("FoldAR/Run Self Test")]
    public static void Run()
    {
        string output = "FoldARSelfTest.txt";
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-testOut") output = args[i + 1];
        EditorPrefs.SetString(Key, System.IO.Path.GetFullPath(output));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }
}
