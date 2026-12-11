using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main Menu buttons. Each public method is linked to a Button's OnClick() event in the Inspector.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] GameObject settingsPanel;
    [SerializeField] PanelPop settingsPop;
    [SerializeField] string gameScene = "Game";

    void Start()
    {
        // the menu always opens with the settings panel closed
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void Play()
    {
        SceneManager.LoadScene(gameScene);
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        settingsPop.Close();
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
