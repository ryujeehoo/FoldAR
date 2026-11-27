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
        public Vector3 localNormal;   // 조각 기준 바깥 방향
        public Color color;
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

    public void Build()
    {
        if (cubeRoot != null) Destroy(cubeRoot.gameObject);
        cubies.Clear();
        stickers.Clear();
        foreach (Material m in materials) Destroy(m);
        materials.Clear();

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
                        quad.GetComponent<MeshRenderer>().sharedMaterial = faceMats[f];
                        stickers.Add(new Sticker { cubie = cubie.transform, localNormal = faceNormals[f], color = faceColors[f] });
                    }
                }
            }
        }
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
        IsTurning = false;
        if (byPlayer) onPlayerTurn?.Invoke();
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
