using DG.Tweening;
using UnityEngine;

/// <summary>
/// Plays the looping background music of its scene. The music fades in, steps back while a win or lose melody plays
/// and fades out when the scene is left. It follows the music switch from the Settings screen.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    [SerializeField] float fadeIn = 1.2f;
    [Tooltip("Share of the normal volume while a win or lose melody plays.")]
    [SerializeField] float duckTo = 0.25f;

    static MusicPlayer current;

    AudioSource source;
    float fullVolume;

    void Awake()
    {
        current = this;
        source = GetComponent<AudioSource>();
        source.mute = PlayerPrefs.GetInt(SettingsController.MusicKey, 1) == 0;
        fullVolume = source.volume;
        source.volume = 0f;
        Fade(fullVolume, fadeIn);
    }

    void OnDestroy() { if (current == this) current = null; }

    public void SetEnabled(bool isOn) => source.mute = !isOn;

    Tween Fade(float to, float time)
    {
        source.DOKill();
        return source.DOFade(to, time).SetUpdate(true).SetLink(gameObject);
    }

    /// <summary>Lowers the music for some seconds, then brings it back.</summary>
    public static void Duck(float seconds)
    {
        if (current == null) return;
        var m = current;
        m.Fade(m.fullVolume * m.duckTo, 0.15f)
            .OnComplete(() => m.source.DOFade(m.fullVolume, 0.8f).SetDelay(seconds).SetUpdate(true).SetLink(m.gameObject));
    }

    public static void FadeOut(float seconds)
    {
        if (current != null) current.Fade(0f, seconds);
    }
}
