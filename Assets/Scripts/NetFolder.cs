using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 전개도를 3D 면으로 만들고, 경첩을 회전시켜 접고 펴는 스크립트
// 면 계층 구조: 바닥 면 -> 경첩 -> 자식 면 -> 경첩 -> 손자 면 ...
// 부모 면이 회전하면 자식 면도 함께 따라 움직임 (5주차 기하변환 계층 구조)
public class NetFolder : MonoBehaviour
{
    public Material faceMaterial;
    public float faceSize = 0.08f;         // 전개도 한 칸의 실제 크기 (미터)
    public float maxNetSize = 0.36f;       // 펼친 전개도가 책상 위에 들어가도록 최대 크기 제한 (미터)
    public float foldTimePerFace = 0.45f;  // 면 하나가 접히는 시간
    public float gap = 0.03f;              // 면 사이 틈 (종이 조각처럼 보이게)
    public Color overlapColor = new Color(0.9f, 0.2f, 0.2f);
    public Color dimColor = new Color(0.85f, 0.85f, 0.85f);

    NetDef currentNet;
    Transform netRoot;
    readonly List<Transform> faceObjects = new List<Transform>();
    readonly List<Transform> hinges = new List<Transform>();
    readonly List<Vector3> hingeAxes = new List<Vector3>();
    readonly List<Renderer> faceRenderers = new List<Renderer>();
    float[] angles;
    Coroutine foldRoutine;
    float unit;                            // 이번 전개도에 실제로 쓰는 한 칸 크기

    public bool IsFolding { get; private set; }

    public void Build(NetDef net)
    {
        Clear();
        currentNet = net;
        angles = new float[net.faces.Count];

        // 전개도 중심이 오브젝트 위치에 오도록 이동
        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
        foreach (FaceDef f in net.faces)
        {
            foreach (Vector2 v in f.verts)
            {
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
        }

        // 큰 전개도(도넛 등)는 책상 위에 들어가도록 한 칸 크기를 줄임
        float extent = Mathf.Max(max.x - min.x, max.y - min.y);
        unit = Mathf.Min(faceSize, maxNetSize / extent);

        netRoot = new GameObject("Net").transform;
        netRoot.SetParent(transform, false);
        netRoot.localPosition = -ToLocal((min + max) * 0.5f) + Vector3.up * 0.003f;

        for (int i = 0; i < net.faces.Count; i++)
        {
            FaceDef f = net.faces[i];
            GameObject face = CreateFaceObject(i, f);

            if (f.parent < 0)
            {
                face.transform.SetParent(netRoot, false);
                hinges.Add(null);
                hingeAxes.Add(Vector3.zero);
            }
            else
            {
                // 경첩을 부모 면의 모서리 위치에 두고, 자식 면은 경첩 기준으로 되돌려 놓음
                Transform hinge = new GameObject("Hinge " + i).transform;
                hinge.SetParent(faceObjects[f.parent], false);
                hinge.localPosition = ToLocal(f.hingeA);
                face.transform.SetParent(hinge, false);
                face.transform.localPosition = -ToLocal(f.hingeA);

                // 회전축 = 모서리 방향. 면이 위로 접히는 방향이 되도록 부호 결정
                Vector3 axis = (ToLocal(f.hingeB) - ToLocal(f.hingeA)).normalized;
                Vector3 toCenter = ToLocal(Centroid(f.verts)) - ToLocal(f.hingeA);
                if ((Quaternion.AngleAxis(90f, axis) * toCenter).y < 0) axis = -axis;

                hinges.Add(hinge);
                hingeAxes.Add(axis);
            }
            faceObjects.Add(face.transform);
        }
    }

    // speed < 1 이면 천천히 (틀렸을 때 천천히 다시 보여 주기)
    public void Fold(float speed = 1f)
    {
        StartFold(true, speed);
    }

    public void Unfold(float speed = 1f)
    {
        StartFold(false, speed);
    }

    // 애니메이션 없이 바로 다 접힌 상태로 (다른 전개도로 펼쳐 보이기 전에 사용)
    public void SetFolded()
    {
        SetAllAngles(1f);
    }

    // 실제로 끝까지 접어 보고 면이 겹치지 않으면 true (O/X 정답 계산용)
    public bool WillFoldCorrectly()
    {
        SetAllAngles(1f);
        bool ok = FindOverlaps().Count == 0;
        SetAllAngles(0f);
        return ok;
    }

    // 끝까지 접었을 때 target 면과 마주 보는 면 번호 (정육면체 전개도용)
    public int FindOpposite(int target)
    {
        SetAllAngles(1f);
        Vector3[] centers = FaceCenters();
        SetAllAngles(0f);

        // 입체 중심을 기준으로 target 면의 반대쪽에 있는 면
        Vector3 center = Vector3.zero;
        foreach (Vector3 c in centers) center += c;
        center /= centers.Length;
        Vector3 mirrored = center * 2f - centers[target];

        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < centers.Length; i++)
        {
            float d = Vector3.Distance(centers[i], mirrored);
            if (i != target && d < bestDistance)
            {
                best = i;
                bestDistance = d;
            }
        }
        return best;
    }

