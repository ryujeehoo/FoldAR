using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 퀴즈 화면 UI를 코드로 만드는 스크립트
// (한글이 바로 보이도록 기본 Text + 내장 폰트 사용, 둥근 모서리 이미지는 코드로 생성)
public class QuizUI : MonoBehaviour
{
    public System.Action<int> onOption;
    public System.Action<bool> onOX;
    public System.Action onNext;
    public System.Action onReplay;
    public System.Action onReplace;
    public System.Action onAlternative;
    public System.Action onStart;
    public System.Action onHandFold;
    public System.Action onCubeStart, onCubeUnfold, onCubeShuffle, onCubeNext, onCubeHint;   // 3x3 큐브 놀이
    public System.Action onTangramStart, onTangramReset, onTangramNext, onTangramHint;   // 칠교 놀이
    public System.Action onLessonStart, onLessonReplay, onLessonHint, onLessonNext;       // 큐브 배우기

    Font font, customFont;
    Sprite rounded;
    Text questionText, levelText, starText, scoreText, resultText, detailText, guideText, nextLabel, timerText;
    GameObject optionPanel, oxPanel, afterPanel, replaceButton, timerBar, altButton, introPanel, scanPanel, toolRow, guideCard;
    RectTransform replayRect, handRect;
    GameObject cubePanel, cubeNextButton;
    Button cubeHintButton;
    GameObject tangramPanel, tangramNextButton, homeButton;
    GameObject lessonPanel, lessonNextButton;
    Text lessonNextLabel;
    Text tangramNextLabel;
    Text cubeUnfoldLabel;
    Image timerFill, scanFill, feedbackIcon, guideIcon;
    RectTransform introBuddy;
    readonly System.Collections.Generic.List<RectTransform> floaters = new System.Collections.Generic.List<RectTransform>();
    float feedbackTime = -1f;
    readonly Text[] optionLabels = new Text[4];
    readonly Button[] optionButtons = new Button[4];

    // 말랑말랑한 파스텔 색 (전개도 면 색과 같은 계열)
    static readonly Color ink = new Color(0.16f, 0.2f, 0.32f);
    static readonly Color cardColor = new Color(1f, 0.99f, 0.96f, 0.95f);
    static readonly Color[] candy =
    {
        new Color(1f, 0.71f, 0.62f),
        new Color(0.56f, 0.86f, 0.76f),
        new Color(0.76f, 0.73f, 0.98f),
        new Color(0.62f, 0.8f, 0.98f),
    };
    static readonly Color oColor = new Color(0.56f, 0.86f, 0.76f);
    static readonly Color xColor = new Color(1f, 0.66f, 0.62f);
    static readonly Color softColor = new Color(0.93f, 0.9f, 0.84f, 0.95f);
    static readonly Color nextColor = new Color(1f, 0.8f, 0.42f);
    static readonly Color subInk = new Color(0.36f, 0.39f, 0.47f);
    static readonly Color coral = new Color(0.88f, 0.47f, 0.35f);   // 발표 자료 제목색과 같은 코랄

    // 글자 크기는 세 단계만: 작게(상태·안내) / 보통(버튼) / 크게(문제·주 버튼)
    const int SizeS = 38, SizeM = 46, SizeL = 60;

    void Awake()
    {
        // 발표 자료와 같은 둥근 Jua 폰트 (없으면 기본 폰트)
        customFont = Resources.Load<Font>("Fonts/Jua-Regular");
        font = customFont != null ? customFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        rounded = MakeRoundedSprite(64, 26);
        BuildUI();
    }

