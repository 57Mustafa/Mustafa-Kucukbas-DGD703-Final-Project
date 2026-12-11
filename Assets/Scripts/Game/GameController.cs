using System.Collections;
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
    const string LevelKey = "Game.Level";

    [Header("Scene")]
    [SerializeField] Camera cam;
    [SerializeField] Canvas canvas;
    [SerializeField] Font font;

    [Header("UI")]
    [SerializeField] HudView hud;
    [SerializeField] PanelPop pausePanel;
    [SerializeField] PanelPop settingsPanel;
    [SerializeField] GameOverPanel gameOverPanel;

    [Header("Scenes")]
    [SerializeField] string menuScene = "MainMenu";
    [SerializeField] string gameScene = "Game";

    Board board;
    WorldView world;
    LevelSession session;
    int level;
    bool over, paused;

    void Start()
    {
        Time.timeScale = 1f;
        level = Mathf.Max(1, PlayerPrefs.GetInt(LevelKey, 1));

        Sfx.Create(transform);
        Fx.Create(transform, cam, canvas, Art.Sparkle, Art.Dot, font);
        world = new WorldView(cam);
        board = new GameObject("Board").AddComponent<Board>();
        board.Setup(cam, Art.Items, Art.Powers, Art.Dot);
        board.OnChain += HandleChain;
        board.OnPower += HandlePower;
        board.OnObstacleCleared += HandleObstacle;

        BeginLevel();
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        if (board != null)
        {
            board.OnChain -= HandleChain;
            board.OnPower -= HandlePower;
            board.OnObstacleCleared -= HandleObstacle;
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
    }

    void Update()
    {
        world?.Tick();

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
        string praise = length >= 9 ? "INCREDIBLE!" : length >= 7 ? "AWESOME!" : length >= 5 ? "GREAT!" : length == 4 ? "NICE!" : null;
        if (praise != null && Fx.I != null)
        {
            Vector3 mid = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.55f, 10));
            Fx.I.FloatText(mid + Vector3.up * 1.2f, Loc.T(praise), Color.white, 110);
            Fx.I.Flash(new Color(1, 1, 1, 0.25f), 0.2f);
        }
        if (length >= 7 && Fx.I != null) Fx.I.Confetti(40);
        hud.Refresh(true);
        CheckEnd();
    }

    void HandlePower(int[] counts, int total, int power)
    {
        session.RegisterPower(counts, total, board.combo);
        hud.Refresh(true);
        CheckEnd();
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

        bool win = session.GoalsMet;
        board.running = false;
        if (win) PlayerPrefs.SetInt(LevelKey, level + 1);
        gameOverPanel.Show(win, level, session.Score, win ? session.Stars() : 0);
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

    public void OpenSettings() => settingsPanel.gameObject.SetActive(true);

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameScene);
    }

    public void NextLevel() => Restart();   // the level number was already saved when the level was won

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
