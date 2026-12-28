using System.Runtime.InteropServices;

namespace LCGoL.Recorder;

/// <summary>The parts of Media Foundation used to write an MP4. Slots and values are from the Windows SDK.</summary>
internal static unsafe partial class MediaFoundation
{
    public static readonly Guid MajorType = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
    public static readonly Guid SubType = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
    public static readonly Guid AverageBitRate = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
    public static readonly Guid Profile = new("ad76a80b-2d5c-4e0b-b375-64e520137036");
    public static readonly Guid InterlaceMode = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
    public static readonly Guid FrameSize = new("1652c33d-d6b2-4012-b834-72030849a37d");
    public static readonly Guid FrameRate = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
    public static readonly Guid PixelAspectRatio = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
    public static readonly Guid DefaultStride = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
    public static readonly Guid Channels = new("37e48bf5-645e-4c5b-89de-ada9e29b696a");
    public static readonly Guid SamplesPerSecond = new("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
    public static readonly Guid BitsPerSample = new("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
    public static readonly Guid BytesPerSecond = new("1aab75c8-cfef-451c-ab95-ac034b8e1731");
    public static readonly Guid BlockAlignment = new("322de230-9eeb-43bd-ab7a-ff412251541d");
    public static readonly Guid HardwareTransforms = new("a634a91c-822b-41b9-a494-4de4643612b0");
    public static readonly Guid DisableThrottling = new("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");

    public static readonly Guid Video = new("73646976-0000-0010-8000-00aa00389b71");
    public static readonly Guid Audio = new("73647561-0000-0010-8000-00aa00389b71");
    public static readonly Guid Rgb32 = Format(22);
    public static readonly Guid H264 = Format(0x34363248);
    public static readonly Guid Pcm = Format(1);
    public static readonly Guid Aac = Format(0x1610);

    private static Guid Format(uint code) => new(code, 0, 0x10, 0x80, 0, 0, 0xAA, 0, 0x38, 0x9B, 0x71);

    [LibraryImport("mfplat")]
    public static partial int MFStartup(uint version, uint flags);

    [LibraryImport("mfplat")]
    private static partial int MFCreateMediaType(out nint type);

    [LibraryImport("mfplat")]
    private static partial int MFCreateAttributes(out nint attributes, uint size);

    [LibraryImport("mfplat")]
    private static partial int MFCreateMemoryBuffer(uint length, out nint buffer);

    [LibraryImport("mfplat")]
    private static partial int MFCreateSample(out nint sample);

    [LibraryImport("mfreadwrite", StringMarshalling = StringMarshalling.Utf16)]
    public static partial int MFCreateSinkWriterFromURL(string url, nint byteStream, nint attributes, out nint writer);

    public static nint MediaType(Guid major, Guid subtype)
    {
        Com.Check(MFCreateMediaType(out nint type), "MFCreateMediaType");
        Set(type, MajorType, major);
        Set(type, SubType, subtype);
        return type;
    }

    public static nint Attributes()
    {
        Com.Check(MFCreateAttributes(out nint attributes, 2), "MFCreateAttributes");
        return attributes;
    }

    public static void Set(nint attributes, Guid key, uint value) =>
        Com.Check(((delegate* unmanaged<nint, Guid*, uint, int>)Com.Method(attributes, 21))(attributes, &key, value), "SetUINT32");

    public static void Set(nint attributes, Guid key, int high, int low)
    {
        ulong value = ((ulong)(uint)high << 32) | (uint)low;
        Com.Check(((delegate* unmanaged<nint, Guid*, ulong, int>)Com.Method(attributes, 22))(attributes, &key, value), "SetUINT64");
    }

    public static void Set(nint attributes, Guid key, Guid value) =>
        Com.Check(((delegate* unmanaged<nint, Guid*, Guid*, int>)Com.Method(attributes, 24))(attributes, &key, &value), "SetGUID");

    /// <summary>The start of MF_SINK_WRITER_STATISTICS, with room for the rest of it.</summary>
    [StructLayout(LayoutKind.Sequential, Size = 112)]
    private struct Statistics
    {
        public uint Size;
        public long LastReceived;
        public long LastEncoded;
    }

    /// <summary>How much given to a stream has yet to be encoded, as a length of time.</summary>
    public static long Waiting(nint writer, uint stream)
    {
        var statistics = new Statistics { Size = (uint)sizeof(Statistics) };
        Com.Check(((delegate* unmanaged<nint, uint, Statistics*, int>)Com.Method(writer, 13))(writer, stream, &statistics), "GetStatistics");
        return statistics.LastReceived - statistics.LastEncoded;
    }

    /// <summary>A buffer holding a copy of the data. The caller releases it.</summary>
    public static nint Buffer(ReadOnlySpan<byte> data)
    {
        Com.Check(MFCreateMemoryBuffer((uint)data.Length, out nint buffer), "MFCreateMemoryBuffer");
        byte* target = null;
        Com.Check(((delegate* unmanaged<nint, byte**, uint*, uint*, int>)Com.Method(buffer, 3))(buffer, &target, null, null), "Lock");
        data.CopyTo(new Span<byte>(target, data.Length));
        ((delegate* unmanaged<nint, int>)Com.Method(buffer, 4))(buffer);
        Com.Check(((delegate* unmanaged<nint, uint, int>)Com.Method(buffer, 6))(buffer, (uint)data.Length), "SetCurrentLength");
        return buffer;
    }

    /// <summary>Times are in 100 nanosecond units.</summary>
    public static void WriteSample(nint writer, uint stream, nint buffer, long time, long duration)
    {
        Com.Check(MFCreateSample(out nint sample), "MFCreateSample");
        try
        {
            Com.Check(((delegate* unmanaged<nint, nint, int>)Com.Method(sample, 42))(sample, buffer), "AddBuffer");
            Com.Check(((delegate* unmanaged<nint, long, int>)Com.Method(sample, 36))(sample, time), "SetSampleTime");
            Com.Check(((delegate* unmanaged<nint, long, int>)Com.Method(sample, 38))(sample, duration), "SetSampleDuration");
            Com.Check(((delegate* unmanaged<nint, uint, nint, int>)Com.Method(writer, 6))(writer, stream, sample), "WriteSample");
        }
        finally
        {
            Com.Release(ref sample);
        }
    }
}
