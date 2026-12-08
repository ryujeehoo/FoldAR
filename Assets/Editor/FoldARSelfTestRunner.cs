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
            if (state != PlayModeStateChange.EnteredPlayMode || !EditorPrefs.HasKey(Key)) return;
            FoldARSelfTest.resultPath = EditorPrefs.GetString(Key);
            EditorPrefs.DeleteKey(Key);
            new GameObject("SelfTest").AddComponent<FoldARSelfTest>();
        };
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
