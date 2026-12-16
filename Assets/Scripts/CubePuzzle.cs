using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 3x3 큐브: 작은 조각 27개를 만들고, 한 줄(층)씩 90도 돌린다
// 줄 돌리기 = 그 줄의 조각들을 잠깐 회전축(pivot)의 자식으로 묶어서 돌린 뒤 다시 풀어 줌 (계층 구조 응용)
public class CubePuzzle : MonoBehaviour
{
    public Material baseMaterial;
    public Material shadowMaterial;
    public float cubieSize = 0.04f;      // 조각 하나 크기 (큐브 한 변 = 3 x 0.04 = 12cm)
    public float turnTime = 0.25f;

    // 면 색 (위 노랑, 아래 하양, 앞 민트, 뒤 하늘, 왼쪽 주황, 오른쪽 분홍)
    static readonly Vector3[] faceNormals = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
    static readonly Color[] faceColors =
    {
        new Color(1f, 0.84f, 0.3f),
        new Color(0.97f, 0.97f, 0.95f),
        new Color(0.4f, 0.82f, 0.6f),
        new Color(0.4f, 0.65f, 0.95f),
        new Color(1f, 0.6f, 0.25f),
        new Color(0.95f, 0.45f, 0.55f),
    };
    static readonly Color bodyColor = new Color(0.2f, 0.22f, 0.3f);

    class Sticker
    {
        public Transform cubie;
        public Vector3 localNormal;   // 조각 기준 바깥 방향 (= 다 맞춘 상태에서의 방향)
        public Color color;
        public Vector3Int homeCell;   // 다 맞춘 상태에서 이 조각이 있는 칸
        public MeshRenderer renderer;
        public Material colorMaterial;
    }

    // 다 맞춘 큐브에서 이 방향 면의 색 (단계 그림용)
    public static Color FaceColor(Vector3Int normal)
    {
        int f = System.Array.IndexOf(faceNormals, (Vector3)normal);
        return f >= 0 ? faceColors[f] : bodyColor;
    }

    static readonly Color focusGrey = new Color(0.62f, 0.64f, 0.68f);
    Material greyMaterial;

    // 가이드: 이번 단계에서 맞출 조각만 색을 보이고 나머지는 회색 (가운데 조각은 늘 색, 방향 잡기용)
    // show(다 맞춘 상태의 칸, 다 맞춘 상태의 스티커 방향). null이면 모두 색
    public void SetFocus(System.Func<Vector3Int, Vector3Int, bool> show)
    {
        if (greyMaterial == null) greyMaterial = MakeMaterial(focusGrey);
        foreach (Sticker s in stickers)
        {
            Vector3Int n = new Vector3Int(Mathf.RoundToInt(s.localNormal.x), Mathf.RoundToInt(s.localNormal.y), Mathf.RoundToInt(s.localNormal.z));
            bool center = Mathf.Abs(s.homeCell.x) + Mathf.Abs(s.homeCell.y) + Mathf.Abs(s.homeCell.z) == 1;
            bool on = show == null || center || show(s.homeCell, n);
            s.renderer.sharedMaterial = on ? s.colorMaterial : greyMaterial;
        }
    }

    Transform cubeRoot;
    SoftShadow shadow;
    readonly List<Transform> cubies = new List<Transform>();
    readonly List<Sticker> stickers = new List<Sticker>();
    readonly List<Material> materials = new List<Material>();

    public bool IsTurning { get; private set; }
    public bool Locked { get; set; }      // 섞는 중에는 손으로 못 돌리게
    public Transform Root => cubeRoot;
    public System.Action onPlayerTurn;    // 사용자가 돌렸을 때 (섞기 제외)

    // 돌린 기록 (섞기 + 사용자). 힌트 = 마지막 수를 거꾸로 돌리기
    readonly List<Vector3Int> history = new List<Vector3Int>();   // (axis, layer, sign)
    static readonly Color hintColor = new Color(1f, 0.55f, 0.2f);

