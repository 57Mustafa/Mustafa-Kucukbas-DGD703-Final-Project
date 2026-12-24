using System.Collections;
using System.Collections.Generic;
using ScrollMatching;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Runs the Game scene: builds the board (from my game ScrollMatching), starts the level that the menu asked for
/// (LevelRequest), feeds the HUD, runs the boosters, and decides win or lose with everything around it:
/// bonus blasts for leftover moves, stars, coins, chest, continue for coins, lives, pause, restart, next level.
/// The buttons made in the scene call the public methods from their OnClick() events.
/// </summary>
public class GameController : MonoBehaviour
{
    enum State { Intro, Playing, Paused, Over }

    [Header("Scene")]
    [SerializeField] Camera cam;
    [SerializeField] Canvas canvas;
    [SerializeField] Font font;

    [Header("UI made in the scene")]
    [SerializeField] LevelHud hud;
    [SerializeField] PanelPop pausePanel;
    [SerializeField] PanelPop settingsPanel;
    [SerializeField] GuidePanel guidePanel;
    [SerializeField] PowerTipPanel tipPanel;
    [SerializeField] HintBanner hintBanner;

    [Header("Scenes")]
    [SerializeField] string menuScene = "MainMenu";

    const float HintAfterSeconds = 5f, HintAfterSecondsEarly = 1.5f;
    const int BonusPointsPerMove = 150, MaxBonusBlasts = 10;
    static readonly Color DarkPurple = new Color(0.14f, 0.06f, 0.32f, 1f);
    static readonly Color SoftGreen = new Color(0.5f, 1f, 0.6f), SoftRed = new Color(1f, 0.5f, 0.45f);

    // board and effects
    Board board;
    WorldView world;
    Fx fx;

    // cards built by code
    LevelBanner banner;
    WinPopup win;
    LosePopup lose;
    ToolTipPopup toolTip;
    OptionsPopup options;
    ConfirmPopup confirm;

    // level state
    State state = State.Intro;
    LevelSession session;
    readonly List<int> startPowers = new List<int>();
    string helpText;
    Coroutine flow;
    bool over;              // the level is decided
    bool losing;            // out of moves, but effects that are still running may finish the goal
    bool bonus;             // leftover moves are turning into blasts
    bool failCounted, ready;
    int granted;            // boosters unlocked just now (bitmask), for the explanation cards

    // =============== start ===============
    void Start()
    {
        Time.timeScale = 1f;
        MetaSystems.Boot();
        world = new WorldView(cam);          // centres the camera, so it has to come before Fx (which remembers that position)
        fx = Fx.Create(transform, cam, canvas, Art.Sparkle, Art.Dot, font);
        Ui.Init(canvas, fx, gameObject.AddComponent<CoroutineRunner>());
        BigText.AddTo(canvas.transform);

        board = new GameObject("Board").AddComponent<Board>();
        board.Setup(cam, Art.Items, Art.Powers, Art.Dot);
        board.OnChain += HandleChain;
        board.OnPower += HandlePower;
        board.OnPowerCreated += HandlePowerCreated;
        board.OnObstacleCleared += HandleObstacle;
        board.OnToolCleared += HandleTool;
        // the rewind booster also takes score, moves and goals back
        board.SessionCapture = () => session != null ? session.Capture() : null;
        board.SessionRestore = saved => { if (session != null) { session.Restore(saved); hud.Resync(); } };
        Item.Popped += HandleItemPopped;

        banner = new LevelBanner();
        toolTip = new ToolTipPopup();
        win = new WinPopup(NextLevel, RestartAfterWin, () => LeaveTo(false));
        lose = new LosePopup(TryContinue, RetryAfterFail, HomeAfterFail);
        options = new OptionsPopup();
        confirm = new ConfirmPopup();
        SettingsController.MoreRequested += options.P.Show;
        hud.ToolBar.OnPressed = HandleToolPressed;
        Ui.Relocalized += () => { hud.Relocalize(); hud.ToolBar.Refresh(); };

        ready = true;
        int level = LevelRequest.Level > 0 ? Mathf.Min(LevelRequest.Level, SaveSystem.Data.level) : SaveSystem.Data.level;
        BeginLevel(level, LevelRequest.Boosters);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        Item.Popped -= HandleItemPopped;
        if (options != null) SettingsController.MoreRequested -= options.P.Show;
        if (SaveSystem.Data != null) SaveSystem.Flush(true);
    }

