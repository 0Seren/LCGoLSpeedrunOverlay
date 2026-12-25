using System.Buffers.Binary;

namespace LCGoL.Overlay;

/// <summary>
/// Port of MemoryProtectionHack.cpp from https://github.com/0Seren/LCGoL-D3D9-Wrapper.
/// Each site gets a 32-bit address followed by two NOPs.
/// </summary>
internal static class MemoryProtectionPatch
{
    private const nint ExpectedImageBase = 0x400000;

    private static readonly (nint Site, uint Value)[] _patches =
    [
        (0x43F902, 0x420760), (0x459E42, 0x64D3A0), (0x4682F2, 0x8144B0), (0x4807D2, 0x7A57E0), (0x4AD182, 0x4CB120),
        (0x4D3042, 0x446410), (0x4D6A12, 0x630F00), (0x526262, 0x759EA0), (0x58AF02, 0x4BCD00), (0x5A3412, 0x71C9B0),
        (0x5CC412, 0x50E230), (0x5CE532, 0x7A1F60), (0x5EE592, 0x60C6C0), (0x5FB8D2, 0x7B1160), (0x607792, 0x6E6BE0),
        (0x60BEC2, 0x77C9A0), (0x60C922, 0x5689B0), (0x640322, 0x527F40), (0x654C92, 0x6144C0), (0x657A62, 0x78BB70),
        (0x65DA32, 0x6A1540), (0x67FC22, 0x4E93E0), (0x69F9B2, 0x6CBBA0), (0x6BE4F2, 0x482980), (0x6D6B62, 0x518E20),
        (0x6E9362, 0x53F180), (0x700FE2, 0x440C10), (0x7044D2, 0x78F310), (0x729012, 0x60CCB0), (0x747562, 0x6B8E90),
        (0x7588F2, 0x4DD9F0), (0x75AA82, 0x402550), (0x7669D2, 0x4C3F60), (0x77D462, 0x4BDB20), (0x7BE002, 0x6D2E50),
        (0x7C6142, 0x6BD1A0), (0x7D0162, 0x624D10), (0x8074E2, 0x695C30),
    ];

    public static unsafe void Apply()
    {
        nint imageBase = Native.GetModuleHandleW(0);
        if (imageBase != ExpectedImageBase)
        {
            Log.Write($"Protection patch skipped: lcgol.exe is loaded at 0x{imageBase:X8}, not 0x{ExpectedImageBase:X8}.");
            return;
        }

        // Check every site before writing any of them, so a different game build is never half patched.
        foreach (var (site, _) in _patches)
        {
            if (!Native.TryRead<uint>(site, out _))
            {
                Log.Write($"Protection patch skipped: 0x{site:X8} is not readable.");
                return;
            }
        }

        Span<byte> bytes = [0, 0, 0, 0, 0x90, 0x90];
        foreach (var (site, value) in _patches)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
            var original = new ReadOnlySpan<byte>((void*)site, bytes.Length);
            if (original.SequenceEqual(bytes))
                continue;

            Log.Write($"Patch 0x{site:X8}: {Convert.ToHexString(original)} -> {Convert.ToHexString(bytes)}");
            Native.WriteCode(site, bytes);
        }

        Log.Write("Protection patch applied.");
    }
}
