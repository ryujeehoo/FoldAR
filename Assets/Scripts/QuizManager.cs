using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 퀴즈 진행: 예측(답 고르기) -> 관찰(전개도 접기) -> 설명(왜 그런지) -> 다음 문제
public class QuizManager : MonoBehaviour
{
    public NetFolder netFolder;
    public QuizUI ui;
    public int shapeQuestionCount = 6;
    public int oppositeQuestionCount = 3;
    public int oxQuestionCount = 3;

    List<NetDef> questions;
    int index;
    int score;
    bool answered;
    bool started;
    string[] currentOptions;
    bool currentOXAnswer;
    int targetFace;
    int oppositeFace;

    void Start()
    {
        ui.onOption = OnOption;
        ui.onOX = OnOX;
        ui.onNext = OnNext;
        ui.onReplay = OnReplay;
    }

    // NetPlacer가 전개도판을 처음 놓았을 때 호출
    public void OnPlaced()
    {
        if (started) return;
        started = true;
        StartQuiz();
    }

    void StartQuiz()
    {
        // 모드마다 접는 횟수가 적은 문제부터 (쉬운 것 -> 어려운 것)
        questions = NetLibrary.EasyToHard(NetLibrary.ShapeQuestions(), shapeQuestionCount);
        questions.AddRange(NetLibrary.EasyToHard(NetLibrary.OppositeQuestions(), oppositeQuestionCount));
        questions.AddRange(NetLibrary.EasyToHard(NetLibrary.OXQuestions(), oxQuestionCount));

        index = 0;
        score = 0;
        ShowQuestion();
    }

    void ShowQuestion()
    {
        NetDef q = questions[index];
        netFolder.Build(q);
        answered = false;
        ui.SetResult("", Color.white);
        UpdateScore();

        if (q.type == QuestionType.Shape)
        {
            ui.SetQuestion("머릿속으로 먼저 접어 보세요\n어떤 입체가 될까요?");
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

            ui.SetQuestion($"접었을 때 {q.faceNames[targetFace]} 면과\n마주 보는 면은 무슨 색일까요?");
            ui.ShowOptions(currentOptions, colors);
        }
        else
        {
            ui.SetQuestion("이 전개도로\n정육면체를 만들 수 있을까요?");
            currentOXAnswer = netFolder.WillFoldCorrectly();
            ui.ShowOX();
        }
    }

    void OnOption(int i)
    {
        if (answered) return;
        NetDef q = questions[index];
        string answer = q.type == QuestionType.Shape ? q.answer : q.faceNames[oppositeFace];
        StartCoroutine(Reveal(currentOptions[i] == answer));
    }

    void OnOX(bool o)
    {
        if (answered) return;
        StartCoroutine(Reveal(o == currentOXAnswer));
    }

    // 먼저 접어서 보여 준 다음 정답과 이유를 공개
    IEnumerator Reveal(bool correct)
    {
        answered = true;
        if (correct) score++;
        ui.HidePanels();
        ui.SetResult("접어서 확인해 볼까요?", Color.white);

        netFolder.Fold();
        yield return new WaitUntil(() => !netFolder.IsFolding);
        AfterFold();

        ui.SetResult(correct ? "정답!" : "아쉬워요", correct ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.5f, 0.45f));
        ui.SetQuestion(Explain(questions[index]));
        UpdateScore();
        ui.ShowAfterAnswer(index + 1 < questions.Count ? "다음 문제" : "결과 보기");
    }

    // 접은 뒤 강조 표시
    void AfterFold()
    {
        if (questions[index].type == QuestionType.Opposite) netFolder.Highlight(targetFace, oppositeFace);
    }

    // 왜 그런 입체가 되는지 설명
    string Explain(NetDef q)
    {
        if (q.type == QuestionType.Shape)
        {
            int triangles = 0, rects = 0;
            foreach (FaceDef f in q.faces)
            {
                if (f.verts.Length == 3) triangles++;
                else rects++;
            }
            string parts = triangles > 0 && rects > 0 ? $"삼각형 {triangles}개 + 사각형 {rects}개"
                : triangles > 0 ? $"삼각형 {triangles}개" : $"사각형 {rects}개";
            return $"{parts}\n→ {q.answer}";
        }
        if (q.type == QuestionType.Opposite)
        {
            string a = q.faceNames[targetFace];
            string b = q.faceNames[oppositeFace];
            return $"{a}{(HasBatchim(a) ? "과" : "와")} {b}{(HasBatchim(b) ? "이" : "가")} 마주 봐요\n뒤쪽으로 걸어가서 확인해 보세요!";
        }
        return currentOXAnswer ? "여섯 면이 모두\n다른 자리로 접혀요 → O" : "빨간 두 면이\n같은 자리로 접혀요 → X";
    }

    // 마지막 글자에 받침이 있는지 (조사 과/와, 이/가 고르기)
    static bool HasBatchim(string word)
    {
        char last = word[word.Length - 1];
        return last >= 0xAC00 && last <= 0xD7A3 && (last - 0xAC00) % 28 != 0;
    }

    void UpdateScore()
    {
        string stars = new string('★', questions[index].Stars()) + new string('☆', 3 - questions[index].Stars());
        ui.SetScore($"{index + 1} / {questions.Count}   {stars}   점수 {score}");
    }

    void OnReplay()
    {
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
        ui.ShowAfterAnswer(index + 1 < questions.Count ? "다음 문제" : "결과 보기");
    }

    void OnNext()
    {
        if (index + 1 < questions.Count)
        {
            index++;
            ShowQuestion();
        }
        else if (index < questions.Count)
        {
            index = questions.Count;
            ui.SetQuestion($"끝! {questions.Count}문제 중 {score}개 맞혔어요");
            ui.SetScore("");
            ui.SetResult("", Color.white);
            ui.ShowAfterAnswer("처음부터");
        }
        else
        {
            StartQuiz();
        }
    }
}