    // =============== level flow ===============
    void BeginLevel(int level, List<BoosterType> boosters)
    {
        int extraMoves = 0;
        startPowers.Clear();
        foreach (var b in boosters)
        {
            if (!Boosters.Consume(b)) continue;
            if (b == BoosterType.ExtraMoves) extraMoves += Boosters.ExtraMovesAmount;
            else startPowers.Add(Boosters.PowerKind(b));
        }
        // a win streak gives free power-ups
        int streak = SaveSystem.Data.winStreak;
        if (streak >= 2) startPowers.Add(1);
        if (streak >= 3) startPowers.Add(2);
        BeginSession(LevelDatabase.Get(level), extraMoves);
    }

    void BeginSession(LevelDefinition def, int extraMoves)
    {
        Time.timeScale = 1f;
        if (flow != null) StopCoroutine(flow);
        over = losing = bonus = failCounted = false;

        // adaptive help: after repeated fails on this level, a little extra room (and starter power-ups)
        int help = 0;
        var d = SaveSystem.Data;
        if (d.failLevel == def.number && d.failsInRow >= 2)
        {
            help = d.failsInRow >= 6 ? 6 : d.failsInRow >= 4 ? 4 : 2;
            if (d.failsInRow >= 4) startPowers.Add(1);
            if (d.failsInRow >= 6) startPowers.Add(2);
        }
        session = new LevelSession(def, extraMoves + (def.IsTimed ? 0 : help));
        if (def.IsTimed) session.TimeLeft += help * 4f;
        helpText = help == 0 ? null : def.IsTimed ? Loc.F("Sevo helps: +{0} sec", help * 4) : Loc.F("Sevo helps: +{0} moves", help);

        // free starter boosters when their level is reached
        granted |= Tools.GrantUnlocks();
        hud.Bind(session);
        hud.ToolBar.SetArmed(-1);
        hintBanner.Show(null);

        // the light ball prefers the type the level asks for
        int preferred = -1;
        foreach (var g in def.goals) if (g.kind == (int)GoalKind.CollectType) { preferred = g.type; break; }
        board.preferType = preferred;
        board.preferCrates = preferred < 0 && def.goals.Exists(g => g.kind == (int)GoalKind.Crates);
        board.hintDelay = def.number <= 2 ? HintAfterSecondsEarly : HintAfterSeconds;

        Canvas.ForceUpdateCanvases();
        world.Layout(board, def, hud.TopPanel);
        world.PlayIntro();
        fx.Flash(DarkPurple, 0.35f);          // soft fade between screens
        flow = StartCoroutine(IntroCo());
    }

    IEnumerator IntroCo()
    {
        state = State.Intro;
        SyncBoard();
        yield return banner.Play(session);
        yield return IntroduceNewThings();
        if (helpText != null) { Ui.Toast(helpText, SoftGreen); Sfx.I.Play(Sfx.I.chime, 1f, 0.8f); }
        foreach (int power in startPowers) board.SpawnStartPower(power);
        startPowers.Clear();
        state = State.Playing;
        SyncBoard();
        // the very first level keeps a reminder on screen until the first chain
        if (session.Def.number == 1) hintBanner.Show("Hold and drag across 3 matching items!");

        // the first ever level starts with the "how to play" screen
        if (session.Def.number == 1 && SaveSystem.Data.tutorialDone == 0)
        {
            SaveSystem.Data.tutorialDone = 1;
            SaveSystem.MarkDirty();
            guidePanel.Show();
        }
    }

