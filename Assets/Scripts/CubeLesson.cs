using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 큐브 맞추기 가이드: 섞인 큐브를 초급 해법 순서 8단계로 앱이 직접 맞춰 보여 줌
// 앱이 8단계 정답 순서를 먼저 정하고, 다 맞춘 큐브에서 그 전체를 거꾸로 돌려 섞음
// 그래서 1단계 뒤에는 진짜 흰 십자가, 3단계 뒤에는 진짜 1층이 생기고, 8단계 뒤에는 다 맞춰짐
// 단계마다: 앱이 천천히 보여 줌 -> 되돌림 -> 아이가 주황 화살표를 따라 돌림
public class CubeLesson : MonoBehaviour
{
    public CubePuzzle puzzle;
    public QuizUI ui;
    public float demoTurnTime = 0.7f;   // 보여 줄 때 한 번 돌리는 시간 (천천히)
    public float setupTurnTime = 0.15f;

    public class Lesson
    {
        public string title, tip, done, moves;
        public bool whiteUp;   // 흰 면 단계는 큐브를 뒤집어 흰 면이 위로 보이게
        public System.Func<Vector3Int, Vector3Int, bool> goal;   // 이 단계가 끝나면 제자리 색이어야 하는 칸
        public Lesson(string title, string tip, string done, string moves, bool whiteUp, System.Func<Vector3Int, Vector3Int, bool> goal)
        { this.title = title; this.tip = tip; this.done = done; this.moves = moves; this.whiteUp = whiteUp; this.goal = goal; }
    }

    // 실제 큐브 맞추기 순서. moves는 큐브 기호 (R = 오른쪽 줄, U = 윗줄, F = 앞면, ' = 반대로)
    // 흰 면 = 아래(y = -1), 노란 면 = 위(y = 1). 뒤 단계의 동작은 앞 단계에서 맞춘 칸을 건드리지 않음 (Sim/cubesim으로 확인)
    public static readonly Lesson[] lessons =
    {
        new Lesson("십자 맞추기", "흰 면에 십자 모양을 만들어요", "흰 십자 완성!", "F F R R", true,
            (c, n) => c.y == -1 && Mathf.Abs(c.x) + Mathf.Abs(c.z) <= 1 && n == Vector3Int.down),
        new Lesson("십자 옆 색 맞추기", "십자 조각의 옆 색을 가운데 색과 맞춰요", "십자 옆 색 완성!", "F F B B U U F F B B", true,
            (c, n) => c.y == -1 && Mathf.Abs(c.x) + Mathf.Abs(c.z) <= 1),
        new Lesson("1층 코너", "큐브를 뒤집고, 귀퉁이를 넣어요", "1층 완성!", "R U R' U'", false,
            (c, n) => c.y == -1),
        new Lesson("2층", "윗줄 조각을 가운데 줄로 보내요", "2층 완성!", "U R U' R' U' F' U F", false,
            (c, n) => c.y <= 0),
        new Lesson("윗면 십자", "노란 십자를 만들어요", "윗면 십자 완성!", "F R U R' U' F'", false,
            (c, n) => c.y <= 0 || (n == Vector3Int.up && Mathf.Abs(c.x) + Mathf.Abs(c.z) <= 1)),
        new Lesson("윗면", "윗면을 모두 노랗게 만들어요", "윗면 완성!", "R U R' U R U U R'", false,
            (c, n) => c.y <= 0 || n == Vector3Int.up),
        new Lesson("3층 코너", "귀퉁이 자리를 맞춰요", "3층 코너 완성!", "R' F R' B B R F' R' B B R R", false,
            (c, n) => c.y <= 0 || n == Vector3Int.up || (Mathf.Abs(c.x) == 1 && Mathf.Abs(c.z) == 1)),
        new Lesson("3층 엣지", "남은 모서리 자리를 맞춰요", "모든 면 완성!", "R U' R U R U R U' R' U' R R", false,
            (c, n) => true),
    };

    // 다 맞춘 큐브에서 8단계 전체를 거꾸로 돌린 순서 = 섞는 순서
    public static List<Vector3Int> ScrambleMoves()
    {
        List<Vector3Int> all = new List<Vector3Int>();
        foreach (Lesson l in lessons) all.AddRange(Parse(l.moves));
        List<Vector3Int> scramble = new List<Vector3Int>();
        for (int i = all.Count - 1; i >= 0; i--) scramble.Add(Inverse(all[i]));
        return scramble;
    }

    int index;
    int step;                 // 아이가 지금까지 맞게 돌린 횟수
    List<Vector3Int> moves;   // (axis, layer, sign)
    bool built;
    bool busy;
    bool practicing;
    bool done;

    void Start()
    {
        ui.onLessonReplay = () => { if (!busy) StartCoroutine(Replay()); };
        ui.onLessonHint = () =>
        {
            if (busy || !practicing || puzzle.IsTurning || step >= moves.Count) return;
            puzzle.HideArrow();
            StartCoroutine(HintThenArrow());
        };
        ui.onLessonNext = () =>
        {
            if (busy) return;
            bool restart = index == lessons.Length - 1;
            index = (index + 1) % lessons.Length;
            StartCoroutine(restart ? NewGame() : StartLesson());
        };
    }

