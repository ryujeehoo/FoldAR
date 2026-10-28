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

    Font font;
    Sprite rounded;
    Text questionText, levelText, starText, scoreText, resultText, detailText, guideText, nextLabel, timerText;
    GameObject optionPanel, oxPanel, afterPanel, replaceButton, timerBar, altButton;
    Image timerFill;
    RectTransform nextRect;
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

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
    public void SetDetail(string text) { detailText.text = text; }
    public void SetGuide(string text) { guideText.text = text; guideText.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text)); }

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

    // showAlternative: 같은 입체의 다른 전개도 보기 버튼
    public void ShowAfterAnswer(string nextText, bool showAlternative)
    {
        HidePanels();
        nextLabel.text = nextText;
        altButton.SetActive(showAlternative);
        nextRect.anchorMin = new Vector2(showAlternative ? 0.66f : 0.4f, 0f);
        afterPanel.SetActive(true);
    }

    public void HidePanels()
    {
        optionPanel.SetActive(false);
        oxPanel.SetActive(false);
        afterPanel.SetActive(false);
    }

    public void ShowReplaceButton(bool show) { replaceButton.SetActive(show); }

    void BuildUI()
    {
        GameObject canvasObj = new GameObject("QuizCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);
        canvasObj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasObj.transform;

        // 상단 상태 줄: 레벨 / 난이도 별 / 점수
        Transform status = MakePanel("Status", root, new Vector2(0.03f, 0.935f), new Vector2(0.97f, 0.985f), cardColor);
        levelText = MakeText("Level", status, 38, TextAnchor.MiddleLeft, new Vector2(0.04f, 0f), new Vector2(0.4f, 1f));
        starText = MakeText("Stars", status, 40, TextAnchor.MiddleCenter, new Vector2(0.35f, 0f), new Vector2(0.7f, 1f));
        starText.color = new Color(0.98f, 0.65f, 0.2f);
        scoreText = MakeText("Score", status, 40, TextAnchor.MiddleRight, new Vector2(0.65f, 0f), new Vector2(0.96f, 1f));

        // 문제 카드
        Transform card = MakePanel("Question", root, new Vector2(0.03f, 0.83f), new Vector2(0.97f, 0.925f), cardColor);
        questionText = MakeText("Text", card, 58, TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

        // 남은 시간 막대
        timerBar = MakeArea("Timer", root, new Vector2(0.06f, 0.795f), new Vector2(0.97f, 0.828f));
        Transform track = MakePanel("Track", timerBar.transform, new Vector2(0f, 0.2f), new Vector2(0.86f, 0.8f), softColor);
        timerFill = MakePanel("Fill", track, Vector2.zero, Vector2.one, oColor).GetComponent<Image>();
        timerText = MakeText("Seconds", timerBar.transform, 44, TextAnchor.MiddleCenter, new Vector2(0.87f, 0f), new Vector2(1f, 1f));
        timerBar.SetActive(false);

        // 정답/오답 + 점수 계산식
        resultText = MakeText("Result", root, 96, TextAnchor.MiddleCenter, new Vector2(0f, 0.7f), new Vector2(1f, 0.79f));
        Outline outline = resultText.gameObject.AddComponent<Outline>();
        outline.effectColor = Color.white;
        outline.effectDistance = new Vector2(4, -4);
        detailText = MakeText("Detail", root, 42, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.655f), new Vector2(0.95f, 0.7f));
        detailText.gameObject.AddComponent<Outline>().effectColor = Color.white;

        // 안내 문구 (책상 인식 중 등)
        Transform guide = MakePanel("Guide", root, new Vector2(0.1f, 0.46f), new Vector2(0.9f, 0.54f), cardColor);
        guideText = MakeText("Text", guide, 50, TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f));

        // 다시 배치 버튼
        replaceButton = MakeButton("Replace", root, "다시 놓기", 34, softColor, new Vector2(0.7f, 0.745f), new Vector2(0.97f, 0.79f), () => onReplace?.Invoke()).gameObject;

        // 보기 4개 (2 x 2)
        optionPanel = MakeArea("Options", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.25f));
        Vector2[] mins = { new Vector2(0f, 0.53f), new Vector2(0.51f, 0.53f), new Vector2(0f, 0f), new Vector2(0.51f, 0f) };
        Vector2[] maxs = { new Vector2(0.49f, 1f), new Vector2(1f, 1f), new Vector2(0.49f, 0.47f), new Vector2(1f, 0.47f) };
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            optionButtons[i] = MakeButton("Option " + i, optionPanel.transform, "", 58, candy[i], mins[i], maxs[i], () => onOption?.Invoke(index));
            optionLabels[i] = optionButtons[i].GetComponentInChildren<Text>();
        }

        // O / X
        oxPanel = MakeArea("OX", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.2f));
        MakeButton("O", oxPanel.transform, "O", 140, oColor, new Vector2(0f, 0f), new Vector2(0.49f, 1f), () => onOX?.Invoke(true));
        MakeButton("X", oxPanel.transform, "X", 140, xColor, new Vector2(0.51f, 0f), new Vector2(1f, 1f), () => onOX?.Invoke(false));

        // 답한 뒤: 다시 접기 / 다른 전개도 / 다음
        afterPanel = MakeArea("After", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.12f));
        MakeButton("Replay", afterPanel.transform, "다시 접기", 44, softColor, new Vector2(0f, 0f), new Vector2(0.32f, 1f), () => onReplay?.Invoke());
        altButton = MakeButton("Alternative", afterPanel.transform, "다르게 펼치기", 44, candy[2], new Vector2(0.34f, 0f), new Vector2(0.64f, 1f), () => onAlternative?.Invoke()).gameObject;
        Button next = MakeButton("Next", afterPanel.transform, "다음", 54, nextColor, new Vector2(0.4f, 0f), new Vector2(1f, 1f), () => onNext?.Invoke());
        nextLabel = next.GetComponentInChildren<Text>();
        nextRect = next.GetComponent<RectTransform>();

        HidePanels();
        SetResult("", Color.white);
        SetQuestion("입체파 키드");
        SetDetail("");
        SetStatus("", "", "");
        ShowReplaceButton(false);

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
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

    Text MakeText(string name, Transform parent, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = align;
        text.color = ink;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Button MakeButton(string name, Transform parent, string label, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.color = color;
        Button button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);

        Text text = MakeText("Label", rect, size, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
        text.text = label;
        return button;
    }
}
