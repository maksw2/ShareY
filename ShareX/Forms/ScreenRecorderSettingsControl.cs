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
using ShareX.ScreenRecordingLib;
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
    public sealed partial class ScreenRecorderSettingsControl : UserControl
    {
        private static readonly ComponentResourceManager resources = new(typeof(TaskSettingsForm));
        private static readonly ComponentResourceManager ffmpegResources = new(typeof(FFmpegOptionsForm));
        private static readonly FFmpegOptions defaultFFmpeg = new();

        private readonly List<Action> loadValues = new();
        private readonly List<(Control Control, Func<bool> Visible)> conditionalControls = new();
        private TaskSettingsCapture settings;
        private bool loading, updatingSources, updatingPreview;
        private string probedPath;
        private int deviceRequest;
        private int builtInDeviceRequest;
        private bool updatingBuiltInDevices;
        private BuiltInDevices builtInDevices = BuiltInDevices.Empty;

        private FFmpegOptions FFmpeg => settings.FFmpegOptions;
        private bool UseNative => settings.ScreenRecordUseNative;
        private bool UseFFmpeg => !UseNative;
        private bool HasVideo => UseFFmpeg && FFmpeg.IsVideoSourceSelected;
        private bool ShowFFmpegAudio => UseFFmpeg && (!FFmpeg.IsVideoSourceSelected || !FFmpeg.IsAnimatedImage);
        private bool HasAudio => UseFFmpeg && FFmpeg.IsAudioSourceSelected;
        private bool UseTwoPass => settings.ScreenRecordTwoPassEncoding || (FFmpeg.IsVideoSourceSelected && FFmpeg.IsAnimatedImage);

        public ScreenRecorderSettingsControl()
        {
            InitializeComponent();
            LocalizeControls();
            BindCaptureSettings();
            BindVideoSettings();
            BindAudioSettings();
            BindCameraSettings();
            BindGIFSettings();
            BindTimingSettings();
            BindCommandSettings();

            VisibleChanged += async (_, _) => await RefreshCaptureDevicesAsync();
            EnabledChanged += async (_, _) => await RefreshCaptureDevicesAsync();
        }

        internal void Bind(TaskSettingsCapture captureSettings)
        {
            settings = captureSettings;
            settings.FFmpegOptions ??= new FFmpegOptions();
            LoadValues();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                deviceRequest++;
                builtInDeviceRequest++;
            }
            base.Dispose(disposing);
        }

        internal static string ExecutableRequired => R("ExecutableRequired");

        private static string R(string key) => resources.GetString("ScreenRecorder." + key);
        private static string T(string control) => resources.GetString(control + ".Text").TrimEnd(':', '：', ' ', '\u00a0');
        private static string F(string control) => ffmpegResources.GetString(control + ".Text").TrimEnd(':', '：', ' ', '\u00a0');

        private void LocalizeControls()
        {
            lblBackend.Text = R("Backend");
            lblCapture.Text = T("tpCapture");
            lblVideoSource.Text = F("lblVideoSource");
            cbCursor.Text = T("cbScreenRecorderShowCursor");
            cbTransparentRegion.Text = T("cbScreenRecordTransparentRegion");
            cbCamera.Text = R("CameraOverlay");
            lblCamera.Text = R("Camera");
            lblSystemAudioDevice.Text = R("SystemAudioDevice");
            lblMicrophoneDevice.Text = R("MicrophoneDevice");
            lblCameraDevice.Text = R("CameraDevice");
            lblCameraShape.Text = R("CameraShape");
            lblCameraWidth.Text = R("CameraWidth");
            lblCameraPosition.Text = R("CameraPosition");
            btnRefresh.Text = R("RefreshDevices");
            btnInstall.Text = F("btnInstallHelperDevices");
            btnHelp.Text = F("btnHelperDevicesHelp");
            lblVideo.Text = R("Video");
            lblVideoFPS.Text = R("FrameRate");
            lblBuiltInBitrateUnit.Text = F("lblNVENCBitrateK");
            lblBuiltInBitrate.Text = F("lblNVENCBitrate");
            cbHardwareEncoder.Text = R("HardwareEncoder");
            lblVideoEncoder.Text = F("lblVideoEncoder");
            lblX264Preset.Text = F("lblx264Preset");
            lblRateControl.Text = R("RateControl");
            lblCRF.Text = R("CRF");
            lblX264BitrateUnit.Text = F("lblNVENCBitrateK");
            lblX264Bitrate.Text = F("lblNVENCBitrate");
            lblVpxBitrateUnit.Text = F("lblNVENCBitrateK");
            lblVpxBitrate.Text = F("lblNVENCBitrate");
            lblXvidQuality.Text = F("lblXvidQscale");
            lblNvencPreset.Text = F("lblNVENCPreset");
            lblNvencTune.Text = F("lblNVENCTune");
            lblNvencBitrateUnit.Text = F("lblNVENCBitrateK");
            lblNvencBitrate.Text = F("lblNVENCBitrate");
            lblAmfUsage.Text = F("lblAMFUsage");
            lblAmfQuality.Text = F("lblAMFQuality");
            lblAmfBitrateUnit.Text = F("lblNVENCBitrateK");
            lblAmfBitrate.Text = F("lblNVENCBitrate");
            lblQsvPreset.Text = F("lblQSVPreset");
            lblQsvBitrateUnit.Text = F("lblNVENCBitrateK");
            lblQsvBitrate.Text = F("lblNVENCBitrate");
            cbTwoPass.Text = R("TwoPassEncoding");
            lblAudio.Text = R("Audio");
            cbSystemAudio.Text = R("SystemAudio");
            cbMicrophone.Text = R("Microphone");
            lblAudioSource.Text = F("lblAudioSource");
            lblAudioEncoder.Text = F("lblAudioEncoder");
            lblAacBitrate.Text = F("lblAACBitrate");
            lblOpusBitrate.Text = F("lblOpusBitrate");
            lblVorbisQuality.Text = F("lblVorbisQuality");
            lblMp3Quality.Text = F("lblMP3Quality");
            lblGIFFPS.Text = R("FrameRate");
            lblPalette.Text = F("lblGIFStatsMode");
            lblDither.Text = F("lblGIFDither");
            lblBayerScale.Text = R("BayerScale");
            lblTiming.Text = R("StartAndStop");
            lblStartMode.Text = R("Start");
            lblDelayUnit.Text = T("lblScreenRecorderStartDelay");
            lblDelay.Text = R("StartDelay");
            cbFixedDuration.Text = R("LimitDuration");
            lblDurationUnit.Text = T("lblScreenRecorderFixedDuration");
            cbConfirmAbort.Text = T("cbScreenRecordConfirmAbort");
            lblFFmpegCommand.Text = R("FFmpegCommand");
            cbOverridePath.Text = F("cbUseCustomFFmpegPath");
            btnBrowse.Text = F("btnFFmpegBrowse");
            lblExecutable.Text = R("ExecutablePath");
            lblArguments.Text = F("lblCommandLineArgs");
            cbCustomCommands.Text = R("EditCommand");
            lblPreview.Text = R("CommandPreview");
            btnReset.Text = F("btnResetOptions");
            btnBrowse.AccessibleName = R("BrowseFFmpeg");
            btnHelp.AccessibleName = F("lblHelperDevices");
            commandPreview.AccessibleName = lblPreview.Text;
            nudDuration.AccessibleName = cbFixedDuration.Text;

            foreach (Control control in layout.Controls)
            {
                int row = layout.GetRow(control);
                if (layout.GetColumn(control) == 1 && string.IsNullOrEmpty(control.AccessibleName) &&
                    layout.GetControlFromPosition(0, row) is Label label)
                {
                    control.AccessibleName = label.Text;
                    if (control is FlowLayoutPanel { Controls.Count: > 0 } flow)
                    {
                        flow.Controls[0].AccessibleName = label.Text;
                    }
                }
            }
        }

        private void LoadValues()
        {
            loading = true;
            deviceRequest++;
            builtInDeviceRequest++;
            probedPath = null;
            layout.SuspendLayout();
            try
            {
                foreach (Action load in loadValues)
                {
                    load();
                }

                txtExecutable.Text = FFmpeg.CLIPath;
                txtArguments.Text = FFmpeg.UserArgs;
                SetDeviceChoices(null);
                UpdateBuiltInDeviceChoices();
                UpdateSettings();
            }
            finally
            {
                layout.ResumeLayout(true);
                loading = false;
            }
        }

        private void BindCaptureSettings()
        {
            BindChoices(cbBackend, new[] { (true, R("Native")), (false, "FFmpeg") }, () => UseNative, true,
                value => settings.ScreenRecordUseNative = value);
            cbBackend.SelectedIndexChanged += async (_, _) =>
            {
                if (!loading) await RefreshCaptureDevicesAsync();
            };

            BindSource(cbVideoSource, value => FFmpeg.VideoSource = value);
            BindCheck(cbCursor, () => settings.ScreenRecordShowCursor, value => settings.ScreenRecordShowCursor = value);
            BindCheck(cbTransparentRegion, () => settings.ScreenRecordTransparentRegion, value => settings.ScreenRecordTransparentRegion = value);
            ShowWhen(() => UseFFmpeg, lblVideoSource, cbVideoSource);
            btnRefresh.Click += async (_, _) => await RefreshCaptureDevicesAsync(true);
#if !MicrosoftStore
            ShowWhen(() => UseFFmpeg, btnInstall, btnHelp);
            btnInstall.Click += async (_, _) => await InstallHelperDevicesAsync();
            btnHelp.Click += (_, _) => URLHelpers.OpenURL("https://github.com/rdp/screen-capture-recorder-to-video-windows-free");
#else
            btnInstall.Visible = false;
            btnHelp.Visible = false;
#endif
        }

        private void BindVideoSettings()
        {
            nudVideoFPS.Maximum = HelpersOptions.DevMode ? 300 : 60;
            BindNumber(nudVideoFPS, () => settings.ScreenRecordFPS, value => settings.ScreenRecordFPS = (int)value);
            BindNumber(nudBuiltInBitrate, () => settings.ScreenRecordVideoBitrate, value => settings.ScreenRecordVideoBitrate = (int)value);
            BindCheck(cbHardwareEncoder, () => settings.ScreenRecordRequireHardwareEncoder, value => settings.ScreenRecordRequireHardwareEncoder = value);

            var videoEncoders = Enum.GetValues<FFmpegVideoCodec>().Select(codec =>
            {
                string description = codec.GetDescription();
                string extension = new FFmpegOptions { VideoCodec = codec }.Extension.ToUpperInvariant();
                return (codec, description.Equals(extension, StringComparison.OrdinalIgnoreCase) ? description : description + ", " + extension);
            });
            BindChoices(cbVideoEncoder, videoEncoders, () => FFmpeg.VideoCodec, defaultFFmpeg.VideoCodec,
                value => FFmpeg.VideoCodec = value);
            BindEnum(cbX264Preset, () => FFmpeg.x264_Preset, defaultFFmpeg.x264_Preset, value => FFmpeg.x264_Preset = value);
            BindChoices(cbRateControl, new[] { (false, R("ConstantQuality")), (true, F("lblNVENCBitrate")) },
                () => FFmpeg.x264_Use_Bitrate, defaultFFmpeg.x264_Use_Bitrate, value => FFmpeg.x264_Use_Bitrate = value);
            BindNumber(nudCRF, () => FFmpeg.x264_CRF, value => FFmpeg.x264_CRF = (int)value);
            BindNumber(nudX264Bitrate, () => FFmpeg.x264_Bitrate, value => FFmpeg.x264_Bitrate = (int)value);
            BindNumber(nudVpxBitrate, () => FFmpeg.VPx_Bitrate, value => FFmpeg.VPx_Bitrate = (int)value);
            BindNumber(nudXvidQuality, () => FFmpeg.XviD_QScale, value => FFmpeg.XviD_QScale = (int)value);
            BindEnum(cbNvencPreset, () => FFmpeg.NVENC_Preset, defaultFFmpeg.NVENC_Preset, value => FFmpeg.NVENC_Preset = value);
            BindEnum(cbNvencTune, () => FFmpeg.NVENC_Tune, defaultFFmpeg.NVENC_Tune, value => FFmpeg.NVENC_Tune = value);
            BindNumber(nudNvencBitrate, () => FFmpeg.NVENC_Bitrate, value => FFmpeg.NVENC_Bitrate = (int)value);
            BindEnum(cbAmfUsage, () => FFmpeg.AMF_Usage, defaultFFmpeg.AMF_Usage, value => FFmpeg.AMF_Usage = value);
            BindEnum(cbAmfQuality, () => FFmpeg.AMF_Quality, defaultFFmpeg.AMF_Quality, value => FFmpeg.AMF_Quality = value);
            BindNumber(nudAmfBitrate, () => FFmpeg.AMF_Bitrate, value => FFmpeg.AMF_Bitrate = (int)value);
            BindEnum(cbQsvPreset, () => FFmpeg.QSV_Preset, defaultFFmpeg.QSV_Preset, value => FFmpeg.QSV_Preset = value);
            BindNumber(nudQsvBitrate, () => FFmpeg.QSV_Bitrate, value => FFmpeg.QSV_Bitrate = (int)value);
            BindCheck(cbTwoPass, () => settings.ScreenRecordTwoPassEncoding, value => settings.ScreenRecordTwoPassEncoding = value);

            ShowWhen(() => UseNative || HasVideo, lblVideo, lblVideoFPS, nudVideoFPS);
            ShowWhen(() => UseNative, lblBuiltInBitrate, flowBuiltInBitrate, cbHardwareEncoder);
            ShowWhen(() => HasVideo, lblVideoEncoder, cbVideoEncoder);
            bool X264() => VideoCodecIs(FFmpegVideoCodec.libx264, FFmpegVideoCodec.libx265);
            ShowWhen(X264, lblX264Preset, cbX264Preset, lblRateControl, cbRateControl);
            ShowWhen(() => X264() && !FFmpeg.x264_Use_Bitrate, lblCRF, nudCRF);
            ShowWhen(() => X264() && FFmpeg.x264_Use_Bitrate, lblX264Bitrate, flowX264Bitrate);
            ShowWhen(() => VideoCodecIs(FFmpegVideoCodec.libvpx, FFmpegVideoCodec.libvpx_vp9), lblVpxBitrate, flowVpxBitrate);
            ShowWhen(() => VideoCodecIs(FFmpegVideoCodec.libxvid), lblXvidQuality, nudXvidQuality);
            ShowWhen(() => VideoCodecIs(FFmpegVideoCodec.h264_nvenc, FFmpegVideoCodec.hevc_nvenc),
                lblNvencPreset, cbNvencPreset, lblNvencTune, cbNvencTune, lblNvencBitrate, flowNvencBitrate);
            ShowWhen(() => VideoCodecIs(FFmpegVideoCodec.h264_amf, FFmpegVideoCodec.hevc_amf),
                lblAmfUsage, cbAmfUsage, lblAmfQuality, cbAmfQuality, lblAmfBitrate, flowAmfBitrate);
            ShowWhen(() => VideoCodecIs(FFmpegVideoCodec.h264_qsv, FFmpegVideoCodec.hevc_qsv),
                lblQsvPreset, cbQsvPreset, lblQsvBitrate, flowQsvBitrate);
            ShowWhen(() => HasVideo && !FFmpeg.IsAnimatedImage, cbTwoPass);
        }

        private void BindAudioSettings()
        {
            BindCheck(cbSystemAudio, () => settings.ScreenRecordSystemAudio, value => settings.ScreenRecordSystemAudio = value);
            BindCheck(cbMicrophone, () => settings.ScreenRecordMicrophone, value => settings.ScreenRecordMicrophone = value);
            BindSource(cbAudioSource, value => FFmpeg.AudioSource = value);
            BindEnum(cbAudioEncoder, () => FFmpeg.AudioCodec, defaultFFmpeg.AudioCodec, value => FFmpeg.AudioCodec = value);
            BindChoices(cbAacBitrate, Helpers.Range(64, 320, 32).Select(value => (value, FormatBitrate(value))), () => FFmpeg.AAC_Bitrate,
                defaultFFmpeg.AAC_Bitrate, value => FFmpeg.AAC_Bitrate = value);
            BindChoices(cbOpusBitrate, Helpers.Range(32, 512, 32).Select(value => (value, FormatBitrate(value))), () => FFmpeg.Opus_Bitrate,
                defaultFFmpeg.Opus_Bitrate, value => FFmpeg.Opus_Bitrate = value);
            BindChoices(cbVorbisQuality, Helpers.Range(0, 10).Select(value => (value, value.ToString())), () => FFmpeg.Vorbis_QScale,
                defaultFFmpeg.Vorbis_QScale, value => FFmpeg.Vorbis_QScale = value);
            BindChoices(cbMp3Quality, Helpers.Range(9, 0).Select(value => (value, value.ToString())), () => FFmpeg.MP3_QScale,
                defaultFFmpeg.MP3_QScale, value => FFmpeg.MP3_QScale = value);

            ShowWhen(() => UseNative || ShowFFmpegAudio, lblAudio);
            ShowWhen(() => UseNative, cbSystemAudio, cbMicrophone);
            ShowWhen(() => UseNative && settings.ScreenRecordSystemAudio, lblSystemAudioDevice, cbSystemAudioDevice);
            ShowWhen(() => UseNative && settings.ScreenRecordMicrophone, lblMicrophoneDevice, cbMicrophoneDevice);
            BindBuiltInDevice(cbSystemAudioDevice, value => settings.ScreenRecordSystemAudioDeviceId = value);
            BindBuiltInDevice(cbMicrophoneDevice, value => settings.ScreenRecordMicrophoneDeviceId = value);
            ShowWhen(() => ShowFFmpegAudio, lblAudioSource, cbAudioSource);
            ShowWhen(() => HasAudio, lblAudioEncoder, cbAudioEncoder);
            ShowWhen(() => AudioCodecIs(FFmpegAudioCodec.libvoaacenc), lblAacBitrate, cbAacBitrate);
            ShowWhen(() => AudioCodecIs(FFmpegAudioCodec.libopus), lblOpusBitrate, cbOpusBitrate);
            ShowWhen(() => AudioCodecIs(FFmpegAudioCodec.libvorbis), lblVorbisQuality, cbVorbisQuality);
            ShowWhen(() => AudioCodecIs(FFmpegAudioCodec.libmp3lame), lblMp3Quality, cbMp3Quality);
        }

        private void BindCameraSettings()
        {
            BindCheck(cbCamera, () => settings.ScreenRecordCamera, value => settings.ScreenRecordCamera = value);
            BindBuiltInDevice(cbCameraDevice, value => settings.ScreenRecordCameraDeviceId = value);
            ShowWhen(() => UseNative, lblCamera, cbCamera);
            BindChoices(cbCameraShape, new[]
            {
                (CameraOverlayShape.Rectangle, R("CameraRectangle")),
                (CameraOverlayShape.Circle, R("CameraCircle"))
            }, () => settings.ScreenRecordCameraShape, CameraOverlayShape.Rectangle, value => settings.ScreenRecordCameraShape = value);
            BindNumber(nudCameraWidth, () => settings.ScreenRecordCameraWidthPercent, value => settings.ScreenRecordCameraWidthPercent = (int)value);
            BindChoices(cbCameraPosition, new[]
            {
                (CameraOverlayPosition.TopLeft, R("CameraTopLeft")),
                (CameraOverlayPosition.TopRight, R("CameraTopRight")),
                (CameraOverlayPosition.BottomLeft, R("CameraBottomLeft")),
                (CameraOverlayPosition.BottomRight, R("CameraBottomRight"))
            }, () => settings.ScreenRecordCameraPosition, CameraOverlayPosition.BottomRight, value => settings.ScreenRecordCameraPosition = value);
            ShowWhen(() => UseNative && settings.ScreenRecordCamera, lblCameraDevice, cbCameraDevice,
                lblCameraShape, cbCameraShape, lblCameraWidth, nudCameraWidth, lblCameraPosition, cbCameraPosition);
        }

        private void BindGIFSettings()
        {
            nudGIFFPS.Maximum = HelpersOptions.DevMode ? 60 : 30;
            BindNumber(nudGIFFPS, () => settings.GIFFPS, value => settings.GIFFPS = (int)value);
            BindChoices(cbPalette, new[]
            {
                (FFmpegPaletteGenStatsMode.full, R("PaletteFull")),
                (FFmpegPaletteGenStatsMode.diff, R("PaletteDiff")),
                (FFmpegPaletteGenStatsMode.single, R("PaletteSingle"))
            }, () => FFmpeg.GIFStatsMode, defaultFFmpeg.GIFStatsMode, value => FFmpeg.GIFStatsMode = value);
            BindChoices(cbDither, Enum.GetValues<FFmpegPaletteUseDither>().Select(value =>
                (value, value == FFmpegPaletteUseDither.none ? R("None") : value.GetDescription())),
                () => FFmpeg.GIFDither, defaultFFmpeg.GIFDither, value => FFmpeg.GIFDither = value);
            BindNumber(nudBayerScale, () => FFmpeg.GIFBayerScale, value => FFmpeg.GIFBayerScale = (int)value);

            ShowWhen(() => UseFFmpeg, lblPalette, cbPalette, lblDither, cbDither);
            ShowWhen(() => UseFFmpeg && FFmpeg.GIFDither == FFmpegPaletteUseDither.bayer, lblBayerScale, nudBayerScale);
        }

        private void BindTimingSettings()
        {
            BindChoices(cbStartMode, new[] { (true, R("Automatic")), (false, R("Manual")) },
                () => settings.ScreenRecordAutoStart, true, value => settings.ScreenRecordAutoStart = value);
            BindNumber(nudDelay, () => (decimal)settings.ScreenRecordStartDelay, value => settings.ScreenRecordStartDelay = (float)value);
            BindNumber(nudDuration, () => (decimal)settings.ScreenRecordDuration, value => settings.ScreenRecordDuration = (float)value);
            BindCheck(cbFixedDuration, () => settings.ScreenRecordFixedDuration, value => settings.ScreenRecordFixedDuration = value);
            BindCheck(cbConfirmAbort, () => settings.ScreenRecordAskConfirmationOnAbort, value => settings.ScreenRecordAskConfirmationOnAbort = value);

            ShowWhen(() => settings.ScreenRecordAutoStart, lblDelay, flowDelay);
        }

        private void BindCommandSettings()
        {
            BindCheck(cbOverridePath, () => FFmpeg.OverrideCLIPath, value => FFmpeg.OverrideCLIPath = value);
            cbOverridePath.CheckedChanged += async (_, _) =>
            {
                if (!loading) await RefreshDevicesAsync();
            };

            txtExecutable.TextChanged += (_, _) =>
            {
                if (!loading && settings != null) FFmpeg.CLIPath = txtExecutable.Text;
            };
            txtExecutable.Validated += async (_, _) => await RefreshDevicesAsync();
            btnBrowse.Click += async (_, _) =>
            {
                if (FileHelpers.BrowseFile(R("BrowseFFmpeg"), txtExecutable, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), true,
                    R("ExecutableFiles") + " (*.exe)|*.exe"))
                {
                    await RefreshDevicesAsync();
                }
            };
            txtArguments.TextChanged += (_, _) =>
            {
                if (loading || settings == null) return;
                FFmpeg.UserArgs = txtArguments.Text;
                UpdateCommandPreview();
            };
            BindCheck(cbCustomCommands, () => FFmpeg.UseCustomCommands, value =>
            {
                FFmpeg.UseCustomCommands = value;
                if (value && string.IsNullOrEmpty(FFmpeg.CustomCommands))
                {
                    FFmpeg.CustomCommands = PreviewOptions().GetFFmpegArgs(true) ?? "";
                }
            });
            commandPreview.TextChanged += (_, _) =>
            {
                if (!updatingPreview && settings != null && FFmpeg.UseCustomCommands)
                {
                    FFmpeg.CustomCommands = commandPreview.Text;
                }
            };
            btnReset.Click += async (_, _) =>
            {
                if (MessageBox.Show(this, R("ResetFFmpeg"), Resources.Confirmation, MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information) == DialogResult.Yes)
                {
                    settings.FFmpegOptions = new FFmpegOptions { OverrideCLIPath = FFmpeg.OverrideCLIPath, CLIPath = FFmpeg.CLIPath };
                    LoadValues();
                    await RefreshDevicesAsync(true);
                }
            };

            ShowWhen(() => UseFFmpeg, lblFFmpegCommand, cbOverridePath, lblArguments, txtArguments, lblPreview, commandPreview, btnReset);
            ShowWhen(() => UseFFmpeg && FFmpeg.OverrideCLIPath, lblExecutable, pathPicker);
            ShowWhen(() => UseFFmpeg && !UseTwoPass, cbCustomCommands);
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
            if (!UseFFmpeg) return;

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
            nudDuration.Enabled = settings.ScreenRecordFixedDuration;
            layout.ResumeLayout(true);
            UpdateCommandPreview();
        }

        private bool VideoCodecIs(params FFmpegVideoCodec[] codecs) => HasVideo && codecs.Contains(FFmpeg.VideoCodec);
        private bool AudioCodecIs(FFmpegAudioCodec codec) => HasAudio && FFmpeg.AudioCodec == codec;

        private void BindSource(ComboBox combo, Action<string> change)
        {
            combo.SelectedIndexChanged += (_, _) =>
            {
                if (!updatingSources && combo.SelectedItem is Choice<string> item)
                {
                    change(item.Value);
                    UpdateSettings();
                }
            };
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
                SetDeviceChoices(cbVideoSource, videoDevices, FFmpeg.VideoSource, defaultFFmpeg.VideoSource);
                SetDeviceChoices(cbAudioSource, audioDevices, FFmpeg.AudioSource, defaultFFmpeg.AudioSource);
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

        private Task RefreshCaptureDevicesAsync(bool force = false)
        {
            if (settings == null || IsDisposed || Disposing || !Visible || !Enabled) return Task.CompletedTask;
            return UseNative ? RefreshBuiltInDevicesAsync() : RefreshDevicesAsync(force);
        }

        private async Task RefreshBuiltInDevicesAsync()
        {
            int request = ++builtInDeviceRequest;
            BuiltInDevices devices = await Task.Run(() => new BuiltInDevices(
                ReadDevices(AudioCaptureDevices.GetSystemAudioDevices),
                ReadDevices(AudioCaptureDevices.GetMicrophones),
                ReadDevices(CameraCaptureDevices.GetCameras)));
            if (IsDisposed || request != builtInDeviceRequest || !UseNative) return;

            builtInDevices = devices;
            UpdateBuiltInDeviceChoices();
        }

        private static IReadOnlyList<T> ReadDevices<T>(Func<IReadOnlyList<T>> getDevices)
        {
            try
            {
                return getDevices();
            }
            catch (Exception e)
            {
                DebugHelper.WriteException(e);
                return Array.Empty<T>();
            }
        }

        private void BindBuiltInDevice(ComboBox combo, Action<string> change)
        {
            combo.SelectedIndexChanged += (_, _) =>
            {
                if (!updatingBuiltInDevices && combo.SelectedItem is Choice<string> item)
                {
                    change(item.Value);
                }
            };
        }

        private void UpdateBuiltInDeviceChoices()
        {
            updatingBuiltInDevices = true;
            try
            {
                SetBuiltInDeviceChoices(cbSystemAudioDevice, builtInDevices.Outputs.Select(d => (d.Id, d.Name)),
                    settings.ScreenRecordSystemAudioDeviceId, R("DefaultSystemAudio"), R("UnavailableSystemAudio"));
                SetBuiltInDeviceChoices(cbMicrophoneDevice, builtInDevices.Microphones.Select(d => (d.Id, d.Name)),
                    settings.ScreenRecordMicrophoneDeviceId, R("DefaultMicrophone"), R("UnavailableMicrophone"));
                SetBuiltInDeviceChoices(cbCameraDevice, builtInDevices.Cameras.Select(d => (d.Id, d.Name)),
                    settings.ScreenRecordCameraDeviceId, DisplayChoice(R("FirstCamera"), true), R("UnavailableCamera"));
            }
            finally
            {
                updatingBuiltInDevices = false;
            }
        }

        private static void SetBuiltInDeviceChoices(ComboBox combo, IEnumerable<(string Id, string Name)> devices,
            string selected, string defaultLabel, string unavailableLabel)
        {
            combo.BeginUpdate();
            try
            {
                combo.Items.Clear();
                combo.Items.Add(new Choice<string>(null, defaultLabel));
                int index = 0;
                foreach (var (id, name) in devices)
                {
                    int deviceIndex = combo.Items.Add(new Choice<string>(id, name));
                    if (string.Equals(id, selected, StringComparison.OrdinalIgnoreCase)) index = deviceIndex;
                }

                if (index == 0 && !string.IsNullOrEmpty(selected))
                {
                    index = combo.Items.Add(new Choice<string>(selected, unavailableLabel));
                }

                combo.SelectedIndex = index;
            }
            finally
            {
                combo.EndUpdate();
            }
        }

        private sealed record BuiltInDevices(IReadOnlyList<AudioCaptureDevice> Outputs,
            IReadOnlyList<AudioCaptureDevice> Microphones, IReadOnlyList<CameraCaptureDevice> Cameras)
        {
            internal static readonly BuiltInDevices Empty = new(Array.Empty<AudioCaptureDevice>(),
                Array.Empty<AudioCaptureDevice>(), Array.Empty<CameraCaptureDevice>());
        }

        private async Task RefreshDevicesAsync(bool force = false, bool selectInstalledDevices = false)
        {
            if (settings == null || IsDisposed || Disposing || !Visible || !Enabled || !UseFFmpeg) return;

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
            if (FFmpegCLIManager.IsExecutablePath(path) && File.Exists(path))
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

#if !MicrosoftStore
        private async Task InstallHelperDevicesAsync()
        {
            string filePath = FileHelpers.GetAbsolutePath("recorder-devices-0.12.10-setup.exe");
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show(this, string.Format(R("DeviceInstallerMissing"), filePath), ShareXResources.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                if (!IsDisposed) MessageBox.Show(this, e.Message, ShareXResources.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
#endif

        private void BindEnum<T>(ComboBox combo, Func<T> selected, T defaultValue, Action<T> change) where T : struct, Enum =>
            BindChoices(combo, Enum.GetValues<T>().Select(value => (value, value.GetDescription())), selected, defaultValue, change);

        private void BindChoices<T>(ComboBox combo, IEnumerable<(T Value, string Label)> choices, Func<T> selected, T defaultValue, Action<T> change)
        {
            EqualityComparer<T> comparer = EqualityComparer<T>.Default;
            foreach (var (value, caption) in choices)
            {
                combo.Items.Add(new Choice<T>(value, DisplayChoice(caption, comparer.Equals(value, defaultValue))));
            }

            loadValues.Add(() =>
            {
                T value = selected();
                var items = combo.Items.Cast<Choice<T>>().ToList();
                int index = items.FindIndex(item => comparer.Equals(item.Value, value));
                combo.SelectedIndex = index >= 0 ? index : items.FindIndex(item => comparer.Equals(item.Value, defaultValue));
            });
            combo.SelectedIndexChanged += (_, _) =>
            {
                if (!loading && settings != null && combo.SelectedItem is Choice<T> item)
                {
                    change(item.Value);
                    UpdateSettings();
                }
            };
        }

        private void BindCheck(CheckBox box, Func<bool> value, Action<bool> change)
        {
            loadValues.Add(() => box.Checked = value());
            box.CheckedChanged += (_, _) =>
            {
                if (loading || settings == null) return;
                change(box.Checked);
                UpdateSettings();
            };
        }

        private void BindNumber(NumericUpDown number, Func<decimal> value, Action<decimal> change)
        {
            loadValues.Add(() => number.SetValue(value()));
            number.ValueChanged += (_, _) =>
            {
                if (loading || settings == null) return;
                change(number.Value);
                UpdateCommandPreview();
            };
        }

        private void ShowWhen(Func<bool> visible, params Control[] controls)
        {
            foreach (Control control in controls)
            {
                conditionalControls.Add((control, visible));
            }
        }

        private static string FormatBitrate(int value) => string.Format("{0} {1}", value, F("lblNVENCBitrateK"));
        private static string DisplayChoice(string label, bool isDefault) => isDefault ? string.Format(R("DefaultChoice"), label) : label;

        private sealed record Choice<T>(T Value, string Label)
        {
            public override string ToString() => Label;
        }

        private void ChoiceDropDown(object sender, EventArgs e)
        {
            ComboBox combo = (ComboBox)sender;
            int textWidth = combo.Items.Cast<object>().Select(item => TextRenderer.MeasureText(item.ToString(), combo.Font).Width)
                .DefaultIfEmpty().Max();
            combo.DropDownWidth = Math.Max(combo.Width, textWidth + SystemInformation.VerticalScrollBarWidth);
        }
    }
}
