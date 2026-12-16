using UnityEngine;

// 수업 때 만든 TouchController를 응용: 한 손가락 드래그 = 회전, 두 손가락 = 확대/축소
public class ShapeTouchController : MonoBehaviour
{
    public float rotSpeed = 0.25f;
    public float zoomSpeed = 0.002f;
    public float minScale = 0.5f;
    public float maxScale = 3f;

    bool dragging;
    Vector2 lastMousePos;
    NetFolder folder;

    void Awake() { folder = GetComponent<NetFolder>(); }

    // 접힌 도형의 가운데를 축으로 돌림 (판 원점으로 돌리면 도형이 옆으로 빙 돌아감)
    void Spin(float degrees)
    {
        Vector3 pivot = transform.position;
        if (folder != null)
        {
            Vector3 c = folder.WorldBounds().center;
            pivot = new Vector3(c.x, transform.position.y, c.z);
        }
        transform.RotateAround(pivot, Vector3.up, degrees);
    }

    void Update()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            // UI 버튼 위에서 시작한 터치는 무시
            if (touch.phase == TouchPhase.Began) dragging = !QuizUI.IsOverUI(touch.position);

            if (touch.phase == TouchPhase.Moved && dragging)
            {
                // x축 터치 이동량에 비례하여 y축 방향으로 회전
                Spin(touch.deltaPosition.x * -1.0f * rotSpeed);
            }
        }
        else if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            Vector2 touch0PrevPos = touch0.position - touch0.deltaPosition;
            Vector2 touch1PrevPos = touch1.position - touch1.deltaPosition;

            float prevDistance = (touch0PrevPos - touch1PrevPos).magnitude;
            float distance = (touch0.position - touch1.position).magnitude;

            Zoom((distance - prevDistance) * zoomSpeed);
            dragging = false;
        }
        else
        {
            MouseControl();
        }
    }

    // 에디터(XR Simulation)에서 마우스로 테스트할 때
    void MouseControl()
    {
        if (Input.GetMouseButtonDown(0))
        {
            dragging = !QuizUI.IsOverUI(Input.mousePosition);
            lastMousePos = Input.mousePosition;
        }
        if (Input.GetMouseButton(0) && dragging)
        {
            Vector2 mousePos = Input.mousePosition;
            Spin((mousePos.x - lastMousePos.x) * -1.0f * rotSpeed);
            lastMousePos = mousePos;
        }
        if (Input.mouseScrollDelta.y != 0) Zoom(Input.mouseScrollDelta.y * 0.1f);
    }

    void Zoom(float amount)
    {
        Vector3 scale = transform.localScale + Vector3.one * amount;
        scale = Vector3.Max(scale, Vector3.one * minScale);
        scale = Vector3.Min(scale, Vector3.one * maxScale);
        transform.localScale = scale;
    }
}
