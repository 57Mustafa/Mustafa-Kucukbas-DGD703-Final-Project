using UnityEngine;

/// <summary>
/// Main Menu buttons. Each public method is linked to a Button's OnClick() event in the Inspector.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] GameObject settingsPanel;

    void Start()
    {
        // the menu always opens with the settings panel closed
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void Play()
    {
        // the game scene comes in a later week; for now we only log the click
        Debug.Log("Play clicked");
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = value;
    }

    public void Quit()
    {
        Debug.Log("Quit clicked");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
