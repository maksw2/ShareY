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

using ShareX.HelpersLib;
using System;
using System.Windows.Forms;

namespace ShareX
{
    public partial class ImageFallbackConditionEditor : UserControl
    {
        private static readonly ImageFallbackCondition[] ConditionTypes = Enum.GetValues<ImageFallbackCondition>();
        private ImageFallbackPredicate condition;
        private Action changed;
        private Action removeCondition;
        private bool updating;

        public ImageFallbackConditionEditor()
        {
            InitializeComponent();

            cbCondition.AccessibleName = ImageSettingsControl.GetText("Condition");
            btnRemove.Text = ImageSettingsControl.GetText("RemoveCondition");

            foreach (ImageFallbackCondition type in ConditionTypes)
            {
                cbCondition.Items.Add(ImageSettingsControl.GetText(type.ToString()));
            }
        }

        internal void Bind(ImageFallbackPredicate newCondition, bool canRemove, Action onChanged, Action onRemove)
        {
            updating = true;
            condition = newCondition;
            changed = onChanged;
            removeCondition = onRemove;
            cbCondition.SelectedIndex = Math.Max(0, Array.IndexOf(ConditionTypes, condition.Condition));
            nudThreshold.SetValue(condition.Threshold);
            btnRemove.Enabled = canRemove;
            UpdateThreshold();
            updating = false;
        }

        private void UpdateThreshold()
        {
            bool size = condition.Condition == ImageFallbackCondition.EncodedSizeAbove;
            nudThreshold.Visible = lblUnit.Visible = size ||
                condition.Condition is ImageFallbackCondition.WidthAbove or ImageFallbackCondition.HeightAbove;
            lblUnit.Text = ImageSettingsControl.GetText(size ? "SizeUnit" : "DimensionUnit");
            nudThreshold.AccessibleName = ImageSettingsControl.GetText(size ? "SizeThreshold" : "DimensionThreshold");
        }

        private void cbCondition_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updating || cbCondition.SelectedIndex < 0 || condition == null) return;

            condition.Condition = ConditionTypes[cbCondition.SelectedIndex];
            UpdateThreshold();
            changed?.Invoke();
        }

        private void nudThreshold_ValueChanged(object sender, EventArgs e)
        {
            if (updating || condition == null) return;

            condition.Threshold = (int)nudThreshold.Value;
            changed?.Invoke();
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            removeCondition?.Invoke();
        }
    }
}
