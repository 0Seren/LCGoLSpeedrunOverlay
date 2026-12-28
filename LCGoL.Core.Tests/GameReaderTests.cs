using System.Buffers.Binary;
using System.Text;
using LCGoL.Core.Game;
using LCGoL.Core.Memory;

namespace LCGoL.Core.Tests;

public class GameReaderTests
{
    private sealed unsafe class FakeMemory : IMemoryReader
    {
        private readonly Dictionary<nint, byte> _bytes = [];

        public nint ModuleBase => 0x400000;

        public void Write(nint address, params byte[] bytes)
        {
            for (int i = 0; i < bytes.Length; i++)
                _bytes[address + i] = bytes[i];
        }

        public void WriteInt(nint address, int value)
        {
            var bytes = new byte[4];
            BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
            Write(address, bytes);
        }

        public bool TryRead(nint address, byte* buffer, int length)
        {
            for (int i = 0; i < length; i++)
            {
                if (!_bytes.TryGetValue(address + i, out byte value))
                    return false;

                buffer[i] = value;
            }

            return true;
        }
    }

    [Fact]
    public void Follows_pointers()
    {
        var memory = new FakeMemory();
        memory.WriteInt(0x400000 + 0x884554, 0x1000000);
        memory.WriteInt(0x1000000 + 0x228, 60);
        memory.WriteInt(0x1000000 + 0x22C, 1);

        var snapshot = new GameReader(memory).Read(default);

        Assert.True(snapshot.HasValidDisplaySettings);
    }

    [Fact]
    public void Reads_the_area_code_up_to_the_null()
    {
        var memory = new FakeMemory();
        var bytes = new byte[64];
        Encoding.ASCII.GetBytes("alc_1_it_beginning", bytes);
        memory.Write(0x400000 + 0xCA8E1C, bytes);

        Assert.Equal("alc_1_it_beginning", new GameReader(memory).Read(default).AreaCode);
    }

    [Fact]
    public void Notices_the_area_changing()
    {
        var memory = new FakeMemory();
        var reader = new GameReader(memory);
        memory.Write(0x400000 + 0xCA8E1C, new byte[64]);

        // Same length, longer, then shorter than the one before.
        foreach (string area in (string[])["area_1", "area_2", "area_10", "area"])
        {
            memory.Write(0x400000 + 0xCA8E1C, Encoding.ASCII.GetBytes(area + "\0"));
            Assert.Equal(area, reader.Read(default).AreaCode);
        }
    }

    [Fact]
    public void Keeps_previous_values_when_memory_cannot_be_read()
    {
        var previous = new GameSnapshot
        {
            AreaCode = "area",
            Level = GameLevel.SpiderTomb,
            HasControl = true,
            GameTime = TimeSpan.FromMilliseconds(1234),
        };

        Assert.Equal(previous, new GameReader(new FakeMemory()).Read(previous));
    }
}
