using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using LCGoL.Core.Memory;
using LiveSplit.ComponentUtil;

namespace LiveSplit.LCGoL;

/// <summary>The running game, read from outside. The game is 32-bit and LiveSplit may be either.</summary>
internal sealed unsafe class GameProcess : IMemoryReader, IDisposable
{
    private const string ProcessName = "lcgol";

    private readonly Process _process;
    private readonly nint _handle;

    private GameProcess(Process process)
    {
        _process = process;
        _handle = process.Handle;
        ModuleBase = process.MainModuleWow64Safe().BaseAddress;
    }

    public nint ModuleBase { get; }

    public int Id => _process.Id;

    public bool HasExited => _process.HasExited;

    /// <summary>Finds the game. Returns null if it is not running, or is not ready to be read.</summary>
    public static GameProcess? TryOpen()
    {
        GameProcess? game = null;
        foreach (var process in Process.GetProcessesByName(ProcessName))
        {
            try
            {
                if (game is null && !process.HasExited)
                {
                    game = new GameProcess(process);
                    continue;
                }
            }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException or NullReferenceException)
            {
                // Still starting, already closing, or running as administrator when LiveSplit is not.
                Log.WriteOnce($"The game is running but cannot be read yet: {e.Message}");
            }

            process.Dispose();
        }

        return game;
    }

    public bool TryRead(nint address, byte* buffer, int length) =>
        ReadProcessMemory(_handle, address, buffer, (nuint)length, out nuint read) && read == (nuint)length;

    public void Dispose() => _process.Dispose();

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(nint process, nint address, byte* buffer, nuint size, out nuint read);
}
