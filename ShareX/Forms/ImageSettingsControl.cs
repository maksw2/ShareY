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
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ShareX
{
    public partial class ImageSettingsControl : UserControl
    {
        private static readonly ComponentResourceManager TextResources = new(typeof(ImageSettingsControl));

        private TaskSettingsImage settings;
        private List<ImageFallbackRule> rules;
        private List<ImageFallbackPredicate> conditions;
        private bool updating;

        private ImageFallbackRule SelectedRule => lstRules.SelectedIndex >= 0 ? rules[lstRules.SelectedIndex] : null;

        public ImageSettingsControl()
        {
            InitializeComponent();

            ComponentResourceManager taskResources = new(typeof(TaskSettingsForm));
            string fileExists = taskResources.GetString("lblImageFileExist.Text", CultureInfo.CurrentUICulture);
            if (!string.IsNullOrEmpty(fileExists))
            {
                lblFileExists.Text = fileExists.TrimEnd(' ', ':', '：');
            }

            cbFileExists.Items.AddRange(Helpers.GetLocalizedEnumDescriptions<FileExistAction>());
            cbFileExists.SelectedIndexChanged += (_, _) =>
            {
                if (!updating && settings != null && cbFileExists.SelectedIndex >= 0)
                {
                    settings.FileExistAction = (FileExistAction)cbFileExists.SelectedIndex;
                }
            };

            primaryEncoder.FormatChanged += (_, _) =>
            {
                if (settings.ImageFallbackRules == null) LoadRules(lstRules.SelectedIndex);
            };
            primaryEncoder.EncoderOptionsChanged += (_, _) =>
            {
                if (settings.ImageFallbackRules == null)
                {
                    LoadRules(lstRules.SelectedIndex);
                }
                else
                {
                    settings.SynchronizeLinkedFallbacks();
                    if (SelectedRule?.LinkEncoderOptions == true)
                    {
                        fallbackEncoder.Bind(SelectedRule.Settings, true);
                    }
                }
            };

            fallbackEncoder.FormatChanged += (_, _) => ChangeSelectedRule();
            fallbackEncoder.EncoderOptionsChanged += (_, _) => ChangeSelectedRule(rule =>
            {
                if (rule.LinkEncoderOptions)
                {
                    settings.CopyEncoderOptionsFrom(rule.Settings);
                    settings.SynchronizeLinkedFallbacks();
                    primaryEncoder.Bind(settings);
                }
            });

            fallbackEncoder.LinkChanged += (_, _) => ChangeSelectedRule(rule =>
            {
                rule.LinkEncoderOptions = fallbackEncoder.Linked;
                if (rule.LinkEncoderOptions)
                {
                    rule.Settings.CopyEncoderOptionsFrom(settings);
                    fallbackEncoder.Bind(rule.Settings, true);
                }
            });

            lstRules.SelectedIndexChanged += (_, _) =>
            {
                if (!updating) ShowSelectedRule();
            };

            btnAdd.Click += (_, _) =>
            {
                rules.Add(new ImageFallbackRule());
                SaveRulesAndSelect(rules.Count - 1);
            };
            btnRemove.Click += (_, _) =>
            {
                int index = lstRules.SelectedIndex;
                if (index < 0) return;
                rules.RemoveAt(index);
                SaveRulesAndSelect(Math.Min(index, rules.Count - 1));
            };
            btnUp.Click += (_, _) => MoveRule(-1);
            btnDown.Click += (_, _) => MoveRule(1);
        }

        internal void Bind(TaskSettingsImage imageSettings)
        {
            updating = true;
            settings = imageSettings;
            settings.SynchronizeLinkedFallbacks();
            primaryEncoder.Bind(settings);
            cbFileExists.SelectedIndex = Enum.IsDefined(settings.FileExistAction) ? (int)settings.FileExistAction : 0;
            updating = false;
            LoadRules(0);
        }

        private void LoadRules(int selection)
        {
            rules = settings.GetFallbackRules().Where(rule => rule?.Settings != null).ToList();
            FillRuleList(selection);
        }

        private void FillRuleList(int selection)
        {
            updating = true;
            lstRules.BeginUpdate();
            lstRules.Items.Clear();
            foreach (ImageFallbackRule rule in rules)
            {
                lstRules.Items.Add(Describe(rule));
            }
            if (rules.Count > 0) lstRules.SelectedIndex = Math.Clamp(selection, 0, rules.Count - 1);
            lstRules.EndUpdate();
            updating = false;
            ShowSelectedRule();
        }

        private void ShowSelectedRule()
        {
            updating = true;
            grpFallback.SuspendLayout();
            ImageFallbackRule rule = SelectedRule;
            int index = lstRules.SelectedIndex;
            bool hasRule = rule != null;
            conditionLayout.Visible = fallbackEncoder.Visible = btnRemove.Enabled = hasRule;
            btnUp.Enabled = index > 0;
            btnDown.Enabled = index >= 0 && index < rules.Count - 1;
            if (rule != null)
            {
                conditions = rule.GetConditions().Where(condition => condition != null).ToList();
                if (conditions.Count == 0) conditions.Add(new ImageFallbackPredicate());
                ShowConditionRows();
                fallbackEncoder.Bind(rule.Settings, rule.LinkEncoderOptions);
            }

            grpFallback.ResumeLayout(true);
            updating = false;
        }

        private void ShowConditionRows()
        {
            conditionRows.SuspendLayout();
            try
            {
                foreach (Control child in conditionRows.Controls.Cast<Control>().Where(child => child != firstConditionEditor).ToArray())
                {
                    child.Dispose();
                }

                conditionRows.RowCount = conditions.Count;
                for (int i = 0; i < conditions.Count; i++)
                {
                    ImageFallbackPredicate condition = conditions[i];
                    ImageFallbackConditionEditor editor = i == 0 ? firstConditionEditor : new ImageFallbackConditionEditor();
                    editor.Bind(condition, conditions.Count > 1, SaveConditions, () => RemoveCondition(condition));

                    if (i > 0)
                    {
                        editor.Dock = DockStyle.Fill;
                        conditionRows.Controls.Add(editor, 0, i);
                        ShareXResources.ApplyCustomThemeToControl(editor);
                    }
                }
            }
            finally
            {
                conditionRows.ResumeLayout(true);
            }
        }

        private void btnAddCondition_Click(object sender, EventArgs e)
        {
            conditions.Add(new ImageFallbackPredicate());
            SaveConditions();
            ShowConditionRows();
        }

        private void RemoveCondition(ImageFallbackPredicate condition)
        {
            if (conditions.Count <= 1) return;

            conditions.Remove(condition);
            SaveConditions();
            ShowConditionRows();
        }

        private void SaveConditions()
        {
            ChangeSelectedRule(rule =>
            {
                rule.Conditions = new List<ImageFallbackPredicate>(conditions);
                rule.Condition = conditions[0].Condition;
                rule.Threshold = conditions[0].Threshold;
            });
        }

        private void ChangeSelectedRule(Action<ImageFallbackRule> change = null)
        {
            if (updating || SelectedRule is not ImageFallbackRule rule) return;
            change?.Invoke(rule);
            settings.ImageFallbackRules = rules;
            updating = true;
            int index = lstRules.SelectedIndex;
            lstRules.Items[index] = Describe(rule);
            lstRules.SelectedIndex = index;
            updating = false;
        }

        private void MoveRule(int offset)
        {
            int index = lstRules.SelectedIndex;
            int target = index + offset;
            if (index < 0 || target < 0 || target >= rules.Count) return;
            (rules[index], rules[target]) = (rules[target], rules[index]);
            SaveRulesAndSelect(target);
        }

        private void SaveRulesAndSelect(int selection)
        {
            settings.ImageFallbackRules = rules;
            FillRuleList(selection);
        }

        private static string Describe(ImageFallbackRule rule)
        {
            string tests = string.Join(GetText("ConditionJoin"), rule.GetConditions()
                .Where(predicate => predicate != null).Select(DescribeCondition));
            return string.Format(CultureInfo.CurrentCulture, GetText("FallbackSummary"), tests, rule.Settings.ImageFormat);
        }

        private static string DescribeCondition(ImageFallbackPredicate predicate)
        {
            string condition = GetText(predicate.Condition.ToString()) ?? predicate.Condition.ToString();
            string unit = predicate.Condition switch
            {
                ImageFallbackCondition.EncodedSizeAbove => GetText("SizeUnit"),
                ImageFallbackCondition.WidthAbove or ImageFallbackCondition.HeightAbove => GetText("DimensionUnit"),
                _ => null
            };

            return unit == null ? condition : string.Format(CultureInfo.CurrentCulture,
                GetText("ThresholdSummary"), condition, predicate.Threshold, unit);
        }

        internal static string GetText(string key) => TextResources.GetString(key, CultureInfo.CurrentUICulture);
    }
}
