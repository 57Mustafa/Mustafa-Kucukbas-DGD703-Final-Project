using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The three Settings controls: volume slider, music toggle and quality dropdown.
/// Values are saved with PlayerPrefs, so they are still there the next time the game starts.
/// </summary>
public class SettingsController : MonoBehaviour
{
    const string VolumeKey = "Settings.Volume";
    const string MusicKey = "Settings.Music";
    const string QualityKey = "Settings.Quality";

    [SerializeField] Slider volumeSlider;
    [SerializeField] Toggle musicToggle;
    [SerializeField] TMP_Dropdown qualityDropdown;
    [SerializeField] AudioSource music;

    void Awake()
    {
        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));

        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        bool musicOn = PlayerPrefs.GetInt(MusicKey, 1) == 1;
        int quality = Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);

        volumeSlider.SetValueWithoutNotify(volume);
        musicToggle.SetIsOnWithoutNotify(musicOn);
        qualityDropdown.SetValueWithoutNotify(quality);

        Apply(volume, musicOn, quality);
    }

    void Apply(float volume, bool musicOn, int quality)
    {
        AudioListener.volume = volume;
        if (music != null) music.mute = !musicOn;
        QualitySettings.SetQualityLevel(quality, true);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void SetMusic(bool isOn)
    {
        if (music != null) music.mute = !isOn;
        PlayerPrefs.SetInt(MusicKey, isOn ? 1 : 0);
    }

    public void SetQuality(int index)
    {
        QualitySettings.SetQualityLevel(index, true);
        PlayerPrefs.SetInt(QualityKey, index);
    }
}
