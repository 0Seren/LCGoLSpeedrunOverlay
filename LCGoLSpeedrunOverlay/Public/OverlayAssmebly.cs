using LCGoLOverlayProcess.Public;
using System.Reflection;

namespace LCGoLSpeedrunOverlay.Public
{
    public class OverlayAssmebly
    {
        public static readonly string Location = Assembly.GetAssembly(typeof(InjectionEntryPoint)).Location;
    }
}
