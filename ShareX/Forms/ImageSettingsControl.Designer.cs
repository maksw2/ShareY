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
        private ListBox lstRules;
        private FlowLayoutPanel ruleActions;
        private Button btnAdd;
        private Button btnRemove;
        private Button btnUp;
        private Button btnDown;
        private TableLayoutPanel conditionLayout;
        private Label lblConditions;
        private TableLayoutPanel conditionRows;
        private ImageFallbackConditionEditor firstConditionEditor;
        private Button btnAddCondition;
        private ImageEncodingSettingsControl fallbackEncoder;
        private GroupBox grpFallback;
        private Label lblFileExists;
        private ComboBox cbFileExists;

        private void InitializeComponent()
        {
            ComponentResourceManager resources = new ComponentResourceManager(typeof(ImageSettingsControl));
            settingsLayout = new TableLayoutPanel();
            primaryEncoder = new ImageEncodingSettingsControl();
            grpPrimary = new GroupBox();
            lstRules = new ListBox();
            ruleActions = new FlowLayoutPanel();
            btnAdd = new Button();
            btnRemove = new Button();
            btnUp = new Button();
            btnDown = new Button();
            conditionLayout = new TableLayoutPanel();
            lblConditions = new Label();
            conditionRows = new TableLayoutPanel();
            firstConditionEditor = new ImageFallbackConditionEditor();
            btnAddCondition = new Button();
            fallbackEncoder = new ImageEncodingSettingsControl();
            grpFallback = new GroupBox();
            lblFileExists = new Label();
            cbFileExists = new ComboBox();
            settingsLayout.SuspendLayout();
            primaryEncoder.SuspendLayout();
            grpPrimary.SuspendLayout();
            ruleActions.SuspendLayout();
            conditionLayout.SuspendLayout();
            conditionRows.SuspendLayout();
            fallbackEncoder.SuspendLayout();
            grpFallback.SuspendLayout();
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
            lstRules.Name = "lstRules";
            lstRules.Dock = DockStyle.Top;
            lstRules.TabIndex = 0;
            lstRules.IntegralHeight = false;
            lstRules.Height = 61;
            lstRules.HorizontalScrollbar = true;
            ruleActions.Name = "ruleActions";
            ruleActions.AutoSize = true;
            ruleActions.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ruleActions.Dock = DockStyle.Top;
            ruleActions.Padding = new Padding(0, 3, 0, 3);
            ruleActions.TabIndex = 1;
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
            conditionLayout.ColumnCount = 1;
            conditionLayout.Dock = DockStyle.Top;
            conditionLayout.TabIndex = 2;
            conditionLayout.Margin = new Padding(0);
            conditionLayout.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            conditionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            conditionLayout.RowCount = 3;
            conditionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionLayout.Controls.Add(lblConditions, 0, 0);
            conditionLayout.Controls.Add(conditionRows, 0, 1);
            conditionLayout.Controls.Add(btnAddCondition, 0, 2);

            lblConditions.Name = "lblConditions";
            resources.ApplyResources(lblConditions, "lblConditions");
            lblConditions.AutoSize = true;
            lblConditions.Anchor = AnchorStyles.Left;

            conditionRows.Name = "conditionRows";
            conditionRows.AutoSize = true;
            conditionRows.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            conditionRows.ColumnCount = 1;
            conditionRows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            conditionRows.Dock = DockStyle.Fill;
            conditionRows.Margin = new Padding(0);
            conditionRows.GrowStyle = TableLayoutPanelGrowStyle.AddRows;
            conditionRows.RowCount = 1;
            conditionRows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            conditionRows.Controls.Add(firstConditionEditor, 0, 0);

            firstConditionEditor.Dock = DockStyle.Fill;
            firstConditionEditor.Name = "firstConditionEditor";

            btnAddCondition.Name = "btnAddCondition";
            resources.ApplyResources(btnAddCondition, "btnAddCondition");
            btnAddCondition.AutoSize = true;
            btnAddCondition.Anchor = AnchorStyles.Left;
            btnAddCondition.UseVisualStyleBackColor = true;
            btnAddCondition.Click += btnAddCondition_Click;

            fallbackEncoder.Name = "fallbackEncoder";
            fallbackEncoder.Dock = DockStyle.Top;
            fallbackEncoder.TabIndex = 3;
            grpFallback.Name = "grpFallback";
            resources.ApplyResources(grpFallback, "grpFallback");
            grpFallback.AutoSize = true;
            grpFallback.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grpFallback.Dock = DockStyle.Top;
            grpFallback.Padding = new Padding(11, 11, 11, 8);
            grpFallback.Margin = new Padding(3, 5, 3, 5);
            grpFallback.Controls.Add(fallbackEncoder);
            grpFallback.Controls.Add(conditionLayout);
            grpFallback.Controls.Add(ruleActions);
            grpFallback.Controls.Add(lstRules);
            lblFileExists.Name = "lblFileExists";
            resources.ApplyResources(lblFileExists, "lblFileExists");
            lblFileExists.AutoSize = true;
            lblFileExists.Anchor = AnchorStyles.Left;
            lblFileExists.Margin = new Padding(3, 6, 3, 3);
            cbFileExists.Name = "cbFileExists";
            cbFileExists.DropDownStyle = ComboBoxStyle.DropDownList;
            cbFileExists.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            settingsLayout.RowCount = 4;
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(grpPrimary, 0, 0);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(grpFallback, 0, 1);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(lblFileExists, 0, 2);
            settingsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            settingsLayout.Controls.Add(cbFileExists, 0, 3);

            AutoScaleMode = AutoScaleMode.Inherit;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Controls.Add(settingsLayout);
            Name = "ImageSettingsControl";
            Size = new Size(550, 718);
            settingsLayout.ResumeLayout(false);
            settingsLayout.PerformLayout();
            primaryEncoder.ResumeLayout(false);
            primaryEncoder.PerformLayout();
            grpPrimary.ResumeLayout(false);
            grpPrimary.PerformLayout();
            ruleActions.ResumeLayout(false);
            ruleActions.PerformLayout();
            conditionRows.ResumeLayout(false);
            conditionRows.PerformLayout();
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
