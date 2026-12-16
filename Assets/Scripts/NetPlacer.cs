using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// 수업 때 만든 ObjectManager를 응용: 바닥을 인식해 인디케이터를 띄우고, 터치하면 전개도판을 놓음
// 흐름: 인트로 -> 책상 찾기 안내 -> 터치해서 시작 큐브 놓기 -> 큐브를 누르면 게임 시작
public class NetPlacer : MonoBehaviour
{
    public GameObject indicator;
    public GameObject board;          // NetFolder가 붙은 전개도판
    public QuizManager quizManager;
    public CubeGame cubeGame;         // 3x3 큐브 놀이
    public TangramGame tangramGame;   // 칠교 놀이
    public CubeLesson cubeLesson;     // 큐브 배우기
    public QuizUI ui;
    public float scanHintTime = 8f;   // 찾는 중 막대가 거의 다 차는 데 걸리는 시간

    ARRaycastManager arManager;
    ARPlaneManager planeManager;
    ShapeTouchController boardTouch;
    CubeTouchController cubeTouch;
    TangramTouchController tangramTouch;
    bool cubeMode;
    bool tangramMode;
    bool lessonMode;
    NetFolder netFolder;
    readonly List<ARRaycastHit> hitInfos = new List<ARRaycastHit>();
    bool isPlacing;
    float scanTime;

    void Start()
    {
        arManager = FindAnyObjectByType<ARRaycastManager>();
        planeManager = FindAnyObjectByType<ARPlaneManager>();
        boardTouch = board.GetComponent<ShapeTouchController>();
        cubeTouch = board.GetComponent<CubeTouchController>();
        if (cubeTouch != null) cubeTouch.enabled = false;
        tangramTouch = board.GetComponent<TangramTouchController>();
        if (tangramTouch != null) tangramTouch.enabled = false;
        netFolder = board.GetComponent<NetFolder>();
        indicator.SetActive(false);
        board.SetActive(false);
        ui.onReplace = StartPlacing;
        ui.onStart = StartScanning;   // 인트로의 "시작하기" 버튼
        ui.onCubeStart = () =>        // 인트로의 "3x3 큐브 놀이" 버튼
        {
            cubeMode = true;
            StartScanning();
        };
        ui.onLessonStart = () =>      // 인트로의 "큐브 배우기" 버튼 (큐브 조작은 큐브 놀이와 같음)
        {
            cubeMode = true;
            lessonMode = true;
            StartScanning();
        };
        ui.onTangramStart = () =>     // 인트로의 "칠교 놀이" 버튼
        {
            tangramMode = true;
            StartScanning();
        };
    }

    void Update()
    {
        if (!isPlacing)
        {
            // 책상 위 시작 큐브를 누르면 게임 시작
            if (quizManager.WaitingStart && TouchBegan(out Vector2 tap) && !QuizUI.IsOverUI(tap) && netFolder.HitTest(tap, Camera.main))
            {
                quizManager.BeginGame();
                ui.ShowReplaceButton(false);   // 게임을 시작하면 다시 놓기는 숨김 (잘못 눌러 판이 옮겨지지 않게)
            }
            return;
        }

        DetectGround();

        // 인디케이터가 보이는 상태에서 화면을 터치하면 배치
        if (indicator.activeInHierarchy && TouchBegan(out Vector2 pos) && !QuizUI.IsOverUI(pos))
        {
            Place();
        }
    }

    void StartScanning()
    {
        isPlacing = true;
        SetPlanesVisible(true);
        scanTime = 0f;
        ui.ShowScanGuide(true);
    }

    public void StartPlacing()
    {
        isPlacing = true;
        SetPlanesVisible(true);
        if (boardTouch != null) boardTouch.enabled = false;
        if (cubeTouch != null) cubeTouch.enabled = false;
        if (tangramTouch != null) tangramTouch.enabled = false;
        ui.ShowReplaceButton(false);
        ui.SetGuide("놓을 곳을 터치하세요", Icons.Kind.Star);
    }

