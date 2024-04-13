using LCGoLSpeedrunOverlay.Shared.DTOs;
using LCGoLSpeedrunOverlay.Shared.Enums;
using System;
using System.Windows.Forms;

namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    public partial class LCGoLSplitterSettingsProfileForm : UserControl
    {
        public LiveSplitProfileSettingsDTO LiveSplitProfileSettings { get; }

        public LCGoLSplitterSettingsProfileForm(LiveSplitProfileSettingsDTO liveSplitProfileSettings)
        {
            LiveSplitProfileSettings = liveSplitProfileSettings;
            InitializeComponent();
            LoadSettings();
        }

        private void LCGoLSplitterSettingsForm_Load(object sender, EventArgs e)
        {
            LoadSettings();
        }

        private void LoadSettings()
        {
            pauseTimerOnEndScreensChkBx.Checked = LiveSplitProfileSettings.PauseOnEndScreens;

            switch (LiveSplitProfileSettings.SplitTiming)
            {
                case SplitTiming.Before:
                    splitBeforeEndScreenRadioBtn.Checked = true;
                    splitAfterEndScreenRadioBtn.Checked = false;
                    break;
                case SplitTiming.After:
                    splitBeforeEndScreenRadioBtn.Checked = false;
                    splitAfterEndScreenRadioBtn.Checked = true;
                    break;
                default:
                    splitBeforeEndScreenRadioBtn.Checked = true;
                    splitAfterEndScreenRadioBtn.Checked = false;
                    break;
            }

            switch (LiveSplitProfileSettings.AfterSplitOccurence)
            {
                case AfterSplitOccurence.Always:
                    splitAfterEndScreenAlwaysRadioBtn.Checked = true;
                    splitAfterEndScreenOnNewLevelRadioBtn.Checked = false;
                    break;
                case AfterSplitOccurence.OnNewLevel:
                    splitAfterEndScreenAlwaysRadioBtn.Checked = false;
                    splitAfterEndScreenOnNewLevelRadioBtn.Checked = true;
                    break;
                default:
                    splitAfterEndScreenAlwaysRadioBtn.Checked = true;
                    splitAfterEndScreenOnNewLevelRadioBtn.Checked = false;
                    break;
            }

            restartTimerOnLevelStartChkBx.Checked = LiveSplitProfileSettings.RestartTimerOnLevelStart;
            embedInGameSplitsChkBx.Checked = LiveSplitProfileSettings.EmbedSplits;
            displayInGameDebugInfoChkBx.Checked = LiveSplitProfileSettings.EmbedDebug;
        }

        private void pauseTimerOnEndScreensChkBx_CheckedChanged(object sender, EventArgs e)
        {
            LiveSplitProfileSettings.PauseOnEndScreens = pauseTimerOnEndScreensChkBx.Checked;
        }

        private void splitBeforeEndScreenRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (splitBeforeEndScreenRadioBtn.Checked)
            {
                splitAfterEndScreenRadioBtn.Checked = false;
                LiveSplitProfileSettings.SplitTiming = SplitTiming.Before;

                splitAfterEndScreenAlwaysRadioBtn.Enabled = false;
                splitAfterEndScreenOnNewLevelRadioBtn.Enabled = false;
            }
        }

        private void splitAfterEndScreenRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (splitAfterEndScreenRadioBtn.Checked)
            {
                splitBeforeEndScreenRadioBtn.Checked = false;
                LiveSplitProfileSettings.SplitTiming = SplitTiming.After;

                splitAfterEndScreenAlwaysRadioBtn.Enabled = true;
                splitAfterEndScreenOnNewLevelRadioBtn.Enabled = true;
            }
        }

        private void splitAfterEndScreenAlwaysRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (splitAfterEndScreenAlwaysRadioBtn.Checked)
            {
                splitAfterEndScreenOnNewLevelRadioBtn.Checked = false;
                LiveSplitProfileSettings.AfterSplitOccurence = AfterSplitOccurence.Always;
            }
        }

        private void splitAfterEndScreenOnNewLevelRadioBtn_CheckedChanged(object sender, EventArgs e)
        {
            if (splitAfterEndScreenOnNewLevelRadioBtn.Checked)
            {
                splitAfterEndScreenAlwaysRadioBtn.Checked = false;
                LiveSplitProfileSettings.AfterSplitOccurence = AfterSplitOccurence.OnNewLevel;
            }
        }

        private void restartTimerOnLevelStartChkBx_CheckedChanged(object sender, EventArgs e)
        {
            LiveSplitProfileSettings.RestartTimerOnLevelStart = restartTimerOnLevelStartChkBx.Checked;
        }

        private void embedInGameSplitsChkBx_CheckedChanged(object sender, EventArgs e)
        {
            LiveSplitProfileSettings.EmbedSplits = embedInGameSplitsChkBx.Checked;
        }

        private void displayInGameDebugInfoChkBx_CheckedChanged(object sender, EventArgs e)
        {
            LiveSplitProfileSettings.EmbedDebug = displayInGameDebugInfoChkBx.Checked;
        }
    }
}
