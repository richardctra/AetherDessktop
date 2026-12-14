namespace AetherDesktop.Core.Recovery;

// A failed automatic session must never retry at the next sign-in without a manual reset.
public sealed class StartupGuard(string root)
{
    private readonly string file = Path.Combine(root, "recovery", "startup.pending");
    public bool Blocked => File.Exists(file);
    public bool TryBegin()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            using var marker = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            marker.WriteByte(1);
            marker.Flush(true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    public bool Clear()
    {
        try
        {
            if (Blocked) File.Delete(file);
            return !Blocked;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}
