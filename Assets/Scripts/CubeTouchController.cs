using UnityEngine;

// 3x3 큐브 조작: 큐브 면을 밀면 그 줄이 돌아가고, 빈 곳을 밀면 큐브 전체가 돌아감, 두 손가락은 확대/축소
// 수업 TouchController(회전·확대)에 Physics.Raycast로 누른 조각 찾기를 더함
public class CubeTouchController : MonoBehaviour
{
    public CubePuzzle puzzle;
    public float rotSpeed = 0.25f;
    public float zoomSpeed = 0.002f;
    public float dragThreshold = 40f;   // 이만큼(픽셀) 밀어야 줄이 돌아감
    public float dragThresholdMm = 3.5f; // 화면이 촘촘한 폰(S24 울트라 약 500ppi)에서는 실제 손가락 거리(mm)로 계산

    float Threshold => Screen.dpi > 0f ? Mathf.Max(dragThreshold, Screen.dpi * dragThresholdMm / 25.4f) : dragThreshold;

    enum DragMode { None, Layer, Spin }
    DragMode mode;
    Transform touchedCubie;
    Vector3 touchedNormal;   // 큐브 기준, 누른 면의 바깥 방향
    Vector2 startPos, lastPos;
    bool turned;

    void Update()
    {
        if (puzzle == null || puzzle.Root == null || !puzzle.Root.gameObject.activeInHierarchy || puzzle.Locked) return;

        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0), t1 = Input.GetTouch(1);
            float prev = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
            float now = (t0.position - t1.position).magnitude;
            Vector3 scale = transform.localScale + Vector3.one * (now - prev) * zoomSpeed;
            transform.localScale = Vector3.one * Mathf.Clamp(scale.x, 0.5f, 3f);
            mode = DragMode.None;
            return;
        }

        bool began, held;
        Vector2 pos;
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            pos = t.position;
            began = t.phase == TouchPhase.Began;
            held = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
        }
        else
        {
            pos = Input.mousePosition;
            began = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0) && !began;
        }

        if (began)
        {
            mode = DragMode.None;
            if (QuizUI.IsOverUI(pos)) return;
            startPos = lastPos = pos;
            turned = false;
            Ray ray = Camera.main.ScreenPointToRay(pos);
            if (Physics.Raycast(ray, out RaycastHit hit, 5f) && puzzle.IsCubie(hit.transform))
            {
                mode = DragMode.Layer;
                touchedCubie = hit.transform;
                touchedNormal = Round(puzzle.Root.InverseTransformDirection(hit.normal));
            }
            else
            {
                mode = DragMode.Spin;
            }
            return;
        }

        if (!held)
        {
            mode = DragMode.None;
            return;
        }

        if (mode == DragMode.Spin)
        {
            // x축 터치 이동량에 비례하여 y축 방향으로 회전
            transform.Rotate(Vector3.up, (pos.x - lastPos.x) * -1f * rotSpeed, Space.World);
        }
        else if (mode == DragMode.Layer && !turned && !puzzle.IsTurning && (pos - startPos).magnitude > Threshold)
        {
            turned = true;
            TurnByDrag(pos - startPos);
        }
        lastPos = pos;
    }

    // 미는 방향과 가장 비슷한, 면 위의 축을 고르고 그 방향으로 줄을 돌림
    void TurnByDrag(Vector2 drag)
    {
        Camera cam = Camera.main;
        Vector3 cell = puzzle.CellOf(touchedCubie);
        Vector3 worldPoint = puzzle.Root.TransformPoint(cell * puzzle.cubieSize);

        Vector3 bestDir = Vector3.zero;
        float bestDot = 0f;
        for (int a = 0; a < 3; a++)
        {
            Vector3 axis = Vector3.zero;
            axis[a] = 1f;
            if (Mathf.Abs(Vector3.Dot(axis, touchedNormal)) > 0.5f) continue;   // 면에 수직인 축은 제외

            Vector3 worldAxis = puzzle.Root.TransformDirection(axis) * puzzle.cubieSize;
            Vector2 screenDir = (Vector2)(cam.WorldToScreenPoint(worldPoint + worldAxis) - cam.WorldToScreenPoint(worldPoint));
            float dot = Vector2.Dot(drag.normalized, screenDir.normalized);
            if (Mathf.Abs(dot) > Mathf.Abs(bestDot))
            {
                bestDot = dot;
                bestDir = axis * Mathf.Sign(dot);
            }
        }
        if (bestDir == Vector3.zero) return;

        // 회전축 = 면 방향 x 미는 방향
        Vector3 r = Vector3.Cross(touchedNormal, bestDir);
        int rotAxis = Mathf.Abs(r.x) > 0.5f ? 0 : Mathf.Abs(r.y) > 0.5f ? 1 : 2;
        Vector3 e = Vector3.zero;
        e[rotAxis] = 1f;

        // +90도로 돌렸을 때 누른 면이 미는 방향으로 움직이면 +, 아니면 -
        Vector3 moved = Quaternion.AngleAxis(90f, e) * touchedNormal;
        int sign = Vector3.Dot(moved, bestDir) > 0f ? 1 : -1;
        int layer = Mathf.RoundToInt(cell[rotAxis]);
        // 이 스크립트가 꺼져도 돌리던 줄이 멈추지 않게 큐브 쪽에서 실행
        puzzle.StartCoroutine(puzzle.Turn(rotAxis, layer, sign, puzzle.turnTime, true));
    }

    static Vector3 Round(Vector3 v)
    {
        Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
        if (a.y >= a.z) return new Vector3(0f, Mathf.Sign(v.y), 0f);
        return new Vector3(0f, 0f, Mathf.Sign(v.z));
    }
}
