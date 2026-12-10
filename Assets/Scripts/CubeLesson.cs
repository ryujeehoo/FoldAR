using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 큐브 배우기: 큐브 맞추는 손동작을 10단계로 나눠 천천히 보여 주고 따라 하게 함
// 단계마다 다 맞춘 큐브에서 시작 -> 그 단계 동작의 반대로 섞음 -> 앱이 천천히 보여 줌 -> 아이가 화살표를 따라 돌림
// 그래서 어느 단계든 끝나면 항상 다 맞춘 큐브가 됨
public class CubeLesson : MonoBehaviour
{
    public CubePuzzle puzzle;
    public QuizUI ui;
    public float demoTurnTime = 0.7f;   // 보여 줄 때 한 번 돌리는 시간 (천천히)
    public float setupTurnTime = 0.15f;

    public class Lesson
    {
        public string title, tip, moves;
        public Lesson(string title, string tip, string moves) { this.title = title; this.tip = tip; this.moves = moves; }
    }

    // 쉬운 것부터. moves는 큐브 기호 (R = 오른쪽 줄, U = 윗줄, F = 앞면, ' = 반대로)
    // 4단계부터는 실제 큐브 맞추기(층 쌓기 방법)에 쓰는 동작들
    public static readonly Lesson[] lessons =
    {
        new Lesson("윗줄 돌리기", "윗줄만 옆으로 돌려요", "U"),
        new Lesson("오른쪽 줄 돌리기", "오른쪽 줄을 위로 올려요", "R"),
        new Lesson("두 번 돌리기", "순서대로 두 번 돌려요", "R U"),
        new Lesson("앞면 반 바퀴", "같은 쪽으로 두 번! 십자가 만들 때 써요", "F F"),
        new Lesson("오른손 주문", "올리고, 밀고, 내리고, 당기고! 모서리를 넣어요", "R U R' U'"),
        new Lesson("왼손 주문", "왼손으로도 해 봐요", "L' U' L U"),
        new Lesson("가운데 줄 오른쪽", "윗줄 조각을 가운데 오른쪽으로 보내요", "U R U' R' U' F' U F"),
        new Lesson("가운데 줄 왼쪽", "이번엔 왼쪽으로 보내요", "U' L' U L U F U' F'"),
        new Lesson("노란 십자가", "앞, 오른손 주문, 앞 반대로!", "F R U R' U' F'"),
        new Lesson("노란 면 완성", "작은 물고기 주문이에요", "R U R' U R U U R'"),
    };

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
            index = (index + 1) % lessons.Length;
            StartCoroutine(StartLesson());
        };
    }

    // NetPlacer가 책상 위에 놓았을 때
    public void OnPlaced()
    {
        if (built) return;
        built = true;
        puzzle.onPlayerTurn = OnPlayerTurn;
        puzzle.Build();
        StartCoroutine(StartLesson());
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

        // 다 맞춘 큐브에서 동작의 반대로 섞기 (보여 주기 전 준비)
        if (!puzzle.IsSolved()) puzzle.Build();
        yield return new WaitForSeconds(0.6f);
        for (int i = moves.Count - 1; i >= 0; i--)
        {
            Vector3Int m = Inverse(moves[i]);
            yield return puzzle.Turn(m.x, m.y, m.z, setupTurnTime, false);
        }
        yield return Demo();
        BeginPractice();
    }

    // 앱이 천천히 보여 주기: 화살표 + 살짝 흔들기 -> 천천히 돌리기
    IEnumerator Demo()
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
        ui.SetGuide("이제 다시 섞을게요", Icons.Kind.Arrows);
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
        ui.SetQuestion(last ? "큐브 주문 박사!" : "잘했어요!");
        ui.SetDetail($"{lessons[index].title} 완성");
        ui.ShowFeedback(true);
        Sfx.Play("clear");
        Haptics.Tap(40);
        Bounds b = new Bounds(puzzle.Root.position, Vector3.one * puzzle.cubieSize * 3f);
        StarBurst.Spawn(b.center + Vector3.up * b.extents.y, b.extents.x, puzzle.baseMaterial);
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
        yield return Demo();
        BeginPractice();
    }

    void UpdateStatus()
    {
        int stars = Mathf.Clamp(index / 2 + 1, 1, 5);
        ui.SetStatus($"배우기 {index + 1}/{lessons.Length}", new string('★', stars) + new string('☆', 5 - stars), moves == null ? "" : $"{step}/{moves.Count}번");
    }
}
