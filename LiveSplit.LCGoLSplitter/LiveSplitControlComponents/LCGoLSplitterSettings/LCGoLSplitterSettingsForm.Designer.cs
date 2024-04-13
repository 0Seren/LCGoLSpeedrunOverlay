namespace LiveSplit.LCGoLSplitter.LiveSplitControlComponents.LCGoLSplitterSettings
{
    partial class LCGoLSplitterSettingsForm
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
            this.topLevelTablePanel = new System.Windows.Forms.TableLayoutPanel();
            this.addTabTablePanel = new System.Windows.Forms.TableLayoutPanel();
            this.newTabNameTxtBx = new System.Windows.Forms.TextBox();
            this.newTabNameLabel = new System.Windows.Forms.Label();
            this.addTabBtn = new System.Windows.Forms.Button();
            this.settingsProfileTabControl = new System.Windows.Forms.TabControl();
            this.topLevelTablePanel.SuspendLayout();
            this.addTabTablePanel.SuspendLayout();
            this.SuspendLayout();
            // 
            // topLevelTablePanel
            // 
            this.topLevelTablePanel.AutoSize = true;
            this.topLevelTablePanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.topLevelTablePanel.ColumnCount = 1;
            this.topLevelTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.topLevelTablePanel.Controls.Add(this.addTabTablePanel, 0, 0);
            this.topLevelTablePanel.Controls.Add(this.settingsProfileTabControl, 0, 1);
            this.topLevelTablePanel.Location = new System.Drawing.Point(3, 3);
            this.topLevelTablePanel.Name = "topLevelTablePanel";
            this.topLevelTablePanel.RowCount = 2;
            this.topLevelTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.topLevelTablePanel.Size = new System.Drawing.Size(506, 314);
            this.topLevelTablePanel.TabIndex = 0;
            // 
            // addTabTablePanel
            // 
            this.addTabTablePanel.AutoSize = true;
            this.addTabTablePanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.addTabTablePanel.ColumnCount = 2;
            this.addTabTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.addTabTablePanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this.addTabTablePanel.Controls.Add(this.newTabNameTxtBx, 0, 1);
            this.addTabTablePanel.Controls.Add(this.newTabNameLabel, 0, 0);
            this.addTabTablePanel.Controls.Add(this.addTabBtn, 1, 1);
            this.addTabTablePanel.Location = new System.Drawing.Point(3, 3);
            this.addTabTablePanel.Name = "addTabTablePanel";
            this.addTabTablePanel.RowCount = 2;
            this.addTabTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.addTabTablePanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.addTabTablePanel.Size = new System.Drawing.Size(310, 42);
            this.addTabTablePanel.TabIndex = 0;
            // 
            // newTabNameTxtBx
            // 
            this.newTabNameTxtBx.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.newTabNameTxtBx.BackColor = System.Drawing.Color.Red;
            this.newTabNameTxtBx.Location = new System.Drawing.Point(3, 17);
            this.newTabNameTxtBx.Name = "newTabNameTxtBx";
            this.newTabNameTxtBx.Size = new System.Drawing.Size(202, 20);
            this.newTabNameTxtBx.TabIndex = 0;
            this.newTabNameTxtBx.TextChanged += new System.EventHandler(this.newTabNameTxtBx_TextChanged);
            // 
            // newTabNameLabel
            // 
            this.newTabNameLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.newTabNameLabel.AutoSize = true;
            this.newTabNameLabel.Location = new System.Drawing.Point(3, 0);
            this.newTabNameLabel.Name = "newTabNameLabel";
            this.newTabNameLabel.Size = new System.Drawing.Size(202, 13);
            this.newTabNameLabel.TabIndex = 1;
            this.newTabNameLabel.Text = "New Profile Name:";
            // 
            // addTabBtn
            // 
            this.addTabBtn.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right)));
            this.addTabBtn.Location = new System.Drawing.Point(211, 16);
            this.addTabBtn.Name = "addTabBtn";
            this.addTabBtn.Size = new System.Drawing.Size(96, 23);
            this.addTabBtn.TabIndex = 2;
            this.addTabBtn.Text = "Add New Profile";
            this.addTabBtn.UseVisualStyleBackColor = true;
            this.addTabBtn.Click += new System.EventHandler(this.addTabBtn_Click);
            // 
            // settingsProfileTabControl
            // 
            this.settingsProfileTabControl.Location = new System.Drawing.Point(3, 51);
            this.settingsProfileTabControl.Name = "settingsProfileTabControl";
            this.settingsProfileTabControl.SelectedIndex = 0;
            this.settingsProfileTabControl.Size = new System.Drawing.Size(500, 260);
            this.settingsProfileTabControl.TabIndex = 0;
            // 
            // LCGoLSplitterSettings
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoSize = true;
            this.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.Controls.Add(this.topLevelTablePanel);
            this.Name = "LCGoLSplitterSettings";
            this.Size = new System.Drawing.Size(512, 320);
            this.Load += new System.EventHandler(this.LCGoLSplitterSettingsForm_Load);
            this.topLevelTablePanel.ResumeLayout(false);
            this.topLevelTablePanel.PerformLayout();
            this.addTabTablePanel.ResumeLayout(false);
            this.addTabTablePanel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel topLevelTablePanel;
        private System.Windows.Forms.TableLayoutPanel addTabTablePanel;
        private System.Windows.Forms.TextBox newTabNameTxtBx;
        private System.Windows.Forms.Label newTabNameLabel;
        private System.Windows.Forms.Button addTabBtn;
        private System.Windows.Forms.TabControl settingsProfileTabControl;
    }
}
