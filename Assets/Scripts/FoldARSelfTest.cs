#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// 폰 없이 PC에서 돌리는 자동 테스트 (에디터 전용, 앱에는 안 들어감)
// Editor/FoldARSelfTestRunner.cs가 플레이 모드로 들어간 뒤 이 컴포넌트를 붙임
public class FoldARSelfTest : MonoBehaviour
{
    public static string resultPath;
    readonly StringBuilder log = new StringBuilder();
    int fails;

    void Check(bool ok, string name)
    {
        log.AppendLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) fails++;
    }

    IEnumerator Start()
    {
        yield return CubeTests();
        yield return LessonTests();
        yield return TangramTests();
        yield return NetTests();
        log.AppendLine(fails == 0 ? "ALL PASS" : $"{fails} FAILED");
        System.IO.File.WriteAllText(resultPath, log.ToString());
        UnityEditor.EditorApplication.Exit(fails == 0 ? 0 : 1);
    }

    // 모든 전개도: 두께 있는 면으로 만들어지고, 다 접으면 책상 위(아래로 안 꺼짐)에 서는지
    IEnumerator NetTests()
    {
        NetFolder f = new GameObject("TestNet").AddComponent<NetFolder>();
        f.faceMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Face.mat");
        f.shadowMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Shadow.mat");
        List<NetDef> nets = new List<NetDef>();
        nets.AddRange(NetLibrary.ShapeQuestions());
        nets.AddRange(NetLibrary.ChallengeQuestions());
        nets.AddRange(NetLibrary.CubeNets());
        int ok = 0;
        foreach (NetDef net in nets)
        {
            bool good = true;
            try
            {
                f.Build(net);
                f.Fold(20f);   // 빠르게 진짜로 접기 (오목한 입체는 접히면서 들어 올려짐)
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                good = false;
            }
            float wait = 0f;
            while (good && f.IsFolding && wait < 5f) { wait += Time.deltaTime; yield return null; }
            yield return null;
            if (good)
            {
                foreach (MeshFilter mf in f.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || mf.GetComponent<MeshRenderer>() == null) continue;
                    if (mf.name.StartsWith("Face") && (mf.sharedMesh.subMeshCount != 2 || mf.sharedMesh.vertexCount % 6 != 0)) good = false;
                    // 상자(bounds)는 비스듬한 면에서 실제보다 커지므로 꼭짓점을 직접 잼
                    float lowest = float.MaxValue;
                    foreach (Vector3 v in mf.sharedMesh.vertices) lowest = Mathf.Min(lowest, mf.transform.TransformPoint(v).y);
                    if (float.IsNaN(lowest) || lowest < f.transform.position.y - 0.002f)
                    {
                        good = false;
                        log.AppendLine($"  {mf.name} 바닥 {(lowest - f.transform.position.y) * 1000f:0.0}mm");
                    }
                }
            }
            if (good) ok++;
            else Check(false, $"전개도 {net.answer} ({net.faces.Count}면): 두께 면 + 다 접으면 책상 위");
        }
        Check(ok == nets.Count, $"전개도 {nets.Count}개 모두 두께 면으로 접힘, 책상 아래로 안 꺼짐");

        // 큐브 펼쳐 보기: 전개도 한 칸 = 큐브 한 변(12cm)이면 접었을 때 크기가 큐브와 같음
        f.faceSize = 0.12f;
        f.Build(NetLibrary.StartCube());
        f.SetFolded();
        yield return null;
        Bounds all = new Bounds();
        bool first = true;
        foreach (MeshRenderer r in f.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.name.StartsWith("Face")) continue;
            if (first) { all = r.bounds; first = false; } else all.Encapsulate(r.bounds);
        }
        Check(Mathf.Abs(all.size.y - 0.12f) < 0.006f, $"큐브 펼쳐 보기: 접힌 크기 {all.size.y * 100f:0.0}cm = 큐브 12cm");
        Destroy(f.gameObject);
    }

    CubePuzzle NewCube()
    {
        CubePuzzle cube = new GameObject("TestCube").AddComponent<CubePuzzle>();
        cube.Build();
        return cube;
    }

    IEnumerator CubeTests()
    {
        CubePuzzle cube = NewCube();
        Check(cube.IsSolved() && !cube.HasHint, "새 큐브는 맞춰져 있고 힌트 없음");

        // 섞은 뒤 힌트대로만 돌리면 풀림
        for (int trial = 0; trial < 3; trial++)
        {
            yield return cube.Scramble(6, 0.01f);
            Check(!cube.IsSolved(), $"섞으면 안 맞춰짐 #{trial}");
            int guard = 0;
            while (cube.TryGetHint(out Vector3Int m) && guard++ < 50) yield return cube.Turn(m.x, m.y, m.z, 0.01f, true);
            Check(cube.IsSolved() && !cube.HasHint, $"힌트만 따라 하면 풀림 #{trial}");
        }

        // 엉뚱하게 돌려도 힌트를 따라가면 풀림 (가운데 줄 포함)
        yield return cube.Scramble(4, 0.01f);
        yield return cube.Turn(0, 0, 1, 0.01f, true);
        yield return cube.Turn(2, 1, -1, 0.01f, true);
        Check(cube.TryGetHint(out Vector3Int h) && h == new Vector3Int(2, 1, 1), "힌트 = 마지막 수의 반대");
        int g2 = 0;
        while (cube.TryGetHint(out Vector3Int m) && g2++ < 50) yield return cube.Turn(m.x, m.y, m.z, 0.01f, true);
        Check(cube.IsSolved(), "엉뚱한 수 뒤에도 힌트로 풀림");

        // 힌트 보는 중에 다시 만들어도 큐브가 멈추지 않음 (이번에 고친 버그)
        yield return cube.Scramble(2, 0.01f);
        cube.StartCoroutine(cube.ShowHint(1f));
        yield return null;
        Check(cube.IsTurning, "힌트 중에는 IsTurning");
        cube.Build();
        yield return null;
        Check(!cube.IsTurning, "Build 하면 IsTurning 풀림");
        yield return cube.Turn(1, 1, 1, 0.01f, true);
        Check(!cube.IsSolved(), "Build 뒤에도 줄이 돌아감");

        // 큐브 기호 방향 확인: 면을 바깥에서 볼 때 시계 방향
        Color front = cube.ColorAt(new Vector3(0f, 0f, -1.5f));   // 앞면(카메라 쪽) 색
        Color top = cube.ColorAt(new Vector3(0f, 1.5f, 0f));
        cube.Build();
        yield return Run(cube, "R");
        Check(cube.ColorAt(new Vector3(1f, 1.5f, 0f)) == front, "R: 앞면 오른쪽 줄이 위로 올라감");
        cube.Build();
        yield return Run(cube, "U");
        Check(cube.ColorAt(new Vector3(-1.5f, 1f, 0f)) == front, "U: 앞면 윗줄이 왼쪽으로 감");
        cube.Build();
        yield return Run(cube, "F");
        Check(cube.ColorAt(new Vector3(1.5f, 0f, -1f)) == top, "F: 윗면 앞줄이 오른쪽으로 감");

        // 같은 주문 6번 = 제자리 (기호 해석과 회전이 맞는지)
        cube.Build();
        for (int i = 0; i < 6; i++) yield return Run(cube, "R U R' U'");
        Check(cube.IsSolved(), "R U R' U' 6번이면 제자리");
        cube.Build();
        for (int i = 0; i < 6; i++) yield return Run(cube, "R U R' U R U U R'");
        Check(cube.IsSolved(), "작은 물고기 6번이면 제자리");
        Destroy(cube.gameObject);
    }

    IEnumerator Run(CubePuzzle cube, string moves)
    {
        foreach (Vector3Int m in CubeLesson.Parse(moves)) yield return cube.Turn(m.x, m.y, m.z, 0.01f, false);
    }

    // 큐브 맞추기: 8단계 전체를 거꾸로 섞은 큐브에서, 단계마다 따라 하면 그 단계 목표(십자가, 첫 층 ...)가 생기고
    // 다음 단계 목표는 아직 안 된 상태여야 함. 마지막엔 다 맞춰짐
    IEnumerator LessonTests()
    {
        CubePuzzle cube = NewCube();
        cube.Build();
        foreach (Vector3Int m in CubeLesson.ScrambleMoves()) yield return cube.Turn(m.x, m.y, m.z, 0.01f, false);
        Check(!cube.IsSolved(), "큐브 맞추기: 섞인 상태로 시작");
        Check(!cube.FaceletsSolved(CubeLesson.lessons[0].goal), "큐브 맞추기: 처음엔 흰 십자가가 없음");
        for (int i = 0; i < CubeLesson.lessons.Length; i++)
        {
            CubeLesson.Lesson lesson = CubeLesson.lessons[i];
            List<Vector3Int> moves = CubeLesson.Parse(lesson.moves);
            Check(moves.Count == lesson.moves.Split(' ').Length, $"맞추기 {i + 1}: 기호 모두 읽힘");
            foreach (Vector3Int m in moves) yield return cube.Turn(m.x, m.y, m.z, 0.01f, true);
            Check(cube.FaceletsSolved(lesson.goal), $"맞추기 {i + 1}: {lesson.done}");
            if (i + 1 < CubeLesson.lessons.Length)
                Check(!cube.FaceletsSolved(CubeLesson.lessons[i + 1].goal), $"맞추기 {i + 1}: 다음 단계는 아직");
        }
        Check(cube.IsSolved(), "큐브 맞추기: 8단계 뒤 모든 면 완성");
        // 단계 그림 8장이 만들어지는지 (그림은 Builds/stage_art에 저장해서 눈으로 확인)
        string artDir = System.IO.Path.Combine(Application.dataPath, "../Builds/stage_art");
        System.IO.Directory.CreateDirectory(artDir);
        bool art = true;
        for (int i = 0; i < CubeLesson.lessons.Length; i++)
        {
            Sprite sp = CubeStageArt.Make("test" + i, CubeLesson.lessons[i].goal, CubeLesson.lessons[i].whiteUp);
            art &= sp != null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(artDir, $"stage{i + 1}.png"), sp.texture.EncodeToPNG());
        }
        Check(art, "큐브 맞추기: 단계 그림 8장");
        Destroy(cube.gameObject);
    }

    IEnumerator TangramTests()
    {
        TangramPuzzle t = new GameObject("TestTangram").AddComponent<TangramPuzzle>();
        t.Build();
        for (int li = 0; li < TangramPuzzle.levels.Length; li++)
        {
            t.StartLevel(li);
            TangramPuzzle.Level level = t.Current;
            Check(t.UsedCount == level.slots.Length, $"칠교 {li + 1}: 쓰는 조각 수 = 자리 수");

            // 처음 늘어놓은 조각끼리 안 겹침 (원으로 대강), 정답 각도가 아님
            List<TangramPuzzle.Piece> used = new List<TangramPuzzle.Piece>();
            foreach (TangramPuzzle.Piece p in t.Pieces) if (p.used) used.Add(p);
            bool apart = true;
            for (int a = 0; a < used.Count; a++)
                for (int b = a + 1; b < used.Count; b++)
                    if (Vector3.Distance(used[a].transform.localPosition, used[b].transform.localPosition) < 0.06f) apart = false;
            Check(apart, $"칠교 {li + 1}: 처음 조각들이 떨어져 있음");

            // 각도가 90도 틀리게 정답 자리에 놓으면 안 붙고 "거의" 알림 (45도까지는 자석이 돌려서 붙여 줌)
            bool near = false;
            t.onNearMiss = () => near = true;
            TangramPuzzle.Piece first = used[0];
            int slot0 = System.Array.FindIndex(level.slots, s => s.kind == first.kind);
            first.rot = (level.slots[slot0].rot + 2) % 8;
            first.transform.localRotation = Quaternion.Euler(0f, -45f * first.rot, 0f);
            first.transform.localPosition = t.SlotPosition(slot0);
            Check(!t.TrySnap(first, true) && near, $"칠교 {li + 1}: 각도가 많이 틀리면 안 붙고 격려 문구");

            // 같은 종류는 뒤에서부터 자리에 넣음 (같은 모양 조각 바꿔 놓기 확인), 대칭 각도로 넣음
            for (int si = level.slots.Length - 1; si >= 0; si--)
            {
                TangramPuzzle.Slot s = level.slots[si];
                TangramPuzzle.Piece p = null;
                for (int k = used.Count - 1; k >= 0; k--) if (!used[k].placed && used[k].kind == s.kind) { p = used[k]; break; }
                int sym = s.kind == TangramPuzzle.Kind.Square ? 2 : s.kind == TangramPuzzle.Kind.Para ? 4 : 0;
                if (si % 2 == 1) sym += 1;   // 홀수 자리는 45도 어긋나게: 자석이 돌려서 붙여야 함
                p.rot = (s.rot + sym) % 8;
                p.transform.localRotation = Quaternion.Euler(0f, -45f * p.rot, 0f);
                p.transform.localPosition = t.SlotPosition(si) + new Vector3(0.012f, 0f, -0.01f);   // 1.6cm 어긋남
                Check(t.TrySnap(p), $"칠교 {li + 1}: {s.kind} 자리 {si}에 붙음");
            }
            Check(t.IsSolved, $"칠교 {li + 1}: 다 맞춤");
        }
        // 다 맞추면 입체로 솟아오름: 바닥은 책상에 붙은 채 높이 riseHeight
        yield return t.RiseUp();
        bool risen = t.Risen;
        foreach (TangramPuzzle.Piece p in t.Pieces)
        {
            if (!p.used) continue;
            Bounds b = p.transform.GetComponent<MeshRenderer>().bounds;
            float bottom = t.transform.InverseTransformPoint(b.min).y, top = t.transform.InverseTransformPoint(b.max).y;
            risen &= Mathf.Abs(bottom) < 0.002f && Mathf.Abs(top - t.riseHeight) < 0.003f;
        }
        Check(risen, "칠교: 다 맞추면 바닥은 붙은 채 5cm 입체로 솟음");
        // 5cm 떨어지면 안 붙음
        t.StartLevel(0);
        TangramPuzzle.Piece q = null;
        foreach (TangramPuzzle.Piece p in t.Pieces) if (p.used) { q = p; break; }
        int qs = System.Array.FindIndex(t.Current.slots, s => s.kind == q.kind);
        q.rot = t.Current.slots[qs].rot;
        q.transform.localRotation = Quaternion.Euler(0f, -45f * q.rot, 0f);
        q.transform.localPosition = t.SlotPosition(qs) + new Vector3(0.05f, 0f, 0f);
        Check(!t.TrySnap(q), "칠교: 5cm 떨어지면 안 붙음");
        Destroy(t.gameObject);
    }
}
#endif
