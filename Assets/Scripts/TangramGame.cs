using System.Collections;
using UnityEngine;

// 칠교 놀이: 회색 그림자에 조각을 끌어다 맞추기 (조각 3개 -> 7개로 점점 어렵게)
// 흐름은 큐브 놀이와 같음: 책상 찾기 -> 터치해서 놓기 -> 퍼즐 시작
public class TangramGame : MonoBehaviour
{
    public TangramPuzzle puzzle;
    public QuizUI ui;

    int level;
    int hints;
    bool built;
    bool busy;

    void Start()
    {
        puzzle.onPiecePlaced = OnPiecePlaced;
        puzzle.onNearMiss = () =>
        {
            // 틀렸다고 하지 않고 다음에 할 일을 알려 줌
            if (!puzzle.Locked) ui.SetDetail("거의 다 왔어요! 톡 눌러서 돌려 봐요");
        };
        ui.onTangramHint = () =>
        {
            if (busy || puzzle.Locked) return;
            if (puzzle.ShowHint()) hints++;
        };
        ui.onTangramReset = () => { if (!busy) StartCoroutine(StartLevel()); };
        ui.onTangramNext = () =>
        {
            if (busy) return;
            level = (level + 1) % TangramPuzzle.levels.Length;   // 마지막 다음은 처음으로
            StartCoroutine(StartLevel());
        };
    }

    // NetPlacer가 책상 위에 놓았을 때
    public void OnPlaced()
    {
        if (built) return;
        built = true;
        puzzle.Build();
        StartCoroutine(StartLevel());
    }

    IEnumerator StartLevel()
    {
        busy = true;
        hints = 0;
        ui.HideFeedback();
        ui.SetResult("", Color.white);
        puzzle.StartLevel(level);
        puzzle.Locked = false;
        TangramPuzzle.Level data = TangramPuzzle.levels[level];
        ui.SetQuestion($"{level + 1}단계: {data.name} 만들기");
        ui.SetDetail("조각을 끌어서 회색 그림자에 맞춰요");
        ui.SetGuide("톡 누르면 조각이 빙글 돌아가요", Icons.Kind.Star);
        UpdateStatus();
        ui.ShowTangramPanel(false, false);
        busy = false;
        // 처음 3초만 돌리기 안내를 보여 줌 (그동안에도 조작·힌트 가능)
        yield return new WaitForSeconds(3f);
        ui.SetGuide("");
    }

    void OnPiecePlaced()
    {
        UpdateStatus();
        ui.SetDetail("딱 맞았어요!");
        if (!puzzle.IsSolved) return;

        puzzle.Locked = true;
        bool last = level == TangramPuzzle.levels.Length - 1;
        ui.SetGuide("");
        ui.SetQuestion(last ? "칠교 박사 완성!" : "다 맞췄어요!");
        ui.SetDetail(hints > 0 ? $"{TangramPuzzle.levels[level].name} 완성! 입체로 솟았어요 (힌트 {hints}번)" : $"{TangramPuzzle.levels[level].name} 완성! 입체로 솟았어요, 옆에서도 봐요");
        puzzle.StartCoroutine(puzzle.RiseUp());
        ui.ShowFeedback(true);
        Sfx.Play("clear");
        Haptics.Tap(40);
        Bounds b = puzzle.WorldBounds();
        StarBurst.Spawn(b.center + Vector3.up * 0.02f, Mathf.Max(b.extents.x, b.extents.z), puzzle.baseMaterial);
        ui.ShowTangramPanel(true, last);
    }

    void UpdateStatus()
    {
        int stars = Mathf.Clamp(level + 1, 1, 5);
        ui.SetStatus($"칠교 {level + 1}단계", new string('★', stars) + new string('☆', 5 - stars), $"{puzzle.PlacedCount}/{puzzle.UsedCount}조각");
    }
}
