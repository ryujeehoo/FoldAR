using UnityEngine;

// 칠교 조작: 조각을 한 손가락으로 끌면 책상(판) 위에서 움직이고, 짧게 톡 누르면 45도 돌아감
// 큐브 조작(CubeTouchController)처럼 Physics.Raycast로 누른 조각을 찾고,
// 끌 때는 손가락 레이와 판 평면이 만나는 점을 따라가게 함
public class TangramTouchController : MonoBehaviour
{
    public TangramPuzzle puzzle;
    public float dragThreshold = 18f;   // 이만큼(픽셀) 움직이면 끌기, 아니면 톡 누르기
    public float dragThresholdMm = 2f;  // 화면이 촘촘한 폰에서는 실제 손가락 거리(mm) 기준 (S24 울트라 약 40픽셀)

    float Threshold => Screen.dpi > 0f ? Mathf.Max(dragThreshold, Screen.dpi * dragThresholdMm / 25.4f) : dragThreshold;
    public float liftHeight = 0.012f;   // 끄는 동안 살짝 들어 올림
    public float maxRadius = 0.45f;     // 조각이 판 밖으로 너무 멀리 못 가게

    TangramPuzzle.Piece grabbed;
    Vector3 grabOffset;   // 조각 중심 - 처음 누른 점 (판 좌표)
    Vector2 startPos;
    bool dragging;
    int drops;

    void Update()
    {
        if (puzzle == null || puzzle.Root == null || !puzzle.Root.gameObject.activeInHierarchy || puzzle.Locked)
        {
            grabbed = null;
            return;
        }

        bool began, held, ended;
        Vector2 pos;
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            pos = t.position;
            began = t.phase == TouchPhase.Began;
            held = t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary;
            ended = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
        }
        else
        {
            pos = Input.mousePosition;
            began = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0) && !began;
            ended = Input.GetMouseButtonUp(0);
        }

        if (began)
        {
            grabbed = null;
            dragging = false;
            if (QuizUI.IsOverUI(pos)) return;
            grabbed = PickPiece(pos);
            if (grabbed != null && BoardPoint(pos, out Vector3 p)) grabOffset = grabbed.transform.localPosition - p;
            startPos = pos;
            return;
        }
        if (grabbed == null || grabbed.placed) { grabbed = null; return; }

        if (held)
        {
            if (!dragging && (pos - startPos).magnitude > Threshold)
            {
                dragging = true;
                Sfx.Play("tap", 0.4f);
            }
            if (dragging && BoardPoint(pos, out Vector3 p))
            {
                Vector3 target = p + grabOffset;
                Vector2 flat = Vector2.ClampMagnitude(new Vector2(target.x, target.z), maxRadius);
                grabbed.transform.localPosition = new Vector3(flat.x, puzzle.thickness * 0.5f + liftHeight, flat.y);
            }
        }
        else if (ended)
        {
            TangramPuzzle.Piece piece = grabbed;
            grabbed = null;
            if (dragging)
            {
                // 내려놓은 순서대로 아주 조금씩 높게 (겹친 조각끼리 깜빡이지 않고 나중 것이 위에 보이게)
                drops = (drops + 1) % 20;
                Vector3 lp = piece.transform.localPosition;
                piece.transform.localPosition = new Vector3(lp.x, puzzle.thickness * 0.5f + drops * 0.0003f, lp.z);
                puzzle.TrySnap(piece, true);
            }
            else
            {
                // 짧게 톡: 45도 돌리기 (이 스크립트가 꺼져도 멈추지 않게 퍼즐 쪽에서 실행)
                puzzle.StartCoroutine(puzzle.RotatePiece(piece));
            }
        }
    }

    // 손가락 아래에서 가장 가까운, 아직 안 붙은 조각
    TangramPuzzle.Piece PickPiece(Vector2 screenPos)
    {
        Physics.SyncTransforms();   // 방금 옮긴 조각의 충돌체 위치를 바로 반영
        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        RaycastHit[] hits = Physics.RaycastAll(ray, 5f);
        TangramPuzzle.Piece best = null;
        float bestDistance = float.MaxValue;
        foreach (RaycastHit hit in hits)
        {
            TangramPuzzle.Piece p = puzzle.PieceOf(hit.transform);
            if (p == null || p.placed || !p.used || hit.distance >= bestDistance) continue;
            best = p;
            bestDistance = hit.distance;
        }
        return best;
    }

    // 손가락 레이가 판 평면(조각 높이)과 만나는 점 (판 좌표)
    bool BoardPoint(Vector2 screenPos, out Vector3 local)
    {
        local = Vector3.zero;
        Transform board = puzzle.Root;
        Plane plane = new Plane(board.up, board.TransformPoint(Vector3.up * puzzle.thickness * 0.5f));
        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        if (!plane.Raycast(ray, out float enter)) return false;
        local = board.InverseTransformPoint(ray.GetPoint(enter));
        return true;
    }
}
