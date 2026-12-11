using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The level map of the Main Menu. Shows every level with its stars and best score,
/// the next level is highlighted and the levels after it are locked. Tapping a level starts it.
/// </summary>
public class LevelSelectController : MonoBehaviour
{
    [SerializeField] LevelButton levelButtonPrefab;
    [SerializeField] RectTransform content;
    [SerializeField] ScrollRect scroll;
    [SerializeField] TMP_Text summaryText;
    [SerializeField] MainMenuController menu;

    LevelButton[] buttons;

    void OnEnable() => Rebuild();

    void Rebuild()
    {
        if (SaveSystem.Data == null) SaveSystem.Load();
        var d = SaveSystem.Data;
        int count = LevelDatabase.Count;

        if (buttons == null)
        {
            buttons = new LevelButton[count];
            for (int i = 0; i < count; i++)
            {
                var b = Instantiate(levelButtonPrefab, content);
                b.name = "Level" + (i + 1);
                int level = i + 1;
                b.Button.onClick.AddListener(() => menu.PlayLevel(level));
                buttons[i] = b;
            }
        }

        for (int i = 0; i < count; i++)
            buttons[i].Setup(i + 1, d.StarsFor(i + 1), d.BestFor(i + 1), i + 1 <= d.level, i + 1 == d.level);

        summaryText.text = "STARS " + d.totalStars + "      LEVEL " + d.level;
        Canvas.ForceUpdateCanvases();
        // scroll so the row of the current level is near the top of the list
        const int columns = 4; const float rowHeight = 226f; const float padding = 28f;
        int rows = Mathf.CeilToInt(count / (float)columns);
        float contentHeight = rows * rowHeight + padding;
        float viewHeight = ((RectTransform)scroll.transform).rect.height;
        float y = Mathf.Max(0f, ((d.level - 1) / columns - 1) * rowHeight);
        float range = Mathf.Max(1f, contentHeight - viewHeight);
        scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - y / range);
    }
}
