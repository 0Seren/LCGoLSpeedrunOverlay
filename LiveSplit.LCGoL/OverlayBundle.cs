using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;

namespace LiveSplit.LCGoL;

/// <summary>The stand-alone app carried inside this DLL.</summary>
internal static class OverlayBundle
{
    public const string LauncherName = "LCGoL.Launcher.exe";

    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LCGoLOverlay", "app");

    /// <summary>
    /// Unpacks the app, unless that has been done, and returns its folder. Null if this DLL was built without it.
    /// </summary>
    public static string? Unpack()
    {
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("overlay.zip");
        if (resource is null)
            return null;

        // Named after the contents, so an update never writes over files that are in use.
        var folder = Path.Combine(Root, Hash(resource));
        Directory.CreateDirectory(folder);
        using var archive = new ZipArchive(resource, ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
            Unpack(entry, Path.Combine(folder, entry.Name));

        RemoveOthers(folder);
        return folder;
    }

    private static string Hash(Stream stream)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(stream);
        stream.Position = 0;
        return BitConverter.ToString(hash, 0, 8).Replace("-", "").ToLowerInvariant();
    }

    // Each file is checked, because antivirus may have removed one.
    private static void Unpack(ZipArchiveEntry entry, string path)
    {
        if (new FileInfo(path) is { Exists: true } file && file.Length == entry.Length)
            return;

        var unfinished = path + ".tmp";
        entry.ExtractToFile(unfinished, overwrite: true);
        File.Delete(path);
        File.Move(unfinished, path);
    }

    private static void RemoveOthers(string current)
    {
        foreach (var folder in Directory.GetDirectories(Root))
        {
            if (string.Equals(folder, current, StringComparison.OrdinalIgnoreCase))
                continue;

            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Still running, so it is left for another time.
            }
        }
    }
}
