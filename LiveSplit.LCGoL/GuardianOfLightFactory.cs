using System.Reflection;
using LiveSplit.LCGoL;
using LiveSplit.Model;
using LiveSplit.UI.Components;

[assembly: ComponentFactory(typeof(GuardianOfLightFactory))]

namespace LiveSplit.LCGoL;

/// <summary>What LiveSplit looks for in the DLL.</summary>
public sealed class GuardianOfLightFactory : IComponentFactory
{
    public string ComponentName => "Lara Croft and the Guardian of Light";

    public string Description => "Load removal and automatic splitting for Lara Croft and the Guardian of Light.";

    public ComponentCategory Category => ComponentCategory.Control;

    public string UpdateName => ComponentName;

    /// <summary>
    /// GitHub gives the files of the newest release here, leaving out pre-releases. LiveSplit looks at startup and asks
    /// before updating. A build that is not a release has no version, and must not be replaced by one that is.
    /// </summary>
    public string UpdateURL => Version == new Version(0, 0, 0, 0)
        ? ""
        : "https://github.com/0Seren/LCGoLSpeedrunOverlay/releases/latest/download/";

    /// <summary>Written by build.ps1.</summary>
    public string XMLURL => UpdateURL.Length == 0 ? "" : UpdateURL + "update.LiveSplit.LCGoL.xml";

    public Version Version => Assembly.GetExecutingAssembly().GetName().Version;

    public IComponent Create(LiveSplitState state) => new GuardianOfLightComponent(state);
}
