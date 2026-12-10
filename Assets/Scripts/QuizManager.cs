using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 퀴즈 진행: 예측(제한 시간 안에 답 고르기) -> 관찰(전개도 접기) -> 다음 문제
// 점수 = 100 x 난이도(별) x (1 + 남은 시간 비율) x (1 + 0.1 x 연속 정답)
public class QuizManager : MonoBehaviour
{
    public NetFolder netFolder;
    public QuizUI ui;
    public int shapeQuestionCount = 9;
    public int oppositeQuestionCount = 2;
    public int oxQuestionCount = 3;
    public int challengeQuestionCount = 2;  // 마지막 챌린저 단계
    public int pointsPerLevel = 800;     // 이 점수마다 공간감각 레벨 +1

    // 레벨별 칭호
    static readonly string[] titles = { "말랑 새싹", "동글 탐험가", "뾰족 건축가", "입체 박사", "입체파 키드 대장" };
    static readonly Color correctColor = new Color(0.25f, 0.75f, 0.45f);
    static readonly Color wrongColor = new Color(0.95f, 0.42f, 0.38f);

    List<NetDef> questions;
    int index;
    int score;
    int correctCount;
    int combo;
    bool answered;
    bool started;
    bool waitingStart;
    bool handFolding;     // 톡톡 직접 접기 중
    string[] currentOptions;
    bool currentOXAnswer;
    int targetFace;
    int oppositeFace;
    float timeLimit;
    float timeLeft;
    List<NetDef> alternatives;
    int altIndex;

    void Start()
    {
        ui.onOption = OnOption;
        ui.onOX = OnOX;
        ui.onNext = OnNext;
        ui.onReplay = OnReplay;
        ui.onAlternative = OnAlternative;
        ui.onHandFold = OnHandFold;
    }

    // 톡톡 직접 접기: 펼친 뒤 아이가 면을 하나씩 눌러 접는다
    void OnHandFold()
    {
        StartCoroutine(BeginHandFold());
    }

    IEnumerator BeginHandFold()
    {
        ui.HidePanels();
        ui.HideFeedback();
        ui.SetDetail("");
        netFolder.Unfold();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        handFolding = true;
        ui.SetGuide("면을 톡! 눌러서 직접 접어 봐요", Icons.Kind.Star);
        ShowAfterPanel();
    }

    void UpdateHandFold()
    {
        if (NetPlacer.TouchBegan(out Vector2 pos) && !QuizUI.IsOverUI(pos))
        {
            int face = netFolder.FaceAt(pos, Camera.main);
            if (face > 0) netFolder.ToggleFace(face);
        }

        if (netFolder.AllFolded())
        {
            handFolding = false;
            StartCoroutine(FinishHandFold());
        }
    }

    IEnumerator FinishHandFold()
    {
        if (netFolder.MarkOverlaps() > 0)
        {
            ui.SetGuide("어? 겹치는 면이 있어요!", Icons.Kind.Oops);
            ui.ShowFeedback(false);
            yield break;
        }
        ui.SetGuide("혼자서 다 접었어요!", Icons.Kind.Happy);
        ui.ShowFeedback(true);
        netFolder.Celebrate();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        AfterFold();
    }

    void StopHandFold()
    {
        handFolding = false;
        ui.SetGuide("");
    }

    public bool WaitingStart => waitingStart;

    // NetPlacer가 전개도판을 처음 놓았을 때 호출: 시작 큐브를 책상 위에 툭 올려 둠
    public void OnPlaced()
    {
        if (started) return;
        if (!waitingStart)
        {
            netFolder.Build(NetLibrary.StartCube());
            netFolder.SetFolded();
            netFolder.Idle = true;
            waitingStart = true;
        }
        ui.SetGuide("큐브를 톡! 눌러서 시작해요", Icons.Kind.CubeBuddy);
    }

    // 시작 큐브를 누르면 펼쳐지면서 첫 문제 시작
    public void BeginGame()
    {
        if (!waitingStart) return;
        waitingStart = false;
        StartCoroutine(OpenStartCube());
    }

    IEnumerator OpenStartCube()
    {
        ui.SetGuide("");
        netFolder.Idle = false;
        netFolder.Unfold(1.5f);
        yield return new WaitUntil(() => !netFolder.IsFolding);
        yield return new WaitForSeconds(0.3f);
        started = true;
        StartQuiz();
    }

