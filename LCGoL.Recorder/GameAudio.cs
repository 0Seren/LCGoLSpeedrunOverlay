using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LCGoL.Recorder;

/// <summary>
/// What one process and its children play, and nothing else, so voice chat and music stay out of the
/// videos. Needs Windows 10 2004 or later.
/// </summary>
internal sealed unsafe partial class GameAudio : IDisposable
{
    public delegate void Packet(ReadOnlySpan<byte> sound, long time);

    private static readonly Guid AudioClientId = new("1cb9ad4c-dbfa-4c32-b178-c2f568a703b2");
    private static readonly Guid CaptureClientId = new("c8adbd64-e71e-48a0-a4de-185c395cd317");
    private static readonly Guid UnknownId = new("00000000-0000-0000-c000-000000000046");
    private static readonly Guid AgileId = new("94ea2b94-e9cc-49e0-c0ff-ee64ca8f5b90");
    private static readonly Guid HandlerId = new("41d949ab-9862-444a-80f6-c261334da5eb");

    private static readonly ManualResetEventSlim Activated = new();
    private static readonly nint Handler = CreateHandler();

    private readonly byte[] _silence = new byte[Mp4Writer.AudioRate * Mp4Writer.AudioBlock];
    private readonly AutoResetEvent _ready = new(false);
    private nint _client;
    private nint _capture;

    [LibraryImport("mmdevapi", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ActivateAudioInterfaceAsync(
        string device, in Guid interfaceId, nint parameters, nint handler, out nint operation);

    public GameAudio(int processId)
    {
        _client = Activate(processId);

        // WAVEFORMATEX for 48 kHz 16 bit stereo PCM.
        byte* format = stackalloc byte[18];
        *(ushort*)format = 1;
        *(ushort*)(format + 2) = 2;
        *(uint*)(format + 4) = Mp4Writer.AudioRate;
        *(uint*)(format + 8) = Mp4Writer.AudioRate * Mp4Writer.AudioBlock;
        *(ushort*)(format + 12) = Mp4Writer.AudioBlock;
        *(ushort*)(format + 14) = 16;
        *(ushort*)(format + 16) = 0;

        const uint Loopback = 0x00020000, EventCallback = 0x00040000, ConvertFormat = 0x80000000;
        const long BufferLength = 10_000_000; // One second, to ride out a slow write.

        var initialize = (delegate* unmanaged<nint, int, uint, long, long, byte*, Guid*, int>)Com.Method(_client, 3);
        Com.Check(initialize(_client, 0, Loopback | EventCallback | ConvertFormat, BufferLength, 0, format, null), "Audio Initialize");

        var setEvent = (delegate* unmanaged<nint, nint, int>)Com.Method(_client, 13);
        Com.Check(setEvent(_client, _ready.SafeWaitHandle.DangerousGetHandle()), "Audio SetEventHandle");

        Guid captureId = CaptureClientId;
        nint capture = 0;
        var getService = (delegate* unmanaged<nint, Guid*, nint*, int>)Com.Method(_client, 14);
        Com.Check(getService(_client, &captureId, &capture), "Audio GetService");
        _capture = capture;

        Com.Check(((delegate* unmanaged<nint, int>)Com.Method(_client, 10))(_client), "Audio Start");
    }

    /// <summary>Hands over everything captured since the last call.</summary>
    public void Read(Packet packet)
    {
        var next = (delegate* unmanaged<nint, uint*, int>)Com.Method(_capture, 5);
        var get = (delegate* unmanaged<nint, byte**, uint*, uint*, ulong*, ulong*, int>)Com.Method(_capture, 3);
        var release = (delegate* unmanaged<nint, uint, int>)Com.Method(_capture, 4);

        uint waiting = 0;
        while (next(_capture, &waiting) >= 0 && waiting > 0)
        {
            byte* data = null;
            uint frames = 0, flags = 0;
            ulong position = 0, time = 0;
            if (get(_capture, &data, &frames, &flags, &position, &time) < 0)
                return;

            const uint Silent = 2;
            int length = (int)frames * Mp4Writer.AudioBlock;
            var sound = (flags & Silent) != 0
                ? _silence.AsSpan(0, Math.Min(length, _silence.Length))
                : new ReadOnlySpan<byte>(data, length);
            try
            {
                packet(sound, (long)time);
            }
            finally
            {
                release(_capture, frames);
            }
        }
    }

    public void Dispose()
    {
        if (_client != 0)
            ((delegate* unmanaged<nint, int>)Com.Method(_client, 11))(_client);

        Com.Release(ref _capture);
        Com.Release(ref _client);
        _ready.Dispose();
    }

    private static nint Activate(int processId)
    {
        // AUDIOCLIENT_ACTIVATION_PARAMS: process loopback, including the target's children.
        int* parameters = stackalloc int[3] { 1, processId, 0 };

        // A PROPVARIANT holding those bytes: type at 0, length at 8, address at 16.
        byte* variant = stackalloc byte[24];
        new Span<byte>(variant, 24).Clear();
        *(ushort*)variant = 0x41; // VT_BLOB
        *(int*)(variant + 8) = 3 * sizeof(int);
        *(int**)(variant + 16) = parameters;

        Activated.Reset();
        Com.Check(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", AudioClientId, (nint)variant, Handler, out nint operation),
            "ActivateAudioInterfaceAsync");
        try
        {
            if (!Activated.Wait(TimeSpan.FromSeconds(3)))
                throw new TimeoutException("Audio capture did not start.");

            int result = 0;
            nint client = 0;
            var getResult = (delegate* unmanaged<nint, int*, nint*, int>)Com.Method(operation, 3);
            Com.Check(getResult(operation, &result, &client), "GetActivateResult");
            Com.Check(result, "Audio activation");
            return client;
        }
        finally
        {
            Com.Release(ref operation);
        }
    }

    // Windows calls back on completion through a COM object. One, never freed, is enough.
    private static nint CreateHandler()
    {
        var vtable = (nint*)NativeMemory.Alloc(4, (nuint)sizeof(nint));
        vtable[0] = (nint)(delegate* unmanaged<nint, Guid*, nint*, int>)&QueryInterface;
        vtable[1] = (nint)(delegate* unmanaged<nint, uint>)&AddOrRelease;
        vtable[2] = (nint)(delegate* unmanaged<nint, uint>)&AddOrRelease;
        vtable[3] = (nint)(delegate* unmanaged<nint, nint, int>)&ActivateCompleted;

        var instance = (nint*)NativeMemory.Alloc((nuint)sizeof(nint));
        *instance = (nint)vtable;
        return (nint)instance;
    }

    [UnmanagedCallersOnly]
    private static int QueryInterface(nint self, Guid* id, nint* result)
    {
        // It must say it is agile, or activation is refused.
        bool known = *id == UnknownId || *id == AgileId || *id == HandlerId;
        *result = known ? self : 0;
        return known ? 0 : unchecked((int)0x80004002); // E_NOINTERFACE
    }

    [UnmanagedCallersOnly]
    private static uint AddOrRelease(nint self) => 1;

    [UnmanagedCallersOnly]
    private static int ActivateCompleted(nint self, nint operation)
    {
        Activated.Set();
        return 0;
    }
}
