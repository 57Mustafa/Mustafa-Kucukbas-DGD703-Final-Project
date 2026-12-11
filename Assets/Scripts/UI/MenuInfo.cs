using ScrollMatching;
using TMPro;
using UnityEngine;

/// <summary>A small line on the Main Menu that shows the progress: level, stars and coins.</summary>
public class MenuInfo : MonoBehaviour
{
    [SerializeField] TMP_Text infoText;

    void OnEnable()
    {
        if (SaveSystem.Data == null) SaveSystem.Load();
        var d = SaveSystem.Data;
        infoText.text = "LEVEL " + d.level + "    STARS " + d.totalStars + "    COINS " + d.coins;
    }
}
