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
    partial class ImageFallbackConditionEditor
    {
        private TableLayoutPanel layout;
        private ComboBox cbCondition;
        private NumericUpDown nudThreshold;
        private Label lblUnit;
        private Button btnRemove;

        private void InitializeComponent()
        {
            layout = new TableLayoutPanel();
            cbCondition = new ComboBox();
            nudThreshold = new NumericUpDown();
            lblUnit = new Label();
            btnRemove = new Button();
            layout.SuspendLayout();
            ((ISupportInitialize)nudThreshold).BeginInit();
            SuspendLayout();

            layout.Name = "layout";
            layout.AutoSize = true;
            layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            layout.ColumnCount = 4;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.Dock = DockStyle.Top;
            layout.Margin = new Padding(0);
            layout.RowCount = 1;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(cbCondition, 0, 0);
            layout.Controls.Add(nudThreshold, 1, 0);
            layout.Controls.Add(lblUnit, 2, 0);
            layout.Controls.Add(btnRemove, 3, 0);

            cbCondition.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            cbCondition.DropDownStyle = ComboBoxStyle.DropDownList;
            cbCondition.Name = "cbCondition";
            cbCondition.TabIndex = 0;
            cbCondition.SelectedIndexChanged += cbCondition_SelectedIndexChanged;

            nudThreshold.Anchor = AnchorStyles.Left;
            nudThreshold.Minimum = 1M;
            nudThreshold.Maximum = 2147483647M;
            nudThreshold.Value = 2048M;
            nudThreshold.Name = "nudThreshold";
            nudThreshold.TabIndex = 1;
            nudThreshold.Width = 98;
            nudThreshold.ValueChanged += nudThreshold_ValueChanged;

            lblUnit.Anchor = AnchorStyles.Left;
            lblUnit.AutoSize = true;
            lblUnit.Name = "lblUnit";
            lblUnit.Text = "KB";

            btnRemove.Anchor = AnchorStyles.Left;
            btnRemove.AutoSize = true;
            btnRemove.Name = "btnRemove";
            btnRemove.TabIndex = 2;
            btnRemove.Text = "Remove condition";
            btnRemove.UseVisualStyleBackColor = true;
            btnRemove.Click += btnRemove_Click;

            AutoScaleMode = AutoScaleMode.Inherit;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Controls.Add(layout);
            Margin = new Padding(0);
            Name = "ImageFallbackConditionEditor";
            Size = new Size(495, 31);
            ((ISupportInitialize)nudThreshold).EndInit();
            layout.ResumeLayout(false);
            layout.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
