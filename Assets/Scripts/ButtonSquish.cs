using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 버튼을 누르면 말랑하게 쏙 들어갔다가, 떼면 통 튀어나옴 (누른 느낌을 손가락 밑에서 바로 보여 줌)
// face가 있으면 색 면이 아래 그림자 쪽으로 눌려 내려가서 진짜 버튼을 누른 것처럼 보임
public class ButtonSquish : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float pressedScale = 0.95f;
    public RectTransform face;
    public float pressDepth = 9f;
    float target = 1f;
    float velocity;
    float scale = 1f;
    Vector2 faceBase;
    bool hasBase;
    Selectable selectable;

    void Awake() { selectable = GetComponent<Selectable>(); }

    public void OnPointerDown(PointerEventData e)
    {
        if (selectable != null && !selectable.IsInteractable()) return;
        target = pressedScale;
        SetPressed(true);
    }

    public void OnPointerUp(PointerEventData e) { Release(); }
    public void OnPointerExit(PointerEventData e) { Release(); }

    void Release()
    {
        target = 1f;
        SetPressed(false);
    }

    void SetPressed(bool pressed)
    {
        if (face == null) return;
        if (!hasBase)
        {
            faceBase = face.anchoredPosition;
            hasBase = true;
        }
        face.anchoredPosition = faceBase - new Vector2(0f, pressed ? pressDepth : 0f);
    }

    void OnDisable()
    {
        target = 1f;
        scale = 1f;
        velocity = 0f;
        transform.localScale = Vector3.one;
        SetPressed(false);
    }

    void Update()
    {
        // 용수철처럼: 떼면 1보다 살짝 커졌다가 돌아옴
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float force = (target - scale) * 400f - velocity * 22f;
        velocity += force * dt;
        scale += velocity * dt;
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
