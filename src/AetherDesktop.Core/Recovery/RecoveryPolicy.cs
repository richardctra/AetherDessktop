using AetherDesktop.Core.Search;

namespace AetherDesktop.Core.Recovery;

public enum Pulse : byte { Ping, Shortcut, Arm, Release, Stop }
public enum Reply : byte { Ok = 1, Conflict, NotReady, Restored }
public enum RecoveryExit { Clean, Invalid, ParentLost, TimedOut, Emergency, ShellChanged }

public sealed class RecoveryPolicy(long now)
{
    public const int Timeout = 8000;
    private long last = now;
    public bool Armed { get; private set; }
    public bool Registered { get; private set; }
    public static Shortcut DefaultKey => new(3, 82);
    public static bool Valid(Shortcut key) => key == DefaultKey ||
        key.Modifiers is 3 or 6 or 7 && key.Key is >= 65 and <= 90 && key.IsValid();

    public RecoveryExit? Check(long tick, bool alive, bool emergency, bool sameShell)
    {
        if (emergency) return RecoveryExit.Emergency;
        if (!alive) return RecoveryExit.ParentLost;
        if (tick - last >= Timeout) return RecoveryExit.TimedOut;
        if (Armed && !sameShell) return RecoveryExit.ShellChanged;
        return null;
    }

    public Reply Receive(Pulse action, long tick, bool success)
    {
        last = tick;
        switch (action)
        {
            case Pulse.Shortcut:
                if (!success) return Reply.Conflict;
                Registered = true;
                return Reply.Ok;
            case Pulse.Arm:
                if (!Registered || !success) return Reply.NotReady;
                Armed = true;
                return Reply.Ok;
            case Pulse.Release:
                if (!success) return Reply.NotReady;
                Armed = false;
                return Reply.Restored;
            case Pulse.Ping:
            case Pulse.Stop:
                return Reply.Ok;
            default: return Reply.NotReady;
        }
    }
}
