using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fills the numbers of the home screen from the save data: the top bar (stars, coins, lives), the PLAY label,
/// the profile page and the awards page. Also hides the PLAY button on the other tabs.
/// </summary>
public class HomeHub : MonoBehaviour
{
    [System.Serializable]
    public class AwardRow { public TMP_Text title; public TMP_Text progress; public Image fill; }

    [Header("Top bar")]
    [SerializeField] TMP_Text starsText;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text livesText;

    [Header("Home")]
    [SerializeField] GameObject playButton;
    [SerializeField] TMP_Text playLabel;
    [SerializeField] BottomNav nav;

    [Header("Profile")]
    [SerializeField] TMP_Text levelValue;
    [SerializeField] TMP_Text starsValue;
    [SerializeField] TMP_Text winsValue;
    [SerializeField] TMP_Text coinsValue;

    [Header("Awards")]
    [SerializeField] AwardRow[] awards;

    float nextTick;

    void OnEnable()
    {
        nav.Changed += OnTab;
        Refresh();
    }

    void OnDisable() { nav.Changed -= OnTab; }

    void Update()
    {
        if (Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + 0.5f;
        RefreshTopBar();
    }

    void OnTab(int index)
    {
        playButton.SetActive(index == 2);
        Refresh();
    }

    public void Refresh()
    {
        if (SaveSystem.Data == null) SaveSystem.Load();
        var d = SaveSystem.Data;
        RefreshTopBar();
        playLabel.text = "PLAY  " + d.level;
        if (levelValue != null) levelValue.text = d.level.ToString();
        if (starsValue != null) starsValue.text = d.totalStars.ToString();
        if (winsValue != null) winsValue.text = d.totalWins.ToString();
        if (coinsValue != null) coinsValue.text = d.coins.ToString();
        SetAward(0, d.totalWins, 5);
        SetAward(1, d.totalStars, 30);
        SetAward(2, d.level, 20);
        SetAward(3, d.coins, 1000);
    }

    void SetAward(int i, int value, int goal)
    {
        if (awards == null || i >= awards.Length) return;
        awards[i].progress.text = Mathf.Min(value, goal) + " / " + goal;
        awards[i].fill.fillAmount = Mathf.Clamp01(value / (float)goal);
    }

    void RefreshTopBar()
    {
        if (SaveSystem.Data == null) return;
        starsText.text = SaveSystem.Data.totalStars.ToString();
        coinsText.text = Economy.Coins.ToString();
        int lives = Economy.Lives;
        if (lives >= Economy.MaxLives) livesText.text = lives + " MAX";
        else
        {
            int s = Mathf.CeilToInt((float)Economy.SecondsToNextLife);
            livesText.text = lives + "  " + (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
