using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 전개도를 3D 면으로 만들고, 경첩을 회전시켜 접고 펴는 스크립트
// 면 계층 구조: 바닥 면 -> 경첩 -> 자식 면 -> 경첩 -> 손자 면 ...
// 부모 면이 회전하면 자식 면도 함께 따라 움직임 (5주차 기하변환 계층 구조)
public class NetFolder : MonoBehaviour
{
    public Material faceMaterial;
    public Material shadowMaterial;        // 책상 위 부드러운 그림자
    public float faceSize = 0.11f;         // 전개도 한 칸의 실제 크기 (미터)
    public float thickness = 0.0024f;      // 면 두께: 두꺼운 종이판처럼 보이게 (2.4mm)
    public Material edgeMaterial;          // 면 옆면(종이 단면) 색. 없으면 크림색으로 만듦
    public float maxNetSize = 0.45f;       // 펼친 전개도가 폰 화면에 들어가도록 최대 크기 제한 (미터)
    public float foldTimePerFace = 0.45f;  // 면 하나가 접히는 시간
    public float maxFoldTime = 4.5f;       // 면이 많아도 전체 접기는 이 시간 안에
    public float gap = 0.03f;              // 면 사이 틈 (종이 조각처럼 보이게)
    public float popScale = 1.2f;          // 정답일 때 커지는 비율
    public Color overlapColor = new Color(0.9f, 0.2f, 0.2f);
    public Color dimColor = new Color(0.85f, 0.85f, 0.85f);

    NetDef currentNet;
    Transform netRoot;
    readonly List<Transform> faceObjects = new List<Transform>();
    readonly List<Transform> hinges = new List<Transform>();
    readonly List<Vector3> hingeAxes = new List<Vector3>();
    readonly List<Renderer> faceRenderers = new List<Renderer>();
    readonly List<Mesh> faceMeshes = new List<Mesh>();
    float[] angles;
    Coroutine foldRoutine;
    readonly Dictionary<int, Coroutine> faceRoutines = new Dictionary<int, Coroutine>();   // 톡톡 접기 중인 면
    float unit;                            // 이번 전개도에 실제로 쓰는 한 칸 크기

    // 전개도판 위치 효과: 오목한 입체가 책상 아래로 들어가지 않게 들어 올리기, 시작 큐브 통통 튀기, 정답 커지기
    Vector3 rootBase;
    float liftHeight;
    float liftProgress;
    float bounce;
    float scale = 1f;
    Vector3 scalePivot;
    float currentGap;

    SoftShadow shadow;

    public bool IsFolding { get; private set; }
    public bool Idle { get; set; }         // 시작 큐브가 통통 튀는 중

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

        // 큰 전개도(도넛, 원기둥 등)는 책상 위에 들어가도록 한 칸 크기를 줄임
        float extent = Mathf.Max(max.x - min.x, max.y - min.y);
        unit = Mathf.Min(faceSize, maxNetSize / extent);

        netRoot = new GameObject("Net").transform;
        netRoot.SetParent(transform, false);
        if (shadow == null) shadow = SoftShadow.Create(transform, netRoot, shadowMaterial);
        shadow.SetTarget(netRoot);
        rootBase = -ToLocal((min + max) * 0.5f) + Vector3.up * (0.003f + thickness * 0.5f);
        currentGap = gap;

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

