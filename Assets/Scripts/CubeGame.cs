using System.Collections;
using UnityEngine;

// 3x3 큐브 놀이: 앱이 큐브를 n번 섞으면 아이가 되돌린다 (단계마다 한 번씩 더 섞음)
// "펼쳐 보기"를 누르면 지금 큐브 색 그대로 전개도로 펼쳐진다 (전개도 접기 엔진 재사용)
public class CubeGame : MonoBehaviour
{
    public CubePuzzle puzzle;
    public NetFolder netFolder;
    public QuizUI ui;
    public int maxLevel = 6;

    static readonly string[] levelNames = { "한 번 섞기", "두 번 섞기", "세 번 섞기", "네 번 섞기", "다섯 번 섞기", "여섯 번 섞기" };

    int level = 1;
    int moves;
    int hints;
    bool built;
    bool solved;
    bool unfolded;
    bool busy;

    void Start()
    {
        ui.onCubeUnfold = OnUnfold;
        ui.onCubeShuffle = () => { if (!busy) StartCoroutine(StartLevel()); };
        ui.onCubeHint = () =>
        {
            if (busy || solved || unfolded || puzzle.IsTurning || !puzzle.HasHint) return;
            hints++;
            puzzle.StartCoroutine(puzzle.ShowHint());
        };
        ui.onCubeNext = () =>
        {
            if (busy) return;
            level = Mathf.Min(level + 1, maxLevel);
            StartCoroutine(StartLevel());
        };
    }

    // NetPlacer가 책상 위에 놓았을 때
    public void OnPlaced()
    {
        if (built) return;
        built = true;
        puzzle.onPlayerTurn = OnPlayerTurn;   // 큐브 배우기와 같은 큐브를 쓰므로 놓을 때 연결
        puzzle.Build();
        StartCoroutine(StartLevel());
    }

    IEnumerator StartLevel()
    {
        busy = true;
        if (unfolded) yield return FoldBack();
        busy = true;
        puzzle.Locked = true;
        solved = false;
        moves = 0;
        hints = 0;
        ui.HideFeedback();
        ui.HideCubePanel();
        ui.SetResult("", Color.white);
        if (!puzzle.IsSolved())
        {
            // 이전 단계에서 못 맞췄으면 새로 만든 큐브로 시작
            puzzle.Build();
        }
        puzzle.ClearHistory();   // 새로 섞을 것만 힌트 기록에 남김
        UpdateStatus();
        ui.SetQuestion($"{level}단계: {levelNames[level - 1]}");
        ui.SetDetail("어떻게 섞이는지 잘 보세요!");
        yield return new WaitForSeconds(0.8f);
        yield return puzzle.Scramble(level, 0.5f);
        ui.SetDetail("면을 밀어서 원래대로 돌려 놓아요");
        ui.SetGuide("");
        ui.ShowCubePanel(false, false, true);
        puzzle.Locked = false;
        busy = false;
    }

    void OnPlayerTurn()
    {
        if (solved) return;
        moves++;
        UpdateStatus();
        if (puzzle.IsSolved())
        {
            solved = true;
            ui.SetQuestion(level < maxLevel ? "다 맞췄어요!" : "큐브 박사 완성!");
            ui.SetDetail(hints > 0 ? $"{moves}번 만에 성공 (힌트 {hints}번)" : $"{moves}번 만에 성공");
            ui.ShowFeedback(true);
            Sfx.Play("clear");
            Haptics.Tap(40);
            Bounds b = new Bounds(puzzle.Root.position, Vector3.one * puzzle.cubieSize * 3f);
            StarBurst.Spawn(b.center + Vector3.up * b.extents.y, b.extents.x, puzzle.baseMaterial);
            ui.ShowCubePanel(level < maxLevel, unfolded);
        }
    }

    void OnUnfold()
    {
        if (busy || puzzle.IsTurning) return;
        StartCoroutine(unfolded ? FoldBack() : Unfold());
    }

    // 지금 큐브 색 그대로 전개도로 펼치기
    IEnumerator Unfold()
    {
        busy = true;
        ui.HideCubePanel();
        // 펼친 전개도가 큐브와 같은 크기(한 변 = 조각 3개)가 되도록 잠깐 한 칸 크기를 맞춤
        float keepSize = netFolder.faceSize;
        netFolder.faceSize = puzzle.cubieSize * 3f;
        netFolder.Build(NetLibrary.StartCube());
        netFolder.faceSize = keepSize;
        netFolder.AddCubeStickers(puzzle.ColorAt);
        netFolder.SetFolded();
        puzzle.SetVisible(false);
        yield return new WaitForSeconds(0.3f);
        netFolder.Unfold(0.7f);
        yield return new WaitUntil(() => !netFolder.IsFolding);
        unfolded = true;
        ui.SetDetail("큐브를 펼치면 이런 전개도가 돼요");
        ui.ShowCubePanel(solved && level < maxLevel, true);
        busy = false;
    }

    IEnumerator FoldBack()
    {
        busy = true;
        ui.HideCubePanel();
        netFolder.Fold(0.9f);
        yield return new WaitUntil(() => !netFolder.IsFolding);
        netFolder.ClearNet();
        puzzle.SetVisible(true);
        unfolded = false;
        ui.SetDetail(solved ? "" : "면을 밀어서 원래대로 돌려 놓아요");
        ui.ShowCubePanel(solved && level < maxLevel, false, !solved);
        busy = false;
    }

    void UpdateStatus()
    {
        int stars = Mathf.Clamp(level, 1, 5);
        ui.SetStatus($"큐브 {level}단계", new string('★', stars) + new string('☆', 5 - stars), $"{moves}번 돌림");
    }
}
