using System.Collections;
using System.Collections.Generic;
using ScrollMatching;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs one level in the Game scene: builds the board (from my game ScrollMatching), keeps the LevelSession,
/// updates the HUD, decides win or lose, and handles Pause / Resume / Restart / Next / Main Menu.
/// The buttons call the public methods from their OnClick() events.
/// </summary>
public class GameController : MonoBehaviour
{
    /// <summary>Set by the level select screen: the level to play next. 0 = the next level of the player.</summary>
    public const string PickKey = "Game.Pick";

    [Header("Scene")]
    [SerializeField] Camera cam;
    [SerializeField] Canvas canvas;
    [SerializeField] Font font;

    [Header("UI")]
    [SerializeField] HudView hud;
    [SerializeField] PanelPop pausePanel;
    [SerializeField] PanelPop settingsPanel;
    [SerializeField] GameOverPanel gameOverPanel;
    [SerializeField] GuidePanel guidePanel;
    [SerializeField] PowerTipPanel tipPanel;
    [SerializeField] HintBanner hintBanner;

    [Header("Scenes")]
    [SerializeField] string menuScene = "MainMenu";
    [SerializeField] string gameScene = "Game";

    Board board;
    WorldView world;
    LevelSession session;
    int level;
    bool over, paused, failCounted;

    void Start()
    {
        Time.timeScale = 1f;
        if (SaveSystem.Data == null) SaveSystem.Load();
        int pick = PlayerPrefs.GetInt(PickKey, 0);
        PlayerPrefs.DeleteKey(PickKey);
        level = pick > 0 ? Mathf.Min(pick, SaveSystem.Data.level) : SaveSystem.Data.level;

        Sfx.Create(transform);
        Fx.Create(transform, cam, canvas, Art.Sparkle, Art.Dot, font);
        world = new WorldView(cam);
        board = new GameObject("Board").AddComponent<Board>();
        board.Setup(cam, Art.Items, Art.Powers, Art.Dot);
        board.OnChain += HandleChain;
        board.OnPower += HandlePower;
        board.OnObstacleCleared += HandleObstacle;
        board.OnPowerCreated += HandlePowerCreated;

        BeginLevel();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (SaveSystem.Data != null) SaveSystem.Flush(true);
        if (board != null)
        {
            board.OnChain -= HandleChain;
            board.OnPower -= HandlePower;
            board.OnObstacleCleared -= HandleObstacle;
            board.OnPowerCreated -= HandlePowerCreated;
        }
    }

    void BeginLevel()
    {
        var def = LevelDatabase.Get(level);
        session = new LevelSession(def, 0);
        over = false;

        hud.Bind(session, level);

        // the light ball prefers the type the level asks for
        int preferred = -1;
        foreach (var g in def.goals) if (g.kind == (int)GoalKind.CollectType) { preferred = g.type; break; }
        board.preferType = preferred;
        board.preferCrates = preferred < 0 && def.goals.Exists(g => g.kind == (int)GoalKind.Crates);

        Canvas.ForceUpdateCanvases();
        world.Layout(board, def, hud.TopBar, canvas.scaleFactor);
        world.PlayIntro();
        board.hintDelay = def.number <= 2 ? 1.5f : 5f;
        board.inputLocked = false;
        board.running = true;

        hintBanner.Show(PowerInfo.HintFor(def.number));
        // the first ever level starts with the "how to play" screen
        if (def.number == 1 && SaveSystem.Data.tutorialDone == 0)
        {
            SaveSystem.Data.tutorialDone = 1;
            SaveSystem.MarkDirty();
            guidePanel.Show();
        }
    }

    /// <summary>The board stands still while a guide or tip is open.</summary>
    bool Blocking => guidePanel.IsOpen || tipPanel.IsOpen;

    void Update()
    {
        world?.Tick();
        SaveSystem.Tick();
        if (board != null && !over)
        {
            board.running = !paused && !Blocking;
            board.inputLocked = paused || Blocking;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !over)
        {
            if (settingsPanel.gameObject.activeSelf) settingsPanel.Close();
            else if (paused) Resume();
            else Pause();
        }

        if (!over && !paused && session != null && session.Timed)
        {
            session.TimeLeft -= Time.deltaTime;
            hud.RefreshTime();
            if (session.TimeLeft <= 0f) CheckEnd();
        }
    }

    // ---------- board events ----------

