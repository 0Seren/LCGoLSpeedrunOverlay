using LCGoLSpeedrunOverlay.Shared.Enums;

namespace LCGoLSpeedrunOverlay.Shared.DTOs
{
    public class LiveSplitProfileSettingsDTO
    {
        public string ProfileName { get; set; } = "Any% NG+";
        public bool PauseOnEndScreens { get; set; } = false;
        public SplitTiming SplitTiming { get; set; } = SplitTiming.Before;
        public AfterSplitOccurence AfterSplitOccurence { get; set; } = AfterSplitOccurence.Always;
        public bool RestartTimerOnLevelStart { get; set; } = false;
        public bool EmbedSplits { get; set; } = true;
        public bool EmbedDebug { get; set; } = false;
    }
}
