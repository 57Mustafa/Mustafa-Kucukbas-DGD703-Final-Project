using DG.Tweening;
using ScrollMatching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One-time tip the first time each power-up appears on the board. The icon pulses.</summary>
public class PowerTipPanel : MonoBehaviour
{
    [SerializeField] Image icon;
    [SerializeField] Sprite[] powerSprites;   // index 0..3 = power-up 1..4
    [SerializeField] TMP_Text nameText;
    [SerializeField] TMP_Text descText;
    [SerializeField] TMP_Text howText;

    public bool IsOpen => gameObject.activeSelf;

    public void Show(int kind)
    {
        icon.sprite = powerSprites[kind - 1];
        nameText.text = Loc.T(PowerInfo.Title[kind]);
        descText.text = Loc.T(PowerInfo.Desc[kind]);
        howText.text = Loc.F("{0} to make one", Loc.T(PowerInfo.How[kind]));
        gameObject.SetActive(true);
        if (Sfx.I != null) Sfx.I.Play(Sfx.I.win, 1.4f, 0.6f);
        icon.transform.DOKill();
        icon.transform.localScale = Vector3.one;
        icon.transform.DOScale(1.12f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true);
    }

    void OnDisable() => icon.transform.DOKill();
}
