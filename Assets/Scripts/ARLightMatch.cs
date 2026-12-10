using UnityEngine;
using UnityEngine.XR.ARFoundation;

// AR 조명 추정: 카메라로 본 방 밝기와 색에 맞춰 가상 조명을 바꿈
// 어두운 방에서는 입체도 어둡게, 노란 조명 아래에서는 살짝 노랗게 보여서 덜 튀어 보임
[RequireComponent(typeof(Light))]
public class ARLightMatch : MonoBehaviour
{
    public ARCameraManager cameraManager;
    public float minIntensity = 0.85f;   // 어두운 방에서도 면 색이 칙칙해지지 않게
    public float maxIntensity = 1.5f;

    Light targetLight;

    void Awake()
    {
        targetLight = GetComponent<Light>();
    }

    void OnEnable()
    {
        if (cameraManager == null) return;
        cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor;
        cameraManager.frameReceived += OnFrame;
    }

    void OnDisable()
    {
        if (cameraManager != null) cameraManager.frameReceived -= OnFrame;
    }

    void OnFrame(ARCameraFrameEventArgs args)
    {
        if (args.lightEstimation.averageBrightness.HasValue)
        {
            float target = Mathf.Clamp(args.lightEstimation.averageBrightness.Value * 2.4f, minIntensity, maxIntensity);
            targetLight.intensity = Mathf.Lerp(targetLight.intensity, target, 0.1f);
        }
        if (args.lightEstimation.colorCorrection.HasValue)
        {
            Color c = args.lightEstimation.colorCorrection.Value;
            // 색은 살짝만 따라가게 (너무 물들면 면 색 구분이 어려움)
            targetLight.color = Color.Lerp(Color.white, new Color(c.r, c.g, c.b) / Mathf.Max(0.01f, c.maxColorComponent), 0.35f);
        }
    }
}
