using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using RegressionProtocol.Core;

namespace RegressionProtocol.DebugTools
{
    /// <summary>
    /// In-game developer console. Press the backquote key (`) or F1 to open or close.
    /// Uses IMGUI so it works with any input backend and needs no prefabs.
    /// Also draws a small status overlay in the corner (toggle with 'overlay').
    /// Strip from release builds by unticking "Enable In Builds".
    /// </summary>
    public class DebugConsole : MonoBehaviour
    {
        [SerializeField] private bool enableInBuilds = true;
        [SerializeField] private int maxLogLines = 200;

        private readonly List<string> log = new List<string>();
        private readonly List<string> history = new List<string>();
        private int historyIndex = -1;
        private string input = string.Empty;
        private bool open;
        private bool showOverlay = true;
        private bool focusInput;
        private Vector2 scroll;
        private float fpsSmoothed;

        private const string InputControlName = "RP_DebugInput";

        public static DebugConsole Instance { get; private set; }

        /// <summary>True while the console is open. Gameplay input is ignored while open.</summary>
        public bool IsOpen => open;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Instance = null;
        }

        private void Awake()
        {
            // Only one console. A duplicate shows up when a scene with its own GameManager reloads.
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            if (!Application.isEditor && !enableInBuilds)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            RegisterBuiltIns();
            Application.logMessageReceived += OnUnityLog;
            Print("Debug console ready. Press ` or F1 to toggle. Type 'help'.");
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Application.logMessageReceived -= OnUnityLog;
            Instance = null;
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            if (dt > 0f) fpsSmoothed = Mathf.Lerp(fpsSmoothed, 1f / dt, 0.1f);

            if (TogglePressed())
            {
                open = !open;
                focusInput = open;
            }
        }

        // Backquote or F1 toggles the console. Reads the Input System directly,
        // which is the only input backend enabled in new Unity 6 projects.
        private static bool TogglePressed()
        {
            var pressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.backquoteKey.wasPressedThisFrame || kb.f1Key.wasPressedThisFrame))
                pressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.F1))
                pressed = true;
#endif
            return pressed;
        }

        private void RegisterBuiltIns()
        {
            DebugCommands.Register("help", "help : list commands", _ =>
                string.Join("\n", DebugCommands.All.Select(c => "  " + c.Help)));

            DebugCommands.Register("clear", "clear : clear the console", _ =>
            {
                log.Clear();
                return string.Empty;
            });

            DebugCommands.Register("echo", "echo <text> : print text", args => string.Join(" ", args));

            DebugCommands.Register("timescale", "timescale <value> : set Time.timeScale (1 = normal)", args =>
            {
                if (args.Length < 1 || !float.TryParse(args[0], out var t)) return $"timeScale = {Time.timeScale}";
                Time.timeScale = Mathf.Clamp(t, 0f, 10f);
                return $"timeScale = {Time.timeScale}";
            });

            DebugCommands.Register("reload", "reload : reload the current scene", _ =>
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                return "Reloading scene.";
            });

            DebugCommands.Register("scene", "scene <name> : load a scene that is in Build Settings", args =>
            {
                if (args.Length < 1) return "Usage: scene <name>";
                SceneManager.LoadScene(args[0]);
                return $"Loading {args[0]}.";
            });

            DebugCommands.Register("overlay", "overlay : toggle the status overlay", _ =>
            {
                showOverlay = !showOverlay;
                return $"Overlay {(showOverlay ? "on" : "off")}.";
            });

            DebugCommands.Register("quit", "quit : exit play mode or the game", _ =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return "Quitting.";
            });
        }

        private void OnUnityLog(string message, string stackTrace, LogType type)
        {
            var prefix = type == LogType.Error || type == LogType.Exception ? "[ERR] "
                : type == LogType.Warning ? "[WARN] " : "";
            Print(prefix + message);
        }

        private void Print(string line)
        {
            if (string.IsNullOrEmpty(line)) return;
            foreach (var l in line.Split('\n')) log.Add(l);
            while (log.Count > maxLogLines) log.RemoveAt(0);
            scroll.y = float.MaxValue;
        }

        private void Submit()
        {
            var cmd = input.Trim();
            input = string.Empty;
            historyIndex = -1;
            if (cmd.Length == 0) return;

            history.Insert(0, cmd);
            Print("> " + cmd);
            Print(DebugCommands.Execute(cmd));
        }

        private void OnGUI()
        {
            var e = Event.current;

            // The toggle itself is read in Update. Here we only swallow the toggle keys
            // so a stray ` never lands in the text field.
            if (e.type == EventType.KeyDown &&
                (e.keyCode == KeyCode.BackQuote || e.keyCode == KeyCode.F1 || e.character == '`'))
            {
                e.Use();
                return;
            }

            if (showOverlay) DrawOverlay();
            if (!open) return;

            if (e.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == InputControlName)
            {
                switch (e.keyCode)
                {
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        Submit();
                        e.Use();
                        break;
                    case KeyCode.UpArrow:
                        if (history.Count > 0)
                        {
                            historyIndex = Mathf.Min(historyIndex + 1, history.Count - 1);
                            input = history[historyIndex];
                        }
                        e.Use();
                        break;
                    case KeyCode.DownArrow:
                        historyIndex = Mathf.Max(historyIndex - 1, -1);
                        input = historyIndex >= 0 ? history[historyIndex] : string.Empty;
                        e.Use();
                        break;
                    case KeyCode.Tab:
                        var match = DebugCommands.Suggest(input).FirstOrDefault();
                        if (match != null) input = match + " ";
                        e.Use();
                        break;
                    case KeyCode.Escape:
                        open = false;
                        e.Use();
                        return;
                }
            }

            var height = Screen.height * 0.45f;
            GUI.Box(new Rect(0, 0, Screen.width, height), GUIContent.none);

            GUILayout.BeginArea(new Rect(8, 8, Screen.width - 16, height - 16));
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (var line in log) GUILayout.Label(line);
            GUILayout.EndScrollView();

            var suggestions = DebugCommands.Suggest(input.Split(' ')[0]).Take(6).ToList();
            if (input.Length > 0 && !input.Contains(" ") && suggestions.Count > 0)
                GUILayout.Label("Tab: " + string.Join("  ", suggestions));

            GUI.SetNextControlName(InputControlName);
            input = GUILayout.TextField(input);
            GUILayout.EndArea();

            if (focusInput)
            {
                GUI.FocusControl(InputControlName);
                focusInput = false;
            }
        }

        private void DrawOverlay()
        {
            var gm = GameManager.Instance;
            var text = gm != null
                ? $"Loop {gm.LoopNumber} | Day {gm.Day}/{gm.LoopLength} | {gm.Slot} | {fpsSmoothed:0} fps"
                : $"{fpsSmoothed:0} fps";

            var rect = new Rect(Screen.width - 330, Screen.height - 30, 320, 24);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 8, rect.y + 3, rect.width - 16, rect.height), text);
        }
    }
}
