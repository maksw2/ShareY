#region License Information (GPL v3)

/*
    ShareX - A program that allows you to take screenshots and share any file type
    Copyright (c) 2007-2026 ShareX Team

    This program is free software; you can redistribute it and/or
    modify it under the terms of the GNU General Public License
    as published by the Free Software Foundation; either version 2
    of the License, or (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with this program; if not, write to the Free Software
    Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.

    Optionally you can also view the license at <http://www.gnu.org/licenses/>.
*/

#endregion License Information (GPL v3)

using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ShareX
{
    partial class ImageSettingsControl
    {
        private TableLayoutPanel settingsLayout;
        private ImageEncodingSettingsControl primaryEncoder;
        private GroupBox grpPrimary;
        private TableLayoutPanel fallbackLayout;
        private ListBox lstRules;
        private FlowLayoutPanel ruleActions;
        private Button btnAdd;
        private Button btnRemove;
        private Button btnUp;
        private Button btnDown;
        private TableLayoutPanel conditionLayout;
        private Label lblCondition;
        private ComboBox cbCondition;
        private Label lblThreshold;
        private NumericUpDown nudThreshold;
        private ImageEncodingSettingsControl fallbackEncoder;
        private GroupBox grpFallback;
        private Label lblRuleOrder;
        private Label lblFileExists;
        private ComboBox cbFileExists;

        private void InitializeComponent()
        {
            ComponentResourceManager resources = new ComponentResourceManager(typeof(ImageSettingsControl));
            settingsLayout = new TableLayoutPanel();
            primaryEncoder = new ImageEncodingSettingsControl();
            grpPrimary = new GroupBox();
            fallbackLayout = new TableLayoutPanel();
            lstRules = new ListBox();
            ruleActions = new FlowLayoutPanel();
            btnAdd = new Button();
            btnRemove = new Button();
            btnUp = new Button();
            btnDown = new Button();
            conditionLayout = new TableLayoutPanel();
            lblCondition = new Label();
            cbCondition = new ComboBox();
            lblThreshold = new Label();
            nudThreshold = new NumericUpDown();
            fallbackEncoder = new ImageEncodingSettingsControl();
            grpFallback = new GroupBox();
            lblRuleOrder = new Label();
            lblFileExists = new Label();
            cbFileExists = new ComboBox();
            settingsLayout.SuspendLayout();
            primaryEncoder.SuspendLayout();
            grpPrimary.SuspendLayout();
            fallbackLayout.SuspendLayout();
            ruleActions.SuspendLayout();
            conditionLayout.SuspendLayout();
            fallbackEncoder.SuspendLayout();
            grpFallback.SuspendLayout();
            ((ISupportInitialize)nudThreshold).BeginInit();
            SuspendLayout();

            settingsLayout.Name = "settingsLayout";
            settingsLayout.AutoSize = true;
            settingsLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            settingsLayout.ColumnCount = 1;
            settingsLayout.Dock = DockStyle.Top;
            settingsLayout.Margin = new Padding(0);
            settingsLayout.Padding = new Padding(7);
            settingsLayout.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            settingsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            primaryEncoder.Name = "primaryEncoder";
            primaryEncoder.Dock = DockStyle.Top;
            grpPrimary.Name = "grpPrimary";
            resources.ApplyResources(grpPrimary, "grpPrimary");
            grpPrimary.AutoSize = true;
            grpPrimary.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grpPrimary.Dock = DockStyle.Fill;
            grpPrimary.Padding = new Padding(8);
            grpPrimary.Margin = new Padding(3, 5, 3, 5);
            grpPrimary.Controls.Add(primaryEncoder);
            fallbackLayout.Name = "fallbackLayout";
            fallbackLayout.AutoSize = true;
            fallbackLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            fallbackLayout.ColumnCount = 1;
            fallbackLayout.Dock = DockStyle.Fill;
            fallbackLayout.Margin = new Padding(0);
            fallbackLayout.Padding = new Padding(0);
            fallbackLayout.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            fallbackLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            lstRules.Name = "lstRules";
            lstRules.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lstRules.IntegralHeight = false;
            lstRules.Height = 61;
            lstRules.HorizontalScrollbar = true;
            ruleActions.Name = "ruleActions";
            ruleActions.AutoSize = true;
            ruleActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ruleActions.Dock = DockStyle.Fill;
            ruleActions.Margin = new Padding(0);
            btnAdd.Name = "btnAdd";
            resources.ApplyResources(btnAdd, "btnAdd");
            btnAdd.AutoSize = true;
            btnAdd.Anchor = AnchorStyles.Left;
            btnAdd.UseVisualStyleBackColor = true;
            ruleActions.Controls.Add(btnAdd);
            btnRemove.Name = "btnRemove";
            resources.ApplyResources(btnRemove, "btnRemove");
            btnRemove.AutoSize = true;
            btnRemove.Anchor = AnchorStyles.Left;
            btnRemove.UseVisualStyleBackColor = true;
            ruleActions.Controls.Add(btnRemove);
            btnUp.Name = "btnUp";
            resources.ApplyResources(btnUp, "btnUp");
            btnUp.AutoSize = true;
            btnUp.Anchor = AnchorStyles.Left;
            btnUp.UseVisualStyleBackColor = true;
            ruleActions.Controls.Add(btnUp);
            btnDown.Name = "btnDown";
            resources.ApplyResources(btnDown, "btnDown");
            btnDown.AutoSize = true;
            btnDown.Anchor = AnchorStyles.Left;
            btnDown.UseVisualStyleBackColor = true;
            ruleActions.Controls.Add(btnDown);
            conditionLayout.Name = "conditionLayout";
            conditionLayout.AutoSize = true;
            conditionLayout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            conditionLayout.ColumnCount = 2;
            conditionLayout.Dock = DockStyle.Fill;
            conditionLayout.Margin = new Padding(0);
            conditionLayout.Padding = new Padding(0);
            conditionLayout.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            conditionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            conditionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            lblCondition.Name = "lblCondition";
            resources.ApplyResources(lblCondition, "lblCondition");
            lblCondition.AutoSize = true;
            lblCondition.Anchor = AnchorStyles.Left;
            cbCondition.Name = "cbCondition";
            cbCondition.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCondition.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            lblThreshold.Name = "lblThreshold";
            resources.ApplyResources(lblThreshold, "lblThreshold");
            lblThreshold.AutoSize = true;
            lblThreshold.Anchor = AnchorStyles.Left;
            nudThreshold.Name = "nudThreshold";
            nudThreshold.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            nudThreshold.Minimum = 1M;
            nudThreshold.Maximum = 2147483647M;
            nudThreshold.Value = 2048M;
            conditionLayout.RowCount = 2;
            conditionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionLayout.Controls.Add(lblCondition, 0, 0);
            conditionLayout.Controls.Add(cbCondition, 1, 0);
            conditionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionLayout.Controls.Add(lblThreshold, 0, 1);
            conditionLayout.Controls.Add(nudThreshold, 1, 1);
            fallbackEncoder.Name = "fallbackEncoder";
            fallbackEncoder.Dock = DockStyle.Fill;
            fallbackLayout.RowCount = 4;
            fallbackLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fallbackLayout.Controls.Add(lstRules, 0, 0);
            fallbackLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fallbackLayout.Controls.Add(ruleActions, 0, 1);
            fallbackLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fallbackLayout.Controls.Add(conditionLayout, 0, 2);
            fallbackLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fallbackLayout.Controls.Add(fallbackEncoder, 0, 3);
            grpFallback.Name = "grpFallback";
            resources.ApplyResources(grpFallback, "grpFallback");
            grpFallback.AutoSize = true;
            grpFallback.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grpFallback.Dock = DockStyle.Fill;
            grpFallback.Padding = new Padding(8);
            grpFallback.Margin = new Padding(3, 5, 3, 5);
            grpFallback.Controls.Add(fallbackLayout);
            lblRuleOrder.Name = "lblRuleOrder";
            resources.ApplyResources(lblRuleOrder, "lblRuleOrder");
            lblRuleOrder.AutoSize = true;
            lblRuleOrder.Anchor = AnchorStyles.Left;
            lblRuleOrder.Margin = new Padding(4, 2, 4, 10);
            lblFileExists.Name = "lblFileExists";
            resources.ApplyResources(lblFileExists, "lblFileExists");
            lblFileExists.AutoSize = true;
            lblFileExists.Anchor = AnchorStyles.Left;
            cbFileExists.Name = "cbFileExists";
            cbFileExists.DropDownStyle = ComboBoxStyle.DropDownList;
            cbFileExists.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            settingsLayout.RowCount = 5;
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(grpPrimary, 0, 0);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(grpFallback, 0, 1);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(lblRuleOrder, 0, 2);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(lblFileExists, 0, 3);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(cbFileExists, 0, 4);

            AutoScaleMode = AutoScaleMode.Inherit;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Controls.Add(settingsLayout);
            Name = "ImageSettingsControl";
            Size = new Size(550, 718);
            ((ISupportInitialize)nudThreshold).EndInit();
            settingsLayout.ResumeLayout(false);
            settingsLayout.PerformLayout();
            primaryEncoder.ResumeLayout(false);
            primaryEncoder.PerformLayout();
            grpPrimary.ResumeLayout(false);
            grpPrimary.PerformLayout();
            fallbackLayout.ResumeLayout(false);
            fallbackLayout.PerformLayout();
            ruleActions.ResumeLayout(false);
            ruleActions.PerformLayout();
            conditionLayout.ResumeLayout(false);
            conditionLayout.PerformLayout();
            fallbackEncoder.ResumeLayout(false);
            fallbackEncoder.PerformLayout();
            grpFallback.ResumeLayout(false);
            grpFallback.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
