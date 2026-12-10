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
using ShareX.MediaLib;
using ShareX.Properties;
using ShareX.ScreenCaptureLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ShareX
{
    internal sealed class ScreenRecorderSettingsControl : UserControl
    {
        private static readonly ComponentResourceManager resources = new(typeof(TaskSettingsForm));
        private static readonly ComponentResourceManager ffmpegResources = new(typeof(FFmpegOptionsForm));
        private static readonly FFmpegOptions defaultFFmpeg = new();

        private readonly TaskSettingsCapture settings;
        private readonly List<(Control Control, Func<bool> Visible)> conditionalControls = new();
        private readonly Font headingFont;
        private TableLayoutPanel layout;
        private ComboBox videoSource, audioSource;
        private TextBox commandPreview;
        private bool updatingSources, updatingPreview;
        private string probedPath;
        private int deviceRequest;

        private FFmpegOptions FFmpeg => settings.FFmpegOptions;
        private bool UseNative => settings.ScreenRecordUseNative;
        private bool UseFFmpeg => !UseNative;
        private bool HasVideo => UseFFmpeg && FFmpeg.IsVideoSourceSelected;
        private bool ShowFFmpegAudio => UseFFmpeg && (!FFmpeg.IsVideoSourceSelected || !FFmpeg.IsAnimatedImage);
        private bool HasAudio => UseFFmpeg && FFmpeg.IsAudioSourceSelected;
        private bool UseTwoPass => settings.ScreenRecordTwoPassEncoding || (FFmpeg.IsVideoSourceSelected && FFmpeg.IsAnimatedImage);

        public ScreenRecorderSettingsControl(TaskSettingsCapture settings)
        {
            this.settings = settings;
            settings.FFmpegOptions ??= new FFmpegOptions();
            AutoScroll = true;
            Dock = DockStyle.Fill;
            headingFont = new Font(Font, FontStyle.Bold);

            BuildSettings();

            VisibleChanged += async (sender, e) => await RefreshDevicesAsync();
            EnabledChanged += async (sender, e) => await RefreshDevicesAsync();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                deviceRequest++;
                headingFont.Dispose();
            }

            base.Dispose(disposing);
        }

        private static string R(string key) => resources.GetString("ScreenRecorder." + key);
        private static string T(string control) => resources.GetString(control + ".Text").TrimEnd(':', '：', ' ', '\u00a0');
        private static string F(string control) => ffmpegResources.GetString(control + ".Text").TrimEnd(':', '：', ' ', '\u00a0');

        private void BuildSettings()
        {
            deviceRequest++;
            probedPath = null;
            SuspendLayout();
            layout?.Dispose();
            conditionalControls.Clear();
            commandPreview = null;
            layout = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                ColumnCount = 2,
                Padding = new Padding(8, 6, 8, 8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
            layout.SuspendLayout();
            Controls.Add(layout);

            AddChoices(R("Backend"), new[] { (true, R("Native")), (false, "FFmpeg") }, UseNative, true, async value =>
            {
                settings.ScreenRecordUseNative = value;
                UpdateSettings();
                await RefreshDevicesAsync();
            });

            AddCaptureSettings();
            AddVideoSettings();
            AddAudioSettings();
            AddGIFSettings();
            AddTimingSettings();
            AddCommandSettings();
            SetDeviceChoices(null);

            UpdateSettings();
            layout.ResumeLayout(true);
            ResumeLayout(true);
        }

        private void AddCaptureSettings()
        {
            AddHeading(T("tpCapture"));
            videoSource = AddSource(F("lblVideoSource"), value => FFmpeg.VideoSource = value, () => UseFFmpeg);
            AddCheck(T("cbScreenRecorderShowCursor"), settings.ScreenRecordShowCursor, value => settings.ScreenRecordShowCursor = value);
            AddCheck(T("cbScreenRecordTransparentRegion"), settings.ScreenRecordTransparentRegion, value => settings.ScreenRecordTransparentRegion = value);
            AddCheck(R("CameraOverlay"), settings.ScreenRecordCamera, value => settings.ScreenRecordCamera = value, () => UseNative);

            FlowLayoutPanel actions = ButtonRow();
            actions.Controls.Add(ActionButton(R("RefreshDevices"), async () => await RefreshDevicesAsync(true)));
#if !MicrosoftStore
            actions.Controls.Add(ActionButton(F("btnInstallHelperDevices"), async () => await InstallHelperDevicesAsync()));
            Button help = ActionButton(F("btnHelperDevicesHelp"),
                () => URLHelpers.OpenURL("https://github.com/rdp/screen-capture-recorder-to-video-windows-free"));
            help.AccessibleName = F("lblHelperDevices");
            actions.Controls.Add(help);
#endif
            AddRow(null, actions, () => UseFFmpeg);
        }

        private void AddVideoSettings()
        {
            AddHeading(R("Video"), () => UseNative || HasVideo);
            AddNumber(R("FrameRate"), settings.ScreenRecordFPS, 1, HelpersOptions.DevMode ? 300 : 60,
                value => settings.ScreenRecordFPS = value, () => UseNative || HasVideo);
            AddBitrate(settings.ScreenRecordVideoBitrate, value => settings.ScreenRecordVideoBitrate = value, () => UseNative, 200000);
            AddCheck(R("HardwareEncoder"), settings.ScreenRecordRequireHardwareEncoder,
                value => settings.ScreenRecordRequireHardwareEncoder = value, () => UseNative);

            var videoEncoders = Enum.GetValues<FFmpegVideoCodec>().Select(codec =>
            {
                string description = codec.GetDescription();
                string extension = new FFmpegOptions { VideoCodec = codec }.Extension.ToUpperInvariant();
                return (codec, description.Equals(extension, StringComparison.OrdinalIgnoreCase) ? description : description + ", " + extension);
            });
            AddChoices(F("lblVideoEncoder"), videoEncoders, FFmpeg.VideoCodec, defaultFFmpeg.VideoCodec,
                value => FFmpeg.VideoCodec = value, () => HasVideo);

            bool X264() => VideoCodecIs(FFmpegVideoCodec.libx264, FFmpegVideoCodec.libx265);
            bool NVENC() => VideoCodecIs(FFmpegVideoCodec.h264_nvenc, FFmpegVideoCodec.hevc_nvenc);
            bool AMF() => VideoCodecIs(FFmpegVideoCodec.h264_amf, FFmpegVideoCodec.hevc_amf);
            bool QuickSync() => VideoCodecIs(FFmpegVideoCodec.h264_qsv, FFmpegVideoCodec.hevc_qsv);

            AddEnum(F("lblx264Preset"), FFmpeg.x264_Preset, defaultFFmpeg.x264_Preset, value => FFmpeg.x264_Preset = value, X264);
            AddChoices(R("RateControl"), new[] { (false, R("ConstantQuality")), (true, F("lblNVENCBitrate")) },
                FFmpeg.x264_Use_Bitrate, defaultFFmpeg.x264_Use_Bitrate, value => FFmpeg.x264_Use_Bitrate = value, X264);
            AddNumber(R("CRF"), FFmpeg.x264_CRF, FFmpegCLIManager.x264_min, FFmpegCLIManager.x264_max,
                value => FFmpeg.x264_CRF = value, () => X264() && !FFmpeg.x264_Use_Bitrate);
            AddBitrate(FFmpeg.x264_Bitrate, value => FFmpeg.x264_Bitrate = value, () => X264() && FFmpeg.x264_Use_Bitrate);
            AddBitrate(FFmpeg.VPx_Bitrate, value => FFmpeg.VPx_Bitrate = value, () => VideoCodecIs(FFmpegVideoCodec.libvpx, FFmpegVideoCodec.libvpx_vp9));
            AddNumber(F("lblXvidQscale"), FFmpeg.XviD_QScale, FFmpegCLIManager.xvid_min, FFmpegCLIManager.xvid_max,
                value => FFmpeg.XviD_QScale = value, () => VideoCodecIs(FFmpegVideoCodec.libxvid));
            AddEnum(F("lblNVENCPreset"), FFmpeg.NVENC_Preset, defaultFFmpeg.NVENC_Preset, value => FFmpeg.NVENC_Preset = value, NVENC);
            AddEnum(F("lblNVENCTune"), FFmpeg.NVENC_Tune, defaultFFmpeg.NVENC_Tune, value => FFmpeg.NVENC_Tune = value, NVENC);
            AddBitrate(FFmpeg.NVENC_Bitrate, value => FFmpeg.NVENC_Bitrate = value, NVENC);
            AddEnum(F("lblAMFUsage"), FFmpeg.AMF_Usage, defaultFFmpeg.AMF_Usage, value => FFmpeg.AMF_Usage = value, AMF);
            AddEnum(F("lblAMFQuality"), FFmpeg.AMF_Quality, defaultFFmpeg.AMF_Quality, value => FFmpeg.AMF_Quality = value, AMF);
            AddBitrate(FFmpeg.AMF_Bitrate, value => FFmpeg.AMF_Bitrate = value, AMF);
            AddEnum(F("lblQSVPreset"), FFmpeg.QSV_Preset, defaultFFmpeg.QSV_Preset, value => FFmpeg.QSV_Preset = value, QuickSync);
            AddBitrate(FFmpeg.QSV_Bitrate, value => FFmpeg.QSV_Bitrate = value, QuickSync);

            AddCheck(R("TwoPassEncoding"), settings.ScreenRecordTwoPassEncoding, value => settings.ScreenRecordTwoPassEncoding = value,
                () => HasVideo && !FFmpeg.IsAnimatedImage);
        }

        private void AddAudioSettings()
        {
            AddHeading(R("Audio"), () => UseNative || ShowFFmpegAudio);
            AddCheck(R("SystemAudio"), settings.ScreenRecordSystemAudio, value => settings.ScreenRecordSystemAudio = value, () => UseNative);
            AddCheck(R("Microphone"), settings.ScreenRecordMicrophone, value => settings.ScreenRecordMicrophone = value, () => UseNative);

            audioSource = AddSource(F("lblAudioSource"), value => FFmpeg.AudioSource = value, () => ShowFFmpegAudio);
            AddEnum(F("lblAudioEncoder"), FFmpeg.AudioCodec, defaultFFmpeg.AudioCodec, value => FFmpeg.AudioCodec = value, () => HasAudio);
            AddChoices(F("lblAACBitrate"), Helpers.Range(64, 320, 32).Select(value => (value, FormatBitrate(value))), FFmpeg.AAC_Bitrate,
                defaultFFmpeg.AAC_Bitrate, value => FFmpeg.AAC_Bitrate = value, () => AudioCodecIs(FFmpegAudioCodec.libvoaacenc));
            AddChoices(F("lblOpusBitrate"), Helpers.Range(32, 512, 32).Select(value => (value, FormatBitrate(value))), FFmpeg.Opus_Bitrate,
                defaultFFmpeg.Opus_Bitrate, value => FFmpeg.Opus_Bitrate = value, () => AudioCodecIs(FFmpegAudioCodec.libopus));
            AddChoices(F("lblVorbisQuality"), Helpers.Range(0, 10).Select(value => (value, value.ToString())), FFmpeg.Vorbis_QScale,
                defaultFFmpeg.Vorbis_QScale, value => FFmpeg.Vorbis_QScale = value, () => AudioCodecIs(FFmpegAudioCodec.libvorbis));
            AddChoices(F("lblMP3Quality"), Helpers.Range(9, 0).Select(value => (value, value.ToString())), FFmpeg.MP3_QScale,
                defaultFFmpeg.MP3_QScale, value => FFmpeg.MP3_QScale = value, () => AudioCodecIs(FFmpegAudioCodec.libmp3lame));
        }

        private void AddGIFSettings()
        {
            AddHeading("GIF");
            AddNumber(R("FrameRate"), settings.GIFFPS, 1, HelpersOptions.DevMode ? 60 : 30, value => settings.GIFFPS = value);
            AddChoices(F("lblGIFStatsMode"), new[]
            {
                (FFmpegPaletteGenStatsMode.full, R("PaletteFull")),
                (FFmpegPaletteGenStatsMode.diff, R("PaletteDiff")),
                (FFmpegPaletteGenStatsMode.single, R("PaletteSingle"))
            }, FFmpeg.GIFStatsMode, defaultFFmpeg.GIFStatsMode, value => FFmpeg.GIFStatsMode = value, () => UseFFmpeg);
            AddChoices(F("lblGIFDither"), Enum.GetValues<FFmpegPaletteUseDither>().Select(value =>
                (value, value == FFmpegPaletteUseDither.none ? R("None") : value.GetDescription())),
                FFmpeg.GIFDither, defaultFFmpeg.GIFDither, value => FFmpeg.GIFDither = value, () => UseFFmpeg);
            AddNumber(R("BayerScale"), FFmpeg.GIFBayerScale, 0, 5, value => FFmpeg.GIFBayerScale = value,
                () => UseFFmpeg && FFmpeg.GIFDither == FFmpegPaletteUseDither.bayer);
        }

        private void AddTimingSettings()
        {
            AddHeading(R("StartAndStop"));
            AddChoices(R("Start"), new[] { (true, R("Automatic")), (false, R("Manual")) },
                settings.ScreenRecordAutoStart, true, value => settings.ScreenRecordAutoStart = value);
            AddRow(R("StartDelay"), WithUnit(DecimalInput(settings.ScreenRecordStartDelay, 0, 60,
                value => settings.ScreenRecordStartDelay = value), T("lblScreenRecorderStartDelay")), () => settings.ScreenRecordAutoStart);
            NumericUpDown duration = DecimalInput(settings.ScreenRecordDuration, 1, 60, value => settings.ScreenRecordDuration = value);
            duration.Enabled = settings.ScreenRecordFixedDuration;
            CheckBox fixedDuration = Check(R("LimitDuration"), settings.ScreenRecordFixedDuration, value =>
            {
                settings.ScreenRecordFixedDuration = value;
                duration.Enabled = value;
            });
            duration.AccessibleName = R("LimitDuration");
            AddControlRow(fixedDuration, WithUnit(duration, T("lblScreenRecorderFixedDuration")));
            AddCheck(T("cbScreenRecordConfirmAbort"), settings.ScreenRecordAskConfirmationOnAbort,
                value => settings.ScreenRecordAskConfirmationOnAbort = value);
        }

        private void AddCommandSettings()
        {
            AddHeading(R("FFmpegCommand"), () => UseFFmpeg);
            AddCheck(F("cbUseCustomFFmpegPath"), FFmpeg.OverrideCLIPath, async value =>
            {
                FFmpeg.OverrideCLIPath = value;
                UpdateSettings();
                await RefreshDevicesAsync();
            }, () => UseFFmpeg);

            TextBox path = new TextBox { Text = FFmpeg.CLIPath, Dock = DockStyle.Fill };
            path.TextChanged += (sender, e) => FFmpeg.CLIPath = path.Text;
            path.Validated += async (sender, e) => await RefreshDevicesAsync();
            Button browse = ActionButton(F("btnFFmpegBrowse"), async () =>
            {
                if (FileHelpers.BrowseFile(R("BrowseFFmpeg"), path, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), true,
                    R("ExecutableFiles") + " (*.exe)|*.exe"))
                {
                    await RefreshDevicesAsync();
                }
            });
            browse.AccessibleName = R("BrowseFFmpeg");
            TableLayoutPanel pathPicker = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2
            };
            pathPicker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            pathPicker.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathPicker.Controls.Add(path, 0, 0);
            pathPicker.Controls.Add(browse, 1, 0);
            AddRow(R("ExecutablePath"), pathPicker, () => UseFFmpeg && FFmpeg.OverrideCLIPath);

            TextBox userArgs = new TextBox { Text = FFmpeg.UserArgs, Dock = DockStyle.Fill };
            userArgs.TextChanged += (sender, e) =>
            {
                FFmpeg.UserArgs = userArgs.Text;
                UpdateCommandPreview();
            };
            AddRow(F("lblCommandLineArgs"), userArgs, () => UseFFmpeg);
            AddCheck(R("EditCommand"), FFmpeg.UseCustomCommands, value =>
            {
                FFmpeg.UseCustomCommands = value;
                if (value && string.IsNullOrEmpty(FFmpeg.CustomCommands))
                {
                    FFmpeg.CustomCommands = PreviewOptions().GetFFmpegArgs(true) ?? "";
                }
            }, () => UseFFmpeg && !UseTwoPass);

            commandPreview = new TextBox
            {
                Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Dock = DockStyle.Fill,
                Height = 84, AccessibleName = R("CommandPreview")
            };
            commandPreview.TextChanged += (sender, e) =>
            {
                if (!updatingPreview && FFmpeg.UseCustomCommands)
                {
                    FFmpeg.CustomCommands = commandPreview.Text;
                }
            };
            AddRow(R("CommandPreview"), commandPreview, () => UseFFmpeg);
            AddRow(null, ActionButton(F("btnResetOptions"), async () =>
            {
                if (MessageBox.Show(this, R("ResetFFmpeg"), Resources.Confirmation, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    settings.FFmpegOptions = new FFmpegOptions { OverrideCLIPath = FFmpeg.OverrideCLIPath, CLIPath = FFmpeg.CLIPath };
                    BuildSettings();
                    ShareXResources.ApplyCustomThemeToControl(this);
                    await RefreshDevicesAsync(true);
                }
            }), () => UseFFmpeg);
        }

        private ScreenRecordingOptions PreviewOptions()
        {
            bool gif = FFmpeg.IsVideoSourceSelected && FFmpeg.VideoCodec == FFmpegVideoCodec.gif;
            return new ScreenRecordingOptions
            {
                IsRecording = true,
                IsLossless = UseTwoPass,
                FFmpeg = FFmpeg,
                FPS = gif ? settings.GIFFPS : settings.ScreenRecordFPS,
                Duration = settings.ScreenRecordFixedDuration ? settings.ScreenRecordDuration : 0,
                OutputPath = "output." + FFmpeg.Extension,
                CaptureArea = Screen.PrimaryScreen.Bounds,
                DrawCursor = settings.ScreenRecordShowCursor
            };
        }

        private void UpdateCommandPreview()
        {
            if (!UseFFmpeg || commandPreview == null) return;

            updatingPreview = true;
            try
            {
                bool useCustomCommand = FFmpeg.UseCustomCommands && !UseTwoPass;
                commandPreview.ReadOnly = !useCustomCommand;
                commandPreview.Text = useCustomCommand ? FFmpeg.CustomCommands : PreviewOptions().GetFFmpegArgs();
            }
            finally
            {
                updatingPreview = false;
            }
        }

        private void UpdateSettings()
        {
            layout.SuspendLayout();
            foreach (var (control, visible) in conditionalControls)
            {
                control.Visible = visible();
            }
            layout.ResumeLayout(true);
            UpdateCommandPreview();
        }

        private bool VideoCodecIs(params FFmpegVideoCodec[] codecs) => HasVideo && codecs.Contains(FFmpeg.VideoCodec);
        private bool AudioCodecIs(FFmpegAudioCodec codec) => HasAudio && FFmpeg.AudioCodec == codec;

        private ComboBox AddSource(string label, Action<string> change, Func<bool> visible)
        {
            ComboBox combo = DropDown();
            combo.SelectedIndexChanged += (sender, e) =>
            {
                if (!updatingSources && combo.SelectedItem is Choice<string> item)
                {
                    change(item.Value);
                    UpdateSettings();
                }
            };
            AddRow(label, combo, visible);
            return combo;
        }

        private void SetDeviceChoices(DirectShowDevices devices)
        {
            var videoDevices = new List<FFmpegCaptureDevice> { FFmpegCaptureDevice.None, FFmpegCaptureDevice.GDIGrab };
            if (Helpers.IsWindows10OrGreater())
            {
                videoDevices.Add(FFmpegCaptureDevice.DDAGrab);
            }

            var audioDevices = new List<FFmpegCaptureDevice> { FFmpegCaptureDevice.None };
            if (devices != null)
            {
                videoDevices.AddRange(devices.VideoDevices.Select(name => new FFmpegCaptureDevice(name, $"dshow ({name})")));
                audioDevices.AddRange(devices.AudioDevices.Select(name => new FFmpegCaptureDevice(name, $"dshow ({name})")));
            }

            updatingSources = true;
            try
            {
                SetDeviceChoices(videoSource, videoDevices, FFmpeg.VideoSource, defaultFFmpeg.VideoSource);
                SetDeviceChoices(audioSource, audioDevices, FFmpeg.AudioSource, defaultFFmpeg.AudioSource);
            }
            finally
            {
                updatingSources = false;
            }
        }

        private void SetDeviceChoices(ComboBox combo, List<FFmpegCaptureDevice> devices, string selected, string defaultValue)
        {
            selected ??= "";
            int index = devices.FindIndex(device => string.Equals(device.Value, selected, StringComparison.OrdinalIgnoreCase));
            if (index < 0)
            {
                index = devices.Count;
                devices.Add(new FFmpegCaptureDevice(selected, $"dshow ({selected})"));
            }

            combo.BeginUpdate();
            combo.Items.Clear();
            foreach (FFmpegCaptureDevice device in devices)
            {
                string caption = device.Value.Length == 0 ? R("None") : device.Title;
                combo.Items.Add(new Choice<string>(device.Value, DisplayChoice(caption, device.Value == defaultValue)));
            }
            combo.SelectedIndex = index;
            combo.EndUpdate();
        }

        private async Task RefreshDevicesAsync(bool force = false, bool selectInstalledDevices = false)
        {
            if (IsDisposed || Disposing || layout.Disposing || !Visible || !Enabled || !UseFFmpeg) return;

            string path;
            try
            {
                path = FFmpeg.FFmpegPath;
            }
            catch (Exception e) when (e is ArgumentException or IOException or NotSupportedException)
            {
                DebugHelper.WriteException(e);
                return;
            }

            if (!force && string.Equals(path, probedPath, StringComparison.OrdinalIgnoreCase)) return;

            probedPath = path;
            int request = ++deviceRequest;
            DirectShowDevices devices = null;
            if (File.Exists(path))
            {
                try
                {
                    devices = await Task.Run(() =>
                    {
                        using FFmpegCLIManager ffmpeg = new FFmpegCLIManager(path);
                        return ffmpeg.GetDirectShowDevices();
                    });
                }
                catch (Exception e)
                {
                    DebugHelper.WriteException(e);
                }
            }

            if (IsDisposed || request != deviceRequest) return;

            if (selectInstalledDevices && devices != null)
            {
                string videoDevice = FFmpegCaptureDevice.ScreenCaptureRecorder.Value;
                string audioDevice = FFmpegCaptureDevice.VirtualAudioCapturer.Value;
                if (devices.VideoDevices.Contains(videoDevice, StringComparer.OrdinalIgnoreCase)) FFmpeg.VideoSource = videoDevice;
                if (devices.AudioDevices.Contains(audioDevice, StringComparer.OrdinalIgnoreCase)) FFmpeg.AudioSource = audioDevice;
            }

            SetDeviceChoices(devices);
            UpdateSettings();
        }

        private async Task InstallHelperDevicesAsync()
        {
            string filePath = FileHelpers.GetAbsolutePath("recorder-devices-0.12.10-setup.exe");
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show(this, string.Format(R("DeviceInstallerMissing"), filePath), "ShareX", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                bool installed = await Task.Run(() =>
                {
                    using Process process = Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                    return process != null && process.WaitForExit(5 * 60 * 1000) && process.ExitCode == 0;
                });
                if (installed) await RefreshDevicesAsync(true, true);
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                if (!IsDisposed) MessageBox.Show(this, e.Message, "ShareX", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AddEnum<T>(string label, T value, T defaultValue, Action<T> change, Func<bool> visible) where T : struct, Enum =>
            AddChoices(label, Enum.GetValues<T>().Select(item => (item, item.GetDescription())), value, defaultValue, change, visible);

        private void AddChoices<T>(string label, IEnumerable<(T Value, string Label)> choices, T selected, T defaultValue,
            Action<T> change, Func<bool> visible = null)
        {
            ComboBox combo = DropDown();
            EqualityComparer<T> comparer = EqualityComparer<T>.Default;
            foreach (var (value, caption) in choices)
            {
                int index = combo.Items.Add(new Choice<T>(value, DisplayChoice(caption, comparer.Equals(value, defaultValue))));
                if (comparer.Equals(value, selected))
                {
                    combo.SelectedIndex = index;
                }
            }

            if (combo.SelectedIndex < 0)
            {
                combo.SelectedIndex = combo.Items.Cast<Choice<T>>().ToList().FindIndex(item => comparer.Equals(item.Value, defaultValue));
            }

            combo.SelectedIndexChanged += (sender, e) =>
            {
                if (combo.SelectedItem is Choice<T> item)
                {
                    change(item.Value);
                    UpdateSettings();
                }
            };
            AddRow(label, combo, visible);
        }

        private string DisplayChoice(string label, bool isDefault) => isDefault ? string.Format(R("DefaultChoice"), label) : label;
        private sealed record Choice<T>(T Value, string Label)
        {
            public override string ToString() => Label;
        }

        private static ComboBox DropDown()
        {
            ComboBox combo = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            combo.DropDown += (sender, e) =>
            {
                int textWidth = combo.Items.Cast<object>().Select(item => TextRenderer.MeasureText(item.ToString(), combo.Font).Width)
                    .DefaultIfEmpty().Max();
                combo.DropDownWidth = Math.Max(combo.Width, textWidth + SystemInformation.VerticalScrollBarWidth);
            };
            return combo;
        }
        private static FlowLayoutPanel ButtonRow() => new() { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
        private static Button ActionButton(string text, Action action)
        {
            Button button = new Button { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Text = text, UseVisualStyleBackColor = true };
            button.Click += (sender, e) => action();
            return button;
        }

        private void AddHeading(string text, Func<bool> visible = null) =>
            AddRow(null, new Label { Text = text, Font = headingFont, AutoSize = true, Margin = new Padding(3, 10, 3, 3) }, visible);

        private void AddCheck(string text, bool value, Action<bool> change, Func<bool> visible = null) =>
            AddRow(null, Check(text, value, change), visible);

        private CheckBox Check(string text, bool value, Action<bool> change)
        {
            CheckBox checkBox = new CheckBox { AutoSize = true, Checked = value, Text = text, UseVisualStyleBackColor = true, Anchor = AnchorStyles.Left };
            checkBox.CheckedChanged += (sender, e) =>
            {
                change(checkBox.Checked);
                UpdateSettings();
            };
            return checkBox;
        }

        private void AddNumber(string label, int value, int min, int max, Action<int> change, Func<bool> visible = null) =>
            AddRow(label, NumericInput(value, min, max, 0, 1, number => change((int)number)), visible);

        private static string FormatBitrate(int value) => string.Format("{0} {1}", value, F("lblNVENCBitrateK"));

        private void AddBitrate(int value, Action<int> change, Func<bool> visible, int max = 100000) =>
            AddRow(F("lblNVENCBitrate"), WithUnit(NumericInput(value, 100, max, 0, 100, number => change((int)number)),
                F("lblNVENCBitrateK")), visible);

        private NumericUpDown DecimalInput(float value, decimal min, decimal max, Action<float> change) =>
            NumericInput((decimal)value, min, max, 1, 0.5m, number => change((float)number));

        private NumericUpDown NumericInput(decimal value, decimal min, decimal max, int decimalPlaces, decimal increment, Action<decimal> change)
        {
            NumericUpDown numeric = new NumericUpDown
            {
                Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), DecimalPlaces = decimalPlaces,
                Increment = increment, Width = 96, Anchor = AnchorStyles.Left
            };
            numeric.ValueChanged += (sender, e) =>
            {
                change(numeric.Value);
                UpdateCommandPreview();
            };
            return numeric;
        }

        private static FlowLayoutPanel WithUnit(Control input, string unit)
        {
            FlowLayoutPanel row = ButtonRow();
            row.Controls.Add(input);
            row.Controls.Add(new Label { Text = unit, AutoSize = true, Anchor = AnchorStyles.Left });
            return row;
        }

        private void AddRow(string label, Control control, Func<bool> visible = null)
        {
            if (string.IsNullOrEmpty(control.AccessibleName)) control.AccessibleName = label;
            AddControlRow(string.IsNullOrEmpty(label) ? null : new Label { Text = label, AutoSize = true, Anchor = AnchorStyles.Left }, control, visible);
        }

        private void AddControlRow(Control label, Control control, Func<bool> visible = null)
        {
            int index = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            if (label != null)
            {
                layout.Controls.Add(label, 0, index);
                layout.Controls.Add(control, 1, index);
                if (visible != null) conditionalControls.Add((label, visible));
            }
            else
            {
                layout.Controls.Add(control, 0, index);
                layout.SetColumnSpan(control, 2);
            }

            if (visible != null) conditionalControls.Add((control, visible));
        }
    }
}
