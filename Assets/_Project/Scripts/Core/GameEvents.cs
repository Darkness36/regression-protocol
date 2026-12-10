namespace RegressionProtocol.Core
{
    // Event payloads for the EventBus. Keep them small structs with plain data.
    // More events get added here as each milestone lands.

    public enum DaySlot
    {
        Morning,
        Afternoon,
        Night
    }

    public struct GameBooted
    {
        public int LoopSeed;
    }

    public struct DayAdvanced
    {
        public int Day;
        public DaySlot Slot;
    }

    public struct LoopRegressed
    {
        public int LoopNumber;
        public string Reason;
    }

    public struct GateCleared
    {
        public string GateId;
    }

    public struct GateBroken
    {
        public string GateId;
    }

    public struct TrustChanged
    {
        public string CharacterId;
        public int OldValue;
        public int NewValue;
    }

    public struct NpcDied
    {
        public string CharacterId;
        public string Cause;
    }

    public struct SkillUnlocked
    {
        public string SkillId;
        public string Source;
    }
}