    // NetPlacer가 책상 위에 놓았을 때
    public void OnPlaced()
    {
        if (built) return;
        built = true;
        puzzle.onPlayerTurn = OnPlayerTurn;
        StartCoroutine(NewGame());
    }

    // 새 큐브를 만들고 흰 면이 위로 오게 뒤집은 뒤, 8단계 전체를 거꾸로 돌려 섞음
    IEnumerator NewGame()
    {
        busy = true;
        practicing = false;
        done = false;
        index = 0;
        moves = null;
        puzzle.Locked = true;
        ui.HideFeedback();
        ui.SetResult("", Color.white);
        ui.HideLessonPanel();
        puzzle.Build();
        puzzle.Root.localRotation = WhiteUpRotation;
        UpdateStatus();
        ui.SetQuestion("큐브 모든 면 맞추기");
        puzzle.SetFocus(null);
        ui.ShowStagePicture(null);
        ui.SetDetail("섞는 걸 잘 보세요!");
        yield return new WaitForSeconds(0.8f);
        foreach (Vector3Int m in ScrambleMoves()) yield return puzzle.Turn(m.x, m.y, m.z, setupTurnTime, false);
        yield return StartLesson();
    }

    static readonly Quaternion WhiteUpRotation = Quaternion.AngleAxis(180f, Vector3.forward);   // 앞면은 그대로, 위아래만 바뀜

