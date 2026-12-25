using System.Collections.Generic;
using System.Linq;
using GhostExpress.Domain;
using UnityEngine;

namespace GhostExpress
{
    /// <summary>
    /// The scene's only entry point. Owns the clock and the tap queue, sends commands to the simulation and hands
    /// its events to the views. Contains no game rules.
    /// </summary>
    public sealed class GameController : MonoBehaviour
    {
        [SerializeField] Camera boardCamera;
        [SerializeField] SpriteCatalog catalog;

        const float WinPause = 1.15f, LossPause = 0.9f;

        readonly Queue<string> taps = new Queue<string>();
        readonly List<string> accepted = new List<string>();
        readonly Simulation simulation = new Simulation();
        List<LevelDefinition> levels;
        int levelIndex;
        StepClock clock;
        Ui ui;
        Sfx sfx;
        BoardView board;
        HudView hud;
        PanelView panel;
        RectTransform boardHost;
        string pressed;
        RoutePreview preview;
        float resultDelay = -1f;

        public Simulation Simulation => simulation;
        public LevelDefinition Level => levels[levelIndex];
        public bool PanelOpen => panel.IsOpen;
        public string PanelTitle => panel.Title;
        public string PanelBody => panel.Body;
        public string PanelPrimary => panel.PrimaryText;
        public string PanelSecondary => panel.SecondaryText;
        public string HudTitle => hud.Title;
        public string HudCount => hud.Count;
        public string HudHint => hud.Hint;

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (catalog == null) catalog = Resources.Load<SpriteCatalog>(SpriteCatalog.ResourcePath);
            ui = new Ui(catalog);
            var source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sfx = new Sfx(source);
            levels = LevelJson.LoadAll();
            BuildScreen();
            StartLevel(0);
        }

