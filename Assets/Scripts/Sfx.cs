using System.Collections.Generic;
using UnityEngine;

// 효과음 재생 (소리 파일은 Sim/make_sounds.py로 직접 합성해서 Resources/Sounds에 둠)
public static class Sfx
{
    static AudioSource source;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static void Play(string name, float volume = 1f)
    {
        if (source == null)
        {
            GameObject obj = new GameObject("Sfx");
            Object.DontDestroyOnLoad(obj);
            source = obj.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }
        if (!clips.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            clips[name] = clip;
        }
        if (clip != null) source.PlayOneShot(clip, volume);
    }
}
