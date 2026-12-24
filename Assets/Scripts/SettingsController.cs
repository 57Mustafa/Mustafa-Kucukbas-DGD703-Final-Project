using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The three Settings controls: volume slider, music toggle and quality dropdown.
/// Values are saved with PlayerPrefs. The saved volume and quality are applied once when the game starts,
/// the music follows the MusicPlayer of whatever scene is open. Lives on the Settings panel prefab,
/// so the Main Menu and the Pause screen share the same panel.
/// </summary>
public class SettingsController : MonoBehaviour
{
    public const string VolumeKey = "Settings.Volume";
    public const string MusicKey = "Settings.Music";
    public const string QualityKey = "Settings.Quality";

    [SerializeField] Slider volumeSlider;
    [SerializeField] Toggle musicToggle;
    [SerializeField] TMP_Dropdown qualityDropdown;

    /// <summary>The MORE OPTIONS button: the open scene shows its options card (vibration, calm scroll, language...).</summary>
    public static event System.Action MoreRequested;
    public void OpenMore() => MoreRequested?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplySaved()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        QualitySettings.SetQualityLevel(SavedQuality(), true);
    }

    static int SavedQuality() =>
        Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, QualitySettings.GetQualityLevel()), 0, QualitySettings.names.Length - 1);

    void Awake()
    {
        Loc.OnChanged += FillQualityNames;
        FillQualityNames();
        volumeSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(VolumeKey, 1f));
        musicToggle.SetIsOnWithoutNotify(PlayerPrefs.GetInt(MusicKey, 1) == 1);
    }

    void OnDestroy() => Loc.OnChanged -= FillQualityNames;

    /// <summary>Low / Medium / High in the chosen language.</summary>
    void FillQualityNames()
    {
        qualityDropdown.ClearOptions();
        var names = new System.Collections.Generic.List<string>();
        foreach (string n in QualitySettings.names) names.Add(Loc.T(n));
        qualityDropdown.AddOptions(names);
        qualityDropdown.SetValueWithoutNotify(SavedQuality());
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
    }

    public void SetMusic(bool isOn)
    {
        PlayerPrefs.SetInt(MusicKey, isOn ? 1 : 0);
        var music = FindFirstObjectByType<MusicPlayer>();
        if (music != null) music.SetEnabled(isOn);
    }

    public void SetQuality(int index)
    {
        QualitySettings.SetQualityLevel(index, true);
        PlayerPrefs.SetInt(QualityKey, index);
    }
}
