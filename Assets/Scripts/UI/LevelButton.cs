using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One cell of the level map: level number, earned stars, best score, or a lock.</summary>
public class LevelButton : MonoBehaviour
{
    [SerializeField] Button button;
    [SerializeField] Image background;
    [SerializeField] TMP_Text numberText;
    [SerializeField] TMP_Text bestText;
    [SerializeField] Image[] stars;
    [SerializeField] GameObject lockOverlay;

    static readonly Color Current = new Color32(0xF3, 0xC2, 0x55, 255);
    static readonly Color Done = Color.white;
    static readonly Color Locked = new Color(0.55f, 0.5f, 0.7f, 1f);

    public int Level { get; private set; }
    public Button Button => button;

    public void Setup(int level, int earnedStars, int bestScore, bool unlocked, bool isCurrent)
    {
        Level = level;
        numberText.text = level.ToString();
        bestText.text = bestScore > 0 ? bestScore.ToString() : "";
        button.interactable = unlocked;
        lockOverlay.SetActive(!unlocked);
        background.color = !unlocked ? Locked : isCurrent ? Current : Done;
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].gameObject.SetActive(unlocked);
            stars[i].color = i < earnedStars ? Color.white : new Color(0.2f, 0.15f, 0.35f, 0.75f);
        }
    }
}
