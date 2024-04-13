using LCGoLSpeedrunOverlay.Shared.DTOs;
using LCGoLSpeedrunOverlay.Shared.Enums;
using System;
using System.Windows.Forms;

namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    public partial class LCGoLSplitterSettingsProfileForm : UserControl
    {
        public LiveSplitProfileSettingsDTO LiveSplitProfileSettings { get; set; }

        public LCGoLSplitterSettingsProfileForm()
        {
            InitializeComponent();
        }

        private void LCGoLSplitterSettingsForm_Load(object sender, EventArgs e)
        {

        }

        private void splitAfterEndScreenRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            UpdateSplitSettings();
        }

        private void splitBeforeEndScreenRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            UpdateSplitSettings();
        }

        private void splitAfterEndScreenAlwaysRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            UpdateSplitSettings();
        }

        private void splitAfterEndScreenOnNewLevelRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            UpdateSplitSettings();
        }

        private void UpdateSplitSettings()
        {
            if (splitAfterEndScreenRadioBtn.Checked)
            {
                LiveSplitProfileSettings.SplitTiming = SplitTiming.After;
            } else
            {
                LiveSplitProfileSettings.SplitTiming = SplitTiming.Before;
            }

            if (splitAfterEndScreenOnNewLevelRadioBtn.Checked)
            {
                LiveSplitProfileSettings.AfterSplitOccurence = AfterSplitOccurence.OnNewLevel;
            } else
            {
                LiveSplitProfileSettings.AfterSplitOccurence = AfterSplitOccurence.Always;
            }
        }
    }
}