        // 뾰족 큐브처럼 오목한 입체는 다 접으면 책상 아래로 내려가므로, 접히는 만큼 들어 올림
        SetAllAngles(1f);
        float lowest = 0f;
        foreach (Transform face in faceObjects)
        {
            foreach (Vector3 v in face.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                lowest = Mathf.Min(lowest, netRoot.InverseTransformPoint(face.TransformPoint(v)).y);
            }
        }
        liftHeight = -lowest;
        SetAllAngles(0f);
    }

    void Update()
    {
        if (netRoot == null) return;
        bounce = Idle ? 0.015f * Mathf.Abs(Mathf.Sin(Time.time * 4f)) : 0f;
        UpdateRoot();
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

    // 정답! 면 사이 틈이 닫히며 하나로 합쳐지고, 통 커지면서 별이 튀어나옴
    public void Celebrate()
    {
        if (currentNet == null) return;
        if (foldRoutine != null) StopCoroutine(foldRoutine);
        foldRoutine = StartCoroutine(CelebrateSequence());
    }

    IEnumerator CelebrateSequence()
    {
        IsFolding = true;

        // 바닥 가운데를 기준으로 커지게 (책상에 붙은 채로)
        Vector3 center = Vector3.zero;
        foreach (Vector3 c in FaceCenters()) center += c;
        center /= faceObjects.Count;
        Vector3 rootPos = rootBase + Vector3.up * (liftHeight * liftProgress);
        scalePivot = rootPos + new Vector3(center.x, 0f, center.z);

        float time = 0f;
        const float duration = 0.6f;
        bool burst = false;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);
            ApplyGap(Mathf.Lerp(gap, 0f, Mathf.SmoothStep(0f, 1f, t * 2f)));
            // 살짝 넘쳤다가 돌아오는 탄성
            scale = 1f + (popScale - 1f) * EaseOutBack(t);
            if (!burst && t > 0.35f)
            {
                burst = true;
                Bounds b = WorldBounds();
                StarBurst.Spawn(b.center + Vector3.up * b.extents.y, Mathf.Max(b.extents.x, b.extents.z), faceMaterial);
            }
            yield return null;
        }
        ApplyGap(0f);
        scale = popScale;

        IsFolding = false;
        foldRoutine = null;
    }

    // 화면을 누른 곳이 지금 입체 위인지 (시작 큐브 누르기용)
    public bool HitTest(Vector2 screenPos, Camera cam)
    {
        if (netRoot == null || cam == null) return false;
        Bounds b = WorldBounds();
        Vector3 center = cam.WorldToScreenPoint(b.center);
        if (center.z < 0f) return false;
        Vector3 edge = cam.WorldToScreenPoint(b.center + cam.transform.right * b.extents.magnitude);
        float radius = Vector2.Distance(center, edge) * 1.4f;   // 아이 손가락도 잘 맞게 넉넉히
        return Vector2.Distance(center, screenPos) < radius;
    }

    // 3x3 큐브 펼쳐 보기: 정육면체 전개도의 각 면에 큐브 색 그대로 3x3 스티커를 붙임
    // colorAt: 큐브 겉면의 점(조각 단위, 예: 윗면 가운데 = (0, 1.5, 0))의 색
    public void AddCubeStickers(System.Func<Vector3, Color> colorAt)
    {
        SetAllAngles(1f);
        Vector3[] centers = FaceCenters();
        Vector3 cubeCenter = Vector3.zero;
        foreach (Vector3 c in centers) cubeCenter += c;
        cubeCenter /= centers.Length;
        float cell = unit / 3f;

        for (int i = 0; i < faceObjects.Count; i++)
        {
            // 접힌 상태에서 이 면이 큐브의 어느 쪽인지 (바깥 방향)
            Vector3 n = Snap(centers[i] - cubeCenter);
            Vector3 u = Mathf.Abs(n.x) > 0.5f ? Vector3.up : Vector3.right;
            Vector3 v = Vector3.Cross(n, u);
            for (int a = -1; a <= 1; a++)
            {
                for (int b = -1; b <= 1; b++)
                {
                    Vector3 surface = n * 1.5f + u * a + v * b;
                    Vector3 local = faceObjects[i].InverseTransformPoint(netRoot.TransformPoint(cubeCenter + surface * cell));
                    AddSticker(faceObjects[i], new Vector2(local.x, local.z), cell * 0.84f, colorAt(surface));
                }
            }
        }
        SetAllAngles(0f);
    }

    public void ClearNet()
    {
        Clear();
    }

    void AddSticker(Transform face, Vector2 center, float size, Color color)
    {
        GameObject sticker = new GameObject("Sticker");
        sticker.transform.SetParent(face, false);
        float h = size * 0.5f;
        Vector3[] vertices = new Vector3[8];
        Vector2[] corners = { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };
        for (int k = 0; k < 4; k++)
        {
            // 면 앞뒤 양쪽에 살짝 띄워서 붙임 (접혔을 때 바깥, 펼쳤을 때 위에서 보이게)
            vertices[k] = new Vector3(center.x + corners[k].x, 0.0015f, center.y + corners[k].y);
            vertices[k + 4] = new Vector3(center.x + corners[k].x, -0.0015f, center.y + corners[k].y);
        }
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 4, 5, 6, 4, 6, 7 };
        mesh.RecalculateNormals();
        sticker.AddComponent<MeshFilter>().mesh = mesh;
        Material mat = faceMaterial != null ? new Material(faceMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Paint(mat, color);
        sticker.AddComponent<MeshRenderer>().material = mat;
    }

    static Vector3 Snap(Vector3 v)
    {
        Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        if (a.x >= a.y && a.x >= a.z) return new Vector3(Mathf.Sign(v.x), 0f, 0f);
        if (a.y >= a.z) return new Vector3(0f, Mathf.Sign(v.y), 0f);
        return new Vector3(0f, 0f, Mathf.Sign(v.z));
    }

    // 톡톡 직접 접기: 화면에서 누른 면 번호 (바닥 면이나 빈 곳이면 -1)
    // 각 면의 로컬 평면(y = 0)과 터치 광선이 만나는 점이 면 다각형 안에 있는지 확인
    public int FaceAt(Vector2 screenPos, Camera cam)
    {
        if (netRoot == null || cam == null) return -1;
        Ray ray = cam.ScreenPointToRay(screenPos);
        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < faceObjects.Count; i++)
        {
            Transform face = faceObjects[i];
            Vector3 o = face.InverseTransformPoint(ray.origin);
            Vector3 d = face.InverseTransformPoint(ray.origin + ray.direction) - o;
            if (Mathf.Abs(d.y) < 1e-6f) continue;
            float s = -o.y / d.y;
            if (s <= 0f) continue;
            Vector3 hit = o + d * s;
            if (!InsidePolygon(new Vector2(hit.x, hit.z) / unit, currentNet.faces[i].verts)) continue;
            float distance = Vector3.Distance(face.TransformPoint(hit), ray.origin);
            if (distance < bestDistance)
            {
                best = i;
                bestDistance = distance;
            }
        }
        return best > 0 ? best : -1;
    }

    // 면 하나만 접거나 다시 펴기 (톡 누를 때마다 번갈아)
    public void ToggleFace(int i)
    {
        if (currentNet == null || i <= 0 || i >= angles.Length || IsFolding) return;
        if (faceRoutines.TryGetValue(i, out Coroutine running)) StopCoroutine(running);
        float to = Mathf.Abs(angles[i]) < Mathf.Abs(currentNet.faces[i].foldAngle) * 0.5f ? currentNet.faces[i].foldAngle : 0f;
        faceRoutines[i] = StartCoroutine(FoldOneFace(i, to));
    }

    IEnumerator FoldOneFace(int i, float to)
    {
        float from = angles[i];
        for (float time = 0f; time < foldTimePerFace; time += Time.deltaTime)
        {
            SetAngle(i, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, time / foldTimePerFace)));
            yield return null;
        }
        SetAngle(i, to);
        faceRoutines.Remove(i);
    }

    // 모든 면이 끝까지 접혔는지 (움직이는 중인 면이 없을 때만)
    public bool AllFolded()
    {
        if (currentNet == null || faceRoutines.Count > 0) return false;
        for (int i = 1; i < angles.Length; i++)
        {
            if (!Mathf.Approximately(angles[i], currentNet.faces[i].foldAngle)) return false;
        }
        return true;
    }

    // 겹친 면을 빨갛게 칠하고 개수 반환
    public int MarkOverlaps()
    {
        List<int> overlaps = FindOverlaps();
        foreach (int i in overlaps) Paint(faceRenderers[i].material, overlapColor);
        return overlaps.Count;
    }

    static bool InsidePolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
            {
                inside = !inside;
            }
        }
        return inside;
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
            Paint(faceRenderers[i].material, kept ? currentNet.faces[i].color : dimColor);
        }
    }

    void StartFold(bool folding, float speed)
    {
        if (currentNet == null) return;
        if (foldRoutine != null) StopCoroutine(foldRoutine);
        foreach (Coroutine c in faceRoutines.Values) StopCoroutine(c);
        faceRoutines.Clear();
        // 면이 많은 전개도(뾰족 큐브 24면)도 너무 오래 걸리지 않게
        float timePerFace = Mathf.Min(foldTimePerFace, maxFoldTime / Mathf.Max(1, currentNet.faces.Count - 1));
        foldRoutine = StartCoroutine(FoldSequence(folding, timePerFace / speed));
    }

    IEnumerator FoldSequence(bool folding, float timePerFace)
    {
        IsFolding = true;
        ResetColors();

        // 정답 효과로 커져 있으면 먼저 원래대로
        if (scale != 1f || currentGap != gap)
        {
            float startScale = scale, startGap = currentGap;
            for (float time = 0f; time < 0.3f; time += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, time / 0.3f);
                scale = Mathf.Lerp(startScale, 1f, t);
                ApplyGap(Mathf.Lerp(startGap, gap, t));
                yield return null;
            }
            scale = 1f;
            ApplyGap(gap);
        }

        int count = currentNet.faces.Count;
        for (int k = 1; k < count; k++)
        {
            // 접을 때는 바닥에서 바깥쪽 순서로, 펼 때는 반대 순서로
            int i = folding ? k : count - k;
            float from = angles[i];
            float to = folding ? currentNet.faces[i].foldAngle : 0f;
            if (Mathf.Approximately(from, to)) continue;
            Sfx.Play("fold", 0.35f);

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
            foreach (int i in FindOverlaps()) Paint(faceRenderers[i].material, overlapColor);
        }
        IsFolding = false;
        foldRoutine = null;
    }

    void SetAngle(int i, float angle)
    {
        angles[i] = angle;
        hinges[i].localRotation = Quaternion.AngleAxis(angle, hingeAxes[i]);
        UpdateLift();
    }

    void SetAllAngles(float t)
    {
        for (int i = 0; i < currentNet.faces.Count; i++)
        {
            if (hinges[i] != null) SetAngle(i, currentNet.faces[i].foldAngle * t);
        }
    }

    // 접힌 정도(0~1)만큼 전개도판을 들어 올림
    void UpdateLift()
    {
        float sum = 0f;
        int count = 0;
        for (int i = 0; i < angles.Length; i++)
        {
            if (hinges.Count <= i || hinges[i] == null) continue;
            sum += angles[i] / currentNet.faces[i].foldAngle;
            count++;
        }
        liftProgress = count > 0 ? sum / count : 0f;
        UpdateRoot();
    }

    void UpdateRoot()
    {
        Vector3 pos = rootBase + Vector3.up * (liftHeight * liftProgress + bounce);
        if (scale != 1f) pos = scalePivot + (pos - scalePivot) * scale;
        netRoot.localPosition = pos;
        netRoot.localScale = Vector3.one * scale;
    }

    // 면 사이 틈 크기를 바꿔 면 메시를 다시 만듦 (0이면 틈 없이 하나로 붙음)
    void ApplyGap(float g)
    {
        currentGap = g;
        for (int i = 0; i < faceMeshes.Count; i++)
        {
            faceMeshes[i].vertices = FaceVertices(currentNet.faces[i].verts, g);
            faceMeshes[i].RecalculateBounds();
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

    public Bounds WorldBounds()
    {
        Bounds b = faceRenderers[0].bounds;
        foreach (Renderer r in faceRenderers) b.Encapsulate(r.bounds);
        return b;
    }

    void ResetColors()
    {
        for (int i = 0; i < faceRenderers.Count; i++) Paint(faceRenderers[i].material, currentNet.faces[i].color);
    }

    void Clear()
    {
        if (foldRoutine != null) StopCoroutine(foldRoutine);
        foldRoutine = null;
        foreach (Coroutine c in faceRoutines.Values) StopCoroutine(c);
        faceRoutines.Clear();
        IsFolding = false;
        Idle = false;
        bounce = 0f;
        scale = 1f;
        liftProgress = 0f;
        if (netRoot != null) Destroy(netRoot.gameObject);
        faceObjects.Clear();
        hinges.Clear();
        hingeAxes.Clear();
        faceRenderers.Clear();
        faceMeshes.Clear();
    }

    GameObject CreateFaceObject(int index, FaceDef f)
    {
        GameObject face = new GameObject("Face " + index);
        MeshFilter filter = face.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = face.AddComponent<MeshRenderer>();
        filter.mesh = CreateFaceMesh(f.verts);
        faceMeshes.Add(filter.mesh);

        Material mat = faceMaterial != null ? new Material(faceMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Paint(mat, f.color);
        meshRenderer.materials = new[] { mat, EdgeMaterial() };   // 0: 앞뒤 면, 1: 옆면(종이 단면)
        faceRenderers.Add(meshRenderer);
        return face;
    }

    // 면 색 칠하기: 자기 색으로 살짝 빛나게 해서 어두운 방에서도 그림자처럼 칙칙해지지 않음
    static void Paint(Material mat, Color color)
    {
        mat.color = color;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * 0.25f);
    }

    Material EdgeMaterial()
    {
        if (edgeMaterial == null)
        {
            edgeMaterial = faceMaterial != null ? new Material(faceMaterial) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Paint(edgeMaterial, new Color(1f, 0.97f, 0.9f));
        }
        return edgeMaterial;
    }

    // 다각형 면 메시: 두께 있는 판 (앞뒤 면 + 옆면 띠), 틈을 주기 위해 중심 쪽으로 살짝 축소
    // 정점 순서: [0, n) 한쪽 면, [n, 2n) 반대쪽 면, [2n, 6n) 옆면 (모서리마다 4개, 모서리가 또렷하게 따로 둠)
    Mesh CreateFaceMesh(Vector2[] verts2D)
    {
        int n = verts2D.Length;
        int[] caps = new int[(n - 2) * 6];
        int t = 0;
        for (int i = 1; i < n - 1; i++)
        {
            // 한쪽 면
            caps[t++] = 0;
            caps[t++] = i + 1;
            caps[t++] = i;
            // 반대쪽 면
            caps[t++] = n;
            caps[t++] = n + i;
            caps[t++] = n + i + 1;
        }

        Vector3[] vertices = FaceVertices(verts2D, gap);
        Vector3 center = ToLocal(Centroid(verts2D));
        int[] sides = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            int a = 2 * n + i * 4;
            // 바깥을 보도록 감는 방향을 고름
            Vector3 normal = Vector3.Cross(vertices[a + 1] - vertices[a], vertices[a + 2] - vertices[a]);
            Vector3 outward = (vertices[a] + vertices[a + 1]) * 0.5f - center;
            outward.y = 0f;
            bool flip = Vector3.Dot(normal, outward) < 0f;
            int[] quad = flip ? new[] { a, a + 2, a + 1, a, a + 3, a + 2 } : new[] { a, a + 1, a + 2, a, a + 2, a + 3 };
            System.Array.Copy(quad, 0, sides, i * 6, 6);
        }

        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.subMeshCount = 2;
        mesh.SetTriangles(caps, 0);
        mesh.SetTriangles(sides, 1);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    Vector3[] FaceVertices(Vector2[] verts2D, float g)
    {
        int n = verts2D.Length;
        Vector2 center = Centroid(verts2D);
        Vector3[] vertices = new Vector3[n * 6];
        Vector3[] ring = new Vector3[n];
        for (int i = 0; i < n; i++) ring[i] = ToLocal(Vector2.Lerp(verts2D[i], center, g));

        // 첫 번째 면 삼각형(0, 2, 1)이 위를 보면 그쪽을 위(+두께/2)로
        float h = thickness * 0.5f;
        if (n >= 3 && Vector3.Cross(ring[2] - ring[0], ring[1] - ring[0]).y < 0f) h = -h;
        for (int i = 0; i < n; i++)
        {
            vertices[i] = ring[i] + Vector3.up * h;
            vertices[i + n] = ring[i] - Vector3.up * h;
            int a = 2 * n + i * 4;
            int j = (i + 1) % n;
            vertices[a] = ring[i] + Vector3.up * h;
            vertices[a + 1] = ring[j] + Vector3.up * h;
            vertices[a + 2] = ring[j] - Vector3.up * h;
            vertices[a + 3] = ring[i] - Vector3.up * h;
        }
        return vertices;
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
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
