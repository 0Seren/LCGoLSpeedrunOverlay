using System.Diagnostics;

namespace LCGoL.Launcher;

/// <summary>Starts and stops the overlay DLL inside a running game.</summary>
internal sealed class OverlayInjector(Process game, string workDirectory)
{
    public const string DllName = "LCGoL.Overlay.dll";

    /// <returns>True if the overlay started.</returns>
    public bool Start(string builtDll)
    {
        // Turn off any overlay left over from an earlier launcher run.
        StopAll();

        // The game keeps the DLL locked until it exits, so inject a copy and leave the build output free.
        var copyDirectory = Path.Combine(workDirectory, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(copyDirectory);
        var copy = Path.Combine(copyDirectory, DllName);
        File.Copy(builtDll, copy);

        RemoteProcess.Load(game, copy);
        var module = LoadedOverlays().Single(m => string.Equals(m.FileName, copy, StringComparison.OrdinalIgnoreCase));
        return RemoteProcess.Call(game, module, "LCGoL_Start", 0) == 0;
    }

    public void StopAll()
    {
        foreach (var overlay in LoadedOverlays())
            RemoteProcess.Call(game, overlay, "LCGoL_Stop", 0);
    }

    private List<ProcessModule> LoadedOverlays()
    {
        game.Refresh();
        return game.Modules.Cast<ProcessModule>()
            .Where(m => m.ModuleName.Equals(DllName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
