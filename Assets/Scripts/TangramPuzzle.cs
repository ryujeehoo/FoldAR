using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 칠교(탱그램) 퍼즐: 조각 7개 + 회색 목표 실루엣
// 조각 좌표는 "칸" 단위 (1칸 = unit 미터, 큰 정사각형 한 변 = 4칸)
// 정답 좌표는 Sim/tangram_puzzles.py로 만들고 겹침·빈틈이 없는지 검증한 값
public class TangramPuzzle : MonoBehaviour
{
    public Material baseMaterial;
    public Material shadowMaterial;        // 반투명 재질 (실루엣용으로 복사해서 씀)
    public float unit = 0.03f;             // 1칸 = 3cm (그림 하나가 약 20cm, 조각과 함께 폰 화면 안에 들어오게)
    public float thickness = 0.006f;       // 조각 두께
    public float snapDistance = 0.04f;     // 정답 자리에서 이만큼(미터) 안이면 자석처럼 딱 붙음
    public Vector3 targetCenter = new Vector3(0f, 0f, 0.1f);   // 실루엣 위치 (카메라에서 먼 쪽)

    public enum Kind { Large, Medium, Small, Square, Para }

    // 기본 모양 (꼭짓점 평균 = 원점). 회전은 45도 단위, 반시계 방향
    static readonly float R2 = Mathf.Sqrt(2f);
    static readonly Dictionary<Kind, Vector2[]> shapes = new Dictionary<Kind, Vector2[]>
    {
        { Kind.Large, Center(new Vector2(0, 0), new Vector2(4, 0), new Vector2(2, 2)) },
        { Kind.Medium, Center(new Vector2(0, 0), new Vector2(2 * R2, 0), new Vector2(R2, R2)) },
        { Kind.Small, Center(new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 1)) },
        { Kind.Square, Center(new Vector2(0, -1), new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0)) },
        { Kind.Para, Center(new Vector2(0, 0), new Vector2(2, 0), new Vector2(1, 1), new Vector2(-1, 1)) },   // 뒤집기 없이 풀리게 퍼즐을 만듦
    };

    // 조각 7개: 종류와 사탕색 (QuizUI candy 계열)
    static readonly Kind[] pieceKinds = { Kind.Large, Kind.Large, Kind.Medium, Kind.Small, Kind.Small, Kind.Square, Kind.Para };
    static readonly Color[] pieceColors =
    {
        new Color(1f, 0.71f, 0.62f),
        new Color(0.62f, 0.8f, 0.98f),
        new Color(0.76f, 0.73f, 0.98f),
        new Color(0.56f, 0.86f, 0.76f),
        new Color(1f, 0.84f, 0.35f),
        new Color(0.97f, 0.6f, 0.72f),
        new Color(1f, 0.66f, 0.38f),
    };
    static readonly Color silhouetteColor = new Color(0.55f, 0.57f, 0.64f, 0.8f);   // 책상 위에서도 잘 보이게 진하게
    static readonly Color guideLineColor = new Color(0.25f, 0.27f, 0.36f, 0.95f);   // 조각 자리 테두리 (어디에 어떤 조각이 들어갈지)

    public struct Slot
    {
        public Kind kind;
        public Vector2 center;
        public int rot;
        public Slot(Kind kind, float x, float y, int rot) { this.kind = kind; center = new Vector2(x, y); this.rot = rot; }
    }

    public class Level
    {
        public string name;
        public Slot[] slots;
        public Level(string name, Slot[] slots) { this.name = name; this.slots = slots; }
    }

    // 그림 맞추기 5개 (배 5조각, 집 6조각, 물고기·로켓·고양이 7조각, 쉬운 것부터). Sim/tangram_pictures.py로 겹침 없는지 검증한 좌표
    public static readonly Level[] levels =
    {
        new Level("배", new[] { new Slot(Kind.Large, -0.6667f, 1.0000f, 2), new Slot(Kind.Large, 0.0000f, -1.6667f, 4), new Slot(Kind.Medium, 0.6667f, -0.3333f, 3), new Slot(Kind.Small, -2.0000f, -2.6667f, 0), new Slot(Kind.Small, 2.0000f, -2.6667f, 0) }),
        new Level("집", new[] { new Slot(Kind.Large, -0.2500f, 0.4167f, 0), new Slot(Kind.Large, -0.2500f, -1.5833f, 0), new Slot(Kind.Medium, -1.5833f, -0.9167f, 1), new Slot(Kind.Small, 0.7500f, -0.5833f, 4), new Slot(Kind.Small, 1.4167f, -1.2500f, 2), new Slot(Kind.Square, 1.2500f, 1.2500f, 0) }),
        new Level("물고기", new[] { new Slot(Kind.Large, 0.0000f, 0.1667f, 0), new Slot(Kind.Large, 0.0000f, -1.1667f, 4), new Slot(Kind.Medium, -3.3333f, 0.1667f, 3), new Slot(Kind.Small, -3.0000f, -0.8333f, 4), new Slot(Kind.Small, -3.6667f, -1.5000f, 6), new Slot(Kind.Square, 3.0000f, 1.5000f, 0), new Slot(Kind.Para, -0.5000f, 2.0000f, 0) }),
        new Level("로켓", new[] { new Slot(Kind.Large, -0.4714f, 0.2357f, 3), new Slot(Kind.Large, 0.4714f, 1.1785f, 7), new Slot(Kind.Medium, -0.0000f, 2.5927f, 0), new Slot(Kind.Small, -1.8856f, -0.2357f, 5), new Slot(Kind.Small, 1.8856f, -0.2357f, 3), new Slot(Kind.Square, -0.0000f, -1.4142f, 1), new Slot(Kind.Para, -0.7071f, -2.8284f, 1) }),
        new Level("고양이", new[] { new Slot(Kind.Large, 0.0000f, -2.8333f, 0), new Slot(Kind.Large, -1.3333f, -1.5000f, 6), new Slot(Kind.Medium, -2.6667f, -2.8333f, 5), new Slot(Kind.Small, -2.6667f, 2.5000f, 6), new Slot(Kind.Small, -1.3333f, 2.5000f, 2), new Slot(Kind.Square, -2.0000f, 1.5000f, 0), new Slot(Kind.Para, 2.5000f, -3.0000f, 0) }),
    };

    public class Piece
    {
        public Transform transform;
        public Kind kind;
        public int rot;            // 지금 각도 (45도 단위)
        public bool placed;        // 정답 자리에 붙음
        public bool used;          // 이번 퍼즐에 쓰는 조각
        public int slot = -1;
    }

    Transform root;
    Transform silhouette;
    SoftShadow shadow;
    readonly List<Piece> pieces = new List<Piece>();
    readonly List<Material> materials = new List<Material>();
    Level level;
    readonly bool[] slotTaken = new bool[7];

    public Transform Root => root;
    public bool Locked { get; set; }      // 다 맞춘 뒤에는 못 움직이게
    public IReadOnlyList<Piece> Pieces => pieces;   // 자동 테스트용
    public Level Current => level;
    public Vector3 SlotPosition(int i) => ToLocal(level.slots[i].center);
    public System.Action onPiecePlaced;   // 조각 하나가 제자리에 붙었을 때
    public System.Action onNearMiss;      // 자리는 맞는데 각도만 다를 때 (격려 문구용)
    public float nearDistance = 0.06f;

    public int UsedCount { get; private set; }
    public int PlacedCount { get; private set; }

    static Vector2[] Center(params Vector2[] pts)
    {
        Vector2 c = Vector2.zero;
        foreach (Vector2 p in pts) c += p;
        c /= pts.Length;
        for (int i = 0; i < pts.Length; i++) pts[i] -= c;
        return pts;
    }

    // 칸 좌표(x, y) -> 판 위 좌표(x, 0, y). 반시계 45도 회전 = y축 -45도 (Unity 기준)
    static Quaternion RotOf(int rot) => Quaternion.Euler(0f, -45f * rot, 0f);
    Vector3 ToLocal(Vector2 grid) => targetCenter + new Vector3(grid.x, 0f, grid.y) * unit;

    public void Build()
    {
        if (root != null) Destroy(root.gameObject);
        pieces.Clear();
        foreach (Material m in materials) Destroy(m);
        materials.Clear();

        root = new GameObject("Tangram").transform;
        root.SetParent(transform, false);
        if (shadow == null) shadow = SoftShadow.Create(transform, root, shadowMaterial);
        shadow.SetTarget(root);

        for (int i = 0; i < pieceKinds.Length; i++)
        {
            GameObject obj = new GameObject("Piece " + pieceKinds[i]);
            obj.transform.SetParent(root, false);
            Mesh mesh = MakePrism(shapes[pieceKinds[i]], thickness, unit);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = MakeMaterial(baseMaterial, pieceColors[i]);
            MeshCollider col = obj.AddComponent<MeshCollider>();
            col.sharedMesh = mesh;
            col.convex = true;   // 얇은 판이라 볼록 충돌체로 충분 (앞뒷면 상관없이 터치됨)
            pieces.Add(new Piece { transform = obj.transform, kind = pieceKinds[i] });
        }
    }

    // 퍼즐 시작: 실루엣을 새로 그리고, 쓰는 조각만 앞쪽에 흩어 놓음
    public void StartLevel(int index)
    {
        level = levels[index];
        StopAllCoroutines();   // 힌트 깜빡임, 솟아오르기 등 이전 단계 움직임 멈춤
        hintRoutine = null;
        foreach (Transform child in root) if (child.name == "HintSlot") Destroy(child.gameObject);
        foreach (Piece p in pieces) p.transform.localScale = Vector3.one;
        Risen = false;
        for (int i = 0; i < slotTaken.Length; i++) slotTaken[i] = false;
        BuildSilhouette();

        // 퍼즐에 필요한 종류만큼 조각을 고름 (같은 종류는 앞에서부터)
        bool[] need = new bool[pieces.Count];
        foreach (Slot s in level.slots)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                if (!need[i] && pieces[i].kind == s.kind) { need[i] = true; break; }
            }
        }

        UsedCount = 0;
        PlacedCount = 0;
        List<Piece> used = new List<Piece>();
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece p = pieces[i];
            p.used = need[i];
            p.placed = false;
            p.slot = -1;
            p.transform.gameObject.SetActive(p.used);
            if (p.used) used.Add(p);
        }
        UsedCount = used.Count;
        Scatter(used);
    }

    // 실루엣 아래 (카메라 쪽)에 줄지어 늘어놓고, 정답 각도와 다르게 돌려 둠
    // 조각 크기(꼭짓점까지 거리)만큼 띄워서 처음부터 서로 겹치지 않게 함
    void Scatter(List<Piece> used)
    {
        const float gap = 0.012f, maxRowWidth = 0.50f;   // 7조각도 두 줄 안에 (큰 세모 2 + 중간 세모 / 나머지 4개)
        float top = float.MaxValue, far = float.MinValue;   // 실루엣의 카메라 쪽 끝, 먼 쪽 끝
        foreach (Slot s in level.slots)
        {
            foreach (Vector3 v in SlotVertices(s))
            {
                top = Mathf.Min(top, v.z);
                far = Mathf.Max(far, v.z);
            }
        }

        List<List<Piece>> rows = new List<List<Piece>> { new List<Piece>() };
        float width = 0f;
        foreach (Piece p in used)
        {
            float d = Radius(p.kind) * 2f + gap;
            if (width + d > maxRowWidth && rows[rows.Count - 1].Count > 0)
            {
                rows.Add(new List<Piece>());
                width = 0f;
            }
            rows[rows.Count - 1].Add(p);
            width += d;
        }

        float z = top - 0.03f;
        foreach (List<Piece> row in rows)
        {
            float rowRadius = 0f, rowWidth = 0f;
            foreach (Piece p in row)
            {
                rowRadius = Mathf.Max(rowRadius, Radius(p.kind));
                rowWidth += Radius(p.kind) * 2f + gap;
            }
            z -= rowRadius;
            float x = -rowWidth * 0.5f;
            foreach (Piece p in row)
            {
                float r = Radius(p.kind);
                p.rot = Random.Range(0, 8);
                p.transform.localPosition = new Vector3(x + r + gap * 0.5f, thickness * 0.5f, z);
                p.transform.localRotation = RotOf(p.rot);
                x += r * 2f + gap;
            }
            z -= rowRadius + gap;
        }
        // 실루엣 + 조각 전체의 가운데가 책상에 놓은 자리에 오도록 통째로 옮김
        root.localPosition = new Vector3(0f, 0f, -(far + z) * 0.5f);
        // 조각이 처음부터 정답 각도로 놓여 있으면 너무 쉬우니 한 칸씩 더 돌림
        foreach (Piece p in used)
        {
            foreach (Slot s in level.slots)
            {
                if (s.kind == p.kind && SameShape(p.kind, p.rot, s.rot))
                {
                    p.rot = (p.rot + 1 + Random.Range(0, 2)) % 8;
                    p.transform.localRotation = RotOf(p.rot);
                    break;
                }
            }
        }
    }

    void BuildSilhouette()
    {
        if (silhouette != null)
        {
            Destroy(silhouette.GetComponent<MeshFilter>().sharedMesh);
            Destroy(silhouette.gameObject);
        }
        // 정답 조각 모양을 모두 합친 납작한 판 = 실루엣 (서로 안 겹치게 검증된 좌표라 하나로 보임)
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        foreach (Slot s in level.slots)
        {
            Vector3[] pts = SlotVertices(s);
            int b = v.Count;
            v.AddRange(pts);
            for (int i = 1; i < pts.Length - 1; i++) AddUpTriangle(tri, v, b, b + i, b + i + 1);
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();

        GameObject obj = new GameObject("Silhouette");
        obj.transform.SetParent(root, false);
        obj.transform.localPosition = Vector3.up * 0.002f;   // 그림자 판(0.001)보다 살짝 위
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        Material mat = MakeMaterial(shadowMaterial, silhouetteColor);
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        obj.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        silhouette = obj.transform;

        // 조각마다 테두리 선: 그림 속 자리가 보여서 아이가 쉽게 맞출 수 있음
        List<Vector3> lv = new List<Vector3>();
        List<int> lt = new List<int>();
        const float w = 0.0018f;
        foreach (Slot s in level.slots)
        {
            Vector3[] pts = SlotVertices(s);
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 a = pts[i], b = pts[(i + 1) % pts.Length];
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized) * w;
                int k = lv.Count;
                lv.Add(a - side); lv.Add(a + side); lv.Add(b + side); lv.Add(b - side);
                AddUpTriangle(lt, lv, k, k + 1, k + 2);
                AddUpTriangle(lt, lv, k, k + 2, k + 3);
            }
        }
        Mesh lineMesh = new Mesh();
        lineMesh.SetVertices(lv);
        lineMesh.SetTriangles(lt, 0);
        lineMesh.RecalculateNormals();
        GameObject lines = new GameObject("GuideLines");
        lines.transform.SetParent(silhouette, false);
        lines.transform.localPosition = Vector3.up * 0.0005f;
        lines.AddComponent<MeshFilter>().sharedMesh = lineMesh;
        MeshRenderer lr = lines.AddComponent<MeshRenderer>();
        lr.sharedMaterial = MakeMaterial(shadowMaterial, guideLineColor);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // 조각 중심에서 가장 먼 꼭짓점까지 거리 (미터). 어느 각도로 돌려도 이 원 안에 들어감
    float Radius(Kind kind)
    {
        float r = 0f;
        foreach (Vector2 v in shapes[kind]) r = Mathf.Max(r, v.magnitude);
        return r * unit;
    }

    // 정답 자리의 꼭짓점 (판 좌표, 바닥 높이 0)
    Vector3[] SlotVertices(Slot s)
    {
        Vector2[] shape = shapes[s.kind];
        Vector3[] pts = new Vector3[shape.Length];
        for (int i = 0; i < shape.Length; i++) pts[i] = ToLocal(s.center) + RotOf(s.rot) * new Vector3(shape[i].x, 0f, shape[i].y) * unit;
        return pts;
    }

    // 회전 a와 b가 이 조각 모양에서 같은 모습인지 (조각 대칭 고려: 정사각형 90도, 평행사변형 180도)
    static bool SameShape(Kind kind, int a, int b)
    {
        Vector2[] shape = shapes[kind];
        foreach (Vector2 p in shape)
        {
            Vector3 pa = RotOf(a) * new Vector3(p.x, 0f, p.y);
            bool found = false;
            foreach (Vector2 q in shape)
            {
                if ((RotOf(b) * new Vector3(q.x, 0f, q.y) - pa).sqrMagnitude < 1e-4f) { found = true; break; }
            }
            if (!found) return false;
        }
        return true;
    }

    public Piece PieceOf(Transform t)
    {
        foreach (Piece p in pieces) if (p.transform == t) return p;
        return null;
    }

    // 톡 누르면 45도 돌리기
    public IEnumerator RotatePiece(Piece p, float time = 0.15f)
    {
        Quaternion from = p.transform.localRotation;
        p.rot = (p.rot + 1) % 8;
        Quaternion to = RotOf(p.rot);
        Sfx.Play("turn", 0.5f);
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            if (p.placed) yield break;
            p.transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t / time));
            yield return null;
        }
        p.transform.localRotation = to;
        TrySnap(p);
    }

    // 놓은 조각이 정답 자리 근처 + 같은 각도면 딱 붙임. 같은 모양 조각끼리는 자리를 바꿔도 정답
    // reportMiss: 끌어 놓았을 때만 "돌려 봐요" 안내 (톡톡 돌리는 중에는 안 띄움)
    public bool TrySnap(Piece p, bool reportMiss = false)
    {
        if (p.placed || level == null) return false;
        bool near = false;
        for (int i = 0; i < level.slots.Length; i++)
        {
            Slot s = level.slots[i];
            if (slotTaken[i] || s.kind != p.kind) continue;
            Vector3 target = ToLocal(s.center);
            Vector3 pos = p.transform.localPosition;
            float distance = new Vector2(pos.x - target.x, pos.z - target.z).magnitude;
            if (distance < nearDistance) near = true;
            if (distance > snapDistance) continue;
            // 각도가 한 칸(45도)까지 달라도 자석처럼 돌려서 붙여 줌 (아이가 정확히 안 맞춰도 됨)
            if (!SameShape(p.kind, p.rot, s.rot) && !SameShape(p.kind, (p.rot + 1) % 8, s.rot) && !SameShape(p.kind, (p.rot + 7) % 8, s.rot)) continue;
            p.rot = s.rot;

            slotTaken[i] = true;
            p.slot = i;
            p.placed = true;
            p.transform.localPosition = new Vector3(target.x, thickness * 0.5f, target.z);
            p.transform.localRotation = RotOf(p.rot);
            PlacedCount++;
            Sfx.Play("snap", 0.9f, 1f + 0.07f * (PlacedCount - 1));   // 연속으로 맞출수록 음이 올라감
            Haptics.Tap(20);
            StartCoroutine(Bounce(p.transform));
            onPiecePlaced?.Invoke();
            return true;
        }
        if (near && reportMiss) onNearMiss?.Invoke();
        return false;
    }

    // 힌트: 아직 안 맞춘 조각 하나의 정답 자리를 그 조각 색으로 깜빡이고, 조각도 통통 튀게 함
    public bool ShowHint()
    {
        if (level == null || hintRoutine != null) return false;
        foreach (Piece p in pieces)
        {
            if (!p.used || p.placed) continue;
            for (int i = 0; i < level.slots.Length; i++)
            {
                if (slotTaken[i] || level.slots[i].kind != p.kind) continue;
                hintRoutine = StartCoroutine(FlashSlot(level.slots[i], p));
                return true;
            }
        }
        return false;
    }

    Coroutine hintRoutine;

    IEnumerator FlashSlot(Slot s, Piece p)
    {
        Vector3[] pts = SlotVertices(s);
        List<Vector3> v = new List<Vector3>(pts);
        List<int> tri = new List<int>();
        for (int i = 1; i < pts.Length - 1; i++) AddUpTriangle(tri, v, 0, i, i + 1);
        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();

        GameObject obj = new GameObject("HintSlot");
        obj.transform.SetParent(root, false);
        obj.transform.localPosition = Vector3.up * 0.003f;
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        Material mat = MakeMaterial(baseMaterial, p.transform.GetComponent<MeshRenderer>().sharedMaterial.color);
        obj.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Sfx.Play("hint", 0.8f);

        const float time = 1.8f;
        for (float t = 0f; t < time && !p.placed; t += Time.deltaTime)
        {
            bool on = Mathf.Repeat(t, 0.45f) < 0.3f;   // 깜빡깜빡
            obj.SetActive(on);
            p.transform.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(t * 7f)));
            yield return null;
        }
        p.transform.localScale = Vector3.one;
        Destroy(mesh);
        Destroy(obj);
        materials.Remove(mat);
        Destroy(mat);
        hintRoutine = null;
    }

    // 붙을 때 살짝 통통
    IEnumerator Bounce(Transform t)
    {
        for (float a = 0f; a < 0.25f; a += Time.deltaTime)
        {
            t.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(a / 0.25f * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    public bool IsSolved => level != null && PlacedCount >= level.slots.Length;

    // 우리 앱만의 칠교: 다 맞추면 납작한 그림이 책상 위에서 입체로 쑥 솟아오름
    // (2D 그림 -> 3D 입체. AR이라서 폰을 들고 옆으로 돌아가며 볼 수 있음)
    public float riseHeight = 0.05f;
    public bool Risen { get; private set; }

    public IEnumerator RiseUp()
    {
        yield return new WaitForSeconds(0.35f);   // 마지막 조각 통통 튀는 게 끝난 뒤
        float k = riseHeight / thickness;
        int order = 0;
        foreach (Piece p in pieces)
        {
            if (!p.used) continue;
            StartCoroutine(RisePiece(p.transform, k));
            Sfx.Play("pop", 0.6f, 1f + 0.08f * order++);   // 하나씩 솟을 때마다 음이 올라감
            yield return new WaitForSeconds(0.12f);
        }
        yield return new WaitForSeconds(0.5f);
        Risen = true;
    }

    IEnumerator RisePiece(Transform t, float k)
    {
        Vector3 pos = t.localPosition;
        const float time = 0.45f;
        for (float a = 0f; a < time; a += Time.deltaTime)
        {
            SetHeight(t, pos, Mathf.LerpUnclamped(1f, k, EaseOutBack(a / time)));
            yield return null;
        }
        SetHeight(t, pos, k);
    }

    // 바닥은 책상에 붙인 채 위로만 늘림 (조각 메시는 두께 가운데가 원점)
    void SetHeight(Transform t, Vector3 pos, float s)
    {
        t.localScale = new Vector3(1f, s, 1f);
        t.localPosition = new Vector3(pos.x, pos.y + thickness * 0.5f * (s - 1f), pos.z);
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    public Bounds WorldBounds()
    {
        Bounds b = new Bounds(root.TransformPoint(targetCenter), Vector3.zero);
        foreach (Piece p in pieces) if (p.used) b.Encapsulate(p.transform.GetComponent<Renderer>().bounds);
        return b;
    }

    // 얇은 판 메시: 윗면 + 아랫면 + 옆면
    static Mesh MakePrism(Vector2[] shape, float thick, float scale)
    {
        float h = thick * 0.5f;
        List<Vector3> v = new List<Vector3>();
        List<Vector3> n = new List<Vector3>();
        List<int> tri = new List<int>();
        int count = shape.Length;
        Vector3 P(int i, float y) => new Vector3(shape[i].x, 0f, shape[i].y) * scale + Vector3.up * y;

        // 윗면, 아랫면
        for (int side = 0; side < 2; side++)
        {
            float y = side == 0 ? h : -h;
            Vector3 normal = side == 0 ? Vector3.up : Vector3.down;
            int b = v.Count;
            for (int i = 0; i < count; i++) { v.Add(P(i, y)); n.Add(normal); }
            for (int i = 1; i < count - 1; i++)
            {
                int a0 = b, a1 = b + i, a2 = b + i + 1;
                bool up = Vector3.Cross(v[a1] - v[a0], v[a2] - v[a0]).y > 0f;
                if (up == (side == 0)) tri.AddRange(new[] { a0, a1, a2 });
                else tri.AddRange(new[] { a0, a2, a1 });
            }
        }
        // 옆면
        Vector3 c = Vector3.zero;
        for (int i = 0; i < count; i++) c += P(i, 0f);
        c /= count;
        for (int i = 0; i < count; i++)
        {
            int j = (i + 1) % count;
            Vector3 a = P(i, -h), b2 = P(j, -h), d = P(i, h), e = P(j, h);
            Vector3 normal = Vector3.Cross(b2 - a, Vector3.up).normalized;
            if (Vector3.Dot(normal, (a + b2) * 0.5f - c) < 0f) normal = -normal;
            int k = v.Count;
            v.Add(a); v.Add(b2); v.Add(e); v.Add(d);
            for (int m = 0; m < 4; m++) n.Add(normal);
            if (Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), normal) > 0f) tri.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
            else tri.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddUpTriangle(List<int> tri, List<Vector3> v, int a, int b, int c)
    {
        if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).y > 0f) tri.AddRange(new[] { a, b, c });
        else tri.AddRange(new[] { a, c, b });
    }

    Material MakeMaterial(Material source, Color color)
    {
        Material m = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        materials.Add(m);
        return m;
    }

    public void SetVisible(bool visible)
    {
        if (root != null) root.gameObject.SetActive(visible);
    }
}