    void StartQuiz()
    {
        // 모드마다 별이 적은 문제부터 (쉬운 것 -> 어려운 것)
        questions = NetLibrary.EasyToHard(NetLibrary.ShapeQuestions(), shapeQuestionCount);
        questions.AddRange(NetLibrary.EasyToHard(NetLibrary.OppositeQuestions(), oppositeQuestionCount));
        questions.AddRange(NetLibrary.EasyToHard(NetLibrary.OXQuestions(), oxQuestionCount));
        questions.AddRange(NetLibrary.EasyToHard(NetLibrary.ChallengeQuestions(), challengeQuestionCount));

        index = 0;
        score = 0;
        correctCount = 0;
        combo = 0;
        ShowQuestion();
    }

    void Update()
    {
        if (handFolding)
        {
            UpdateHandFold();
            return;
        }
        if (!started || answered || questions == null || index >= questions.Count) return;

        timeLeft -= Time.deltaTime;
        ui.SetTimer(Mathf.Clamp01(timeLeft / timeLimit), Mathf.Max(0f, timeLeft));
        if (timeLeft <= 0f) StartCoroutine(Reveal(false, true));
    }

    void ShowQuestion()
    {
        NetDef q = questions[index];
        netFolder.Build(q);
        answered = false;
        timeLimit = 10f + 5f * q.Stars();   // 어려운 문제일수록 시간을 더 줌
        timeLeft = timeLimit;
        alternatives = q.type == QuestionType.Shape ? NetLibrary.Alternatives(q.answer) : new List<NetDef>();
        altIndex = 0;
        ui.SetResult("", Color.white);
        ui.SetDetail("");
        ui.HideFeedback();
        UpdateStatus();

        if (NetLibrary.IsChallenge(q))
        {
            ui.SetQuestion("챌린저! 무엇이 될까?");
            ui.SetDetail("처음 보는 모양이에요");
            currentOptions = NetLibrary.MakeOptions(q.answer, NetLibrary.ChallengeNames);
            ui.ShowOptions(currentOptions);
        }
        else if (q.type == QuestionType.Shape)
        {
            ui.SetQuestion("접으면 무엇이 될까?");
            currentOptions = NetLibrary.MakeOptions(q.answer, NetLibrary.ShapeNames);
            ui.ShowOptions(currentOptions);
        }
        else if (q.type == QuestionType.Opposite)
        {
            targetFace = Random.Range(0, q.faces.Count);
            oppositeFace = netFolder.FindOpposite(targetFace);

            List<string> candidates = new List<string>(q.faceNames);
            candidates.RemoveAt(targetFace);
            currentOptions = NetLibrary.MakeOptions(q.faceNames[oppositeFace], candidates.ToArray());

            Color[] colors = new Color[4];
            for (int i = 0; i < 4; i++) colors[i] = q.faces[System.Array.IndexOf(q.faceNames, currentOptions[i])].color;

            ui.SetQuestion($"{q.faceNames[targetFace]} 면의 맞은편은?");
            ui.ShowOptions(currentOptions, colors);
        }
        else
        {
            ui.SetQuestion("상자(정육면체)가 될까?");
            currentOXAnswer = netFolder.WillFoldCorrectly();
            ui.ShowOX();
        }
    }

    void OnOption(int i)
    {
        if (answered) return;
        NetDef q = questions[index];
        string answer = q.type == QuestionType.Shape ? q.answer : q.faceNames[oppositeFace];
        StartCoroutine(Reveal(currentOptions[i] == answer, false));
    }

    void OnOX(bool o)
    {
        if (answered) return;
        StartCoroutine(Reveal(o == currentOXAnswer, false));
    }

