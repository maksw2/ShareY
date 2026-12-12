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
using SkiaSharp;
using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Forms;

namespace ShareX
{
    public partial class ImageEncodingSettingsControl : UserControl
    {
        private static readonly ComponentResourceManager TextResources = new(typeof(ImageEncodingSettingsControl));
        private static readonly ComponentResourceManager TaskResources = new(typeof(TaskSettingsForm));
        private static readonly EImageFormat[] Formats = Enum.GetValues<EImageFormat>();
        private static readonly PNGBitDepth[] PNGModes = Enum.GetValues<PNGBitDepth>();
        private static readonly BMPBitDepth[] BMPDepths = Enum.GetValues<BMPBitDepth>();

        private static readonly SKPngEncoderFilterFlags[] PNGFilters =
        {
            SKPngEncoderFilterFlags.AllFilters, SKPngEncoderFilterFlags.None, SKPngEncoderFilterFlags.Sub,
            SKPngEncoderFilterFlags.Up, SKPngEncoderFilterFlags.Avg, SKPngEncoderFilterFlags.Paeth
        };

        private static readonly SKJpegEncoderDownsample[] JPEGSubsamplings =
        {
            SKJpegEncoderDownsample.Downsample420, SKJpegEncoderDownsample.Downsample422, SKJpegEncoderDownsample.Downsample444
        };

        private static readonly GIFQuality[] GIFOptions =
        {
            GIFQuality.Adaptive, GIFQuality.Bit8, GIFQuality.Bit4, GIFQuality.Grayscale
        };

        private ImageEncodingSettings settings;
        private bool updating;
        private EImageFormat? defaultFormat;

        internal event EventHandler FormatChanged;
        internal event EventHandler EncoderOptionsChanged;
        internal event EventHandler LinkChanged;

        internal bool Linked => cbLink.Checked;

        public ImageEncodingSettingsControl()
        {
            InitializeComponent();

            UseExistingLabel(lblFormat, "lblImageFormat.Text");
            UseExistingLabel(lblPNGCompression, "ImageEncoder.PNGCompression");
            UseExistingLabel(lblPNGFilter, "ImageEncoder.PNGFilter");
            UseExistingLabel(lblJPEGSubsampling, "ImageEncoder.JPEGSubsampling");
            UseExistingLabel(lblGIFColor, "lblImageGIFQuality.Text");
            UseExistingLabel(lblBMPDepth, "ImageEncoder.BMPBitDepth");
            UseExistingLabel(lblWebPQuality, "ImageEncoder.WebPQuality");
            UseExistingLabel(lblWebPEffort, "ImageEncoder.WebPEffort");

            cbPNGMode.Items.AddRange(new[] { DefaultText(GetText("PNGModePreserve")), GetText("PNGModeAutomatic"),
                PNGBitDepth.Bit32.GetLocalizedDescription(), PNGBitDepth.Bit24.GetLocalizedDescription(), GetText("PNGModeGrayscale") });
            cbPNGFilter.Items.AddRange(new[] { DefaultText(EncoderText("FilterAutomatic")), EncoderText("FilterNone"),
                EncoderText("FilterSub"), EncoderText("FilterUp"), EncoderText("FilterAverage"), EncoderText("FilterPaeth") });
            cbJPEGSubsampling.Items.AddRange(new[] { DefaultText(EncoderText("JPEG420")), EncoderText("JPEG422"), EncoderText("JPEG444") });
            cbGIFColor.Items.AddRange(new[] { DefaultText(EncoderText("GIFAdaptive")), EncoderText("GIFOctree256"),
                EncoderText("GIFOctree16"), EncoderText("GIFGrayscale") });
            foreach (BMPBitDepth depth in BMPDepths)
            {
                string text = depth.GetLocalizedDescription();
                cbBMPDepth.Items.Add(depth == BMPBitDepth.Bit24 ? DefaultText(text) : text);
            }

            cbFormat.SelectedIndexChanged += (_, _) =>
            {
                if (updating || settings == null || cbFormat.SelectedIndex < 0) return;
                settings.ImageFormat = Formats[cbFormat.SelectedIndex];
                UpdateVisibility();
                FormatChanged?.Invoke(this, EventArgs.Empty);
            };

            cbLink.CheckedChanged += (_, _) =>
            {
                if (updating || settings == null) return;
                SetLinkDescription();
                LinkChanged?.Invoke(this, EventArgs.Empty);
            };

            cbPNGMode.SelectedIndexChanged += (_, _) => UpdateOption(() => settings.ImagePNGBitDepth = PNGModes[cbPNGMode.SelectedIndex]);
            cbPNGFilter.SelectedIndexChanged += (_, _) => UpdateOption(() => settings.ImagePNGFilter = PNGFilters[cbPNGFilter.SelectedIndex]);
            cbJPEGSubsampling.SelectedIndexChanged += (_, _) => UpdateOption(() => settings.ImageJPEGSubsampling = JPEGSubsamplings[cbJPEGSubsampling.SelectedIndex]);
            cbGIFColor.SelectedIndexChanged += (_, _) => UpdateOption(() => settings.ImageGIFQuality = GIFOptions[cbGIFColor.SelectedIndex]);
            cbBMPDepth.SelectedIndexChanged += (_, _) => UpdateOption(() => settings.ImageBMPBitDepth = BMPDepths[cbBMPDepth.SelectedIndex]);
            cbJPEGFit.CheckedChanged += (_, _) => UpdateOption(() => settings.ImageJPEGFitToSize = cbJPEGFit.Checked, true);
            nudJPEGTarget.ValueChanged += (_, _) => UpdateOption(() => settings.ImageJPEGTargetSize = (int)nudJPEGTarget.Value);
            cbLossless.CheckedChanged += (_, _) => UpdateOption(() => settings.ImageWebPLossless = cbLossless.Checked, true);
            ConnectSlider(tbPNGCompression, nudPNGCompression, value => settings.ImagePNGCompressionLevel = value);
            ConnectSlider(tbJPEGQuality, nudJPEGQuality, value => settings.ImageJPEGQuality = value);
            ConnectSlider(tbWebPQuality, nudWebPQuality, value => settings.ImageWebPQuality = value);
            ConnectSlider(tbWebPEffort, nudWebPEffort, value => settings.ImageWebPCompressionEffort = value);
        }

