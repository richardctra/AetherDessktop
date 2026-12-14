using AetherDesktop.Core.Recovery;
using AetherDesktop.Core.Search;
using Xunit;

namespace AetherDesktop.Core.Tests;

public sealed class RecoveryTests
{
    private static RecoveryPolicy Protected()
    {
        var policy = new RecoveryPolicy(0);
        Assert.Equal(Reply.NotReady, policy.Receive(Pulse.Arm, 0, true));
        Assert.Equal(Reply.Ok, policy.Receive(Pulse.Shortcut, 1, true));
        Assert.Equal(Reply.Ok, policy.Receive(Pulse.Arm, 2, true));
        return policy;
    }

    [Theory]
    [InlineData(3, false, false, true, RecoveryExit.ParentLost)]
    [InlineData(4, true, true, true, RecoveryExit.Emergency)]
    [InlineData(5, true, false, false, RecoveryExit.ShellChanged)]
    [InlineData(8002, true, false, true, RecoveryExit.TimedOut)]
    public void LossOfProtectionRestoresTheDesktop(long tick, bool alive, bool emergency,
        bool sameExplorer, RecoveryExit expected)
    {
        var policy = Protected();
        Assert.True(policy.Armed);
        Assert.Equal(expected, policy.Check(tick, alive, emergency, sameExplorer));
    }

    [Fact]
    public void HeartbeatsRenewOnlyUntilTheDispatcherStalls()
    {
        var policy = Protected();
        Assert.Null(policy.Check(8001, true, false, true));
        policy.Receive(Pulse.Ping, 8001, true);
        Assert.Null(policy.Check(16000, true, false, true));
        Assert.Equal(RecoveryExit.TimedOut, policy.Check(16001, true, false, true));
    }

    [Fact]
    public void FailedRestoreKeepsTheBackupArmed()
    {
        var policy = Protected();
        Assert.Equal(Reply.NotReady, policy.Receive(Pulse.Release, 10, false));
        Assert.True(policy.Armed);
        Assert.Equal(Reply.Restored, policy.Receive(Pulse.Release, 20, true));
        Assert.False(policy.Armed);
        Assert.Null(policy.Check(25, true, false, false));
    }

    [Fact]
    public void ShortcutConflictsKeepExistingRegistration()
    {
        var policy = new RecoveryPolicy(0);
        Assert.Equal(Reply.Conflict, policy.Receive(Pulse.Shortcut, 0, false));
        Assert.False(policy.Registered);
        Assert.Equal(Reply.NotReady, policy.Receive(Pulse.Arm, 1, true));
        policy.Receive(Pulse.Shortcut, 2, true);
        Assert.Equal(Reply.Conflict, policy.Receive(Pulse.Shortcut, 3, false));
        Assert.True(policy.Registered);
        Assert.Equal(Reply.NotReady, policy.Receive(Pulse.Arm, 4, false));
        Assert.False(policy.Armed);
    }

    [Fact]
    public void ReservedCombinationsCannotReplaceTheEmergencyShortcut()
    {
        Assert.True(RecoveryPolicy.Valid(new(3, 82)));
        Assert.True(RecoveryPolicy.Valid(new(6, 82)));
        Assert.False(RecoveryPolicy.Valid(new(1, 9)));
        Assert.False(RecoveryPolicy.Valid(new(6, 27)));
        Assert.False(RecoveryPolicy.Valid(Shortcut.Default));
        foreach (int letter in "CDGL") Assert.False(RecoveryPolicy.Valid(new(3, letter)));
    }

    [Fact]
    public void InterruptedSignInDoesNotLoop()
    {
        var root = Directory.CreateTempSubdirectory("AetherRecovery-");
        try
        {
            var session = new StartupGuard(root.FullName);
            Assert.True(session.TryBegin());
            var next = new StartupGuard(root.FullName);
            Assert.True(next.Blocked);
            Assert.False(next.TryBegin());
            Assert.True(next.Clear());
            Assert.True(next.TryBegin());
            Assert.True(next.Clear());
            Assert.False(next.Blocked);
        }
        finally { root.Delete(true); }
    }
}