    // 접어서 보여 주고 점수 계산. 틀리면 천천히 펼쳤다가 다시 접어서 보여 줌
    IEnumerator Reveal(bool correct, bool timeout)
    {
        answered = true;
        NetDef q = questions[index];
        int oldLevel = Level();
        ui.HidePanels();
        ui.HideTimer();

        if (correct)
        {
            float timeBonus = 1f + timeLeft / timeLimit;
            float comboBonus = 1f + 0.1f * Mathf.Min(combo, 5);
            int gained = Mathf.RoundToInt(100f * q.Stars() * timeBonus * comboBonus);
            score += gained;
            correctCount++;
            combo++;
            ui.SetResult($"정답! +{gained}", correctColor);
            ui.SetDetail($"별 {q.Stars()} x 시간 {timeBonus:0.0} x 연속 {comboBonus:0.0}");
        }
        else
        {
            combo = 0;
            ui.SetResult(timeout ? "시간 끝!" : "아쉬워요!", wrongColor);
        }
        UpdateStatus();
        ui.ShowFeedback(correct);
        Sfx.Play(correct ? "correct" : "wrong");
        if (correct) Haptics.Tap(30);

        netFolder.Fold();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        if (correct)
        {
            // 면이 하나로 합쳐지며 커지고 별이 튀어나옴
            netFolder.Celebrate();
            yield return new WaitUntil(() => !netFolder.IsFolding);
        }
        AfterFold();

        if (!correct)
        {
            // 어떻게 접히는지 천천히 다시 보여 주기
            yield return new WaitForSeconds(0.6f);
            ui.SetDetail("천천히 펼쳐 볼게요");
            netFolder.Unfold(0.45f);
            yield return new WaitUntil(() => !netFolder.IsFolding);
            yield return new WaitForSeconds(0.4f);
            netFolder.Fold(0.45f);
            yield return new WaitUntil(() => !netFolder.IsFolding);
            AfterFold();
        }

        ui.SetQuestion(Explain(q));
        if (Level() > oldLevel) ui.SetDetail($"레벨 업! 공간감각 Lv.{Level()}");
        else if (!correct) ui.SetDetail("");
        ShowAfterPanel();
    }

    void ShowAfterPanel()
    {
        ui.ShowAfterAnswer(index + 1 < questions.Count ? "다음" : "결과 보기", alternatives.Count > 1);
    }

    // 접은 뒤 강조 표시
    void AfterFold()
    {
        if (questions[index].type == QuestionType.Opposite) netFolder.Highlight(targetFace, oppositeFace);
    }

    // 짧은 설명 (그림이 설명의 대부분을 대신함)
    string Explain(NetDef q)
    {
        if (q.type == QuestionType.Shape) return $"정답은 {q.answer}";
        if (q.type == QuestionType.Opposite)
        {
            return $"{q.faceNames[targetFace]}의 맞은편은 {q.faceNames[oppositeFace]}\n책상 반대편에서 봐요!";
        }
        return currentOXAnswer ? "O! 여섯 면이 딱 맞아요" : "X! 빨간 면이 겹쳐요";
    }

    int Level()
    {
        return 1 + score / pointsPerLevel;
    }

    void UpdateStatus()
    {
        int stars = questions[index].Stars();
        ui.SetStatus($"Lv.{Level()}  {index + 1}/{questions.Count}", new string('★', stars) + new string('☆', 5 - stars), $"{score}점");
    }

    void OnReplay()
    {
        StopHandFold();
        StartCoroutine(Replay());
    }

    IEnumerator Replay()
    {
        ui.HidePanels();
        netFolder.Unfold();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        yield return new WaitForSeconds(0.3f);
        netFolder.Fold();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        AfterFold();
        ShowAfterPanel();
    }

    // 같은 입체를 다른 전개도로 펼쳐 보이기 (정육면체 11가지 등)
    void OnAlternative()
    {
        StopHandFold();
        StartCoroutine(ShowAlternative());
    }

    IEnumerator ShowAlternative()
    {
        ui.HidePanels();
        altIndex = (altIndex + 1) % alternatives.Count;
        NetDef alt = alternatives[altIndex];
        netFolder.Build(alt);
        netFolder.SetFolded();
        ui.SetDetail($"다른 전개도 {altIndex + 1} / {alternatives.Count}");
        yield return new WaitForSeconds(0.6f);
        netFolder.Unfold(0.6f);
        yield return new WaitUntil(() => !netFolder.IsFolding);
        ui.SetQuestion($"{alt.answer}도 이렇게 펼쳐져요");
        ShowAfterPanel();
    }

    void OnNext()
    {
        StopHandFold();
        if (index + 1 < questions.Count)
        {
            index++;
            ShowQuestion();
        }
        else if (index < questions.Count)
        {
            index = questions.Count;
            string title = titles[Mathf.Min(Level() - 1, titles.Length - 1)];
            ui.SetQuestion($"공간감각 Lv.{Level()}\n{title}");
            ui.ShowFeedback(true);
            ui.SetResult($"{score}점", correctColor);
            ui.SetDetail($"{questions.Count}문제 중 {correctCount}개 정답");
            ui.SetStatus("", "", "");
            ui.HideTimer();
            ui.ShowAfterAnswer("처음부터", false, false);
        }
        else
        {
            ui.HideFeedback();
            StartQuiz();
        }
    }
}
