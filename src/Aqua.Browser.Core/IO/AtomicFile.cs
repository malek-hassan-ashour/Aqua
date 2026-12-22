namespace Aqua.Browser.Core.IO;

/// <summary>Atomic file helpers so a failed update can never corrupt existing data.</summary>
public static class AtomicFile
{
    /// <summary>Writes all text to a temp file in the same directory, then replaces the target.</summary>
    public static void WriteAllTextAtomic(string path, string contents)
    {
        var dir = Path.GetDirectoryName(path) ?? ".";
        Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, Path.GetRandomFileName() + ".tmp");
        try
        {
            File.WriteAllText(tmp, contents);
            File.Move(tmp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp))
            {
                try
                {
                    File.Delete(tmp);
                }
                catch
                {
                    // Best effort cleanup; the move either succeeded or failed atomically.
                }
            }
        }
    }

    /// <summary>Moves a fully written temp file onto the target atomically.</summary>
    public static void MoveAtomic(string tempFile, string target)
    {
        var dir = Path.GetDirectoryName(target) ?? ".";
        if (!Path.GetFullPath(tempFile).StartsWith(Path.GetFullPath(dir), StringComparison.Ordinal))
        {
            throw new IOException("Temp file must be in the target directory for atomic move.");
        }

        File.Move(tempFile, target, overwrite: true);
    }
}
