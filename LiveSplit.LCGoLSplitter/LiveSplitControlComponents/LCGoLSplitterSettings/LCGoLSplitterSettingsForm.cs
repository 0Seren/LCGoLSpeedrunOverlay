using LCGoLSpeedrunOverlay.Shared.DTOs;
using LCGoLSpeedrunOverlay.Shared.Enums;
using LiveSplit.UI;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    public partial class LCGoLSplitterSettingsForm : UserControl
    {
        private List<LiveSplitProfileSettingsDTO> SettingsProfiles { get; set; } = new List<LiveSplitProfileSettingsDTO>();

        public LCGoLSplitterSettingsForm()
        {
            InitializeComponent();
        }

        private void LCGoLSplitterSettingsForm_Load(object sender, EventArgs e)
        {

        }

        private void BuildSettingsProfilesTabs()
        {
            settingsProfileTabControl.SuspendLayout();

            while (settingsProfileTabControl.TabCount > 0)
            {
                var tab = settingsProfileTabControl.SelectedTab;
                settingsProfileTabControl.Controls.RemoveAt(settingsProfileTabControl.SelectedIndex);
                settingsProfileTabControl.SelectedIndex = 0;
                RecursiveDispose(tab);
            }

            int i = 0;
            foreach (var settingsProfile in SettingsProfiles)
            {
                AddProfileTab(settingsProfile, i++);
            }

            settingsProfileTabControl.ResumeLayout();
        }

        public void SetSettings(XmlNode node)
        {
            SettingsProfiles = new List<LiveSplitProfileSettingsDTO>();
            foreach (XmlNode childNode in node.ChildNodes)
            {
                if ("SettingsProfile".Equals(childNode.Name, StringComparison.OrdinalIgnoreCase))
                {
                    var sp = new LiveSplitProfileSettingsDTO();
                    sp.ProfileName = SettingsHelper.ParseString(childNode[nameof(sp.ProfileName)]);
                    sp.PauseOnEndScreens = SettingsHelper.ParseBool(childNode[nameof(sp.PauseOnEndScreens)]);
                    sp.SplitTiming = SettingsHelper.ParseEnum<SplitTiming>(childNode[nameof(sp.SplitTiming)]);
                    sp.AfterSplitOccurence = SettingsHelper.ParseEnum<AfterSplitOccurence>(childNode[nameof(sp.AfterSplitOccurence)]);
                    sp.RestartTimerOnLevelStart = SettingsHelper.ParseBool(childNode[nameof(sp.RestartTimerOnLevelStart)]);
                    sp.EmbedSplits = SettingsHelper.ParseBool(childNode[nameof(sp.EmbedSplits)]);
                    sp.EmbedDebug = SettingsHelper.ParseBool(childNode[nameof(sp.EmbedDebug)]);
                    SettingsProfiles.Add(sp);
                }
            }

            BuildSettingsProfilesTabs();

            settingsProfileTabControl.SuspendLayout();
            settingsProfileTabControl.SelectedIndex = SettingsHelper.ParseInt(node[nameof(settingsProfileTabControl.SelectedIndex)]);
            settingsProfileTabControl.ResumeLayout();
        }

        public XmlNode GetSettings(XmlDocument document)
        {
            var parent = document.CreateElement("Settings");
            CreateSettingsNode(document, parent);
            return parent;
        }

        private int CreateSettingsNode(XmlDocument document, XmlElement parent)
        {
            var hash = SettingsHelper.CreateSetting(document, parent, "Version", "1.0");

            foreach (var settingsProfile in SettingsProfiles)
            {
                hash ^= CreateSettingsProfileNode(document, parent, settingsProfile);
            }

            return hash
                ^ SettingsHelper.CreateSetting(document, parent, nameof(settingsProfileTabControl.SelectedIndex), settingsProfileTabControl.SelectedIndex);
        }

        private int CreateSettingsProfileNode(XmlDocument document, XmlElement parent, LiveSplitProfileSettingsDTO liveSplitProfileSettings)
        {
            var settingsProfileNode = document.CreateElement("SettingsProfile");
            parent.AppendChild(settingsProfileNode);

            return SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.ProfileName), liveSplitProfileSettings.ProfileName)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.PauseOnEndScreens), liveSplitProfileSettings.PauseOnEndScreens)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.SplitTiming), liveSplitProfileSettings.SplitTiming)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.AfterSplitOccurence), liveSplitProfileSettings.AfterSplitOccurence)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.RestartTimerOnLevelStart), liveSplitProfileSettings.RestartTimerOnLevelStart)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.EmbedSplits), liveSplitProfileSettings.EmbedSplits)
                ^ SettingsHelper.CreateSetting(document, settingsProfileNode, nameof(liveSplitProfileSettings.EmbedDebug), liveSplitProfileSettings.EmbedDebug);
        }

        public int GetSettingsHashCode()
        {
            return CreateSettingsNode(null, null);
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

            SettingsProfiles.Add(profileSettings);
            AddProfileTab(profileSettings, SettingsProfiles.Count - 1);

            newTabNameTxtBx.Text = string.Empty;
            newTabNameTxtBx.BackColor = Color.Red;
        }

        private void AddProfileTab(LiveSplitProfileSettingsDTO liveSplitProfileSettings, int tabIndex)
        {
            settingsProfileTabControl.SuspendLayout();

            LCGoLSplitterSettingsProfileForm profileForm = new LCGoLSplitterSettingsProfileForm(liveSplitProfileSettings)
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(3, 3),
                Name = $"lcgolSplitterSettingsProfileForm{liveSplitProfileSettings.ProfileName}",
                Size = new Size(350, 195),
                TabIndex = tabIndex,
            };

            Button deleteButton = new Button()
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                ForeColor = Color.Red,
                Location = new Point(3, 204),
                Name = $"deleteSettingsProfileBtn{liveSplitProfileSettings.ProfileName}",
                Size = new Size(484, 23),
                TabIndex = tabIndex,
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
                TabIndex = tabIndex,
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
            if (settingsProfileTabControl.TabCount < 1)
            {
                return;
            }

            settingsProfileTabControl.SuspendLayout();

            var tab = settingsProfileTabControl.SelectedTab;
            settingsProfileTabControl.Controls.RemoveAt(settingsProfileTabControl.SelectedIndex);
            settingsProfileTabControl.SelectedIndex = 0;

            var settingsProfile = SettingsProfiles.FirstOrDefault(sp => string.Equals(sp.ProfileName, tab.Text, StringComparison.OrdinalIgnoreCase));
            if (settingsProfile != null)
            {
                SettingsProfiles.Remove(settingsProfile);
            }
            RecursiveDispose(tab);

            settingsProfileTabControl.ResumeLayout();

            if (SettingsProfiles.Count == 0)
            {
                var defaultprofile = new LiveSplitProfileSettingsDTO();
                SettingsProfiles.Add(defaultprofile);
                AddProfileTab(defaultprofile, 0);
            }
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
            return !string.IsNullOrWhiteSpace(newTabNameTxtBx.Text)
                && SettingsProfiles.All((sp) => !string.Equals(sp.ProfileName, newTabNameTxtBx.Text, StringComparison.OrdinalIgnoreCase));
        }
    }
}
