using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 퀴즈 진행: 문제 출제 -> 답 선택 -> 전개도 접기로 확인 -> 다음 문제
public class QuizManager : MonoBehaviour
{
    public NetFolder netFolder;
    public QuizUI ui;
    public int oxQuestionCount = 4;

    List<NetDef> questions;
    int index;
    int score;
    bool answered;
    bool started;
    string[] currentOptions;
    bool currentOXAnswer;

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
        // 모드 1(모양 맞히기)을 먼저, 모드 2(O/X)를 나중에
        questions = NetLibrary.ShapeQuestions();
        NetLibrary.Shuffle(questions);
        List<NetDef> ox = NetLibrary.OXQuestions();
        NetLibrary.Shuffle(ox);
        questions.AddRange(ox.GetRange(0, Mathf.Min(oxQuestionCount, ox.Count)));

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
        ui.SetScore($"{index + 1} / {questions.Count}   점수 {score}");

        if (q.answer != null)
        {
            ui.SetQuestion("이 전개도를 접으면\n어떤 입체가 될까요?");
            currentOptions = NetLibrary.MakeOptions(q.answer);
            ui.ShowOptions(currentOptions);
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
        bool correct = currentOptions[i] == questions[index].answer;
        StartCoroutine(Reveal(correct, $"정답은 {questions[index].answer}"));
    }

    void OnOX(bool o)
    {
        if (answered) return;
        bool correct = o == currentOXAnswer;
        StartCoroutine(Reveal(correct, currentOXAnswer ? "정육면체가 돼요" : "면이 겹쳐요 (빨간 면)"));
    }

    // 먼저 접어 보여 준 다음 정답 공개
    IEnumerator Reveal(bool correct, string explanation)
    {
        answered = true;
        if (correct) score++;
        ui.HidePanels();
        ui.SetResult("접어서 확인해 볼까요?", Color.white);

        netFolder.Fold();
        yield return new WaitUntil(() => !netFolder.IsFolding);

        ui.SetResult(correct ? "정답!" : "아쉬워요", correct ? new Color(0.4f, 1f, 0.6f) : new Color(1f, 0.5f, 0.45f));
        ui.SetQuestion(explanation);
        ui.SetScore($"{index + 1} / {questions.Count}   점수 {score}");
        ui.ShowAfterAnswer(index + 1 < questions.Count ? "다음 문제" : "결과 보기");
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
            ui.SetResult("", Color.white);
            ui.ShowAfterAnswer("처음부터");
        }
        else
        {
            StartQuiz();
        }
    }
}
