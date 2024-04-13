namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    partial class LCGoLSplitterSettingsProfileForm
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.topLevelLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            this.pauseTimerOnEndScreensChkBx = new System.Windows.Forms.CheckBox();
            this.displayInGameDebugInfoChkBx = new System.Windows.Forms.CheckBox();
            this.embedInGameSplitsChkBx = new System.Windows.Forms.CheckBox();
            this.restartTimerOnLevelStartChkBx = new System.Windows.Forms.CheckBox();
            this.splitBeforeAfterEndScreenTopLevelTablePanel = new System.Windows.Forms.TableLayoutPanel();
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel = new System.Windows.Forms.TableLayoutPanel();
            this.splitBeforeEndScreenRadioBtn = new System.Windows.Forms.RadioButton();
            this.splitAfterEndScreenRadioBtn = new System.Windows.Forms.RadioButton();
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel = new System.Windows.Forms.TableLayoutPanel();
            this.splitAfterEndScreenAlwaysRadioBtn = new System.Windows.Forms.RadioButton();
            this.splitAfterEndScreenOnNewLevelRadioBtn = new System.Windows.Forms.RadioButton();
            this.splitBeforeAfterEndScreenLabel = new System.Windows.Forms.Label();
            this.topLevelLayoutPanel.SuspendLayout();
            this.splitBeforeAfterEndScreenTopLevelTablePanel.SuspendLayout();
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.SuspendLayout();
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // topLevelLayoutPanel
            // 
            this.topLevelLayoutPanel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.topLevelLayoutPanel.AutoSize = true;
            this.topLevelLayoutPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.topLevelLayoutPanel.ColumnCount = 1;
            this.topLevelLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.topLevelLayoutPanel.Controls.Add(this.pauseTimerOnEndScreensChkBx, 0, 0);
            this.topLevelLayoutPanel.Controls.Add(this.displayInGameDebugInfoChkBx, 0, 4);
            this.topLevelLayoutPanel.Controls.Add(this.embedInGameSplitsChkBx, 0, 3);
            this.topLevelLayoutPanel.Controls.Add(this.restartTimerOnLevelStartChkBx, 0, 2);
            this.topLevelLayoutPanel.Controls.Add(this.splitBeforeAfterEndScreenTopLevelTablePanel, 0, 1);
            this.topLevelLayoutPanel.Location = new System.Drawing.Point(0, 0);
            this.topLevelLayoutPanel.Name = "topLevelLayoutPanel";
            this.topLevelLayoutPanel.RowCount = 5;
            this.topLevelLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelLayoutPanel.Size = new System.Drawing.Size(347, 192);
            this.topLevelLayoutPanel.TabIndex = 0;
            // 
            // pauseTimerOnEndScreensChkBx
            // 
            this.pauseTimerOnEndScreensChkBx.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.pauseTimerOnEndScreensChkBx.AutoSize = true;
            this.pauseTimerOnEndScreensChkBx.Location = new System.Drawing.Point(3, 3);
            this.pauseTimerOnEndScreensChkBx.Name = "pauseTimerOnEndScreensChkBx";
            this.pauseTimerOnEndScreensChkBx.Size = new System.Drawing.Size(341, 17);
            this.pauseTimerOnEndScreensChkBx.TabIndex = 0;
            this.pauseTimerOnEndScreensChkBx.Text = "Pause Timer On End Screens";
            this.pauseTimerOnEndScreensChkBx.UseVisualStyleBackColor = true;
            this.pauseTimerOnEndScreensChkBx.CheckedChanged += new System.EventHandler(this.pauseTimerOnEndScreensChkBx_CheckedChanged);
            // 
            // displayInGameDebugInfoChkBx
            // 
            this.displayInGameDebugInfoChkBx.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.displayInGameDebugInfoChkBx.AutoSize = true;
            this.displayInGameDebugInfoChkBx.Location = new System.Drawing.Point(3, 172);
            this.displayInGameDebugInfoChkBx.Name = "displayInGameDebugInfoChkBx";
            this.displayInGameDebugInfoChkBx.Size = new System.Drawing.Size(341, 17);
            this.displayInGameDebugInfoChkBx.TabIndex = 1;
            this.displayInGameDebugInfoChkBx.Text = "Embed Debug Info In Game (Always)";
            this.displayInGameDebugInfoChkBx.UseVisualStyleBackColor = true;
            this.displayInGameDebugInfoChkBx.CheckedChanged += new System.EventHandler(this.displayInGameDebugInfoChkBx_CheckedChanged);
            // 
            // embedInGameSplitsChkBx
            // 
            this.embedInGameSplitsChkBx.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.embedInGameSplitsChkBx.AutoSize = true;
            this.embedInGameSplitsChkBx.Checked = true;
            this.embedInGameSplitsChkBx.CheckState = System.Windows.Forms.CheckState.Checked;
            this.embedInGameSplitsChkBx.Location = new System.Drawing.Point(3, 149);
            this.embedInGameSplitsChkBx.Name = "embedInGameSplitsChkBx";
            this.embedInGameSplitsChkBx.Size = new System.Drawing.Size(341, 17);
            this.embedInGameSplitsChkBx.TabIndex = 2;
            this.embedInGameSplitsChkBx.Text = "Embed Splits In Game During Loading and End Screen Scenes";
            this.embedInGameSplitsChkBx.UseVisualStyleBackColor = true;
            this.embedInGameSplitsChkBx.CheckedChanged += new System.EventHandler(this.embedInGameSplitsChkBx_CheckedChanged);
            // 
            // restartTimerOnLevelStartChkBx
            // 
            this.restartTimerOnLevelStartChkBx.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.restartTimerOnLevelStartChkBx.AutoSize = true;
            this.restartTimerOnLevelStartChkBx.Location = new System.Drawing.Point(3, 126);
            this.restartTimerOnLevelStartChkBx.Name = "restartTimerOnLevelStartChkBx";
            this.restartTimerOnLevelStartChkBx.Size = new System.Drawing.Size(341, 17);
            this.restartTimerOnLevelStartChkBx.TabIndex = 4;
            this.restartTimerOnLevelStartChkBx.Text = "Restart Timer On Level Start";
            this.restartTimerOnLevelStartChkBx.UseVisualStyleBackColor = true;
            this.restartTimerOnLevelStartChkBx.CheckedChanged += new System.EventHandler(this.restartTimerOnLevelStartChkBx_CheckedChanged);
            // 
            // splitBeforeAfterEndScreenTopLevelTablePanel
            // 
            this.splitBeforeAfterEndScreenTopLevelTablePanel.AutoSize = true;
            this.splitBeforeAfterEndScreenTopLevelTablePanel.ColumnCount = 1;
            this.splitBeforeAfterEndScreenTopLevelTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.splitBeforeAfterEndScreenTopLevelTablePanel.Controls.Add(this.splitBeforeAfterEndScreenRadioButtonsTablePanel, 0, 1);
            this.splitBeforeAfterEndScreenTopLevelTablePanel.Controls.Add(this.splitBeforeAfterEndScreenLabel, 0, 0);
            this.splitBeforeAfterEndScreenTopLevelTablePanel.Location = new System.Drawing.Point(3, 26);
            this.splitBeforeAfterEndScreenTopLevelTablePanel.Name = "splitBeforeAfterEndScreenTopLevelTablePanel";
            this.splitBeforeAfterEndScreenTopLevelTablePanel.RowCount = 2;
            this.splitBeforeAfterEndScreenTopLevelTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitBeforeAfterEndScreenTopLevelTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitBeforeAfterEndScreenTopLevelTablePanel.Size = new System.Drawing.Size(341, 94);
            this.splitBeforeAfterEndScreenTopLevelTablePanel.TabIndex = 5;
            // 
            // splitBeforeAfterEndScreenRadioButtonsTablePanel
            // 
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.AutoSize = true;
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.ColumnCount = 2;
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Controls.Add(this.splitBeforeEndScreenRadioBtn, 0, 0);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Controls.Add(this.splitAfterEndScreenRadioBtn, 0, 1);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Controls.Add(this.splitEndScreenAfterAlwaysLevelChangeTablePanel, 1, 1);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Location = new System.Drawing.Point(3, 16);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Name = "splitBeforeAfterEndScreenRadioButtonsTablePanel";
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.RowCount = 2;
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.Size = new System.Drawing.Size(335, 75);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.TabIndex = 0;
            // 
            // splitBeforeEndScreenRadioBtn
            // 
            this.splitBeforeEndScreenRadioBtn.AutoSize = true;
            this.splitBeforeEndScreenRadioBtn.Checked = true;
            this.splitBeforeEndScreenRadioBtn.Location = new System.Drawing.Point(3, 3);
            this.splitBeforeEndScreenRadioBtn.Name = "splitBeforeEndScreenRadioBtn";
            this.splitBeforeEndScreenRadioBtn.Size = new System.Drawing.Size(56, 17);
            this.splitBeforeEndScreenRadioBtn.TabIndex = 0;
            this.splitBeforeEndScreenRadioBtn.TabStop = true;
            this.splitBeforeEndScreenRadioBtn.Text = "Before";
            this.splitBeforeEndScreenRadioBtn.UseVisualStyleBackColor = true;
            this.splitBeforeEndScreenRadioBtn.CheckedChanged += new System.EventHandler(this.splitBeforeEndScreenRadioBtn_CheckedChanged);
            // 
            // splitAfterEndScreenRadioBtn
            // 
            this.splitAfterEndScreenRadioBtn.AutoSize = true;
            this.splitAfterEndScreenRadioBtn.Location = new System.Drawing.Point(3, 26);
            this.splitAfterEndScreenRadioBtn.Name = "splitAfterEndScreenRadioBtn";
            this.splitAfterEndScreenRadioBtn.Size = new System.Drawing.Size(167, 17);
            this.splitAfterEndScreenRadioBtn.TabIndex = 1;
            this.splitAfterEndScreenRadioBtn.Text = "After (Last Level Splits Before)";
            this.splitAfterEndScreenRadioBtn.UseVisualStyleBackColor = true;
            this.splitAfterEndScreenRadioBtn.CheckedChanged += new System.EventHandler(this.splitAfterEndScreenRadioBtn_CheckedChanged);
            // 
            // splitEndScreenAfterAlwaysLevelChangeTablePanel
            // 
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.AutoSize = true;
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.ColumnCount = 1;
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.Controls.Add(this.splitAfterEndScreenAlwaysRadioBtn, 0, 0);
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.Controls.Add(this.splitAfterEndScreenOnNewLevelRadioBtn, 0, 1);
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.Location = new System.Drawing.Point(176, 26);
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.Name = "splitEndScreenAfterAlwaysLevelChangeTablePanel";
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.RowCount = 2;
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.Size = new System.Drawing.Size(156, 46);
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.TabIndex = 2;
            // 
            // splitAfterEndScreenAlwaysRadioBtn
            // 
            this.splitAfterEndScreenAlwaysRadioBtn.AutoSize = true;
            this.splitAfterEndScreenAlwaysRadioBtn.Checked = true;
            this.splitAfterEndScreenAlwaysRadioBtn.Enabled = false;
            this.splitAfterEndScreenAlwaysRadioBtn.Location = new System.Drawing.Point(3, 3);
            this.splitAfterEndScreenAlwaysRadioBtn.Name = "splitAfterEndScreenAlwaysRadioBtn";
            this.splitAfterEndScreenAlwaysRadioBtn.Size = new System.Drawing.Size(58, 17);
            this.splitAfterEndScreenAlwaysRadioBtn.TabIndex = 0;
            this.splitAfterEndScreenAlwaysRadioBtn.TabStop = true;
            this.splitAfterEndScreenAlwaysRadioBtn.Text = "Always";
            this.splitAfterEndScreenAlwaysRadioBtn.UseVisualStyleBackColor = true;
            this.splitAfterEndScreenAlwaysRadioBtn.CheckedChanged += new System.EventHandler(this.splitAfterEndScreenAlwaysRadioBtn_CheckedChanged);
            // 
            // splitAfterEndScreenOnNewLevelRadioBtn
            // 
            this.splitAfterEndScreenOnNewLevelRadioBtn.AutoSize = true;
            this.splitAfterEndScreenOnNewLevelRadioBtn.Enabled = false;
            this.splitAfterEndScreenOnNewLevelRadioBtn.Location = new System.Drawing.Point(3, 26);
            this.splitAfterEndScreenOnNewLevelRadioBtn.Name = "splitAfterEndScreenOnNewLevelRadioBtn";
            this.splitAfterEndScreenOnNewLevelRadioBtn.Size = new System.Drawing.Size(150, 17);
            this.splitAfterEndScreenOnNewLevelRadioBtn.TabIndex = 1;
            this.splitAfterEndScreenOnNewLevelRadioBtn.TabStop = true;
            this.splitAfterEndScreenOnNewLevelRadioBtn.Text = "When Entering New Level";
            this.splitAfterEndScreenOnNewLevelRadioBtn.UseVisualStyleBackColor = true;
            this.splitAfterEndScreenOnNewLevelRadioBtn.CheckedChanged += new System.EventHandler(this.splitAfterEndScreenOnNewLevelRadioBtn_CheckedChanged);
            // 
            // splitBeforeAfterEndScreenLabel
            // 
            this.splitBeforeAfterEndScreenLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.splitBeforeAfterEndScreenLabel.AutoSize = true;
            this.splitBeforeAfterEndScreenLabel.Location = new System.Drawing.Point(3, 0);
            this.splitBeforeAfterEndScreenLabel.Name = "splitBeforeAfterEndScreenLabel";
            this.splitBeforeAfterEndScreenLabel.Size = new System.Drawing.Size(335, 13);
            this.splitBeforeAfterEndScreenLabel.TabIndex = 3;
            this.splitBeforeAfterEndScreenLabel.Text = "Split Before/After End Screen:";
            // 
            // LCGoLSplitterSettingsProfileForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSize = true;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.Controls.Add(this.topLevelLayoutPanel);
            this.Name = "LCGoLSplitterSettingsProfileForm";
            this.Size = new System.Drawing.Size(350, 195);
            this.Load += new System.EventHandler(this.LCGoLSplitterSettingsForm_Load);
            this.topLevelLayoutPanel.ResumeLayout(false);
            this.topLevelLayoutPanel.PerformLayout();
            this.splitBeforeAfterEndScreenTopLevelTablePanel.ResumeLayout(false);
            this.splitBeforeAfterEndScreenTopLevelTablePanel.PerformLayout();
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.ResumeLayout(false);
            this.splitBeforeAfterEndScreenRadioButtonsTablePanel.PerformLayout();
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.ResumeLayout(false);
            this.splitEndScreenAfterAlwaysLevelChangeTablePanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel topLevelLayoutPanel;
        private System.Windows.Forms.CheckBox pauseTimerOnEndScreensChkBx;
        private System.Windows.Forms.CheckBox displayInGameDebugInfoChkBx;
        private System.Windows.Forms.CheckBox embedInGameSplitsChkBx;
        private System.Windows.Forms.Label splitBeforeAfterEndScreenLabel;
        private System.Windows.Forms.CheckBox restartTimerOnLevelStartChkBx;
        private System.Windows.Forms.TableLayoutPanel splitBeforeAfterEndScreenTopLevelTablePanel;
        private System.Windows.Forms.TableLayoutPanel splitBeforeAfterEndScreenRadioButtonsTablePanel;
        private System.Windows.Forms.RadioButton splitBeforeEndScreenRadioBtn;
        private System.Windows.Forms.RadioButton splitAfterEndScreenRadioBtn;
        private System.Windows.Forms.TableLayoutPanel splitEndScreenAfterAlwaysLevelChangeTablePanel;
        private System.Windows.Forms.RadioButton splitAfterEndScreenAlwaysRadioBtn;
        private System.Windows.Forms.RadioButton splitAfterEndScreenOnNewLevelRadioBtn;
    }
}