        void BuildScreen()
        {
            var canvasObject = new GameObject("GameCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = boardCamera != null ? RenderMode.ScreenSpaceCamera : RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = boardCamera;
            canvas.planeDistance = 10f;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;

            var village = ui.Image("Village", canvasObject.transform, "village", Vector2.zero, Color.white);
            Ui.Fill(village.rectTransform);
            village.gameObject.AddComponent<Canvas>();
            var cover = village.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            cover.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = 1080f / 1920f;

            var safe = ui.Stretch("SafeArea", canvasObject.transform);
            safe.gameObject.AddComponent<SafeArea>();
            var middle = Band("BoardArea", safe, 0.08f, 0.9f);
            var top = Band("TopBar", safe, 0.9f, 1f);
            var bottom = Band("BottomBar", safe, 0f, 0.08f);
            boardHost = ui.Node("Board", middle);
            boardHost.sizeDelta = new Vector2(BoardLayout.Width, BoardLayout.Height);
            middle.gameObject.AddComponent<BoardFitter>().Content = boardHost;
            hud = new HudView(ui, top, bottom, boardHost, Pause, AskRestart);
            panel = new PanelView(ui, ui.Stretch("Panels", canvasObject.transform));
        }

        RectTransform Band(string bandName, RectTransform parent, float low, float high)
        {
            var band = ui.Stretch(bandName, parent);
            band.anchorMin = new Vector2(0f, low);
            band.anchorMax = new Vector2(1f, high);
            return band;
        }

        /// <summary>Starts a level by its authored id. Unknown ids open the first level.</summary>
        public void OpenLevel(int id) => StartLevel(Mathf.Max(0, levels.FindIndex(l => l.Id == id)));

        void StartLevel(int index)
        {
            levelIndex = index;
            simulation.LoadLevel(Level);
            var stuck = LevelValidator.ReplaySolution(Level);
            if (stuck != null) Debug.LogWarning($"Level {Level.Id}: {stuck}");
            BeginRun();
        }

        void Restart()
        {
            simulation.Restart();
            BeginRun();
        }

        /// <summary>Drops everything that belonged to the previous run: views, tweens, sounds, taps and clock debt.</summary>
        void BeginRun()
        {
            taps.Clear();
            accepted.Clear();
            pressed = null;
            preview = null;
            resultDelay = -1f;
            clock = new StepClock(Level.TickMs);
            sfx.Stop();
            panel.Hide();
            board?.Dispose();
            var root = ui.BoardLayer("Run", boardHost);
            root.SetAsFirstSibling();
            board = new BoardView(ui, sfx, root, Level, simulation.Snapshot(), OnPress, OnRelease, OnTap);
            hud.ClearFlash();
            hud.SetLevel(Level.Id);
            Present(0f);
            if (simulation.Outcome != Outcome.Playing) resultDelay = LossPause;
        }

        void OnPress(string house)
        {
            if (panel.IsOpen || simulation.Outcome != Outcome.Playing) return;
            pressed = house;
            preview = simulation.PreviewRelease(house);
            board.House(house).Press();
            sfx.Play(Cue.Press, 0.6f);
            if (preview?.MissedSignal == null) return;
            var color = preview.MissedSignal.Value;
            board.WarnMissedSignal(color);
            hud.Flash($"{color} needs to pass the lock first.", 2.2f, true);
            sfx.Play(Cue.Warning, 0.6f);
        }

        void OnRelease(string house)
        {
            board.House(house).Unpress();
            // With two fingers down, only the latest press owns the route preview.
            if (pressed != house) return;
            pressed = null;
            preview = null;
        }

        void OnTap(string house)
        {
            if (!panel.IsOpen && simulation.Outcome == Outcome.Playing) taps.Enqueue(house);
        }

        void Update()
        {
            var dt = Time.deltaTime;
            panel.Tick(Time.unscaledDeltaTime);
            if (simulation.IsPaused) return;

            if (simulation.Outcome == Outcome.Playing) Advance(dt);
            Present(dt);

            if (resultDelay < 0f) return;
            resultDelay -= dt;
            if (resultDelay < 0f) ShowResult();
        }

        void Advance(float dt)
        {
            // Arrivals first, then the taps received since the last frame, each checked against the updated board.
            if (!simulation.IsRailEmpty) clock.Add(dt * 1000.0);
            while (simulation.Outcome == Outcome.Playing && !simulation.IsRailEmpty && clock.TryConsumeStep()) Handle(simulation.Step());
            if (simulation.IsRailEmpty) clock.Reset();

            while (taps.Count > 0)
            {
                var house = taps.Dequeue();
                var result = simulation.TryRelease(house);
                if (result.Accepted)
                {
                    accepted.Add(house);
                    Handle(result.Events);
                }
                else if (result.Reason != RejectReason.Ended)
                {
                    board.Refuse(house, result.Reason);
                    hud.Flash(Explain(result.Reason), 1.3f, false);
                    if (result.Reason == RejectReason.RailFull) hud.PulseCount();
                }
            }
        }

        void Handle(IReadOnlyList<DomainEvent> events)
        {
            board.Apply(events, simulation.Snapshot());
            if (events.Any(e => e.Type == DomainEventType.RunEnded))
                resultDelay = simulation.Outcome == Outcome.Won ? WinPause : LossPause;
        }

        void Present(float dt)
        {
            hud.SetCount(simulation.Occupied, Level.RailCapacity);
            hud.SetHint(StandingHint());
            hud.Tick(dt);
            board.Tick(dt, clock.Alpha, simulation, Suggestion(), preview?.StopHouseId);
        }

        /// <summary>The next tutorial house, only while the player's taps so far match the tutorial.</summary>
        string Suggestion()
        {
            var tutorial = Level.Tutorial;
            if (tutorial == null || simulation.Outcome != Outcome.Playing || accepted.Count >= tutorial.Taps.Count) return null;
            return accepted.SequenceEqual(tutorial.Taps.Take(accepted.Count)) ? tutorial.Taps[accepted.Count] : null;
        }

        string StandingHint()
        {
            if (Level.Tutorial == null || simulation.Outcome != Outcome.Playing) return string.Empty;
            var needed = Level.Lock != null ? simulation.Snapshot().House(Level.Lock.HouseId).Sealed : Suggestion() != null;
            return needed ? Level.Tutorial.Text : string.Empty;
        }

        static string Explain(RejectReason reason)
        {
            switch (reason)
            {
                case RejectReason.RailFull: return "The railway is full. Wait for a group to settle.";
                case RejectReason.PortOccupied: return "Wait for the doorway to clear.";
                case RejectReason.Sealed: return "Light both crystals to open this house.";
                case RejectReason.Completed: return "This family is already home.";
                case RejectReason.Empty: return "This house is empty.";
                default: return string.Empty;
            }
        }

        public void Pause()
        {
            if (panel.IsOpen || simulation.Outcome != Outcome.Playing) return;
            Freeze();
            panel.Show("Paused", "The ghosts will wait.", "ghost_blue", "Resume", Resume, "Restart", Restart);
        }

        public void AskRestart()
        {
            if (panel.IsOpen || simulation.Outcome != Outcome.Playing) return;
            Freeze();
            panel.Show("Start over?", "Every ghost returns to its first house.", "ghost_yellow", "Restart", Restart, "Keep playing", Resume);
        }

        void Freeze()
        {
            taps.Clear();
            if (pressed != null) OnRelease(pressed);
            simulation.Pause();
        }

        void Resume()
        {
            panel.Hide();
            simulation.Resume();
        }

        void ShowResult()
        {
            var last = levelIndex == levels.Count - 1;
            switch (simulation.Outcome)
            {
                case Outcome.Won when last:
                    sfx.Play(Cue.Win);
                    panel.Show("Village complete!", "Every family is home tonight.", "ghost_green", "Play Again", () => StartLevel(0), "Restart", Restart);
                    break;
                case Outcome.Won:
                    sfx.Play(Cue.Win);
                    panel.Show("All aboard!", "Every family is home.", "ghost_yellow", "Next Level", () => StartLevel(levelIndex + 1), "Restart", Restart);
                    break;
                case Outcome.LostCrystal:
                    var color = simulation.MissingColor.Value;
                    board.WarnMissedSignal(color);
                    sfx.Play(Cue.Lose);
                    panel.Show("Signal missed", $"{color} settled before the crystal lit.", $"gem_{Palette.Key(color)}", "Restart", Restart);
                    break;
                default:
                    sfx.Play(Cue.Lose);
                    panel.Show("No room to sort", "Nothing could move or settle.", "lock", "Restart", Restart);
                    break;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && panel != null) Pause();
        }

        /// <summary>Reloads level files and restarts the current level. Used by the editor when a level is edited during play.</summary>
        public void ReloadLevels()
        {
            var id = Level.Id;
            levels = LevelJson.LoadAll();
            OpenLevel(id);
        }
    }
}