    // 흰 면 단계가 끝나면 큐브를 천천히 뒤집어 노란 면이 위로 오게
    IEnumerator FlipTo(Quaternion target)
    {
        Quaternion from = puzzle.Root.localRotation;
        if (Quaternion.Angle(from, target) < 1f) yield break;
        ui.SetGuide("큐브를 뒤집어요! 이제 노란 면이 위로", Icons.Kind.Arrows);
        Sfx.Play("turn", 0.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
        {
            puzzle.Root.localRotation = Quaternion.Slerp(from, target, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        puzzle.Root.localRotation = target;
        yield return new WaitForSeconds(0.4f);
    }

    // "R U R' U'" -> (axis, layer, sign) 목록
    // 각 면을 그 면 바깥에서 봤을 때 시계 방향이 기본. 앞면(F) = 카메라 쪽(-z)
    public static List<Vector3Int> Parse(string text)
    {
        List<Vector3Int> list = new List<Vector3Int>();
        foreach (string token in text.Split(' '))
        {
            if (token.Length == 0) continue;
            Vector3Int m;
            switch (token[0])
            {
                case 'R': m = new Vector3Int(0, 1, 1); break;
                case 'L': m = new Vector3Int(0, -1, -1); break;
                case 'U': m = new Vector3Int(1, 1, 1); break;
                case 'D': m = new Vector3Int(1, -1, -1); break;
                case 'F': m = new Vector3Int(2, -1, -1); break;
                case 'B': m = new Vector3Int(2, 1, 1); break;
                default: continue;
            }
            if (token.EndsWith("'")) m.z = -m.z;
            list.Add(m);
        }
        return list;
    }

    static Vector3Int Inverse(Vector3Int m) => new Vector3Int(m.x, m.y, -m.z);

    IEnumerator StartLesson()
    {
        busy = true;
        practicing = false;
        done = false;
        puzzle.Locked = true;
        puzzle.HideArrow();
        ui.HideFeedback();
        ui.SetResult("", Color.white);
        ui.HideLessonPanel();
        Lesson lesson = lessons[index];
        moves = Parse(lesson.moves);
        step = 0;
        UpdateStatus();
        ui.SetQuestion($"{index + 1}단계: {lesson.title}");
        ui.SetDetail(lesson.tip);
        puzzle.SetFocus(lesson.goal);   // 그림 가이드처럼: 이번 단계 목표 조각만 색, 나머지는 회색
        ui.ShowStagePicture(CubeStageArt.Make("stage" + index, lesson.goal, lesson.whiteUp), lesson.title);

        yield return FlipTo(lesson.whiteUp ? WhiteUpRotation : Quaternion.identity);
        yield return new WaitForSeconds(0.4f);
        // 가이드: 앱이 "이렇게 하는 거야"를 직접 돌려 보여 주고, 돌린 그대로 다음 단계로 이어감 (완성까지)
        yield return Demo(false);
        step = moves.Count;
        busy = false;
        Finish();
    }

    // 앱이 천천히 보여 주기: 화살표 + 살짝 흔들기 -> 천천히 돌리기
    IEnumerator Demo(bool undo = true)
    {
        ui.SetGuide("잘 보세요!", Icons.Kind.Star);
        yield return new WaitForSeconds(0.8f);
        for (int i = 0; i < moves.Count; i++)
        {
            Vector3Int m = moves[i];
            ui.SetDetail($"{i + 1}번째 / 모두 {moves.Count}번");
            yield return puzzle.ShowMove(m.x, m.y, m.z, 0.9f);
            yield return puzzle.Turn(m.x, m.y, m.z, demoTurnTime, false);
            yield return new WaitForSeconds(0.25f);
        }
        if (!undo)
        {
            ui.SetGuide("");
            yield break;
        }
        ui.SetGuide("이제 되돌릴게요. 직접 해 봐요!", Icons.Kind.Arrows);
        yield return new WaitForSeconds(0.8f);
        for (int i = moves.Count - 1; i >= 0; i--)
        {
            Vector3Int m = Inverse(moves[i]);
            yield return puzzle.Turn(m.x, m.y, m.z, setupTurnTime, false);
        }
    }

    void BeginPractice()
    {
        step = 0;
        practicing = true;
        busy = false;
        puzzle.Locked = false;
        ui.SetGuide("");
        ui.SetDetail("화살표 쪽으로 돌려 봐요");
        ui.ShowLessonPanel(false);
        ShowStepArrow();
        UpdateStatus();
    }

    void ShowStepArrow()
    {
        if (step >= moves.Count) return;
        Vector3Int m = moves[step];
        puzzle.ShowArrow(m.x, m.y, m.z);
    }

    IEnumerator HintThenArrow()
    {
        Vector3Int m = moves[step];
        yield return puzzle.ShowMove(m.x, m.y, m.z, 1.2f);
        if (practicing) ShowStepArrow();
    }

    void OnPlayerTurn()
    {
        if (!practicing || done) return;
        Vector3Int turned = puzzle.LastTurn;
        if (turned == moves[step])
        {
            step++;
            UpdateStatus();
            puzzle.HideArrow();
            if (step >= moves.Count)
            {
                Finish();
                return;
            }
            Sfx.Play("snap", 0.6f, 1f + 0.06f * step);   // 맞게 돌릴수록 음이 조금씩 올라감
            Haptics.Tap(15);
            ui.SetDetail($"좋아요! {step + 1}번째 / 모두 {moves.Count}번");
            ShowStepArrow();
        }
        else
        {
            // 틀리면 혼내지 않고 앱이 되돌려 줌
            StartCoroutine(UndoWrong(turned));
        }
    }

    IEnumerator UndoWrong(Vector3Int turned)
    {
        busy = true;
        puzzle.Locked = true;
        puzzle.HideArrow();
        Sfx.Play("wrong", 0.5f);
        ui.SetDetail("앗, 다른 줄이에요. 되돌려 줄게요");
        yield return new WaitForSeconds(0.4f);
        yield return puzzle.Turn(turned.x, turned.y, -turned.z, 0.3f, false);
        ui.SetDetail("주황 화살표 쪽으로 돌려 봐요");
        ShowStepArrow();
        puzzle.Locked = false;
        busy = false;
    }

    void Finish()
    {
        done = true;
        practicing = false;
        puzzle.Locked = true;
        bool last = index == lessons.Length - 1;
        ui.SetQuestion(last ? "큐브를 다 맞췄어요!" : lessons[index].done);
        ui.SetDetail(last ? "여섯 면이 모두 맞았어요" : "다음 단계를 눌러 이어서 봐요");
        ui.ShowFeedback(true);
        Sfx.Play("clear");
        Haptics.Tap(40);
        Bounds b = new Bounds(puzzle.Root.position, Vector3.one * puzzle.cubieSize * 3f);
        StarBurst.Spawn(b.center + Vector3.up * b.extents.y, b.extents.x, puzzle.baseMaterial);
        if (last) StarBurst.Spawn(b.center + Vector3.up * b.extents.y * 2f, b.extents.x * 1.6f, puzzle.baseMaterial);
        ui.ShowLessonPanel(true, last);
    }

    // 다시 보기: 지금까지 돌린 것을 되돌린 뒤 처음부터 다시 보여 줌
    IEnumerator Replay()
    {
        busy = true;
        practicing = false;
        puzzle.Locked = true;
        puzzle.HideArrow();
        ui.HideFeedback();
        ui.HideLessonPanel();
        yield return new WaitUntil(() => !puzzle.IsTurning);
        if (done) step = moves.Count;
        done = false;
        for (int i = step - 1; i >= 0; i--)
        {
            Vector3Int m = Inverse(moves[i]);
            yield return puzzle.Turn(m.x, m.y, m.z, setupTurnTime, false);
        }
        ui.SetQuestion($"{index + 1}단계: {lessons[index].title}");
        ui.SetDetail(lessons[index].tip);
        yield return Demo(false);
        step = moves.Count;
        busy = false;
        Finish();
    }

    void UpdateStatus()
    {
        int stars = Mathf.Clamp(index / 2 + 1, 1, 5);
        ui.SetStatus($"맞추기 {index + 1}/{lessons.Length}", new string('★', stars) + new string('☆', 5 - stars), moves == null ? "" : $"{step}/{moves.Count}번");
    }
}
