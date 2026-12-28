namespace LCGoL.Launcher;

/// <summary>Prints lines the overlay adds to its log file.</summary>
internal sealed class LogTail(string path)
{
    private long _position = File.Exists(path) ? new FileInfo(path).Length : 0;

    public void PrintNewLines()
    {
        if (!File.Exists(path))
            return;

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        stream.Position = _position;
        Console.Write(new StreamReader(stream).ReadToEnd());
        _position = stream.Position;
    }
}
