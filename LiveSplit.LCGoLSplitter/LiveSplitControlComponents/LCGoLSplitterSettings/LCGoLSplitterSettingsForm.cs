using LCGoLSpeedrunOverlay.Shared.DTOs;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    public partial class LCGoLSplitterSettingsForm : UserControl
    {
        private const string SETTINGSVERSION = "0.1";

        public List<LiveSplitProfileSettingsDTO> settingsProfiles;

        public LCGoLSplitterSettingsForm()
        {
            InitializeComponent();
        }

        private void LCGoLSplitterSettingsForm_Load(object sender, EventArgs e)
        {
            
        }

        private void addTabBtn_Click(object sender, EventArgs e)
        {
            if (!IsValidNewProfileName())
            {
                newTabNameTxtBx.BackColor = Color.Red;
                return;
            }

            var profileSettings = new LiveSplitProfileSettingsDTO()
            {
                ProfileName = newTabNameTxtBx.Text
            };

            newTabNameTxtBx.Text = string.Empty;
            newTabNameTxtBx.BackColor = Color.Red;
        }

        private void AddProfileTab(LiveSplitProfileSettingsDTO liveSplitProfileSettings)
        {
            settingsProfileTabControl.SuspendLayout();

            LCGoLSplitterSettingsProfileForm profileForm = new LCGoLSplitterSettingsProfileForm()
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                LiveSplitProfileSettings = liveSplitProfileSettings,
                Location = new Point(3, 3),
                Name = $"lcgolSplitterSettingsProfileForm{liveSplitProfileSettings.ProfileName}",
                Size = new Size(350, 195),
                TabIndex = 1,
            };

            Button deleteButton = new Button()
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.Red,
                Location = new Point(3, 204),
                Name = $"deleteSettingsProfileBtn{liveSplitProfileSettings.ProfileName}",
                Size = new Size(484, 23),
                TabIndex = 0,
                Text = "Delete Settings Profile",
                UseVisualStyleBackColor = true
            };

            deleteButton.Click += deleteSettingsProfileBtn_Click;

            TableLayoutPanel tableLayoutPanel = new TableLayoutPanel()
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                Location = new Point(2, 0),
                Name = $"innerProfileTabTablePanel{liveSplitProfileSettings.ProfileName}",
                RowCount = 2,
                Size = new Size(490, 230),
                TabIndex = 0,
            };

            tableLayoutPanel.ColumnStyles.Add(new ColumnStyle());
            tableLayoutPanel.Controls.Add(profileForm, 0, 0);
            tableLayoutPanel.Controls.Add(deleteButton, 0, 1);
            tableLayoutPanel.RowStyles.Add(new RowStyle());
            tableLayoutPanel.RowStyles.Add(new RowStyle());

            TabPage newPage = new TabPage()
            {
                Name = $"settingsProfileTabPage{liveSplitProfileSettings.ProfileName}",
                Padding = new Padding(3),
                Size = new Size(492, 234),
                Text = liveSplitProfileSettings.ProfileName,
                UseVisualStyleBackColor = true,
            };

            newPage.Controls.Add(tableLayoutPanel);

            settingsProfileTabControl.Controls.Add(newPage);
            settingsProfileTabControl.SelectedIndex = settingsProfileTabControl.TabCount - 1;

            settingsProfileTabControl.ResumeLayout();
        }

        private void deleteSettingsProfileBtn_Click(object sender, EventArgs e)
        {
            if (settingsProfileTabControl.TabCount <= 1)
            {
                return;
            }

            settingsProfileTabControl.SuspendLayout();

            var tab = settingsProfileTabControl.SelectedTab;
            settingsProfileTabControl.Controls.RemoveAt(settingsProfileTabControl.SelectedIndex);
            settingsProfileTabControl.SelectedIndex = 0;

            var settingsProfile = settingsProfiles.FirstOrDefault(sp => string.Equals(sp.ProfileName, tab.Text, StringComparison.OrdinalIgnoreCase));
            if (settingsProfile != null)
            {
                settingsProfiles.Remove(settingsProfile);
            }
            RecursiveDispose(tab);

            settingsProfileTabControl.ResumeLayout();
        }

        private void RecursiveDispose(Control control)
        {
            foreach (Control child in control.Controls)
            {
                RecursiveDispose(child);
            }

            control.Dispose();
        }

        private void newTabNameTxtBx_TextChanged(object sender, EventArgs e)
        {
            if (!IsValidNewProfileName())
            {
                newTabNameTxtBx.BackColor = Color.Red;
            } else
            {
                newTabNameTxtBx.BackColor = SystemColors.Window;
            }
        }

        private bool IsValidNewProfileName()
        {
            return !(string.IsNullOrWhiteSpace(newTabNameTxtBx.Text)
                || settingsProfiles.Any((sp) => string.Equals(sp.ProfileName, newTabNameTxtBx.Text, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
