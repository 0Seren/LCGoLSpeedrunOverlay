using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace LCGoL.Launcher;

/// <summary>Loads a native DLL into another 32-bit process and runs its exports there.</summary>
internal static partial class RemoteProcess
{
    private const uint MemCommitReserve = 0x3000;
    private const uint MemRelease = 0x8000;
    private const uint PageReadWrite = 0x04;
    private const uint DontResolveDllReferences = 0x1;

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial nint VirtualAllocEx(nint process, nint address, nint size, uint type, uint protect);

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool VirtualFreeEx(nint process, nint address, nint size, uint type);

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool WriteProcessMemory(nint process, nint address, byte[] buffer, nint size, out nint written);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial nint CreateRemoteThread(nint process, nint attributes, nint stackSize, nint start, nint parameter, uint flags, out uint threadId);

    [LibraryImport("kernel32", SetLastError = true)]
    private static partial uint WaitForSingleObject(nint handle, uint milliseconds);

    [LibraryImport("kernel32", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetExitCodeThread(nint thread, out uint exitCode);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("kernel32", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint LoadLibraryExW(string path, nint file, uint flags);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeLibrary(nint module);

    public static void Load(Process process, string dllPath)
    {
        var bytes = Encoding.Unicode.GetBytes(dllPath + '\0');
        nint memory = VirtualAllocEx(process.Handle, 0, bytes.Length, MemCommitReserve, PageReadWrite);
        if (memory == 0 || !WriteProcessMemory(process.Handle, memory, bytes, bytes.Length, out _))
            throw new Win32Exception();

        var kernel32 = NativeLibrary.Load("kernel32.dll");
        uint module = Run(process, NativeLibrary.GetExport(kernel32, "LoadLibraryW"), memory);
        VirtualFreeEx(process.Handle, memory, 0, MemRelease);

        if (module == 0)
            throw new InvalidOperationException($"The game could not load {dllPath}");
    }

    /// <summary>Runs an export of an already loaded DLL on a new thread and returns its result.</summary>
    public static uint Call(Process process, ProcessModule module, string export, nint parameter)
    {
        // Map the file here without running it, to find the export's offset from the start of the module.
        nint local = LoadLibraryExW(module.FileName, 0, DontResolveDllReferences);
        if (local == 0)
            throw new Win32Exception();

        try
        {
            nint offset = NativeLibrary.GetExport(local, export) - local;
            return Run(process, module.BaseAddress + offset, parameter);
        }
        finally
        {
            FreeLibrary(local);
        }
    }

    private static uint Run(Process process, nint start, nint parameter)
    {
        nint thread = CreateRemoteThread(process.Handle, 0, 0, start, parameter, 0, out _);
        if (thread == 0)
            throw new Win32Exception();

        try
        {
            if (WaitForSingleObject(thread, 15_000) != 0)
                throw new TimeoutException("The game did not respond within 15 seconds.");

            return GetExitCodeThread(thread, out uint exitCode) ? exitCode : throw new Win32Exception();
        }
        finally
        {
            CloseHandle(thread);
        }
    }
}
