using UnityEngine;
using RegressionProtocol.DebugTools;

namespace RegressionProtocol.Core
{
    /// <summary>
    /// Persistent root object. Owns the loop seed and current day/slot for now.
    /// LoopManager, DayManager and SaveSystem split out of this in Milestone 5.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Loop")]
        [Tooltip("Same seed + same player choices = same world. 0 picks a random seed on boot.")]
        [SerializeField] private int loopSeed = 0;
        [SerializeField] private int loopLength = 20;

        public int LoopSeed => loopSeed;
        public int LoopNumber { get; private set; } = 1;
        public int Day { get; private set; } = 1;
        public DaySlot Slot { get; private set; } = DaySlot.Morning;
        public int LoopLength => loopLength;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (loopSeed == 0) loopSeed = Random.Range(1, int.MaxValue);

            RegisterDebugCommands();
            EventBus.Publish(new GameBooted { LoopSeed = loopSeed });
            Debug.Log($"[GameManager] Booted. Loop {LoopNumber}, seed {loopSeed}.");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void AdvanceSlot()
        {
            if (Slot == DaySlot.Night)
            {
                SetDay(Day + 1, DaySlot.Morning);
            }
            else
            {
                SetDay(Day, Slot + 1);
            }
        }

        public void SetDay(int day, DaySlot slot)
        {
            if (day > loopLength)
            {
                Regress("Loop ended");
                return;
            }

            Day = Mathf.Max(1, day);
            Slot = slot;
            EventBus.Publish(new DayAdvanced { Day = Day, Slot = Slot });
            Debug.Log($"[GameManager] Day {Day}, {Slot}.");
        }

        public void Regress(string reason)
        {
            LoopNumber++;
            Day = 1;
            Slot = DaySlot.Morning;
            EventBus.Publish(new LoopRegressed { LoopNumber = LoopNumber, Reason = reason });
            Debug.Log($"[GameManager] Regressed ({reason}). Now loop {LoopNumber}.");
        }

        private void RegisterDebugCommands()
        {
            DebugCommands.Register("day", "day <number> [morning|afternoon|night] : jump to a day", args =>
            {
                if (args.Length < 1 || !int.TryParse(args[0], out var d))
                    return "Usage: day <number> [morning|afternoon|night]";

                var slot = DaySlot.Morning;
                if (args.Length > 1 && !System.Enum.TryParse(args[1], true, out slot))
                    return $"Unknown slot '{args[1]}'.";

                SetDay(d, slot);
                return $"Now day {Day}, {Slot}.";
            });

            DebugCommands.Register("next", "next : advance one day slot", _ =>
            {
                AdvanceSlot();
                return $"Day {Day}, {Slot}. Loop {LoopNumber}.";
            });

            DebugCommands.Register("regress", "regress : reset to day 1 of a new loop", _ =>
            {
                Regress("Debug command");
                return $"Loop {LoopNumber} started.";
            });

            DebugCommands.Register("status", "status : show loop, day, slot and seed", _ =>
                $"Loop {LoopNumber} | Day {Day}/{loopLength} | {Slot} | Seed {loopSeed}");
        }
    }
}
