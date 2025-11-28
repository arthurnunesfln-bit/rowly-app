// Assets/_Audio/OneShotAudio.cs
using UnityEngine;
using UnityEngine.Audio;

public class OneShotAudio : MonoBehaviour
{
    private AudioSource _src;

    public static void PlayAt(AudioClip clip, Vector3 pos, AudioMixerGroup grp, float vol, float pitch, float spatial)
    {
        var go = new GameObject("SFX_OneShot");
        go.transform.position = pos;
        var osa = go.AddComponent<OneShotAudio>();
        osa._src = go.AddComponent<AudioSource>();
        osa._src.clip = clip;
        osa._src.volume = vol;
        osa._src.pitch = pitch;
        osa._src.spatialBlend = spatial;
        osa._src.outputAudioMixerGroup = grp;
        osa._src.Play();
        Destroy(go, clip.length / Mathf.Max(0.01f, osa._src.pitch) + 0.05f);
    }
}
