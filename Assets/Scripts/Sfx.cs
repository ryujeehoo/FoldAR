using System.Collections.Generic;
using UnityEngine;

// 효과음 재생 (소리 파일은 Sim/make_sounds.py로 직접 합성해서 Resources/Sounds에 둠)
// pitch: 1보다 크면 높은 소리 (조각을 연속으로 맞출수록 음을 올려서 신나게)
// 같은 소리가 기계처럼 똑같이 들리지 않게 음높이를 아주 조금씩 흔듦
public static class Sfx
{
    const int Voices = 6;   // 소리가 겹쳐도 앞 소리가 끊기지 않게 여러 채널
    static AudioSource[] sources;
    static int next;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static void Play(string name, float volume = 1f, float pitch = 1f)
    {
        if (sources == null || sources[0] == null)
        {
            GameObject obj = new GameObject("Sfx");
            Object.DontDestroyOnLoad(obj);
            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                sources[i] = obj.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
        }
        if (!clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            clips[name] = clip;
        }
        if (clip == null) return;
        AudioSource source = sources[next];
        next = (next + 1) % Voices;
        source.pitch = pitch * Random.Range(0.97f, 1.03f);
        source.PlayOneShot(clip, volume);
    }
}

// 짧은 진동 (안드로이드). 조각이 딱 맞을 때, 정답일 때 손끝으로도 알려 줌
public static class Haptics
{
#if UNITY_ANDROID && !UNITY_EDITOR
    static AndroidJavaObject vibrator;
    static bool failed;
    static bool useLegacy;   // 항상 false: Handheld.Vibrate가 코드에 있어야 진동 권한(VIBRATE)이 앱에 들어감
#endif

    public static void Tap(int milliseconds = 25)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (useLegacy) Handheld.Vibrate();
        if (failed) return;
        try
        {
            if (vibrator == null)
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
            }
            using (AndroidJavaClass effect = new AndroidJavaClass("android.os.VibrationEffect"))
            using (AndroidJavaObject oneShot = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, -1))
            {
                vibrator.Call("vibrate", oneShot);
            }
        }
        catch (System.Exception)
        {
            failed = true;   // 진동이 안 되는 폰이면 조용히 넘어감
        }
#endif
    }
}
