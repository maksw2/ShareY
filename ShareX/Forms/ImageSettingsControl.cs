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
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ShareX
{
    public partial class ImageSettingsControl : UserControl
    {
        private static readonly ComponentResourceManager TextResources = new(typeof(ImageSettingsControl));
        private static readonly ImageFallbackCondition[] Conditions = Enum.GetValues<ImageFallbackCondition>();

        private TaskSettingsImage settings;
        private List<ImageFallbackRule> rules;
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

            foreach (ImageFallbackCondition condition in Conditions)
            {
                cbCondition.Items.Add(GetText(condition.ToString()));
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

            cbCondition.SelectedIndexChanged += (_, _) =>
            {
                if (cbCondition.SelectedIndex >= 0)
                {
                    ChangeSelectedRule(rule => rule.Condition = Conditions[cbCondition.SelectedIndex]);
                    UpdateThreshold();
                }
            };

            nudThreshold.ValueChanged += (_, _) => ChangeSelectedRule(rule => rule.Threshold = (int)nudThreshold.Value);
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
            settingsLayout.SizeChanged += (_, _) =>
            {
                int width = settingsLayout.ClientSize.Width - settingsLayout.Padding.Horizontal - lblRuleOrder.Margin.Horizontal;
                lblRuleOrder.MaximumSize = new Size(Math.Max(100, width), 0);
            };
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
            fallbackLayout.SuspendLayout();
            ImageFallbackRule rule = SelectedRule;
            int index = lstRules.SelectedIndex;
            conditionLayout.Visible = fallbackEncoder.Visible = btnRemove.Enabled = rule != null;
            btnUp.Enabled = index > 0;
            btnDown.Enabled = index >= 0 && index < rules.Count - 1;
            if (rule != null)
            {
                cbCondition.SelectedIndex = Math.Max(0, Array.IndexOf(Conditions, rule.Condition));
                nudThreshold.SetValue(rule.Threshold);
                fallbackEncoder.Bind(rule.Settings, rule.LinkEncoderOptions);
                UpdateThreshold();
            }

            fallbackLayout.ResumeLayout(true);
            updating = false;
        }

        private void UpdateThreshold()
        {
            ImageFallbackCondition? condition = SelectedRule?.Condition;
            bool size = condition == ImageFallbackCondition.EncodedSizeAbove;
            lblThreshold.Visible = nudThreshold.Visible = size || condition is ImageFallbackCondition.WidthAbove or ImageFallbackCondition.HeightAbove;
            lblThreshold.Text = GetText(size ? "SizeThreshold" : "DimensionThreshold");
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
            string condition = GetText(rule.Condition.ToString()) ?? rule.Condition.ToString();
            string format = rule.Settings.ImageFormat.ToString();
            return rule.Condition switch
            {
                ImageFallbackCondition.EncodedSizeAbove => DescribeRule("SizeRule", condition, rule.Threshold, format),
                ImageFallbackCondition.WidthAbove or ImageFallbackCondition.HeightAbove => DescribeRule("DimensionRule", condition, rule.Threshold, format),
                _ => DescribeRule("TransparencyRule", condition, format)
            };
        }

        private static string DescribeRule(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, GetText(key), args);

        private static string GetText(string key) => TextResources.GetString(key, CultureInfo.CurrentUICulture);
    }
}
