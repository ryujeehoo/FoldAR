using System.IO;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

// 메뉴 FoldAR > Build Scene 으로 퀴즈 씬을 자동 생성
public static class FoldARBuilder
{
    const string ScenePath = "Assets/Scenes/FoldQuiz.unity";

    [MenuItem("FoldAR/Build Scene")]
    public static void BuildScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Prefabs");

        Material faceMat = CreateLitMaterial("Assets/Materials/M_Face.mat", Color.white);
        faceMat.EnableKeyword("_EMISSION");   // 면이 자기 색으로 살짝 빛나는 기능을 빌드에 포함
        faceMat.SetColor("_EmissionColor", Color.black);
        Material planeMat = CreateTransparentMaterial("Assets/Materials/M_Plane.mat", new Color(1f, 1f, 1f, 0.18f));
        Material indicatorMat = CreateTransparentMaterial("Assets/Materials/M_Indicator.mat", new Color(1f, 0.62f, 0.7f, 0.75f));
        Material shadowMat = CreateTransparentMaterial("Assets/Materials/M_Shadow.mat", new Color(1f, 1f, 1f, 0.45f));
        GameObject planePrefab = CreatePlanePrefab(planeMat);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 조명
        GameObject light = new GameObject("Directional Light");
        Light l = light.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // AR Session
        GameObject session = new GameObject("AR Session");
        session.AddComponent<ARSession>();
        session.AddComponent<ARInputManager>();

        // XR Origin + 카메라
        GameObject origin = new GameObject("XR Origin");
        XROrigin xrOrigin = origin.AddComponent<XROrigin>();
        GameObject offset = new GameObject("Camera Offset");
        offset.transform.SetParent(origin.transform, false);

        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        camObj.transform.SetParent(offset.transform, false);
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 30f;
        camObj.AddComponent<AudioListener>();
        ARCameraManager cameraManager = camObj.AddComponent<ARCameraManager>();
        light.AddComponent<ARLightMatch>().cameraManager = cameraManager;   // 방 밝기에 맞춰 조명 조절
        camObj.AddComponent<ARCameraBackground>();
        TrackedPoseDriver driver = camObj.AddComponent<TrackedPoseDriver>();
        InputAction position = new InputAction("Position", InputActionType.Value, "<HandheldARInputDevice>/devicePosition", expectedControlType: "Vector3");
        position.AddBinding("<XRHMD>/centerEyePosition");
        InputAction rotation = new InputAction("Rotation", InputActionType.Value, "<HandheldARInputDevice>/deviceRotation", expectedControlType: "Quaternion");
        rotation.AddBinding("<XRHMD>/centerEyeRotation");
        driver.positionInput = new InputActionProperty(position);
        driver.rotationInput = new InputActionProperty(rotation);

        xrOrigin.Camera = cam;
        xrOrigin.CameraFloorOffsetObject = offset;

        ARPlaneManager planeManager = origin.AddComponent<ARPlaneManager>();
        planeManager.planePrefab = planePrefab;
        planeManager.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
        origin.AddComponent<ARRaycastManager>();

        // 이벤트 시스템 (UI 버튼 입력)
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // 인디케이터
        GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        indicator.name = "Indicator";
        Object.DestroyImmediate(indicator.GetComponent<Collider>());
        indicator.transform.localScale = new Vector3(0.12f, 0.001f, 0.12f);
        indicator.GetComponent<MeshRenderer>().sharedMaterial = indicatorMat;

        // 전개도판
        GameObject board = new GameObject("NetBoard");
        NetFolder folder = board.AddComponent<NetFolder>();
        folder.faceMaterial = faceMat;
        folder.shadowMaterial = shadowMat;
        folder.faceSize = 0.11f;   // 정육면체 한 변 11cm (13cm는 폰 화면 밖으로 넘쳐서 줄임)
        board.AddComponent<ShapeTouchController>();
        CubePuzzle cube = board.AddComponent<CubePuzzle>();
        cube.baseMaterial = faceMat;
        cube.shadowMaterial = shadowMat;
        board.AddComponent<CubeTouchController>().puzzle = cube;
        TangramPuzzle tangram = board.AddComponent<TangramPuzzle>();
        tangram.baseMaterial = faceMat;
        tangram.shadowMaterial = shadowMat;
        board.AddComponent<TangramTouchController>().puzzle = tangram;

        // 퀴즈 시스템
        GameObject system = new GameObject("QuizSystem");
        QuizUI ui = system.AddComponent<QuizUI>();
        QuizManager quiz = system.AddComponent<QuizManager>();
        quiz.netFolder = folder;
        quiz.ui = ui;
        NetPlacer placer = system.AddComponent<NetPlacer>();
        placer.indicator = indicator;
        placer.board = board;
        placer.quizManager = quiz;
        placer.ui = ui;
        CubeGame cubeGame = system.AddComponent<CubeGame>();
        cubeGame.puzzle = cube;
        cubeGame.netFolder = folder;
        cubeGame.ui = ui;
        placer.cubeGame = cubeGame;
        TangramGame tangramGame = system.AddComponent<TangramGame>();
        tangramGame.puzzle = tangram;
        tangramGame.ui = ui;
        placer.tangramGame = tangramGame;
        CubeLesson lesson = system.AddComponent<CubeLesson>();
        lesson.puzzle = cube;
        lesson.ui = ui;
        placer.cubeLesson = lesson;

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("FoldAR: scene built at " + ScenePath);
    }

    [MenuItem("FoldAR/Build Android APK")]
    public static void BuildAndroid()
    {
        // 스크립트 기본값이 바뀌어도 반영되도록 매번 씬을 새로 만듦
        BuildScene();
        PlayerSettings.productName = "입체파 키드";
        // 앱 아이콘: 웃는 큐브 (그림/4_아이콘.png를 1024로 줄여 넣음)
        TextureImporter iconImporter = AssetImporter.GetAtPath("Assets/Icons/AppIcon.png") as TextureImporter;
        if (iconImporter != null && iconImporter.textureCompression != TextureImporterCompression.Uncompressed)
        {
            iconImporter.textureCompression = TextureImporterCompression.Uncompressed;   // 아이콘은 압축하면 선이 뭉개짐
            iconImporter.SaveAndReimport();
        }
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/AppIcon.png");
        if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        Directory.CreateDirectory("Builds");
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = "Builds/FoldAR.apk",
            target = BuildTarget.Android,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("FoldAR: build result " + report.summary.result + " size " + report.summary.totalSize);
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    static Material CreateLitMaterial(string path, Color color)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.2f);
        mat.SetFloat("_Cull", (float)CullMode.Off);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Material CreateTransparentMaterial(string path, Color color)
    {
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        mat.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static GameObject CreatePlanePrefab(Material mat)
    {
        GameObject plane = new GameObject("ARPlane");
        plane.AddComponent<ARPlane>();
        plane.AddComponent<MeshFilter>();
        plane.AddComponent<MeshRenderer>().sharedMaterial = mat;
        plane.AddComponent<ARPlaneMeshVisualizer>();
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(plane, "Assets/Prefabs/ARPlane.prefab");
        Object.DestroyImmediate(plane);
        return prefab;
    }
}
