using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// 수업 때 만든 ObjectManager를 응용: 바닥을 인식해 인디케이터를 띄우고, 터치하면 전개도판을 놓음
public class NetPlacer : MonoBehaviour
{
    public GameObject indicator;
    public GameObject board;          // NetFolder가 붙은 전개도판
    public QuizManager quizManager;
    public QuizUI ui;

    ARRaycastManager arManager;
    ShapeTouchController boardTouch;
    readonly List<ARRaycastHit> hitInfos = new List<ARRaycastHit>();
    bool isPlacing = true;

    void Start()
    {
        arManager = FindAnyObjectByType<ARRaycastManager>();
        boardTouch = board.GetComponent<ShapeTouchController>();
        indicator.SetActive(false);
        board.SetActive(false);
        ui.onReplace = StartPlacing;
        ui.SetGuide("책상 위를 천천히 비춰 주세요");
    }

    void Update()
    {
        if (!isPlacing) return;

        DetectGround();

        // 인디케이터가 보이는 상태에서 화면을 터치하면 배치
        if (indicator.activeInHierarchy && TouchBegan(out Vector2 pos) && !QuizUI.IsOverUI(pos))
        {
            Place();
        }
    }

    public void StartPlacing()
    {
        isPlacing = true;
        if (boardTouch != null) boardTouch.enabled = false;
        ui.ShowReplaceButton(false);
        ui.SetGuide("놓을 곳을 터치하세요");
    }

    void Place()
    {
        board.SetActive(true);
        board.transform.position = indicator.transform.position;

        // 전개도판이 카메라를 바라보도록 y축으로만 회전
        Vector3 toCamera = Camera.main.transform.position - board.transform.position;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude > 0.0001f) board.transform.rotation = Quaternion.LookRotation(-toCamera);

        isPlacing = false;
        indicator.SetActive(false);
        if (boardTouch != null) boardTouch.enabled = true;
        ui.SetGuide("");
        ui.ShowReplaceButton(true);
        quizManager.OnPlaced();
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
            ui.SetGuide(board.activeSelf ? "놓을 곳을 터치하세요" : "책상을 찾았어요! 화면을 터치하세요");
        }
        else
        {
            indicator.SetActive(false);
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