    /// <summary>Everything that is new on this level gets its own card; the columns only start after the last one is closed.</summary>
    IEnumerator IntroduceNewThings()
    {
        var cards = Intros.Take(session.Def, granted, out int newTools);
        granted = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            toolTip.Show(cards[i], null, i + 1, cards.Count);
            while (toolTip.P.IsOpen) yield return null;
            yield return new WaitForSecondsRealtime(0.2f);      // the old card is gone before the next one opens
        }
        hud.ToolBar.PointAt(newTools);
    }

    /// <summary>The board stands still while a guide, a tip or the pause screen is open.</summary>
    bool Blocked => guidePanel.IsOpen || tipPanel.IsOpen || toolTip.P.IsOpen;

    void SyncBoard()
    {
        if (board.Rewinding || board.Spinning) return;       // these boosters move the board themselves
        board.running = bonus || (state == State.Playing && !over && !Blocked);
        board.inputLocked = bonus;
    }

    Vector3 Mid(float height) => cam.ViewportToWorldPoint(new Vector3(0.5f, height, 10f));

    // =============== board events ===============
    /// <summary>Progress may still arrive while the out-of-moves check waits for delayed effects.</summary>
    bool Accepting => session != null && (!over || losing);

    void HandleChain(int type, int length, int combo)
    {
        session.RegisterChain(type, length, combo);
        hintBanner.Hide();
        string praise = length >= 9 ? "INCREDIBLE!" : length >= 7 ? "AWESOME!" : length >= 5 ? "GREAT!" : length == 4 ? "NICE!" : null;
        if (praise != null)
        {
            fx.FloatText(Mid(0.55f) + Vector3.up * 1.2f, Loc.T(praise), Color.white, 110);
            fx.Flash(new Color(1, 1, 1, 0.25f), 0.2f);
        }
        if (length >= 7) fx.Confetti(40);
        hud.ShowCombo(combo);
        hud.PunchScore();
        hud.PunchMoves();
        CheckEnd();
    }

    void HandlePower(int[] counts, int total, int power)
    {
        session.RegisterPower(counts, total, board.combo);
        fx.FloatText(Mid(0.55f) + Vector3.up * 1.2f, total > 0 ? Loc.F("BOOM! +{0}", total * 15) : Loc.T("BOOM!"), Ui.Gold, 100);
        hud.PunchScore();
        hud.PunchMoves();
        CheckEnd();
    }

    void HandleTool(int[] counts, int total)
    {
        if (!Accepting) return;
        session.RegisterTool(counts, total);
        hud.PunchScore();
        CheckEnd();
    }

    void HandleObstacle(int kind, Vector3 position)
    {
        if (!Accepting) return;
        session.RegisterObstacle(kind);
        SendToGoal(g => g.kind == (int)(kind == 1 ? GoalKind.Crates : GoalKind.Ice), position);
        CheckEnd();
    }

    /// <summary>An item that popped flies into its goal chip.</summary>
    void HandleItemPopped(int type, Vector3 position)
    {
        if (session == null || (state != State.Playing && state != State.Over)) return;
        SendToGoal(g => g.kind == (int)GoalKind.CollectType && g.type == type, position);
    }

    void SendToGoal(System.Predicate<GoalDef> match, Vector3 position)
    {
        var goals = session.Def.goals;
        for (int i = 0; i < goals.Count; i++)
            if (match(goals[i]) && hud.WantsFlyer(i)) { hud.FlyToGoal(i, Art.Goal(goals[i]), position); return; }
    }

    /// <summary>The first time each power-up is made, a small tip explains it.</summary>
    void HandlePowerCreated(int kind)
    {
        if (over || state != State.Playing) return;
        var d = SaveSystem.Data;
        int bit = 1 << kind;
        if ((d.tipsSeen & bit) != 0) return;
        d.tipsSeen |= bit;
        SaveSystem.MarkDirty();
        tipPanel.Show(kind);
        SyncBoard();
    }

    // =============== boosters under the board ===============
    void HandleToolPressed(int tool)
    {
        if (session == null || over || state != State.Playing || Blocked || board.Spinning || board.Rewinding) return;
        if (!Tools.Unlocked(tool)) { Refuse(Loc.F("Unlocks at level {0}", Tools.UnlockLevel[tool])); return; }
        if (board.ArmedTool == tool)                     // a second tap on the chosen booster cancels it
        {
            board.DisarmTool();
            hud.ToolBar.SetArmed(-1);
            hintBanner.Hide();
            return;
        }
        if (tool == Tools.Freeze && board.FreezeLeft > 0f) return;
        if (Tools.NeedsIntro(tool))
        {
            // the first time Sevo explains the booster, then the player taps it again to use it
            Tools.IntroSeen(tool);
            toolTip.Show(tool, SyncBoard);
            SyncBoard();
            return;
        }
        if (tool == Tools.Rewind && !board.CanRewind) { Refuse(Loc.T("Nothing to rewind yet!")); return; }
        if (Tools.Owned(tool) <= 0)
        {
            if (!hud.ToolBar.ConfirmBuy(tool)) return;
            if (!Tools.Buy(tool)) { Refuse(Loc.T("Not enough coins")); return; }
            Sfx.I.Play(Sfx.I.coin, 1f, 0.8f);
            hud.ToolBar.Refresh();
        }
        board.DisarmTool();
        if (Tools.NeedsTarget(tool))
        {
            hud.ToolBar.SetArmed(tool);
            hintBanner.Show(Tools.HelpKey(tool));
            board.ArmTool(tool, () => { SpendTool(tool); hintBanner.Hide(); });
            return;
        }
        SpendTool(tool);
        if (tool == Tools.Freeze) board.UseFreeze();
        else if (tool == Tools.Spin) board.UseSpin();
        else { hud.PlayRewindFx(); board.UseRewind(null); }
    }

    void SpendTool(int tool)
    {
        Tools.Consume(tool);
        hud.ToolBar.SetArmed(-1);
        hud.ToolBar.Refresh();
    }

    void Refuse(string message)
    {
        Ui.Toast(message, SoftRed);
        Sfx.I.Play(Sfx.I.error, 1f, 0.6f);
    }

    // =============== end of the level ===============
    void CheckEnd()
    {
        if (session == null) return;
        if (losing && session.GoalsMet)
        {
            // the goal was finished by an effect that landed after the last move: that is a win
            lose.P.Hide();
            StartFlow(WinCo());
            return;
        }
        if (over) return;
        if (session.GoalsMet) StartFlow(WinCo());
        else if (session.OutOfMoves) StartFlow(LoseCo());
        else if (!session.Timed && session.MovesLeft == 5 && session.Def.moves > 8 && session.MovesUsed != warnedAt)
        {
            warnedAt = session.MovesUsed;
            fx.FloatText(Mid(0.5f), Loc.T("5 MOVES LEFT!"), new Color(1f, 0.55f, 0.45f), 96);
            Sfx.I.Play(Sfx.I.leak, 1.6f, 0.45f);
            Haptic.Medium();
        }
    }
    int warnedAt = -1;

    void StartFlow(IEnumerator routine)
    {
        if (flow != null) StopCoroutine(flow);
        flow = StartCoroutine(routine);
    }

    // ---------- win ----------
    IEnumerator WinCo()
    {
        over = true; losing = false; state = State.Over;
        hud.CompleteGoals();
        hintBanner.Hide();
        board.DisarmTool();
        hud.ToolBar.SetArmed(-1);
        SyncBoard();

        // captured before the leftover moves turn into bonus points
        int level = session.Def.number, stars = session.Stars(), movesLeft = session.MovesLeft;
        float leftFraction = session.LeftFraction;
        int toNextStar = session.MovesToNextStar();

        var d = SaveSystem.Data;
        if (d.failLevel == level) d.failsInRow = 0;
        while (d.stars.Count < level) d.stars.Add(0);
        if (stars > d.stars[level - 1]) { d.totalStars += stars - d.stars[level - 1]; d.stars[level - 1] = stars; }
        if (level == d.level) { d.level = level + 1; LevelRequest.AdvanceFrom = level; }
        if (IsMilestone(level) && level > d.milestone) { d.milestone = level; LevelRequest.Milestone = level; }
        d.totalWins++;
        d.winStreak++;
        int coins = EconomyConfig.WinCoins(stars, session.Def.IsBoss) * (session.Def.IsBonus ? 2 : 1);
        int coinsBefore = Economy.Coins;
        Economy.AddCoins(coins, "level_win");
        SaveSystem.MarkDirty();
        GameEvents.RaiseLevelWon(level, stars, movesLeft);

        Sfx.I.Play(Sfx.I.jingleWin, 1f, 0.9f);
        Haptic.Success();
        fx.Confetti(140);
        fx.Flash(new Color(1f, 0.95f, 0.5f, 0.5f), 0.5f);
        fx.Shake(0.2f, 0.5f);
        yield return new WaitForSecondsRealtime(0.5f);
        yield return BonusMovesCo();
        yield return new WaitForSecondsRealtime(0.8f);

        // the best score counts the bonus points too
        while (d.best.Count < level) d.best.Add(0);
        bool newBest = d.best[level - 1] > 0 && session.Score > d.best[level - 1];
        if (session.Score > d.best[level - 1]) d.best[level - 1] = session.Score;
        SaveSystem.Flush(true);
        yield return Ui.Run(win.Play(level, stars, session.Score, coins, coinsBefore, EconomyConfig.HasChest(level), newBest, leftFraction, toNextStar, session.Timed));
    }

    /// <summary>Power-ups still on the board go off for free, then every move that is left becomes a blast worth points.</summary>
    IEnumerator BonusMovesCo()
    {
        // the last chain may still be making a power-up, and a booster may still be moving the board
        yield return WaitForBoard(2f);
        int left = session.BonusUnits;
        if (left <= 0 && !board.HasWaitingPower) yield break;
        int[] kinds = { 1, 2, 1, 3, 2, 4 };
        bonus = true;
        SyncBoard();
        fx.FloatText(Mid(0.62f) + Vector3.up * 1.6f, Loc.T("SWEET BONUS!"), Ui.Gold, 100);
        Sfx.I.Play(Sfx.I.win, 1.5f, 0.6f);
        while (board.BlastWaitingPower(out Vector3 at))
        {
            session.Score += BonusPointsPerMove;
            fx.FloatText(at, "+" + BonusPointsPerMove, Ui.Gold, 72);
            hud.PunchScore();
            yield return new WaitForSecondsRealtime(0.45f);
        }
        for (int i = 0; i < left; i++)
        {
            session.MovesUsed++;
            session.Score += BonusPointsPerMove;
            if (i >= MaxBonusBlasts) continue;
            board.BonusBlast(kinds[i % kinds.Length]);
            Vector3 p = cam.ViewportToWorldPoint(new Vector3(Random.Range(0.25f, 0.75f), Random.Range(0.35f, 0.6f), 10));
            fx.FloatText(p, "+" + BonusPointsPerMove, Color.white, 72);
            Sfx.I.Play(Sfx.I.pick, 1f + i * 0.08f, 0.8f);
            Haptic.Light();
            hud.PunchScore();
            yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, 0.4f - i * 0.03f));     // faster and faster
        }
        if (left > MaxBonusBlasts) fx.FloatText(Mid(0.62f), "+" + (left - MaxBonusBlasts) * BonusPointsPerMove, Ui.Gold, 80);
        yield return new WaitForSecondsRealtime(0.7f);
        yield return WaitForBoard(3f);              // propellers finish their flight before the win card
        bonus = false;
        SyncBoard();
    }

    /// <summary>Waits for effects that are still running on the board, but never longer than the given time.</summary>
    IEnumerator WaitForBoard(float longest)
    {
        for (float t = 0f; t < longest && (board.Busy > 0 || board.Spinning || board.Rewinding); t += Time.unscaledDeltaTime) yield return null;
    }

    static bool IsMilestone(int level) => level == 10 || level == 25 || level == 50 || level == 75 || level == 100 || level == 150 || level == 200;

    // ---------- lose ----------
    IEnumerator LoseCo()
    {
        over = true; losing = true; state = State.Over;
        hintBanner.Hide();
        SyncBoard();
        // let propellers, new power-ups and boosters finish: what they break still counts
        float waited = 0f;
        while ((board.Busy > 0 || hud.FlyersPending) && waited < 3f) { waited += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(0.25f);
        if (session.GoalsMet) { CheckEnd(); yield break; }
        losing = false;
        Sfx.I.Play(Sfx.I.jingleLose, 1f, 0.9f);
        fx.Shake(0.3f, 0.6f);
        Haptic.Fail();
        yield return new WaitForSecondsRealtime(0.9f);
        lose.ShowMissing(session);
        lose.Show(session.ContinueCost);
    }

    /// <summary>The green button of the lose card: pay coins, get extra moves and play on.</summary>
    bool TryContinue()
    {
        if (!Economy.SpendCoins(session.ContinueCost, "continue")) return false;
        session.ContinueCount++;
        session.AddMoves(LosePopup.ContinueMoves);
        over = losing = false;
        state = State.Playing;
        SyncBoard();
        Sfx.I.Play(Sfx.I.win, 1.3f);
        Haptic.Heavy();
        fx.Flash(new Color(0.5f, 1f, 0.6f, 0.4f), 0.35f);
        fx.FloatText(Mid(0.55f), session.Timed ? Loc.F("+{0} SEC!", 10) : Loc.F("+{0} MOVES!", LosePopup.ContinueMoves), SoftGreen, 110);
        fx.Burst(Mid(0.55f), SoftGreen, 30, 9f, 0.32f);
        hud.PunchMoves();
        return true;
    }

    /// <summary>A lost (or left) level costs a life, except the first levels, and ends the win streak.</summary>
    void CountFail(bool gaveUp)
    {
        if (failCounted) return;
        failCounted = true;
        int level = session.Def.number;
        var d = SaveSystem.Data;
        if (!gaveUp)
        {
            if (d.failLevel == level) d.failsInRow++; else { d.failLevel = level; d.failsInRow = 1; }
            GameEvents.RaiseLevelFailed(level);
        }
        if (!LevelRequest.IsFree(level)) Economy.UseLife();
        d.totalFails++;
        d.winStreak = 0;
        SaveSystem.MarkDirty();
    }

    void RetryAfterFail()
    {
        CountFail(false);
        lose.P.Hide();
        PlayAgain();
    }

    void HomeAfterFail()
    {
        CountFail(false);
        LevelRequest.OutOfLives = !LevelRequest.CanPlay(session.Def.number);
        LeaveTo(false);
    }

    void PlayAgain()
    {
        startPowers.Clear();
        if (LevelRequest.CanPlay(session.Def.number)) BeginSession(session.Def, 0);
        else { LevelRequest.OutOfLives = true; LeaveTo(false); }
    }

    // =============== buttons ===============
    void NextLevel() => LeaveTo(true);

    void RestartAfterWin()
    {
        win.P.Hide();
        PlayAgain();
    }

    void LeaveTo(bool nextLevel)
    {
        Time.timeScale = 1f;
        LevelRequest.OpenNext = nextLevel;
        SceneFader.Go(menuScene);
    }

    public void Pause()
    {
        if (!ready || state != State.Playing || over || Blocked || board.Spinning || board.Rewinding) return;
        state = State.Paused;
        SyncBoard();
        Time.timeScale = 0f;
        Open(pausePanel.gameObject);
    }

    public void Resume()
    {
        if (state != State.Paused) return;
        Time.timeScale = 1f;
        state = State.Playing;
        pausePanel.Close();
        SyncBoard();
    }

    /// <summary>Leaving a level that was already played costs a life; leaving before the first move is free.</summary>
    void GiveUp() { if (session.MovesUsed > 0) CountFail(true); }

    /// <summary>Runs the action at once when leaving is free, otherwise asks first and says what it costs.</summary>
    void AskBeforeLeaving(string title, string leave, System.Action action)
    {
        bool life = !LevelRequest.IsFree(session.Def.number), streak = SaveSystem.Data.winStreak > 1;
        if (session.MovesUsed == 0 || !(life || streak)) { action(); return; }
        string cost = life && streak ? "You lose 1 life and your win streak." : life ? "You lose 1 life." : "You lose your win streak.";
        confirm.Show(title, Loc.T(cost), "KEEP PLAYING", Resume, leave, action);
    }

    public void Restart()
    {
        if (state != State.Paused) return;
        AskBeforeLeaving("RESTART LEVEL?", "RESTART", () =>
        {
            pausePanel.Close();
            GiveUp();
            PlayAgain();
        });
    }

    public void GoToMenu()
    {
        AskBeforeLeaving("LEAVE LEVEL?", "LEAVE", () =>
        {
            GiveUp();
            LeaveTo(false);
        });
    }

    public void OpenGuide() => Open(guidePanel.gameObject);
    public void OpenSettings() => Open(settingsPanel.gameObject);

    static void Open(GameObject panel)
    {
        panel.transform.SetAsLastSibling();      // on top of everything that was opened before
        panel.SetActive(true);
    }

    // =============== every frame ===============
    void Update()
    {
        if (!ready) return;
        Ui.Tick();
        SaveSystem.Tick();
        world.Tick();
        hud.Tick();
        win.Tick();
        options.Tick();
        SyncBoard();

        if (state == State.Playing && !over)
        {
            if (session.Timed && board.running && !board.Rewinding) TickClock();
            // safety net: whatever finished the goals, a finished level always ends
            if (session.GoalsMet) CheckEnd();
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();
    }

    void TickClock()
    {
        float before = session.TimeLeft;
        session.TimeLeft = Mathf.Max(0f, before - Time.deltaTime);
        if (session.TimeLeft <= 5f && session.TimeLeft > 0f && Mathf.CeilToInt(before) != Mathf.CeilToInt(session.TimeLeft))
        {
            Sfx.I.Play(Sfx.I.click, 1.4f, 0.6f);
            Haptic.Light();
        }
        if (session.TimeLeft <= 0f) CheckEnd();
    }

    /// <summary>ESC (back button on a phone) closes the topmost thing, or pauses the level.</summary>
    void OnBack()
    {
        if (confirm.P.IsOpen) confirm.P.Hide();
        else if (options.P.IsOpen) options.Back();
        else if (settingsPanel.gameObject.activeSelf) settingsPanel.Close();
        else if (guidePanel.IsOpen) guidePanel.GetComponent<PanelPop>().Close();
        else if (tipPanel.IsOpen) tipPanel.GetComponent<PanelPop>().Close();
        else if (toolTip.P.IsOpen) toolTip.P.Hide();
        else if (state == State.Playing) Pause();
        else if (state == State.Paused) Resume();
    }

    void OnApplicationPause(bool paused)
    {
        if (!ready || !paused) return;
        Pause();
        SaveSystem.Flush(true);
    }

    void OnApplicationQuit() { if (SaveSystem.Data != null) SaveSystem.Flush(true); }
}