        internal void Bind(ImageEncodingSettings encodingSettings, bool? linked = null)
        {
            updating = true;
            settings = encodingSettings;
            LoadFormats(linked.HasValue ? EImageFormat.JPEG : EImageFormat.PNG);
            cbLink.Visible = linked.HasValue;
            cbLink.Checked = linked == true;
            SetLinkDescription();
            SelectedIndex(cbFormat, Formats, settings.ImageFormat);
            SelectedIndex(cbPNGMode, PNGModes, settings.ImagePNGBitDepth);
            SelectedIndex(cbPNGFilter, PNGFilters, settings.ImagePNGFilter);
            SelectedIndex(cbJPEGSubsampling, JPEGSubsamplings, settings.ImageJPEGSubsampling);
            SelectedIndex(cbGIFColor, GIFOptions, settings.ImageGIFQuality, 1);
            SelectedIndex(cbBMPDepth, BMPDepths, settings.ImageBMPBitDepth, 2);
            cbJPEGFit.Checked = settings.ImageJPEGFitToSize;
            nudJPEGTarget.SetValue(settings.ImageJPEGTargetSize);
            cbLossless.Checked = settings.ImageWebPLossless;
            nudPNGCompression.SetValue(settings.ImagePNGCompressionLevel);
            nudJPEGQuality.SetValue(settings.ImageJPEGQuality);
            nudWebPQuality.SetValue(settings.ImageWebPQuality);
            nudWebPEffort.SetValue(settings.ImageWebPCompressionEffort);
            UpdateVisibility();
            updating = false;
        }

        private void UpdateOption(Action change, bool refresh = false)
        {
            if (updating || settings == null) return;
            change();
            if (refresh) UpdateVisibility();
            EncoderOptionsChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ConnectSlider(TrackBar slider, NumericUpDown number, Action<int> save)
        {
            slider.ValueChanged += (_, _) => number.Value = slider.Value;
            number.ValueChanged += (_, _) =>
            {
                int value = (int)number.Value;
                slider.Value = value;
                UpdateOption(() => save(value));
            };
        }

        private void UpdateVisibility()
        {
            encodingLayout.SuspendLayout();
            jpegValuePanel.SuspendLayout();
            webpLayout.SuspendLayout();

            EImageFormat format = Formats[cbFormat.SelectedIndex];
            pngLayout.Visible = format == EImageFormat.PNG;
            jpegLayout.Visible = format == EImageFormat.JPEG;
            gifLayout.Visible = format == EImageFormat.GIF;
            bmpLayout.Visible = format == EImageFormat.BMP;
            webpLayout.Visible = format == EImageFormat.WEBP;

            lblJPEGValue.Text = GetText(settings.ImageJPEGFitToSize ? "JPEGTarget" : "JPEGQuality");
            JPEGQualityLayout.Visible = !settings.ImageJPEGFitToSize;
            jpegTargetLayout.Visible = settings.ImageJPEGFitToSize;
            lblWebPQuality.Visible = WebPQualityLayout.Visible = !settings.ImageWebPLossless;
            lblWebPEffort.Visible = WebPEffortLayout.Visible = settings.ImageWebPLossless;

            webpLayout.ResumeLayout(true);
            jpegValuePanel.ResumeLayout(true);
            encodingLayout.ResumeLayout(true);
        }

        private void LoadFormats(EImageFormat defaultValue)
        {
            if (defaultFormat == defaultValue) return;
            defaultFormat = defaultValue;
            cbFormat.Items.Clear();
            foreach (EImageFormat format in Formats)
            {
                string text = format.ToString();
                cbFormat.Items.Add(format == defaultValue ? DefaultText(text) : text);
            }
        }

        private void SetLinkDescription()
        {
            string text = GetText(cbLink.Checked ? "LinkEnabled" : "LinkDisabled");
            cbLink.AccessibleName = text;
            ttLink.SetToolTip(cbLink, text);
        }

        private static void SelectedIndex<T>(ComboBox box, T[] choices, T value, int fallback = 0)
        {
            int index = Array.IndexOf(choices, value);
            box.SelectedIndex = index >= 0 ? index : fallback;
        }

        private static void UseExistingLabel(Label label, string key)
        {
            string translation = TaskResources.GetString(key, CultureInfo.CurrentUICulture);
            if (!string.IsNullOrEmpty(translation))
            {
                label.Text = translation.TrimEnd(' ', ':', '：');
            }
        }

        private static string GetText(string key) => TextResources.GetString(key, CultureInfo.CurrentUICulture);

        private static string EncoderText(string key) => TaskResources.GetString("ImageEncoder." + key, CultureInfo.CurrentUICulture);

        private static string DefaultText(string text) => string.Format(CultureInfo.CurrentUICulture, GetText("DefaultChoice"), text);
    }
}
