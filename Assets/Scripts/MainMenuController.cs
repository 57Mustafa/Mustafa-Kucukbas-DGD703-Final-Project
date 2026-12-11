using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Main Menu buttons. Each public method is linked to a Button's OnClick() event in the Inspector.
/// The Settings panel closes itself (its Back button calls PanelPop.Close).
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject levelsPanel;
    [SerializeField] string gameScene = "Game";

    void Start()
    {
        // the menu always opens with the settings panel closed
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (levelsPanel != null) levelsPanel.SetActive(false);
    }

    /// <summary>PLAY continues with the next level the player has not finished.</summary>
    public void Play()
    {
        PlayerPrefs.SetInt(GameController.PickKey, 0);
        SceneManager.LoadScene(gameScene);
    }

    public void OpenLevels()
    {
        levelsPanel.SetActive(true);
    }

    /// <summary>Called by the level map: play that level (again).</summary>
    public void PlayLevel(int level)
    {
        PlayerPrefs.SetInt(GameController.PickKey, level);
        SceneManager.LoadScene(gameScene);
    }

    public void OpenSettings()
    {
        settingsPanel.SetActive(true);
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