    void Place()
    {
        Sfx.Play("pop");
        board.SetActive(true);
        board.transform.position = indicator.transform.position;

        // 전개도판이 카메라를 바라보도록 y축으로만 회전
        Vector3 toCamera = Camera.main.transform.position - board.transform.position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude > 0.0001f) board.transform.rotation = Quaternion.LookRotation(-toCamera);

        isPlacing = false;
        indicator.SetActive(false);
        ui.SetGuide("");
        ui.ShowScanGuide(false);
        SetPlanesVisible(false);   // 놓은 뒤에는 책상 인식 판(하얀 면)을 숨겨 화면을 깨끗하게
        // 다시 놓기는 전개도 퀴즈의 시작 큐브를 누르기 전까지만 보여 줌. 큐브, 칠교는 바로 시작하므로 숨김
        ui.ShowReplaceButton(!cubeMode && !tangramMode);
        if (cubeMode)
        {
            // 큐브 놀이: 줄 돌리기 조작을 켜고, 전개도판 회전 조작은 끔
            if (boardTouch != null) boardTouch.enabled = false;
            if (cubeTouch != null) cubeTouch.enabled = true;
            if (lessonMode) cubeLesson.OnPlaced();
            else cubeGame.OnPlaced();
        }
        else if (tangramMode)
        {
            // 칠교 놀이: 조각 끌기 조작만 켬 (한 손가락 끌기가 판 회전과 겹치지 않게)
            if (boardTouch != null) boardTouch.enabled = false;
            if (tangramTouch != null) tangramTouch.enabled = true;
            tangramGame.OnPlaced();
        }
        else
        {
            if (boardTouch != null) boardTouch.enabled = true;
            quizManager.OnPlaced();
        }
    }

    // 평면 찾기와 하얀 평면 표시를 함께 켜고 끔
    void SetPlanesVisible(bool visible)
    {
        if (planeManager == null) return;
        planeManager.enabled = visible;
        foreach (ARPlane plane in planeManager.trackables) plane.gameObject.SetActive(visible);
    }

    void DetectGround()
    {
        // 스크린 중앙에서 레이를 쏴서 평면을 찾음
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        if (arManager != null && arManager.Raycast(screenCenter, hitInfos, TrackableType.PlaneWithinPolygon))
        {
            indicator.SetActive(true);
            indicator.transform.position = hitInfos[0].pose.position;
            indicator.transform.rotation = hitInfos[0].pose.rotation;
            ui.ShowScanGuide(false);
            if (board.activeSelf) ui.SetGuide("놓을 곳을 터치하세요", Icons.Kind.Star);
            else ui.SetGuide(tangramMode ? "책상을 찾았어요! 터치해서 칠교판을 놓아요" : "책상을 찾았어요! 터치해서 큐브를 놓아요", Icons.Kind.Happy);
            return;
        }

        indicator.SetActive(false);
        bool anyPlane = planeManager != null && planeManager.trackables.count > 0;
        if (anyPlane)
        {
            // 평면은 찾았지만 화면 가운데가 책상 밖을 보고 있음
            ui.ShowScanGuide(false);
            ui.SetGuide("화면 가운데를 책상에 맞춰 주세요", Icons.Kind.Arrows);
        }
        else if (!board.activeSelf)
        {
            // 아직 아무 평면도 없음: 안내 카드와 찾는 중 막대
            scanTime += Time.deltaTime;
            ui.SetGuide("");
            ui.ShowScanGuide(true, Mathf.Min(0.9f, scanTime / scanHintTime));
        }
    }

    // 터치(폰) 또는 마우스 클릭(에디터) 시작 확인
    public static bool TouchBegan(out Vector2 position)
    {
        position = Vector2.zero;
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            position = touch.position;
            return touch.phase == TouchPhase.Began;
        }
        if (Input.GetMouseButtonDown(0))
        {
            position = Input.mousePosition;
            return true;
        }
        return false;
    }
}