    // 지정한 면만 원래 색으로 두고 나머지는 흐리게
    public void Highlight(params int[] keep)
    {
        for (int i = 0; i < faceRenderers.Count; i++)
        {
            bool kept = System.Array.IndexOf(keep, i) >= 0;
            faceRenderers[i].material.color = kept ? currentNet.faces[i].color : dimColor;
        }
    }

    void StartFold(bool folding, float speed)
    {
        if (currentNet == null) return;
        if (foldRoutine != null) StopCoroutine(foldRoutine);
        foldRoutine = StartCoroutine(FoldSequence(folding, foldTimePerFace / speed));
    }

    IEnumerator FoldSequence(bool folding, float timePerFace)
    {
        IsFolding = true;
        ResetColors();

        int count = currentNet.faces.Count;
        for (int k = 1; k < count; k++)
        {
            // 접을 때는 바닥에서 바깥쪽 순서로, 펼 때는 반대 순서로
            int i = folding ? k : count - k;
            float from = angles[i];
            float to = folding ? currentNet.faces[i].foldAngle : 0f;
            if (Mathf.Approximately(from, to)) continue;

            float time = 0f;
            while (time < timePerFace)
            {
                time += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, time / timePerFace);
                SetAngle(i, Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetAngle(i, to);
        }

        if (folding)
        {
            foreach (int i in FindOverlaps()) faceRenderers[i].material.color = overlapColor;
        }
        IsFolding = false;
        foldRoutine = null;
    }

    void SetAngle(int i, float angle)
    {
        angles[i] = angle;
        hinges[i].localRotation = Quaternion.AngleAxis(angle, hingeAxes[i]);
    }

    void SetAllAngles(float t)
    {
        for (int i = 0; i < currentNet.faces.Count; i++)
        {
            if (hinges[i] != null) SetAngle(i, currentNet.faces[i].foldAngle * t);
        }
    }

    // 다 접은 뒤 같은 자리에 겹친 면 찾기 (면 중심이 거의 같으면 겹친 것)
    List<int> FindOverlaps()
    {
        List<int> result = new List<int>();
        int count = currentNet.faces.Count;
        Vector3[] centers = FaceCenters();

        for (int i = 0; i < count; i++)
        {
            for (int j = i + 1; j < count; j++)
            {
                if (Vector3.Distance(centers[i], centers[j]) < unit * 0.2f)
                {
                    if (!result.Contains(i)) result.Add(i);
                    if (!result.Contains(j)) result.Add(j);
                }
            }
        }
        return result;
    }

    // 각 면 중심 위치 (전개도 기준 좌표)
    Vector3[] FaceCenters()
    {
        Vector3[] centers = new Vector3[faceObjects.Count];
        for (int i = 0; i < faceObjects.Count; i++)
        {
            Vector3 world = faceObjects[i].TransformPoint(ToLocal(Centroid(currentNet.faces[i].verts)));
            centers[i] = netRoot.InverseTransformPoint(world);
        }
        return centers;
    }

    void ResetColors()
    {
        for (int i = 0; i < faceRenderers.Count; i++) faceRenderers[i].material.color = currentNet.faces[i].color;
    }

    void Clear()
    {
        if (foldRoutine != null) StopCoroutine(foldRoutine);
        foldRoutine = null;
        IsFolding = false;
        if (netRoot != null) Destroy(netRoot.gameObject);
        faceObjects.Clear();
        hinges.Clear();
        hingeAxes.Clear();
        faceRenderers.Clear();
    }

    GameObject CreateFaceObject(int index, FaceDef f)
    {
        GameObject face = new GameObject("Face " + index);
        MeshFilter filter = face.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = face.AddComponent<MeshRenderer>();
        filter.mesh = CreateFaceMesh(f.verts);

        Material mat = faceMaterial != null ? new Material(faceMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = f.color;
        meshRenderer.material = mat;
        faceRenderers.Add(meshRenderer);
        return face;
    }

    // 다각형 면 메시 (앞뒤 양면, 틈을 주기 위해 중심 쪽으로 살짝 축소)
    Mesh CreateFaceMesh(Vector2[] verts2D)
    {
        int n = verts2D.Length;
        Vector2 center = Centroid(verts2D);
        Vector3[] vertices = new Vector3[n * 2];
        for (int i = 0; i < n; i++)
        {
            Vector2 v = Vector2.Lerp(verts2D[i], center, gap);
            vertices[i] = ToLocal(v);
            vertices[i + n] = ToLocal(v);
        }

        int[] triangles = new int[(n - 2) * 6];
        int t = 0;
        for (int i = 1; i < n - 1; i++)
        {
            // 윗면
            triangles[t++] = 0;
            triangles[t++] = i + 1;
            triangles[t++] = i;
            // 아랫면
            triangles[t++] = n;
            triangles[t++] = n + i;
            triangles[t++] = n + i + 1;
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // 전개도 좌표(2D)를 바닥 평면(XZ) 좌표로 변환
    Vector3 ToLocal(Vector2 p)
    {
        return new Vector3(p.x, 0f, p.y) * unit;
    }

    static Vector2 Centroid(Vector2[] verts)
    {
        Vector2 sum = Vector2.zero;
        foreach (Vector2 v in verts) sum += v;
        return sum / verts.Length;
    }
}
