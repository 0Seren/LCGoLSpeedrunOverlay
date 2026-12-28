using LCGoL.Core.Recording;
using MF = LCGoL.Recorder.MediaFoundation;

namespace LCGoL.Recorder;

/// <summary>
/// One H.264 and AAC file. Times are from the start of the video, in 100 nanosecond units. The encoder is
/// the graphics card's where Windows offers one.
/// </summary>
internal sealed unsafe class Mp4Writer : IDisposable
{
    public const int AudioRate = 48000;
    public const int AudioBlock = 4; // 16 bit stereo
    private const int FramesPerSecond = 60;
    private const long FrameDuration = RecordingClock.PerSecond / FramesPerSecond;
    private const int BitRateAt1080 = 12_000_000;

    private static readonly byte[] Silence = new byte[AudioRate / 10 * AudioBlock];

    private readonly uint _video;
    private readonly uint _audio;
    private nint _writer;
    private nint _lastPicture;
    private long _videoEnd;
    private long _audioFrames;

    public Mp4Writer(string path, int width, int height)
    {
        nint attributes = MF.Attributes();
        MF.Set(attributes, MF.HardwareTransforms, 1u);
        MF.Set(attributes, MF.DisableThrottling, 1u);
        try
        {
            Com.Check(MF.MFCreateSinkWriterFromURL(path, 0, attributes, out _writer), "Creating the file");
        }
        finally
        {
            Com.Release(ref attributes);
        }

        try
        {
            nint videoOut = VideoType(MF.H264, width, height);
            MF.Set(videoOut, MF.AverageBitRate, (uint)(BitRateAt1080 * (long)width * height / (1920 * 1080)));
            MF.Set(videoOut, MF.Profile, 100u); // High: better looking than the default for the same size.
            _video = AddStream(videoOut);

            nint audioOut = AudioType(MF.Aac);
            MF.Set(audioOut, MF.BytesPerSecond, 20000u);
            _audio = AddStream(audioOut);

            nint videoIn = VideoType(MF.Rgb32, width, height);
            MF.Set(videoIn, MF.DefaultStride, (uint)(width * 4)); // Positive: the top row comes first.
            SetInput(_video, videoIn);

            nint audioIn = AudioType(MF.Pcm);
            MF.Set(audioIn, MF.BlockAlignment, (uint)AudioBlock);
            MF.Set(audioIn, MF.BytesPerSecond, (uint)(AudioRate * AudioBlock));
            SetInput(_audio, audioIn);

            Com.Check(((delegate* unmanaged<nint, int>)Com.Method(_writer, 5))(_writer), "BeginWriting");
        }
        catch
        {
            Dispose(); // It holds the file open.
            throw;
        }
    }

    public long VideoEnd => _videoEnd;

    /// <summary>
    /// True if the encoder is a second behind. Pictures wait for it uncompressed, at 500 MB a second of video,
    /// so it must be given no more until it has caught up.
    /// </summary>
    public bool IsBehind => _videoEnd > 0 && MF.Waiting(_writer, _video) > RecordingClock.PerSecond;

    public void WriteFrame(ReadOnlySpan<byte> pixels, long time)
    {
        // Left to itself, the encoder fills a gap with the picture that ends it, showing it too early.
        Hold(time - FrameDuration / 2);
        time = Math.Max(time, _videoEnd > 0 ? _videoEnd - FrameDuration + 1 : 0); // Times must only go up.
        Com.Release(ref _lastPicture);
        _lastPicture = MF.Buffer(pixels);
        MF.WriteSample(_writer, _video, _lastPicture, time, FrameDuration);
        _videoEnd = time + FrameDuration;
    }

    /// <summary>Repeats the last picture until the given time.</summary>
    public void Hold(long until)
    {
        for (; _lastPicture != 0 && _videoEnd < until; _videoEnd += FrameDuration)
            MF.WriteSample(_writer, _video, _lastPicture, _videoEnd, FrameDuration);
    }

    /// <summary>Sound heard at <paramref name="time"/>. Any gap before it is filled with silence.</summary>
    public void WriteAudio(ReadOnlySpan<byte> sound, long time)
    {
        long at = time * AudioRate / RecordingClock.PerSecond;
        if (at < 0)
            return;

        // Small differences are clock jitter; correcting them would be heard as clicks.
        long early = at - _audioFrames;
        if (early > AudioRate / 50)
            PadAudio(time);
        else if (early < -AudioRate / 50)
            sound = sound[(int)Math.Min(sound.Length, -early * AudioBlock)..]; // Silence has gone in its place.

        Write(sound);
    }

    /// <summary>
    /// Adds silence up to the given time. The sound must not fall far behind the pictures: they are held back,
    /// uncompressed, until there is sound to go with them.
    /// </summary>
    public void PadAudio(long until)
    {
        long missing = until * AudioRate / RecordingClock.PerSecond - _audioFrames;
        while (missing > 0)
        {
            int frames = (int)Math.Min(missing, Silence.Length / AudioBlock);
            Write(Silence.AsSpan(0, frames * AudioBlock));
            missing -= frames;
        }
    }

    public void Finish()
    {
        PadAudio(_videoEnd);
        Com.Check(((delegate* unmanaged<nint, int>)Com.Method(_writer, 11))(_writer), "Finalize");
    }

    public void Dispose()
    {
        Com.Release(ref _lastPicture);
        Com.Release(ref _writer);
    }

    private void Write(ReadOnlySpan<byte> sound)
    {
        if (sound.IsEmpty)
            return;

        long frames = sound.Length / AudioBlock;
        long start = _audioFrames * RecordingClock.PerSecond / AudioRate;
        long end = (_audioFrames + frames) * RecordingClock.PerSecond / AudioRate;

        nint buffer = MF.Buffer(sound);
        try
        {
            MF.WriteSample(_writer, _audio, buffer, start, end - start);
        }
        finally
        {
            Com.Release(ref buffer);
        }

        _audioFrames += frames;
    }

    private static nint VideoType(Guid format, int width, int height)
    {
        nint type = MF.MediaType(MF.Video, format);
        MF.Set(type, MF.FrameSize, width, height);
        MF.Set(type, MF.FrameRate, FramesPerSecond, 1);
        MF.Set(type, MF.PixelAspectRatio, 1, 1);
        MF.Set(type, MF.InterlaceMode, 2u); // Progressive.
        return type;
    }

    private static nint AudioType(Guid format)
    {
        nint type = MF.MediaType(MF.Audio, format);
        MF.Set(type, MF.Channels, 2u);
        MF.Set(type, MF.SamplesPerSecond, (uint)AudioRate);
        MF.Set(type, MF.BitsPerSample, 16u);
        return type;
    }

    private uint AddStream(nint type)
    {
        uint index = 0;
        Com.Check(((delegate* unmanaged<nint, nint, uint*, int>)Com.Method(_writer, 3))(_writer, type, &index), "AddStream");
        Com.Release(ref type);
        return index;
    }

    private void SetInput(uint stream, nint type)
    {
        Com.Check(((delegate* unmanaged<nint, uint, nint, nint, int>)Com.Method(_writer, 4))(_writer, stream, type, 0), "SetInputMediaType");
        Com.Release(ref type);
    }
}