    void HandleChain(int type, int length, int combo)
    {
        session.RegisterChain(type, length, combo);
        hintBanner.Hide();
        string praise = length >= 9 ? "INCREDIBLE!" : length >= 7 ? "AWESOME!" : length >= 5 ? "GREAT!" : length == 4 ? "NICE!" : null;
        if (praise != null && Fx.I != null)
        {
            Vector3 mid = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.55f, 10));
            Fx.I.FloatText(mid + Vector3.up * 1.2f, Loc.T(praise), Color.white, 110);
            Fx.I.Flash(new Color(1, 1, 1, 0.25f), 0.2f);
        }
        if (length >= 7 && Fx.I != null) Fx.I.Confetti(40);
        hud.Refresh(true);
        if (!session.Timed && session.MovesLeft == 5 && session.Def.moves > 8 && Fx.I != null)
            Fx.I.FloatText(cam.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 10)), Loc.T("5 MOVES LEFT!"), new Color(1f, 0.55f, 0.45f), 96);
        CheckEnd();
    }

    void HandlePower(int[] counts, int total, int power)
    {
        session.RegisterPower(counts, total, board.combo);
        hud.Refresh(true);
        CheckEnd();
    }

    /// <summary>The first time each power-up is made, a small tip explains it.</summary>
    void HandlePowerCreated(int kind)
    {
        if (over) return;
        var d = SaveSystem.Data;
        int bit = 1 << kind;
        if ((d.tipsSeen & bit) != 0) return;
        d.tipsSeen |= bit;
        SaveSystem.MarkDirty();
        tipPanel.Show(kind);
    }

    void HandleObstacle(int kind, Vector3 position)
    {
        session.RegisterObstacle(kind);
        hud.Refresh(true);
        CheckEnd();
    }

    // ---------- win / lose ----------

    void CheckEnd()
    {
        if (over || session == null) return;
        if (session.GoalsMet || session.OutOfMoves)
        {
            over = true;
            StartCoroutine(EndRoutine());
        }
    }

    IEnumerator EndRoutine()
    {
        board.inputLocked = true;
        // let the last effects finish before the result is shown
        float waited = 0f;
        while (board.Busy > 0 && waited < 3f) { waited += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(0.6f);

        board.running = false;
        if (session.GoalsMet) RecordWin(); else RecordFail();
    }

    void RecordWin()
    {
        var d = SaveSystem.Data;
        int stars = session.Stars();
        while (d.stars.Count < level) d.stars.Add(0);
        while (d.best.Count < level) d.best.Add(0);
        int previousBest = d.best[level - 1];
        bool newBest = previousBest > 0 && session.Score > previousBest;
        if (session.Score > previousBest) d.best[level - 1] = session.Score;
        if (stars > d.stars[level - 1]) { d.totalStars += stars - d.stars[level - 1]; d.stars[level - 1] = stars; }
        if (level == d.level) d.level = level + 1;
        d.totalWins++;
        d.winStreak++;
        if (d.failLevel == level) d.failsInRow = 0;

        int reward = EconomyConfig.WinCoins(stars, session.Def.IsBoss) * (session.Def.IsBonus ? 2 : 1);
        Economy.AddCoins(reward, "level_win");
        SaveSystem.Flush(true);

        if (Fx.I != null) { Fx.I.Confetti(140); Fx.I.Flash(new Color(1f, 0.95f, 0.5f, 0.5f), 0.5f); }
        gameOverPanel.Show(true, level, session.Score, stars, newBest, reward);
    }

    void RecordFail()
    {
        if (failCounted) return;
        failCounted = true;
        var d = SaveSystem.Data;
        if (d.failLevel == level) d.failsInRow++; else { d.failLevel = level; d.failsInRow = 1; }
        d.totalFails++;
        d.winStreak = 0;
        Economy.UseLife();
        SaveSystem.Flush(true);
        gameOverPanel.Show(false, level, session.Score, 0, false, 0);
    }

    // ---------- buttons ----------

    public void Pause()
    {
        if (over || paused) return;
        paused = true;
        board.inputLocked = true;
        Time.timeScale = 0f;
        pausePanel.gameObject.SetActive(true);
    }

    public void Resume()
    {
        if (!paused) return;
        paused = false;
        Time.timeScale = 1f;
        board.inputLocked = false;
        pausePanel.Close();
    }

    public void OpenGuide() => guidePanel.Show();

    public void OpenSettings() => settingsPanel.gameObject.SetActive(true);

    public void Restart()
    {
        PlayerPrefs.SetInt(PickKey, level);   // retry plays the same level again
        Reload();
    }

    public void NextLevel()
    {
        PlayerPrefs.SetInt(PickKey, SaveSystem.Data.level);
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameScene);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
