using ScrollMatching;
using TMPro;
using UnityEngine;

/// <summary>"How to play" screen: the basic rule and the four power-ups. The texts are translated when it opens.</summary>
public class GuidePanel : MonoBehaviour
{
    [SerializeField] TMP_Text ruleText;
    [SerializeField] TMP_Text powerHeader;
    [SerializeField] TMP_Text footerText;
    [SerializeField] TMP_Text[] rowTitles;   // index 0..3 = power-up 1..4
    [SerializeField] TMP_Text[] rowDescs;

    public bool IsOpen => gameObject.activeSelf;

    void OnEnable()
    {
        ruleText.text = Loc.T("Hold and drag across 3 or more\nmatching items, then let go!");
        powerHeader.text = Loc.T("Longer links make POWER-UPS:");
        footerText.text = Loc.T("Tap a power-up, or drag it into a chain.\nTwo power-ups together = SUPER BLAST!");
        for (int i = 0; i < rowTitles.Length; i++)
        {
            rowTitles[i].text = Loc.T(PowerInfo.Title[i + 1]) + "  -  " + Loc.T(PowerInfo.How[i + 1]);
            rowDescs[i].text = Loc.T(PowerInfo.Desc[i + 1]);
        }
    }

    public void Show() => gameObject.SetActive(true);
}
