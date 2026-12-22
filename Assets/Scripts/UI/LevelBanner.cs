using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollMatching
{
    /// <summary>"LEVEL 12 - goal - moves" card that slides across the screen before play starts.</summary>
    public class LevelBanner
    {
        readonly RectTransform rt;
        readonly Text title, goal, moves, tag;
        readonly RectTransform goalRow;

        public LevelBanner()
        {
            var img = Ui.Img(Ui.Canvas.transform, "Banner", Art.Panel ?? Util.Rounded(), Art.Panel != null ? Color.white : Ui.Purple,
                Ui.C, Vector2.zero, new Vector2(1000, 620), true);
            rt = img.rectTransform;
            tag = Ui.Label(rt, "", 40, new Color(1f, 0.5f, 0.4f), Ui.C, new Vector2(0, 250), new Vector2(900, 60));
            title = Ui.Label(rt, "LEVEL", 104, Color.white, Ui.C, new Vector2(0, 170), new Vector2(900, 130));
            var tray = Ui.Img(rt, "GoalTray", Art.Hud ?? Util.Rounded(), Art.Hud != null ? Color.white : Ui.Purple, Ui.C, new Vector2(0, -10), new Vector2(820, 220), true);
            goalRow = tray.rectTransform;
            goal = Ui.Label(rt, "", 40, Ui.Gold, Ui.C, new Vector2(0, -170), new Vector2(900, 110));
            moves = Ui.Label(rt, "", 42, new Color(0.85f, 0.92f, 1f), Ui.C, new Vector2(0, -250), new Vector2(900, 60));
            rt.gameObject.SetActive(false);
        }

        public IEnumerator Play(LevelSession s)
        {
            title.text = Loc.F("LEVEL {0}", s.Def.number);
            goal.text = s.Def.Describe();
            for (int i = goalRow.childCount - 1; i >= 0; i--) Object.Destroy(goalRow.GetChild(i).gameObject);
            int n = s.Def.goals.Count;
            for (int i = 0; i < n; i++)
            {
                var g = s.Def.goals[i];
                float x = (i - (n - 1) / 2f) * 280f;
                Sprite icon = Art.Goal(g);
                Ui.Img(goalRow, "Glow", Util.Glow(), new Color(1f, 0.95f, 0.7f, 0.45f), Ui.C, new Vector2(x - 55, 0), new Vector2(210, 210));
                Ui.Img(goalRow, "Icon", icon, Color.white, Ui.C, new Vector2(x - 55, 0), new Vector2(140, 140));
                Ui.Label(goalRow, (g.kind == (int)GoalKind.Score ? "" : "x") + g.count, 64, Color.white, Ui.C, new Vector2(x + 115, 0), new Vector2(180, 90), TextAnchor.MiddleLeft);
            }
            moves.text = s.Timed ? Loc.F("{0} sec", s.Def.timeLimit) : Loc.F("{0} moves", s.MaxMoves);
            tag.text = s.Def.IsBoss ? Loc.T("BOSS LEVEL") : s.Def.IsBonus ? Loc.T("BONUS LEVEL") : s.Def.IsTimed ? Loc.T("RACE THE CLOCK") : "";
            rt.SetAsLastSibling();
            rt.gameObject.SetActive(true);
            Sfx.I.Play(Sfx.I.whoosh);
            rt.anchoredPosition = new Vector2(-1400f, 0f);
            yield return rt.DOAnchorPosX(0f, 0.45f).SetEase(Ease.OutBack).SetLink(rt.gameObject).WaitForCompletion();
            yield return new WaitForSeconds(1.8f);       // long enough to read the goals
            yield return rt.DOAnchorPosX(1400f, 0.3f).SetEase(Ease.InQuad).SetLink(rt.gameObject).WaitForCompletion();
            rt.gameObject.SetActive(false);
        }

        public void Hide() { rt.gameObject.SetActive(false); }
    }
}