    // 화면 좌표가 UI 위인지 확인 (UI를 누를 때 AR 배치/회전이 같이 일어나지 않도록)
    public static bool IsOverUI(Vector2 screenPos)
    {
        if (EventSystem.current == null) return false;
        PointerEventData data = new PointerEventData(EventSystem.current) { position = screenPos };
        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);
        return results.Count > 0;
    }

    public void SetQuestion(string text) { questionText.text = text; }
    public void SetDetail(string text)
    {
        detailText.text = text;
        bool has = !string.IsNullOrEmpty(text);
        detailText.gameObject.SetActive(has);
        questionText.rectTransform.anchorMin = new Vector2(0.04f, has ? 0.42f : 0f);
    }

    // icon: 안내 문구 왼쪽에 붙는 아이콘 (없으면 null)
    GameObject stagePanel;
    Image stageImage;
    Text stageText;

    // 큐브 맞추기 단계 그림 보이기 (sprite가 null이면 숨김)
    public void ShowStagePicture(Sprite sprite, string text = "")
    {
        if (stagePanel == null) return;
        stagePanel.SetActive(sprite != null);
        if (sprite == null) return;
        stageImage.sprite = sprite;
        stageText.text = text;
    }

    public void SetGuide(string text, Icons.Kind? icon = null)
    {
        guideText.text = text;
        guideCard.SetActive(!string.IsNullOrEmpty(text));
        guideIcon.gameObject.SetActive(icon.HasValue);
        if (icon.HasValue) guideIcon.sprite = Icons.Get(icon.Value);
        guideText.rectTransform.anchorMin = new Vector2(icon.HasValue ? 0.2f : 0.04f, 0f);
    }

    // 책상 찾기 안내 카드 (팁 3개 + 찾는 중 막대)
    public void ShowScanGuide(bool show, float progress = 0f)
    {
        scanPanel.SetActive(show);
        scanFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
    }

    // 정답/오답 표정 아이콘이 톡 튀어나옴
    public void ShowFeedback(bool correct)
    {
        feedbackIcon.sprite = Icons.Get(correct ? Icons.Kind.Happy : Icons.Kind.Oops);
        feedbackIcon.gameObject.SetActive(true);
        feedbackTime = 0f;
    }

    public void HideFeedback()
    {
        feedbackIcon.gameObject.SetActive(false);
        feedbackTime = -1f;
    }

    RectTransform safeRect;
    Rect lastSafeArea;

    void ApplySafeArea()
    {
        Rect area = Screen.safeArea;
        lastSafeArea = area;
        if (Screen.width <= 0 || Screen.height <= 0) return;
        safeRect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safeRect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
    }

    void Update()
    {
        if (Screen.safeArea != lastSafeArea) ApplySafeArea();
        homeButton.SetActive(!introPanel.activeSelf);

        // 인트로 아이콘들이 둥실둥실
        if (introPanel.activeSelf)
        {
            for (int i = 0; i < floaters.Count; i++)
            {
                floaters[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.5f + i) * 12f);
                floaters[i].localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 2f + i * 1.7f));
            }
            introBuddy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.5f) * 6f);
            introBuddy.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 30f);
        }

        // 표정 아이콘: 0에서 크게 튀어나왔다가 제자리
        if (feedbackTime >= 0f)
        {
            feedbackTime += Time.deltaTime;
            float t = Mathf.Clamp01(feedbackTime / 0.5f);
            float s = t < 1f ? Mathf.Sin(t * Mathf.PI * 0.75f) / Mathf.Sin(Mathf.PI * 0.75f) : 1f;
            feedbackIcon.rectTransform.localScale = Vector3.one * s;
            feedbackIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(feedbackTime * 6f) * 8f);
        }
    }

    public void SetStatus(string level, string stars, string score)
    {
        levelText.text = level;
        starText.text = stars;
        scoreText.text = score;
    }

    public void SetResult(string text, Color color)
    {
        resultText.text = text;
        resultText.color = color;
    }

    // 남은 시간 막대: 초록 -> 노랑 -> 빨강
    public void SetTimer(float ratio, float seconds)
    {
        timerBar.SetActive(true);
        timerFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
        timerFill.color = ratio > 0.5f ? Color.Lerp(new Color(1f, 0.8f, 0.4f), new Color(0.45f, 0.82f, 0.6f), (ratio - 0.5f) * 2f)
            : Color.Lerp(new Color(0.96f, 0.45f, 0.4f), new Color(1f, 0.8f, 0.4f), ratio * 2f);
        timerText.text = Mathf.CeilToInt(seconds).ToString();
    }

    public void HideTimer() { timerBar.SetActive(false); }

    // colors를 주면 버튼을 그 색으로 칠함 (마주 보는 면 문제)
    public void ShowOptions(string[] labels, Color[] colors = null)
    {
        HidePanels();
        for (int i = 0; i < 4; i++)
        {
            optionLabels[i].text = labels[i];
            optionButtons[i].image.color = colors != null ? colors[i] : candy[i];
            optionButtons[i].interactable = true;
        }
        optionPanel.SetActive(true);
    }

    public void ShowOX()
    {
        HidePanels();
        oxPanel.SetActive(true);
    }

    // 윗줄: 다시 접기 · 톡톡 접기 · (다르게 펼치기), 아랫줄: 다음
    // showAlternative: 같은 입체의 다른 전개도 보기 버튼, showTools: 윗줄 버튼들 (결과 화면에서는 숨김)
    public void ShowAfterAnswer(string nextText, bool showAlternative, bool showTools = true)
    {
        HidePanels();
        nextLabel.text = nextText;
        toolRow.SetActive(showTools);
        altButton.SetActive(showAlternative);
        float third = showAlternative ? 0.32f : 0.49f;
        replayRect.anchorMax = new Vector2(third, 1f);
        handRect.anchorMin = new Vector2(showAlternative ? 0.34f : 0.51f, 0f);
        handRect.anchorMax = new Vector2(showAlternative ? 0.66f : 1f, 1f);
        afterPanel.SetActive(true);
    }

    public void HidePanels()
    {
        optionPanel.SetActive(false);
        oxPanel.SetActive(false);
        afterPanel.SetActive(false);
    }

    public void ShowReplaceButton(bool show) { replaceButton.SetActive(show); }

    // 큐브 놀이 버튼: 힌트 · 펼쳐 보기(또는 다시 접기) · 다시 섞기, 맞추면 다음 단계
    // canHint: 아직 못 맞췄고 큐브가 접혀 있을 때만 힌트를 누를 수 있음
    public void ShowCubePanel(bool canNext, bool unfolded, bool canHint = false)
    {
        cubeUnfoldLabel.text = unfolded ? "다시 접기" : "펼쳐 보기";
        cubeHintButton.interactable = canHint;
        cubeNextButton.SetActive(canNext);
        cubePanel.SetActive(true);
    }

    public void HideCubePanel() { cubePanel.SetActive(false); }

    // 큐브 배우기 버튼: 다시 보기 · 힌트, 다 따라 하면 다음 단계 (마지막이면 처음 단계로)
    public void ShowLessonPanel(bool finished, bool last = false)
    {
        lessonNextButton.SetActive(finished);
        lessonNextLabel.text = last ? "다시 섞어서 도전" : "다음 단계";
        lessonPanel.SetActive(true);
    }

    public void HideLessonPanel() { lessonPanel.SetActive(false); }

    // 칠교 놀이 버튼: 처음부터 다시, 다 맞추면 다음 퍼즐 (마지막이면 처음 퍼즐로)
    public void ShowTangramPanel(bool solved, bool last)
    {
        tangramNextButton.SetActive(solved);
        tangramNextLabel.text = last ? "처음 퍼즐로" : "다음 퍼즐";
        tangramPanel.SetActive(true);
    }

    void BuildUI()
    {
        GameObject canvasObj = new GameObject("QuizCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        // 세로로 긴 폰(갤럭시 S24 울트라 19.5:9)에서도 가로 폭은 1080 기준 그대로 -> 글자·버튼이 옆으로 넘치지 않고 위아래로만 늘어남
        scaler.matchWidthOrHeight = 0f;

        // 화면 위 카메라 구멍·둥근 모서리를 피하는 안전 영역 (AR 카메라 화면은 끝까지, UI만 안쪽에)
        safeRect = MakeRect("SafeArea", canvasObj.transform, Vector2.zero, Vector2.one);
        ApplySafeArea();
        Transform root = safeRect;

        // 상단 상태 줄: 레벨 / 난이도 별 / 점수
        Transform status = MakeCard("Status", root, new Vector2(0.03f, 0.932f), new Vector2(0.97f, 0.988f));
        // 처음 화면으로 (놀이를 바꾸고 싶을 때). 씬을 다시 불러서 모든 상태를 깨끗하게 초기화
        // 처음 화면 버튼은 글자 대신 집 아이콘 (글을 못 읽는 아이도 알아봄)
        homeButton = MakeButton("Home", status, "", SizeS, softColor, new Vector2(0.01f, 0.06f), new Vector2(0.13f, 0.94f), () =>
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex), Icons.Kind.House).gameObject;
        levelText = MakeText("Level", status, SizeS, TextAnchor.MiddleLeft, new Vector2(0.16f, 0f), new Vector2(0.45f, 1f));
        starText = MakeText("Stars", status, SizeS, TextAnchor.MiddleCenter, new Vector2(0.38f, 0f), new Vector2(0.68f, 1f));
        starText.color = new Color(0.98f, 0.65f, 0.2f);
        scoreText = MakeText("Score", status, SizeS, TextAnchor.MiddleRight, new Vector2(0.65f, 0f), new Vector2(0.96f, 1f));

        // 문제 카드
        Transform card = MakeCard("Question", root, new Vector2(0.03f, 0.81f), new Vector2(0.97f, 0.922f));
        questionText = MakeText("Text", card, SizeL, TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
        detailText = MakeText("Detail", card, SizeS, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.44f));
        detailText.color = subInk;

        // 남은 시간 막대
        timerBar = MakeArea("Timer", root, new Vector2(0.06f, 0.77f), new Vector2(0.97f, 0.8f));
        Transform track = MakePanel("Track", timerBar.transform, new Vector2(0f, 0.2f), new Vector2(0.86f, 0.8f), softColor);
        timerFill = MakePanel("Fill", track, Vector2.zero, Vector2.one, oColor).GetComponent<Image>();
        timerText = MakeText("Seconds", timerBar.transform, SizeM, TextAnchor.MiddleCenter, new Vector2(0.87f, 0f), new Vector2(1f, 1f));
        timerBar.SetActive(false);

        // 정답/오답 + 점수 계산식
        resultText = MakeText("Result", root, 110, TextAnchor.MiddleCenter, new Vector2(0f, 0.66f), new Vector2(1f, 0.76f));
        Outline outline = resultText.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.white;
        outline.effectDistance = new Vector2(6, -6);
        resultText.gameObject.AddComponent<Shadow>().effectColor = ink;   // 카메라 화면 위에서도 또렷하게

        // 정답/오답 표정 아이콘 (결과 글자 왼쪽 위)
        feedbackIcon = MakeIcon("Feedback", root, Icons.Kind.Happy, new Vector2(0.03f, 0.645f), new Vector2(0.21f, 0.765f));
        feedbackIcon.preserveAspect = true;
        feedbackIcon.gameObject.SetActive(false);

        // 큐브 맞추기 단계 그림 (질문 카드 아래 오른쪽): 이번 단계 목표 + 한 줄 설명
        Transform stage = MakeCard("StagePicture", root, new Vector2(0.58f, 0.6f), new Vector2(0.97f, 0.8f));
        stagePanel = stage.parent.gameObject;
        Text stageLabel = MakeText("Label", stage, SizeS, TextAnchor.MiddleCenter, new Vector2(0f, 0.84f), new Vector2(1f, 0.99f));
        stageLabel.text = "이번 목표";
        stageLabel.color = new Color(0.88f, 0.47f, 0.35f);
        stageImage = MakeIcon("Image", stage, Icons.Kind.CubeBuddy, new Vector2(0.08f, 0.22f), new Vector2(0.92f, 0.85f));
        stageImage.preserveAspect = true;
        stageText = MakeText("Text", stage, SizeS - 6, TextAnchor.MiddleCenter, new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.22f));
        stagePanel.SetActive(false);

        // 안내 문구 (책상 찾음, 큐브 누르기 등): 화면 가운데를 가리지 않게 아래 버튼 바로 위에 얇게
        Transform guide = MakeCard("Guide", root, new Vector2(0.08f, 0.235f), new Vector2(0.92f, 0.29f));
        guideCard = guide.parent.gameObject;
        guideText = MakeText("Text", guide, SizeM, TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));
        guideIcon = MakeIcon("Icon", guide, Icons.Kind.Star, new Vector2(0.03f, 0.1f), new Vector2(0.17f, 0.9f));
        guideIcon.preserveAspect = true;

        // 책상 찾기 안내 카드
        Transform scanCard = MakeCard("ScanGuide", root, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.5f));
        scanPanel = scanCard.parent.gameObject;
        Text scanTitle = MakeText("Title", scanCard, SizeL, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.8f), new Vector2(0.95f, 0.96f));
        scanTitle.text = "책상을 찾아 주세요";
        string[] tips = { "밝은 곳에서 해요", "무늬 없는 책상엔 책을 올려 두세요", "폰을 천천히 좌우로 움직여요" };
        Icons.Kind[] tipIcons = { Icons.Kind.Sun, Icons.Kind.Book, Icons.Kind.Arrows };
        for (int i = 0; i < tips.Length; i++)
        {
            float top = 0.76f - i * 0.17f;
            Image icon = MakeIcon("TipIcon" + i, scanCard, tipIcons[i], new Vector2(0.05f, top - 0.15f), new Vector2(0.18f, top));
            icon.preserveAspect = true;
            Text tip = MakeText("Tip" + i, scanCard, SizeM, TextAnchor.MiddleLeft, new Vector2(0.21f, top - 0.15f), new Vector2(0.97f, top));
            tip.text = tips[i];
        }
        Transform scanTrack = MakePanel("Track", scanCard, new Vector2(0.06f, 0.08f), new Vector2(0.7f, 0.17f), softColor);
        scanFill = MakePanel("Fill", scanTrack, Vector2.zero, new Vector2(0f, 1f), candy[0]).GetComponent<Image>();
        Text scanLabel = MakeText("Label", scanCard, SizeS, TextAnchor.MiddleCenter, new Vector2(0.7f, 0.05f), new Vector2(0.97f, 0.2f));
        scanLabel.text = "찾는 중...";
        scanPanel.SetActive(false);

        // 다시 배치 버튼
        replaceButton = MakeButton("Replace", root, "다시 놓기", SizeS, softColor, new Vector2(0.7f, 0.705f), new Vector2(0.97f, 0.755f), () => onReplace?.Invoke()).gameObject;

        // 보기 4개 (2 x 2)
        optionPanel = MakeArea("Options", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.25f));
        Vector2[] mins = { new Vector2(0f, 0.53f), new Vector2(0.51f, 0.53f), new Vector2(0f, 0f), new Vector2(0.51f, 0f) };
        Vector2[] maxs = { new Vector2(0.49f, 1f), new Vector2(1f, 1f), new Vector2(0.49f, 0.47f), new Vector2(1f, 0.47f) };
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            optionButtons[i] = MakeButton("Option " + i, optionPanel.transform, "", SizeL, candy[i], mins[i], maxs[i], () => onOption?.Invoke(index));
            optionLabels[i] = optionButtons[i].GetComponentInChildren<Text>();
        }

        // O / X
        oxPanel = MakeArea("OX", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.2f));
        MakeButton("O", oxPanel.transform, "O", 130, oColor, new Vector2(0f, 0f), new Vector2(0.49f, 1f), () => onOX?.Invoke(true));
        MakeButton("X", oxPanel.transform, "X", 130, xColor, new Vector2(0.51f, 0f), new Vector2(1f, 1f), () => onOX?.Invoke(false));

        // 답한 뒤: 윗줄 다시 접기 / 톡톡 접기 / 다르게 펼치기, 아랫줄 다음
        afterPanel = MakeArea("After", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.205f));
        toolRow = MakeArea("Tools", afterPanel.transform, new Vector2(0f, 0.53f), new Vector2(1f, 1f));
        replayRect = MakeButton("Replay", toolRow.transform, "다시 접기", SizeM, softColor, new Vector2(0f, 0f), new Vector2(0.32f, 1f), () => onReplay?.Invoke()).GetComponent<RectTransform>();
        handRect = MakeButton("HandFold", toolRow.transform, "톡톡 접기", SizeM, candy[1], new Vector2(0.34f, 0f), new Vector2(0.66f, 1f), () => onHandFold?.Invoke()).GetComponent<RectTransform>();
        altButton = MakeButton("Alternative", toolRow.transform, "다르게 펼치기", SizeS, candy[2], new Vector2(0.68f, 0f), new Vector2(1f, 1f), () => onAlternative?.Invoke()).gameObject;
        Button next = MakeButton("Next", afterPanel.transform, "다음", SizeL, nextColor, new Vector2(0f, 0f), new Vector2(1f, 0.47f), () => onNext?.Invoke());
        nextLabel = next.GetComponentInChildren<Text>();

        // 3x3 큐브 놀이 버튼
        cubePanel = MakeArea("Cube", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.205f));
        cubeHintButton = MakeButton("Hint", cubePanel.transform, "힌트", SizeM, candy[0], new Vector2(0f, 0.53f), new Vector2(0.32f, 1f), () => onCubeHint?.Invoke(), Icons.Kind.Bulb);
        cubeUnfoldLabel = MakeButton("Unfold", cubePanel.transform, "펼쳐 보기", SizeM, candy[2], new Vector2(0.34f, 0.53f), new Vector2(0.66f, 1f), () => onCubeUnfold?.Invoke()).GetComponentInChildren<Text>();
        MakeButton("Shuffle", cubePanel.transform, "다시 섞기", SizeM, softColor, new Vector2(0.68f, 0.53f), new Vector2(1f, 1f), () => onCubeShuffle?.Invoke());
        cubeNextButton = MakeButton("NextLevel", cubePanel.transform, "다음 단계", SizeL, nextColor, new Vector2(0f, 0f), new Vector2(1f, 0.47f), () => onCubeNext?.Invoke()).gameObject;
        cubePanel.SetActive(false);

        // 큐브 배우기 버튼
        lessonPanel = MakeArea("Lesson", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.205f));
        // 큐브 맞추기는 앱이 보여 주는 가이드라 힌트 없이 "다시 보기"만
        MakeButton("Replay", lessonPanel.transform, "이 단계 다시 보기", SizeM, candy[2], new Vector2(0f, 0.53f), new Vector2(1f, 1f), () => onLessonReplay?.Invoke(), Icons.Kind.Replay);
        Button lessonNext = MakeButton("NextLesson", lessonPanel.transform, "다음 단계", SizeL, nextColor, new Vector2(0f, 0f), new Vector2(1f, 0.47f), () => onLessonNext?.Invoke());
        lessonNextButton = lessonNext.gameObject;
        lessonNextLabel = lessonNext.GetComponentInChildren<Text>();
        lessonPanel.SetActive(false);

        // 칠교 놀이 버튼
        tangramPanel = MakeArea("Tangram", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.205f));
        MakeButton("Hint", tangramPanel.transform, "힌트", SizeM, candy[0], new Vector2(0f, 0.53f), new Vector2(0.49f, 1f), () => onTangramHint?.Invoke(), Icons.Kind.Bulb);
        MakeButton("Reset", tangramPanel.transform, "처음부터", SizeM, softColor, new Vector2(0.51f, 0.53f), new Vector2(1f, 1f), () => onTangramReset?.Invoke());
        Button tangramNext = MakeButton("NextPuzzle", tangramPanel.transform, "다음 퍼즐", SizeL, nextColor, new Vector2(0f, 0f), new Vector2(1f, 0.47f), () => onTangramNext?.Invoke());
        tangramNextButton = tangramNext.gameObject;
        tangramNextLabel = tangramNext.GetComponentInChildren<Text>();
        tangramPanel.SetActive(false);

        BuildIntro(canvasObj.transform);   // 인트로 배경은 화면 끝까지 덮음

        HidePanels();
        SetResult("", Color.white);
        SetQuestion("입체파 키드");
        SetDetail("");
        SetStatus("", "", "");
        SetGuide("");
        ShowReplaceButton(false);

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
    }

    // 시작 화면: 큐브 친구 + 제목 + 둥실둥실 별·하트 + 시작 버튼
    void BuildIntro(Transform root)
    {
        RectTransform panel = MakeRect("Intro", root, Vector2.zero, Vector2.one);
        panel.gameObject.AddComponent<Image>().color = new Color(1f, 0.97f, 0.93f, 1f);
        introPanel = panel.gameObject;

        Icons.Kind[] deco = { Icons.Kind.Star, Icons.Kind.Heart, Icons.Kind.Star, Icons.Kind.Heart, Icons.Kind.Star, Icons.Kind.Star };
        Vector2[] spots = { new Vector2(0.12f, 0.88f), new Vector2(0.84f, 0.9f), new Vector2(0.88f, 0.6f), new Vector2(0.1f, 0.55f), new Vector2(0.08f, 0.66f), new Vector2(0.92f, 0.76f) };
        for (int i = 0; i < deco.Length; i++)
        {
            float half = i % 2 == 0 ? 0.07f : 0.055f;
            Image icon = MakeIcon("Deco" + i, panel, deco[i], spots[i] - new Vector2(half, half * 0.56f), spots[i] + new Vector2(half, half * 0.56f));
            icon.preserveAspect = true;
            floaters.Add(icon.rectTransform);
        }

        RectTransform buddyArea = MakeRect("BuddyArea", panel, new Vector2(0.27f, 0.58f), new Vector2(0.73f, 0.84f));
        Image buddy = MakeIcon("CubeBuddy", buddyArea, Icons.Kind.CubeBuddy, Vector2.zero, Vector2.one);
        buddy.preserveAspect = true;
        introBuddy = buddy.rectTransform;

        Text title = MakeText("Title", panel, 140, TextAnchor.MiddleCenter, new Vector2(0f, 0.46f), new Vector2(1f, 0.57f));
        title.text = "입체파 키드";
        title.color = coral;
        Outline titleOutline = title.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = Color.white;
        titleOutline.effectDistance = new Vector2(5, -5);
        title.gameObject.AddComponent<Shadow>().effectColor = ink;

        // 부제 (닌텐도 게임 이름과 겹치지 않게 우리 말로)
        Text sub = MakeText("Subtitle", panel, SizeM, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.4f), new Vector2(0.95f, 0.46f));
        sub.text = "접고 펼치며 키우는 공간 감각";
        sub.color = subInk;

        // 화면마다 가장 중요한 것 하나: 노란 시작 버튼 (노랑 = 앞으로 가기)
        MakeButton("Start", panel, "전개도 퀴즈 시작!", SizeL, nextColor, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.375f), () =>
        {
            introPanel.SetActive(false);
            onStart?.Invoke();
        }, Icons.Kind.Net);

        Text more = MakeText("More", panel, SizeS, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.235f), new Vector2(0.95f, 0.27f));
        more.text = "다른 놀이";
        more.color = subInk;
        // 큐브 배우기와 큐브 놀이는 "큐브 맞추기" 하나로 합침 (초급 해법 8단계를 앱이 보여 주며 모든 면 완성)
        MakeModeCard("LessonStart", panel, "큐브 맞추기", Icons.Kind.CubeBuddy, candy[1], 0, () => onLessonStart?.Invoke());
        MakeModeCard("TangramStart", panel, "칠교 놀이", Icons.Kind.Tangram, candy[2], 1, () => onTangramStart?.Invoke());

        Text hint = MakeText("Hint", panel, SizeS, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.02f), new Vector2(0.95f, 0.06f));
        hint.text = "책상 앞에 앉아서 시작해요";
        hint.color = subInk;
    }

    // 인트로 아래 놀이 카드: 위에 아이콘, 아래 이름 (세 장을 한 줄로)
    void MakeModeCard(string name, Transform parent, string label, Icons.Kind icon, Color color, int column, System.Action onClick)
    {
        float left = 0.08f + column * 0.43f;
        Button button = MakeButton(name, parent, "", SizeS, color, new Vector2(left, 0.075f), new Vector2(left + 0.41f, 0.225f), () =>
        {
            introPanel.SetActive(false);
            onClick();
        });
        Transform face = button.targetGraphic.transform;
        Image image = MakeIcon("Icon", face, icon, new Vector2(0.2f, 0.36f), new Vector2(0.8f, 0.92f));
        image.preserveAspect = true;
        Text text = MakeText("Name", face, SizeS, TextAnchor.MiddleCenter, new Vector2(0f, 0.04f), new Vector2(1f, 0.36f));
        text.text = label;
    }

    Image MakeIcon(string name, Transform parent, Icons.Kind kind, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = Icons.Get(kind);
        image.raycastTarget = false;
        return image;
    }

    // 둥근 모서리 사각형 스프라이트 (9-slice로 늘려도 모서리가 유지됨)
    static Sprite MakeRoundedSprite(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d + 0.5f));
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    GameObject MakeArea(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        return MakeRect(name, parent, anchorMin, anchorMax).gameObject;
    }

    Transform MakePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        return rect;
    }

    // 테두리 있는 카드: 바깥은 잉크색(아래쪽이 두꺼워 그림자처럼), 안쪽은 크림색. 안쪽 Transform을 돌려줌
    Transform MakeCard(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
    {
        Transform back = MakePanel(name, parent, anchorMin, anchorMax, ink);
        RectTransform face = (RectTransform)MakePanel("Face", back, Vector2.zero, Vector2.one, new Color(1f, 0.99f, 0.96f));
        face.offsetMin = new Vector2(4f, 10f);
        face.offsetMax = new Vector2(-4f, -4f);
        return face;
    }

    Text MakeText(string name, Transform parent, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = customFont != null ? FontStyle.Normal : FontStyle.Bold;   // Jua는 원래 굵어서 Bold를 빼야 깔끔
        text.alignment = align;
        text.color = ink;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    // 스티커 버튼: 잉크색 바닥(테두리 + 아래 그림자) 위에 색 면. 누르면 색 면이 쏙 내려감 (ButtonSquish)
    // icon: 글자 왼쪽 아이콘 (label이 비어 있으면 가운데에 아이콘만)
    Button MakeButton(string name, Transform parent, string label, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick, Icons.Kind? icon = null)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Image back = rect.gameObject.AddComponent<Image>();
        back.sprite = rounded;
        back.type = Image.Type.Sliced;
        back.color = ink;
        RectTransform faceRect = MakeRect("Face", rect, Vector2.zero, Vector2.one);
        faceRect.offsetMin = new Vector2(5f, 14f);
        faceRect.offsetMax = new Vector2(-5f, -5f);
        Image face = faceRect.gameObject.AddComponent<Image>();
        face.sprite = rounded;
        face.type = Image.Type.Sliced;
        face.color = color;
        face.raycastTarget = false;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        ColorBlock colors = button.colors;
        colors.pressedColor = new Color(0.92f, 0.92f, 0.92f);
        colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.55f);
        button.colors = colors;
        rect.gameObject.AddComponent<ButtonSquish>().face = faceRect;
        button.onClick.AddListener(() => Sfx.Play("tap", 0.6f));
        button.onClick.AddListener(onClick);

        Text text = MakeText("Label", faceRect, size, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
        text.text = label;
        if (icon.HasValue)
        {
            bool iconOnly = string.IsNullOrEmpty(label);
            Image image = MakeIcon("Icon", faceRect, icon.Value, iconOnly ? new Vector2(0.15f, 0.12f) : new Vector2(0.04f, 0.14f), iconOnly ? new Vector2(0.85f, 0.88f) : new Vector2(0.24f, 0.86f));
            image.preserveAspect = true;
            if (!iconOnly) text.rectTransform.anchorMin = new Vector2(0.18f, 0f);
        }
        return button;
    }
}
