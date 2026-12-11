using UnityEngine;

/// <summary>Plays the looping background music. It follows the music switch from the Settings screen.</summary>
[RequireComponent(typeof(AudioSource))]
public class MusicPlayer : MonoBehaviour
{
    AudioSource source;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        source.mute = PlayerPrefs.GetInt(SettingsController.MusicKey, 1) == 0;
    }

    public void SetEnabled(bool isOn) => source.mute = !isOn;
}
