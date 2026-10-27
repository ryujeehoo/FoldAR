using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 퀴즈 화면 UI를 코드로 만드는 스크립트
// (한글이 바로 보이도록 기본 Text + 내장 폰트 사용)
public class QuizUI : MonoBehaviour
{
    public System.Action<int> onOption;
    public System.Action<bool> onOX;
    public System.Action onNext;
    public System.Action onReplay;
    public System.Action onReplace;

    Font font;
    Text questionText, scoreText, resultText, guideText, nextLabel;
    GameObject optionPanel, oxPanel, afterPanel, replaceButton;
    readonly Text[] optionLabels = new Text[4];
    readonly Button[] optionButtons = new Button[4];

    static readonly Color panelColor = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color buttonColor = new Color(0.17f, 0.36f, 0.62f, 0.92f);
    static readonly Color oColor = new Color(0.12f, 0.55f, 0.42f, 0.92f);
    static readonly Color xColor = new Color(0.75f, 0.27f, 0.25f, 0.92f);
    static readonly Color grayColor = new Color(0.3f, 0.3f, 0.3f, 0.85f);

    void Awake()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
    public void SetScore(string text) { scoreText.text = text; }
    public void SetGuide(string text) { guideText.text = text; guideText.gameObject.SetActive(!string.IsNullOrEmpty(text)); }

    public void SetResult(string text, Color color)
    {
        resultText.text = text;
        resultText.color = color;
    }

    // colors를 주면 버튼을 그 색으로 칠함 (마주 보는 면 문제)
    public void ShowOptions(string[] labels, Color[] colors = null)
    {
        HidePanels();
        for (int i = 0; i < 4; i++)
        {
            optionLabels[i].text = labels[i];
            optionLabels[i].color = colors != null ? new Color(0.1f, 0.1f, 0.15f) : Color.white;
            optionButtons[i].image.color = colors != null ? colors[i] : buttonColor;
            optionButtons[i].interactable = true;
        }
        optionPanel.SetActive(true);
    }

    public void ShowOX()
    {
        HidePanels();
        oxPanel.SetActive(true);
    }

    public void ShowAfterAnswer(string nextText)
    {
        HidePanels();
        nextLabel.text = nextText;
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

        // 상단: 문제 + 점수
        Transform top = MakePanel("Top", root, new Vector2(0f, 0.85f), new Vector2(1f, 1f), panelColor);
        questionText = MakeText("Question", top, 52, TextAnchor.MiddleCenter, new Vector2(0.04f, 0f), new Vector2(0.96f, 0.72f));
        scoreText = MakeText("Score", top, 36, TextAnchor.MiddleRight, new Vector2(0.5f, 0.7f), new Vector2(0.96f, 0.97f));

        // 정답/오답 표시
        resultText = MakeText("Result", root, 90, TextAnchor.MiddleCenter, new Vector2(0f, 0.7f), new Vector2(1f, 0.8f));
        resultText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3);

        // 안내 문구 (바닥 인식 중 등)
        guideText = MakeText("Guide", root, 50, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.45f), new Vector2(0.95f, 0.55f));
        guideText.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);

        // 다시 배치 버튼
        replaceButton = MakeButton("Replace", root, "다시 배치", 34, grayColor, new Vector2(0.68f, 0.8f), new Vector2(0.97f, 0.84f), () => onReplace?.Invoke()).gameObject;

        // 보기 4개 (2 x 2)
        optionPanel = MakeArea("Options", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.25f));
        Vector2[] mins = { new Vector2(0f, 0.53f), new Vector2(0.51f, 0.53f), new Vector2(0f, 0f), new Vector2(0.51f, 0f) };
        Vector2[] maxs = { new Vector2(0.49f, 1f), new Vector2(1f, 1f), new Vector2(0.49f, 0.47f), new Vector2(1f, 0.47f) };
        for (int i = 0; i < 4; i++)
        {
            int index = i;
            optionButtons[i] = MakeButton("Option " + i, optionPanel.transform, "", 54, buttonColor, mins[i], maxs[i], () => onOption?.Invoke(index));
            optionLabels[i] = optionButtons[i].GetComponentInChildren<Text>();
        }

        // O / X
        oxPanel = MakeArea("OX", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.2f));
        MakeButton("O", oxPanel.transform, "O", 130, oColor, new Vector2(0f, 0f), new Vector2(0.49f, 1f), () => onOX?.Invoke(true));
        MakeButton("X", oxPanel.transform, "X", 130, xColor, new Vector2(0.51f, 0f), new Vector2(1f, 1f), () => onOX?.Invoke(false));

        // 답한 뒤: 다시 보기 / 다음 문제
        afterPanel = MakeArea("After", root, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.12f));
        MakeButton("Replay", afterPanel.transform, "다시 접기", 50, grayColor, new Vector2(0f, 0f), new Vector2(0.38f, 1f), () => onReplay?.Invoke());
        nextLabel = MakeButton("Next", afterPanel.transform, "다음 문제", 54, buttonColor, new Vector2(0.4f, 0f), new Vector2(1f, 1f), () => onNext?.Invoke()).GetComponentInChildren<Text>();

        HidePanels();
        SetResult("", Color.white);
        SetQuestion("");
        SetScore("");
        ShowReplaceButton(false);

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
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
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    Text MakeText(string name, Transform parent, int size, TextAnchor align, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Button MakeButton(string name, Transform parent, string label, int size, Color color, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rect = MakeRect(name, parent, anchorMin, anchorMax);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        Button button = rect.gameObject.AddComponent<Button>();
        button.onClick.AddListener(onClick);

        Text text = MakeText("Label", rect, size, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one);
        text.text = label;
        return button;
    }
}