    public void ClearHistory() { history.Clear(); }
    public bool HasHint => history.Count > 0;
    public Vector3Int LastTurn { get; private set; }   // 방금 돌린 수 (axis, layer, sign), 배우기 모드에서 맞게 돌렸는지 확인용

    // 힌트로 보여 줄 수 = 기록의 마지막 수를 거꾸로
    public bool TryGetHint(out Vector3Int move)
    {
        move = Vector3Int.zero;
        if (history.Count == 0) return false;
        Vector3Int last = history[history.Count - 1];
        move = new Vector3Int(last.x, last.y, -last.z);
        return true;
    }

    // 기록에 쌓되, 바로 앞 수를 되돌린 것이면 둘 다 지움
    void Record(int axis, int layer, int sign)
    {
        int last = history.Count - 1;
        if (last >= 0 && history[last] == new Vector3Int(axis, layer, -sign)) history.RemoveAt(last);
        else history.Add(new Vector3Int(axis, layer, sign));
    }

    public void Build()
    {
        // 돌리던 줄이나 힌트가 남아 있으면 멈춤 (안 멈추면 IsTurning이 true로 남아 큐브가 영영 안 돌아감)
        StopAllCoroutines();
        IsTurning = false;
        arrowObject = null;
        if (cubeRoot != null) Destroy(cubeRoot.gameObject);
        history.Clear();
        cubies.Clear();
        stickers.Clear();
        foreach (Material m in materials) Destroy(m);
        materials.Clear();
        greyMaterial = null;

        cubeRoot = new GameObject("Cube3x3").transform;
        cubeRoot.SetParent(transform, false);
        cubeRoot.localPosition = Vector3.up * cubieSize * 1.5f;   // 책상 위에 올려 둠
        if (shadow == null) shadow = SoftShadow.Create(transform, cubeRoot, shadowMaterial);
        shadow.SetTarget(cubeRoot);

        Material body = MakeMaterial(bodyColor);
        Material[] faceMats = new Material[faceColors.Length];
        for (int f = 0; f < faceColors.Length; f++) faceMats[f] = MakeMaterial(faceColors[f]);

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    GameObject cubie = GameObject.CreatePrimitive(PrimitiveType.Cube);   // 상자 충돌체로 터치 감지
                    cubie.name = $"Cubie {x},{y},{z}";
                    cubie.transform.SetParent(cubeRoot, false);
                    cubie.transform.localPosition = new Vector3(x, y, z) * cubieSize;
                    cubie.transform.localScale = Vector3.one * cubieSize * 0.97f;
                    cubie.GetComponent<MeshRenderer>().sharedMaterial = body;
                    cubies.Add(cubie.transform);

                    // 바깥쪽 면에만 색 스티커
                    Vector3 p = new Vector3(x, y, z);
                    for (int f = 0; f < faceNormals.Length; f++)
                    {
                        if (Vector3.Dot(p, faceNormals[f]) < 0.5f) continue;
                        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        Destroy(quad.GetComponent<Collider>());
                        quad.transform.SetParent(cubie.transform, false);
                        quad.transform.localPosition = faceNormals[f] * 0.505f;
                        quad.transform.localRotation = Quaternion.LookRotation(-faceNormals[f]);
                        quad.transform.localScale = Vector3.one * 0.84f;
                        MeshRenderer qr = quad.GetComponent<MeshRenderer>();
                        qr.sharedMaterial = faceMats[f];
                        stickers.Add(new Sticker { cubie = cubie.transform, localNormal = faceNormals[f], color = faceColors[f],
                            homeCell = new Vector3Int(x, y, z), renderer = qr, colorMaterial = faceMats[f] });
                    }
                }
            }
        }
    }

    // 주황 화살표: 반투명 (큐브가 가려지지 않게). 반투명 재질(shadowMaterial)을 복사해서 씀
    Material MakeArrowMaterial()
    {
        if (shadowMaterial == null) return MakeMaterial(hintColor);
        Material m = new Material(shadowMaterial);
        m.color = new Color(hintColor.r, hintColor.g, hintColor.b, 0.45f);
        materials.Add(m);
        return m;
    }

    Material MakeMaterial(Color color)
    {
        Material m = baseMaterial != null ? new Material(baseMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = color;
        materials.Add(m);
        return m;
    }

    // 조각이 지금 놓인 칸 (-1, 0, 1)
    public Vector3Int CellOf(Transform cubie)
    {
        Vector3 p = cubie.localPosition / cubieSize;
        return new Vector3Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z));
    }

    public bool IsCubie(Transform t) => t != null && cubies.Contains(t);

    // axis: 0=x, 1=y, 2=z / layer: -1, 0, 1 / sign: +1 또는 -1 (축 방향 기준 90도)
    public IEnumerator Turn(int axis, int layer, int sign, float time, bool byPlayer)
    {
        if (IsTurning) yield break;
        IsTurning = true;
        Sfx.Play("turn", 0.6f);

        Transform pivot = new GameObject("Pivot").transform;
        pivot.SetParent(cubeRoot, false);
        List<Transform> group = new List<Transform>();
        foreach (Transform c in cubies)
        {
            if (CellOf(c)[axis] == layer)
            {
                c.SetParent(pivot, true);
                group.Add(c);
            }
        }

        Vector3 axisVector = Vector3.zero;
        axisVector[axis] = 1f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            pivot.localRotation = Quaternion.AngleAxis(90f * sign * Mathf.SmoothStep(0f, 1f, t / time), axisVector);
            yield return null;
        }
        pivot.localRotation = Quaternion.AngleAxis(90f * sign, axisVector);

        // 다시 큐브에 붙이고, 위치·각도를 딱 맞는 값으로 정리 (오차가 쌓이지 않게)
        foreach (Transform c in group)
        {
            c.SetParent(cubeRoot, true);
            Vector3Int cell = CellOf(c);
            c.localPosition = (Vector3)cell * cubieSize;
            c.localRotation = SnapRotation(c.localRotation);
        }
        Destroy(pivot.gameObject);
        Record(axis, layer, sign);
        LastTurn = new Vector3Int(axis, layer, sign);
        IsTurning = false;
        if (byPlayer) onPlayerTurn?.Invoke();
    }

    // 힌트: 기록의 마지막 수를 거꾸로 돌리라고 보여 줌
    public IEnumerator ShowHint(float time = 1.8f)
    {
        if (IsTurning || !TryGetHint(out Vector3Int move)) yield break;
        yield return ShowMove(move.x, move.y, move.z, time);
    }

    // 돌릴 줄 둘레에 휘어진 화살표를 띄우고, 그 줄을 돌릴 방향으로 살짝 흔들어 보여 줌
    public IEnumerator ShowMove(int axis, int layer, int sign, float time)
    {
        if (IsTurning) yield break;
        IsTurning = true;   // 보여 주는 동안은 못 돌리게
        Sfx.Play("hint", 0.7f);

        Vector3 axisVector = Vector3.zero;
        axisVector[axis] = 1f;
        GameObject arrow = new GameObject("HintArrow");
        arrow.transform.SetParent(cubeRoot, false);
        Mesh arrowMesh = MakeArrowMesh(axisVector, layer * cubieSize, sign);
        arrow.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
        Material arrowMat = MakeArrowMaterial();
        arrow.AddComponent<MeshRenderer>().sharedMaterial = arrowMat;

        Transform pivot = new GameObject("HintPivot").transform;
        pivot.SetParent(cubeRoot, false);
        List<Transform> group = new List<Transform>();
        foreach (Transform c in cubies)
        {
            if (CellOf(c)[axis] == layer)
            {
                c.SetParent(pivot, true);
                group.Add(c);
            }
        }

        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            // 돌릴 방향으로만 톡톡 (0 -> 18도 -> 0) 흔들기
            float wave = Mathf.Abs(Mathf.Sin(t / time * Mathf.PI * 5f));
            pivot.localRotation = Quaternion.AngleAxis(18f * sign * wave, axisVector);
            // 화살표는 줄 가운데를 기준으로 살짝 커졌다 작아졌다
            float pulse = 1f + 0.06f * Mathf.Sin(t * 12f);
            Vector3 c = axisVector * layer * cubieSize;
            arrow.transform.localScale = Vector3.one * pulse;
            arrow.transform.localPosition = c - c * pulse;
            yield return null;
        }

        foreach (Transform c in group)
        {
            c.SetParent(cubeRoot, true);
            c.localPosition = (Vector3)CellOf(c) * cubieSize;
            c.localRotation = SnapRotation(c.localRotation);
        }
        Destroy(pivot.gameObject);
        Destroy(arrowMesh);
        Destroy(arrow);
        materials.Remove(arrowMat);
        Destroy(arrowMat);
        IsTurning = false;
    }

    // 계속 떠 있는 화살표 (배우기 모드: 아이가 돌릴 때까지 다음에 돌릴 줄을 보여 줌)
    GameObject arrowObject;

    public void ShowArrow(int axis, int layer, int sign)
    {
        HideArrow();
        Vector3 axisVector = Vector3.zero;
        axisVector[axis] = 1f;
        arrowObject = new GameObject("StepArrow");
        arrowObject.transform.SetParent(cubeRoot, false);
        arrowObject.AddComponent<MeshFilter>().sharedMesh = MakeArrowMesh(axisVector, layer * cubieSize, sign);
        arrowObject.AddComponent<MeshRenderer>().sharedMaterial = MakeArrowMaterial();
    }

    public void HideArrow()
    {
        if (arrowObject == null) return;
        Material m = arrowObject.GetComponent<MeshRenderer>().sharedMaterial;
        materials.Remove(m);
        Destroy(m);
        Destroy(arrowObject.GetComponent<MeshFilter>().sharedMesh);
        Destroy(arrowObject);
        arrowObject = null;
    }

    // 줄 둘레를 도는 화살표: 납작한 고리 + 바깥 띠 (어느 쪽에서 봐도 보이게), 끝에 화살촉
    // 도는 방향은 Turn과 같은 Quaternion.AngleAxis로 계산해서 실제 회전 방향과 항상 같음
    Mesh MakeArrowMesh(Vector3 axisVector, float offset, int sign)
    {
        Vector3 start = Mathf.Abs(axisVector.y) > 0.5f ? Vector3.back : Vector3.up;
        float inner = cubieSize * 2.2f, outer = cubieSize * 2.55f, half = cubieSize * 0.3f;
        const int steps = 36;
        const float arc = 250f;
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        Vector3 center = axisVector * offset;
        for (int i = 0; i < steps; i++)
        {
            Vector3 r0 = Quaternion.AngleAxis(arc * i / steps * sign, axisVector) * start;
            Vector3 r1 = Quaternion.AngleAxis(arc * (i + 1) / steps * sign, axisVector) * start;
            AddQuad(v, tri, center + r0 * inner, center + r0 * outer, center + r1 * outer, center + r1 * inner);
            AddQuad(v, tri, center + r0 * outer - axisVector * half, center + r0 * outer + axisVector * half,
                center + r1 * outer + axisVector * half, center + r1 * outer - axisVector * half);
        }

        // 화살촉: 고리 끝에서 도는 방향으로 뾰족하게 (고리 면 + 띠 면 두 장)
        Vector3 radial = Quaternion.AngleAxis(arc * sign, axisVector) * start;
        Vector3 forward = (Quaternion.AngleAxis(arc * sign + sign, axisVector) * start - radial).normalized;
        float mid = (inner + outer) * 0.5f;
        Vector3 tip = center + radial * mid + forward * cubieSize * 0.8f;
        AddTriangle(v, tri, center + radial * (mid - cubieSize * 0.5f), center + radial * (mid + cubieSize * 0.5f), tip);
        AddTriangle(v, tri, center + radial * outer - axisVector * half * 1.8f, center + radial * outer + axisVector * half * 1.8f,
            center + radial * outer + forward * cubieSize * 0.8f);

        Mesh mesh = new Mesh();
        mesh.SetVertices(v);
        mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals();
        return mesh;
    }

    static void AddQuad(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    static void AddTriangle(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        tri.AddRange(new[] { i, i + 1, i + 2 });
    }

    // 섞기: 바로 앞 움직임을 되돌리는 움직임은 피해서 count번 돌림 (아이가 볼 수 있게 천천히)
    public IEnumerator Scramble(int count, float timePerTurn)
    {
        int lastAxis = -1, lastLayer = 0;
        for (int i = 0; i < count; i++)
        {
            int axis, layer;
            do
            {
                axis = Random.Range(0, 3);
                layer = Random.Range(0, 2) == 0 ? -1 : 1;   // 가운데 줄은 아이에게 어려워서 바깥 줄만
            } while (axis == lastAxis && layer == lastLayer);
            lastAxis = axis;
            lastLayer = layer;
            yield return Turn(axis, layer, Random.Range(0, 2) == 0 ? 1 : -1, timePerTurn, false);
            yield return new WaitForSeconds(0.15f);
        }
    }

    // 여섯 면이 모두 한 가지 색이면 다 맞춘 것
    public bool IsSolved()
    {
        Dictionary<Vector3Int, Color> faceColor = new Dictionary<Vector3Int, Color>();
        foreach (Sticker s in stickers)
        {
            Vector3 n = s.cubie.localRotation * s.localNormal;
            Vector3Int key = new Vector3Int(Mathf.RoundToInt(n.x), Mathf.RoundToInt(n.y), Mathf.RoundToInt(n.z));
            if (faceColor.TryGetValue(key, out Color c))
            {
                if (c != s.color) return false;
            }
            else
            {
                faceColor[key] = s.color;
            }
        }
        return true;
    }

    // 조건에 맞는 칸의 스티커가 모두 제자리 색인지 (큐브 맞추기 단계 확인용)
    // pred(칸, 스티커가 향한 방향): 예) 아랫줄 = 칸.y == -1
    public bool FaceletsSolved(System.Func<Vector3Int, Vector3Int, bool> pred)
    {
        foreach (Sticker s in stickers)
        {
            Vector3 n = s.cubie.localRotation * s.localNormal;
            Vector3Int normal = new Vector3Int(Mathf.RoundToInt(n.x), Mathf.RoundToInt(n.y), Mathf.RoundToInt(n.z));
            if (!pred(CellOf(s.cubie), normal)) continue;
            int f = System.Array.IndexOf(faceNormals, (Vector3)normal);
            if (s.color != faceColors[f]) return false;
        }
        return true;
    }

    // 큐브 겉면의 한 점(조각 단위 좌표, 예: 윗면 가운데 = (0, 1.5, 0))에 붙은 스티커 색
    public Color ColorAt(Vector3 surfacePoint)
    {
        Color best = bodyColor;
        float bestDistance = float.MaxValue;
        foreach (Sticker s in stickers)
        {
            Vector3 n = s.cubie.localRotation * s.localNormal;
            Vector3 center = (Vector3)CellOf(s.cubie) + n * 0.5f;
            float d = Vector3.Distance(center, surfacePoint);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = s.color;
            }
        }
        return best;
    }

    public void SetVisible(bool visible)
    {
        if (cubeRoot != null) cubeRoot.gameObject.SetActive(visible);
    }

    // 회전을 가장 가까운 90도 단위로 맞춤
    static Quaternion SnapRotation(Quaternion q)
    {
        Vector3 forward = SnapAxis(q * Vector3.forward);
        Vector3 up = SnapAxis(q * Vector3.up);
        return Quaternion.LookRotation(forward, up);
    }

    static Vector3 SnapAxis(Vector3 v)
    {
        Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
        if (a.y >= a.z) return new Vector3(0f, Mathf.Sign(v.y), 0f);
        return new Vector3(0f, 0f, Mathf.Sign(v.z));
    }
}
