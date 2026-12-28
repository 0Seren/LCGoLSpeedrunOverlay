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

    // Empty means LiveSplit finds no updates.
    public string UpdateURL => "";

    public string XMLURL => "";

    public Version Version => Assembly.GetExecutingAssembly().GetName().Version;

    public IComponent Create(LiveSplitState state) => new GuardianOfLightComponent(state);
}
