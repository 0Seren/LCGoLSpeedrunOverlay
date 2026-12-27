using LCGoL.Core.Settings;

namespace LCGoL.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("lcgol-tests").FullName;

    private SettingsStore Open() => new(Path.Combine(_directory, "settings.json"), e => Assert.Fail(e.Message));

    public void Dispose() => Directory.Delete(_directory, true);

    [Fact]
    public void Starts_with_the_debug_panel_hidden() => Assert.Equal(new OverlaySettings(), Open().Current);

    [Fact]
    public void Gives_settings_missing_from_the_file_their_defaults()
    {
        File.WriteAllText(Path.Combine(_directory, "settings.json"), """{"ShowDebug":true}""");

        Assert.Equal(new OverlaySettings { ShowDebug = true }, Open().Current);
    }

    [Fact]
    public async Task Remembers_changes()
    {
        var store = Open();
        store.Change(store.Current with { ShowSplits = false });
        store.Change(store.Current with { ShowDebug = true });
        await store.Completion;

        Assert.Equal(new OverlaySettings { ShowSplits = false, ShowDebug = true }, Open().Current);
    }
}
