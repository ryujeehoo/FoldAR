#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// PC에서 앱 화면을 갤럭시 S24 울트라 해상도(1080x2340)로 찍어 보는 도구 (에디터 전용, 앱에는 안 들어감)
// 실행: Unity.exe -batchmode -projectPath ... -executeMethod FoldARSelfTestRunner.RunScreens -testOut 폴더
// AR 카메라 화면 대신 책상 색 배경 + 위에서 내려다보는 카메라로 찍음
public class FoldARScreenshots : MonoBehaviour
{
    public static string outDir;
    const int W = 1080, H = 2340;

    Camera cam;
    RenderTexture rt;
    QuizUI ui;
    Transform board;
    Material face, shadow;

    IEnumerator Start()
    {
        Debug.Log("FoldAR shots start");
        System.IO.Directory.CreateDirectory(outDir);
        face = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Face.mat");
        shadow = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Shadow.mat");

        GameObject light = new GameObject("Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 폰을 들고 책상을 비스듬히 내려다보는 위치
        cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.62f, 0.52f, 0.42f);   // 나무 책상 느낌
        cam.nearClipPlane = 0.02f;
        cam.fieldOfView = 62f;
        cam.transform.position = new Vector3(0.12f, 0.5f, -0.5f);
        cam.transform.LookAt(new Vector3(0f, 0f, 0.02f));
        rt = new RenderTexture(W, H, 24);
        cam.targetTexture = rt;

        board = new GameObject("Board").transform;

        GameObject sys = new GameObject("UI");
        sys.SetActive(false);
        ui = sys.AddComponent<QuizUI>();
        sys.SetActive(true);   // Awake에서 UI를 만듦
        Canvas canvas = sys.GetComponentInChildren<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 0.1f;
        yield return null;

        // 1. 인트로
        yield return Shot("1_intro");

        // 2. 책상 찾기
        HideIntro();
        ui.ShowScanGuide(true, 0.45f);
        yield return Shot("2_scan");
        ui.ShowScanGuide(false);

        // 3. 전개도 퀴즈
        NetFolder net = board.gameObject.AddComponent<NetFolder>();
        net.faceMaterial = face;
        net.shadowMaterial = shadow;
        net.Build(NetLibrary.ShapeQuestions()[2]);
        ui.ShowReplaceButton(true);
        ui.SetStatus("Lv.2 동글 탐험가", "★★☆☆☆", "1,240점");
        ui.SetQuestion("접으면 어떤 입체가 될까요?");
        ui.SetTimer(0.62f, 9.3f);
        ui.ShowOptions(new[] { "정육면체", "삼각기둥", "사각뿔", "오각뿔" });
        yield return Shot("3_quiz");

        // 4. 정답 화면
        ui.HidePanels();
        ui.HideTimer();
        net.SetFolded();
        ui.SetResult("정답!", new Color(0.3f, 0.7f, 0.5f));
        ui.SetDetail("+300점 (빠르게 맞힘 x1.5)");
        ui.ShowFeedback(true);
        ui.ShowAfterAnswer("다음 문제", true);
        yield return new WaitForSeconds(0.6f);
        yield return Shot("4_correct");
        net.ClearNet();
        ui.HidePanels();
        ui.HideFeedback();
        ui.SetResult("", Color.white);

        // 5. 큐브 배우기 (화살표 따라 하기)
        CubePuzzle cube = board.gameObject.AddComponent<CubePuzzle>();
        cube.baseMaterial = face;
        cube.shadowMaterial = shadow;
        cube.Build();
        yield return cube.Turn(0, 1, -1, 0.01f, false);
        cube.ShowArrow(0, 1, 1);
        ui.SetStatus("배우기 5/10", "★★★☆☆", "0/4번");
        ui.SetQuestion("5단계: 오른손 주문");
        ui.SetDetail("화살표 쪽으로 돌려 봐요");
        ui.ShowLessonPanel(false);
        yield return Shot("5_lesson");
        cube.HideArrow();
        cube.SetVisible(false);
        ui.HideLessonPanel();

        // 6. 칠교 (몇 개 맞춘 상태)
        TangramPuzzle tan = board.gameObject.AddComponent<TangramPuzzle>();
        tan.baseMaterial = face;
        tan.shadowMaterial = shadow;
        tan.Build();
        tan.StartLevel(3);
        for (int i = 0; i < 3; i++) PlaceSlot(tan, i);
        ui.SetStatus("칠교 4단계", "★★★★☆", $"{tan.PlacedCount}/{tan.UsedCount}조각");
        ui.SetQuestion("4단계: 큰 네모 만들기");
        ui.SetDetail("거의 다 왔어요! 톡 눌러서 돌려 봐요");
        ui.ShowTangramPanel(false, false);
        yield return Shot("6_tangram");
        canvas.enabled = false;   // 발표 자료용: UI 없이 칠교만
        yield return Shot("6b_tangram_clean");
        canvas.enabled = true;

        // 7. 칠교 완성
        for (int i = 3; i < tan.Current.slots.Length; i++) PlaceSlot(tan, i);
        ui.SetQuestion("다 맞췄어요!");
        ui.SetDetail("큰 네모 완성");
        ui.ShowFeedback(true);
        ui.ShowTangramPanel(true, false);
        yield return tan.RiseUp();
        yield return Shot("7_tangram_done");
        canvas.enabled = false;
        yield return Shot("7b_tangram_clean");
        canvas.enabled = true;

        UnityEditor.EditorApplication.Exit(0);
    }

    void PlaceSlot(TangramPuzzle tan, int si)
    {
        TangramPuzzle.Slot s = tan.Current.slots[si];
        foreach (TangramPuzzle.Piece p in tan.Pieces)
        {
            if (!p.used || p.placed || p.kind != s.kind) continue;
            p.rot = s.rot;
            p.transform.localRotation = Quaternion.Euler(0f, -45f * p.rot, 0f);
            p.transform.localPosition = tan.SlotPosition(si);
            tan.TrySnap(p);
            return;
        }
    }

    void HideIntro()
    {
        var f = typeof(QuizUI).GetField("introPanel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ((GameObject)f.GetValue(ui)).SetActive(false);
    }

    IEnumerator Shot(string name)
    {
        // 배치 모드에서는 WaitForEndOfFrame이 오지 않으므로 몇 프레임만 기다렸다가 직접 그림
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        cam.Render();
        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        Debug.Log("FoldAR shot " + name);
    }

    void Update()
    {
        // 혹시 멈추면 2분 뒤 스스로 종료
        if (Time.time > 120f) UnityEditor.EditorApplication.Exit(2);
    }
}
#endif
